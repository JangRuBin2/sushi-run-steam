// 샤리싸움: 공격 키 = 몸에서 밥풀을 떼서 던지기. 규칙은 Core/Combat/ShariLogic.
//   던질수록 몸(밥)이 작아지고, 다 쓰면 몸을 뭉쳐 다시 커져요(재장전). 왕 오니기리면 몸이 커지고 김·왕관이 붙어요.
// 몸 크기는 Visual 위에 끼운 "ShariBody"로 바꿔요 (JellyBody가 Visual 자체의 크기를 매 프레임 덮어써서).
using System.Collections.Generic;
using SushiRun.Core;
using SushiRun.Core.Combat;
using SushiRun.Core.Movement;
using UnityEngine;

namespace SushiRun.Runtime
{
    [DisallowMultipleComponent]
    public sealed class ShariThrower : MonoBehaviour
    {
        public const float KingScale = 1.6f;
        private const float EmptyScale = 0.72f; // 다 던졌을 때 몸 크기

        private static readonly List<Vec3> s_targets = new List<Vec3>();

        /// <summary>친구와 플레이: 내가 던졌어요 (던진 사람, 출발 자리, 속도) → 친구 PC에서도 같은 밥풀이 날아가요.</summary>
        public static event System.Action<SushiCharacter, Vector3, Vector3> Thrown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Thrown = null;
        }

        private SushiCharacter _ch;
        private ShariFightLevel _level;
        private ShariConfig _cfg;
        private ShariAmmo _ammo;
        private Transform _body;
        private GameObject _kingParts;
        private float _scale = 1f;
        private float _scaleVel;
        private float _pop; // 던질 때 살짝 튀는 크기

        public ShariAmmo Ammo => _ammo;

        public bool Reloading => _ammo.Reloading(Time.time);

        /// <summary>재장전 진행 0~1 (뭉치는 중이 아니면 1).</summary>
        public float ReloadProgress => Reloading ? 1f - (_ammo.ReloadUntil - Time.time) / _cfg.ReloadSeconds : 1f;

        public static ShariThrower Attach(SushiCharacter ch, ShariFightLevel level, ShariConfig cfg)
        {
            var t = ch.gameObject.AddComponent<ShariThrower>();
            t._ch = ch;
            t._level = level;
            t._cfg = cfg;
            t._ammo = ShariAmmo.Full(cfg);
            if (ch.Visual != null)
            {
                var body = new GameObject("ShariBody").transform;
                body.SetParent(ch.transform, false);
                ch.Visual.SetParent(body, false);
                t._body = body;
                t._kingParts = BuildKingParts(ch.Visual);
                t._kingParts.SetActive(false);
            }
            return t;
        }

        /// <summary>부활·라운드 시작: 탄창 가득, 몸 원래 크기.</summary>
        public void ResetAmmo()
        {
            _ammo = ShariAmmo.Full(_cfg);
            _scale = TargetScale();
            _scaleVel = 0f;
        }

        private void FixedUpdate()
        {
            if (_ch == null || _ch.Input == null || _level == null)
            {
                return;
            }
            float now = Time.time;
            ShariLogic.Tick(ref _ammo, now, _cfg);
            if (!_ch.Input.ConsumeAttack())
            {
                return;
            }
            if (_ch.IsDespawned || _ch.IsDown || _ch.Mode == MotorMode.GettingUp || _level.ThrowsPaused)
            {
                return;
            }
            bool king = _level.IsKing(_ch);
            if (!ShariLogic.TryThrow(ref _ammo, now, king, _cfg))
            {
                return;
            }
            Vector3 fwd = _ch.transform.forward;
            Vector3 from = _ch.transform.position;
            s_targets.Clear();
            List<SushiCharacter> others = _level.InCharacters();
            for (int i = 0; i < others.Count; i++)
            {
                if (others[i] != _ch && !others[i].IsDespawned)
                {
                    Vector3 p = others[i].transform.position;
                    s_targets.Add(new Vec3(p.x, p.y, p.z));
                }
            }
            Vec3 d = ShariLogic.AimAssist(new Vec3(from.x, from.y, from.z), new Vec3(fwd.x, 0f, fwd.z), s_targets, _cfg);
            Vector3 dir = new Vector3(d.X, 0f, d.Z);
            float size = king ? KingScale : _scale;
            Vector3 spawn = _ch.Center + Vector3.up * (0.25f * size) + dir * (0.55f * size + _cfg.BallRadius);
            Vector3 ballVel = dir * _cfg.BallSpeed + Vector3.up * _cfg.BallLift;
            ShariBall.Throw(_level, _ch, spawn, ballVel, _cfg);
            Thrown?.Invoke(_ch, spawn, ballVel);
            // 몸에서 떼어 낸 밥알 몇 알
            RiceGrainFx.Burst(spawn - dir * 0.2f, king ? 3 : 5, 1.6f, 0.8f);
            _pop = 0.12f;
        }

