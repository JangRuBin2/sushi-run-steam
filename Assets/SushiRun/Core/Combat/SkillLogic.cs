// 스킬 모드 — 방 설정이 "스킬"이면 라운드 시작 때 모두에게 스킬 하나를 무작위로 나눠 줘요.
// 스킬은 캐릭터·스킨과 상관없어요 (판정에 스킨 id 금지). 일반 모드는 아무도 스킬이 없어요.
using System;
using System.Collections.Generic;

namespace SushiRun.Core.Combat
{
    public enum MatchMode
    {
        Normal,
        Skill,
    }

    public enum SkillKind
    {
        None,
        Missile,   // 앞으로 날아가 처음 닿은 상대를 넘어뜨림
        SoyBreath, // 앞쪽 부채꼴로 간장을 뿜어 범위 안 상대를 밀어냄
    }

    [Serializable]
    public sealed class SkillConfig
    {
        public float MissileSpeed = 18f;
        public float MissileRange = 30f;
        public float MissileHitRadius = 0.7f;
        public float MissileKnockHorizontal = 10f;
        public float MissileKnockUp = 4.5f;
        public float MissileStun = 1.5f;
        public float MissileCooldown = 10f;

        public float BreathRange = 5.5f;
        public float BreathHalfAngle = 35f; // 도
        public float BreathDuration = 1.2f; // 뿜는 시간 (초) — 그동안 범위에 들어온 상대는 한 번씩 맞아요
        public float BreathKnockHorizontal = 7.5f;
        public float BreathKnockUp = 3f;
        public float BreathStun = 1.0f;
        public float BreathCooldown = 12f;

        public static readonly SkillConfig Default = new SkillConfig();

        public float CooldownOf(SkillKind kind)
        {
            switch (kind)
            {
                case SkillKind.Missile:
                    return MissileCooldown;
                case SkillKind.SoyBreath:
                    return BreathCooldown;
                default:
                    return 0f;
            }
        }
    }

    public static class SkillLogic
    {
        /// <summary>나눠 줄 수 있는 스킬 (None 제외).</summary>
        public static readonly SkillKind[] Pool = { SkillKind.Missile, SkillKind.SoyBreath };

        /// <summary>
        /// 라운드 시작 때 스킬 나눠 주기. 일반 모드면 모두 None. 스킬 모드면 각자 Pool에서 무작위 하나 (같은 스킬이 겹쳐도 돼요).
        /// 같은 seed·같은 id 순서면 같은 답 (2단계에서 호스트가 seed를 정해 나눠 주면 모두 같은 결과).
        /// </summary>
        public static Dictionary<int, SkillKind> Assign(IReadOnlyList<int> ids, MatchMode mode, int seed)
        {
            var result = new Dictionary<int, SkillKind>(ids.Count);
            var rng = new Random(seed);
            for (int i = 0; i < ids.Count; i++)
            {
                result[ids[i]] = mode == MatchMode.Skill ? Pool[rng.Next(Pool.Length)] : SkillKind.None;
            }
            return result;
        }

        /// <summary>
        /// 미사일이 이번 틱에 from → to로 움직일 때 처음 닿는 상대 (선분과 가장 가까운 거리 ≤ 반지름, 경로상 가장 앞). 없으면 -1.
        /// 쏜 사람·죽은·넘어진·면역 상대는 안 맞아요.
        /// </summary>
        public static int MissileHit(int ownerId, Vec3 from, Vec3 to, IEnumerable<AttackCandidate> candidates, float hitRadius)
        {
            Vec3 seg = to - from;
            float segLen2 = seg.X * seg.X + seg.Y * seg.Y + seg.Z * seg.Z;
            int best = -1;
            float bestT = float.MaxValue;
            foreach (var c in candidates)
            {
                if (c.Id == ownerId || !c.Alive || c.Down || c.Immune)
                {
                    continue;
                }
                Vec3 rel = c.Position - from;
                float t = segLen2 > 1e-9f ? (rel.X * seg.X + rel.Y * seg.Y + rel.Z * seg.Z) / segLen2 : 0f;
                t = Math.Max(0f, Math.Min(1f, t));
                Vec3 closest = from + seg * t;
                if (Vec3.Distance(closest, c.Position) <= hitRadius && (t < bestT || (t == bestT && c.Id < best)))
                {
                    best = c.Id;
                    bestT = t;
                }
            }
            return best;
        }

        /// <summary>브레스 부채꼴 안인가 (수평 기준: 거리 ≤ range, 보는 방향과 각도 ≤ halfAngle, 높이 차 2 m 이내).</summary>
        public static bool InBreath(Vec3 origin, Vec3 look, Vec3 target, float range, float halfAngleDeg)
        {
            float dx = target.X - origin.X;
            float dz = target.Z - origin.Z;
            if (Math.Abs(target.Y - origin.Y) > 2f)
            {
                return false;
            }
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            if (dist > range)
            {
                return false;
            }
            if (dist < 1e-4f)
            {
                return true; // 딱 붙어 있으면 맞아요
            }
            float lx = look.X;
            float lz = look.Z;
            float ll = (float)Math.Sqrt(lx * lx + lz * lz);
            if (ll < 1e-6f)
            {
                return false;
            }
            float cos = (dx * lx + dz * lz) / (dist * ll);
            return cos >= (float)Math.Cos(halfAngleDeg * Math.PI / 180.0);
        }

        /// <summary>날아가는 방향(수평)으로 튕기는 속도. dir이 0이면 -Z.</summary>
        public static Vec3 KnockAlong(Vec3 dir, float horizontal, float up)
        {
            float len = (float)Math.Sqrt(dir.X * dir.X + dir.Z * dir.Z);
            if (len < 1e-6f)
            {
                return new Vec3(0f, up, -horizontal);
            }
            return new Vec3(dir.X / len * horizontal, up, dir.Z / len * horizontal);
        }
    }
}
