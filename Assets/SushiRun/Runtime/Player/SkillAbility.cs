// 스킬 모드의 스킬 (미사일 · 간장 브레스) 로컬판 — 판정 규칙은 Core/Combat/SkillLogic.
// 어떤 스킬을 쓸지는 라운드 시작 때 FeelPrototype이 무작위로 정해요 (캐릭터·스킨과 상관없음).
using System.Collections.Generic;
using SushiRun.Core;
using SushiRun.Core.Combat;
using SushiRun.Core.Movement;
using UnityEngine;

namespace SushiRun.Runtime
{
    [DisallowMultipleComponent]
    public sealed class SkillAbility : MonoBehaviour
    {
        private static readonly List<AttackCandidate> s_candidates = new List<AttackCandidate>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_candidates.Clear();
        }

        public SkillConfig Config = new SkillConfig();

        /// <summary>이번 라운드 스킬 (None = 일반 모드).</summary>
        public SkillKind Kind { get; private set; } = SkillKind.None;

        /// <summary>스킬을 씀 (연출·JellyBody용).</summary>
        public event System.Action<SkillKind> Used;

        private SushiCharacter _ch;
        private float _readyAt;
        private float _breathUntil;
        private readonly HashSet<int> _breathHit = new HashSet<int>();
        private SoyBreathFx _breathFx;

        private void Awake()
        {
            _ch = GetComponent<SushiCharacter>();
        }

        /// <summary>스킬을 바꾸고 바로 쓸 수 있게 (라운드 시작 때).</summary>
        public void SetKind(SkillKind kind)
        {
            Kind = kind;
            _readyAt = 0f;
            StopBreath();
        }

        public bool HasSkill => Kind != SkillKind.None;

        public float CooldownRemaining => Mathf.Max(0f, _readyAt - Time.time);

        public bool IsBreathing => Time.fixedTime < _breathUntil;

        public bool CanUseNow =>
            HasSkill && _ch != null && !_ch.IsDespawned && _ch.Mode != MotorMode.Down && _ch.Mode != MotorMode.GettingUp
            && Time.time >= _readyAt;

        private void FixedUpdate()
        {
            if (_ch == null)
            {
                return;
            }
            if (_ch.Input != null && _ch.Input.ConsumeSkill())
            {
                TryUse();
            }
            if (IsBreathing)
            {
                if (_ch.IsDespawned || _ch.IsDown)
                {
                    StopBreath(); // 맞아서 넘어지거나 떨어지면 브레스 끊김
                }
                else
                {
                    BreathTick();
                }
            }
            else if (_breathFx != null)
            {
                StopBreath();
            }
        }

        public bool TryUse()
        {
            if (!CanUseNow)
            {
                return false;
            }
            _readyAt = Time.time + Config.CooldownOf(Kind);
            Vector3 look = Flat(_ch.transform.forward);
            if (Kind == SkillKind.Missile)
            {
                MissileProjectile.Launch(_ch.Id, _ch.Center + look * 0.75f, look, Config);
            }
            else if (Kind == SkillKind.SoyBreath)
            {
                _breathHit.Clear();
                _breathUntil = Time.fixedTime + Config.BreathDuration;
                _breathFx = SoyBreathFx.Spawn(_ch.transform, Config.BreathRange, Config.BreathHalfAngle);
            }
            Used?.Invoke(Kind);
            return true;
        }

        private void BreathTick()
        {
            Vector3 origin = _ch.Center;
            Vector3 look = Flat(_ch.transform.forward);
            List<SushiCharacter> all = SushiCharacter.All;
            for (int i = 0; i < all.Count; i++)
            {
                SushiCharacter other = all[i];
                if (other == null || other == _ch || other.IsDespawned || other.IsDown || _breathHit.Contains(other.Id))
                {
                    continue;
                }
                if (!SkillLogic.InBreath(ToVec(origin), ToVec(look), ToVec(other.Center), Config.BreathRange, Config.BreathHalfAngle))
                {
                    continue;
                }
                _breathHit.Add(other.Id); // 한 번 뿜는 동안 한 사람은 한 번만
                Vector3 away = other.Center - origin;
                Vec3 knock = SkillLogic.KnockAlong(ToVec(away), Config.BreathKnockHorizontal, Config.BreathKnockUp);
                other.Knock(new Vector3(knock.X, knock.Y, knock.Z), Config.BreathStun);
            }
        }

        private void StopBreath()
        {
            _breathUntil = 0f;
            if (_breathFx != null)
            {
                _breathFx.Stop();
                _breathFx = null;
            }
        }

        /// <summary>지금 쓰면 누군가 맞을 것 같은가 (봇이 쓸지 고를 때). 미사일은 앞쪽 좁은 각도, 브레스는 부채꼴.</summary>
        public bool WouldHitSomeone()
        {
            if (_ch == null || !HasSkill)
            {
                return false;
            }
            Vector3 origin = _ch.Center;
            Vector3 look = Flat(_ch.transform.forward);
            List<SushiCharacter> all = SushiCharacter.All;
            for (int i = 0; i < all.Count; i++)
            {
                SushiCharacter other = all[i];
                if (other == null || other == _ch || other.IsDespawned || other.IsDown)
                {
                    continue;
                }
                bool hit = Kind == SkillKind.Missile
                    ? SkillLogic.InBreath(ToVec(origin), ToVec(look), ToVec(other.Center), Config.MissileRange * 0.6f, 8f)
                    : SkillLogic.InBreath(ToVec(origin), ToVec(look), ToVec(other.Center), Config.BreathRange * 0.8f, Config.BreathHalfAngle * 0.8f);
                if (hit)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnDisable()
        {
            StopBreath();
        }

        public static string NameOf(SkillKind kind)
        {
            switch (kind)
            {
                case SkillKind.Missile:
                    return "미사일";
                case SkillKind.SoyBreath:
                    return "간장 브레스";
                default:
                    return "없음";
            }
        }

        internal static List<AttackCandidate> Candidates(float now)
        {
            s_candidates.Clear();
            List<SushiCharacter> all = SushiCharacter.All;
            for (int i = 0; i < all.Count; i++)
            {
                SushiCharacter other = all[i];
                if (other == null)
                {
                    continue;
                }
                s_candidates.Add(new AttackCandidate
                {
                    Id = other.Id,
                    Position = ToVec(other.Center),
                    Alive = !other.IsDespawned,
                    Down = other.IsDown,
                    Immune = AttackAbility.Book.IsImmune(other.Id, now),
                });
            }
            return s_candidates;
        }

        internal static SushiCharacter FindById(int id)
        {
            List<SushiCharacter> all = SushiCharacter.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].Id == id)
                {
                    return all[i];
                }
            }
            return null;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        internal static Vec3 ToVec(Vector3 v)
        {
            return new Vec3(v.x, v.y, v.z);
        }
    }
}