        private float TargetScale()
        {
            if (_level != null && _level.IsKing(_ch))
            {
                return KingScale;
            }
            if (Reloading)
            {
                // 뭉치는 중: 작은 몸에서 원래 크기로 (탱글탱글 흔들리며)
                float p = Mathf.Clamp01(ReloadProgress);
                return Mathf.Lerp(EmptyScale, 1f, p) + Mathf.Sin(p * Mathf.PI * 6f) * 0.04f * (1f - p);
            }
            float left = _cfg.Ammo > 0 ? _ammo.Count / (float)_cfg.Ammo : 1f;
            return Mathf.Lerp(EmptyScale, 1f, left);
        }

        private void LateUpdate()
        {
            if (_body == null)
            {
                return;
            }
            bool king = _level != null && _level.IsKing(_ch);
            if (_kingParts != null && _kingParts.activeSelf != king)
            {
                _kingParts.SetActive(king);
            }
            _scale = Mathf.SmoothDamp(_scale, TargetScale(), ref _scaleVel, king ? 0.18f : 0.08f);
            _pop = Mathf.MoveTowards(_pop, 0f, Time.deltaTime * 0.8f);
            _body.localScale = Vector3.one * (_scale * (1f + _pop));
            // 뭉치는 동안 밥알이 몸으로 모여들어요
            if (Reloading && !_ch.IsDespawned && Random.value < Time.deltaTime * 18f)
            {
                Vector3 c = _ch.Center;
                Vector3 off = Random.onUnitSphere * 0.9f;
                off.y = Mathf.Abs(off.y) * 0.5f;
                RiceGrainFx.Spawn(c + off, -off * 2.4f, 0.35f);
            }
        }

        /// <summary>왕 오니기리 장식: 아래쪽을 감싼 김 + 머리 위 금 왕관 (Visual 아래라 숨김·쫀득 모션을 같이 따라가요).</summary>
        private static GameObject BuildKingParts(Transform visual)
        {
            var root = new GameObject("KingParts");
            root.transform.SetParent(visual, false);
            Material nori = SinkKit.TexMat("Soy/nori_sheet", 1f, new Color(0.16f, 0.22f, 0.16f), 0.35f);
            SinkKit.Part(root.transform, "NoriWrap", MeshKit.RoundedBox(new Vector3(1.08f, 0.36f, 0.88f), 0.16f), new Vector3(0f, 0.3f, 0f), Quaternion.identity, nori);
            Material gold = SinkKit.Mat(new Color(1f, 0.80f, 0.20f), 0.8f, 0.6f);
            Material ruby = SinkKit.Mat(new Color(0.9f, 0.15f, 0.2f), 0.85f);
            Vector2[] band = { new Vector2(0f, 0.16f), new Vector2(0.24f, 0.16f), new Vector2(0.26f, 0.13f), new Vector2(0.26f, 0f), new Vector2(0f, 0f) };
            Vector3 crownBase = new Vector3(0f, 1.0f, 0f);
            SinkKit.Part(root.transform, "CrownBand", MeshKit.Lathe(band, 24), crownBase, Quaternion.identity, gold);
            for (int i = 0; i < 5; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 72f, 0f);
                ProtoMaterials.VisualPart(root.transform, "CrownSpike", PrimitiveType.Sphere, crownBase + q * new Vector3(0f, 0.2f, 0.22f), new Vector3(0.11f, 0.2f, 0.06f), q, gold);
                ProtoMaterials.VisualPart(root.transform, "CrownGem", PrimitiveType.Sphere, crownBase + q * new Vector3(0f, 0.08f, 0.26f), Vector3.one * 0.06f, q, ruby, false);
            }
            return root;
        }
    }
}
