// 청새치 떼 — 정해진 순서(일제히 3마리 → 쉬고 → 엇갈려 3마리 …)로 물에서 튀어나와 길을 가로질러 날아가며
// 가슴 높이에서 부리로 찔러요. 점프로 넘거나 다이브로 엎드려 피해요. 튀어나오기 0.7초 전에 물보라로 알려 줘요.
using System.Collections.Generic;
using SushiRun.Core.Movement;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class MarlinSchool : MonoBehaviour
    {
        public struct Lane
        {
            public float Z;        // 가로지르는 줄 (월드 z)
            public float Delay;    // 패턴 안에서 출발 시각 (초)
            public bool FromLeft;  // 왼쪽(-x)에서 오른쪽으로
        }

        public float HalfWidth = 8f;     // 물에서 나와서 들어갈 때까지 x 거리의 절반
        public float FlyTime = 1.5f;     // 길을 가로지르는 시간
        public float FlyHeight = 0.75f;  // 발 기준 부리 높이 (서 있으면 맞고, 점프·다이브면 피해요)
        public float Cycle = 6f;         // 패턴 한 바퀴
        public float WarnTime = 0.7f;
        public float WaterY = 0f;
        public float KnockHorizontal = 9f;
        public float KnockUp = 4f;
        public float Stun = 1.2f;

        public readonly List<Lane> Lanes = new List<Lane>();

        private readonly List<Transform> _fish = new List<Transform>();
        private readonly List<Transform> _splash = new List<Transform>();
        private readonly Dictionary<SushiCharacter, float> _lastHit = new Dictionary<SushiCharacter, float>();
        private Material _body;
        private Material _belly;
        private Material _foam;

        public void Init(Material body, Material belly, Material foam)
        {
            _body = body;
            _belly = belly;
            _foam = foam;
            for (int i = 0; i < Lanes.Count; i++)
            {
                _fish.Add(MakeMarlin(transform, "Marlin" + i));
                _splash.Add(ProtoMaterials.VisualPart(transform, "Splash" + i, PrimitiveType.Sphere, Vector3.zero, Vector3.one, Quaternion.identity, _foam, false).transform);
            }
        }

        /// <summary>패턴 안에서 지금 이 줄이 몇 초째 날고 있나 (음수 = 아직 / FlyTime 넘으면 끝).</summary>
        private float LaneTime(int i, float now)
        {
            return Mathf.Repeat(now, Cycle) - Lanes[i].Delay;
        }

        private void Update()
        {
            float now = NetClock.Now; // 친구와 플레이: 방장 시계
            for (int i = 0; i < Lanes.Count; i++)
            {
                Lane lane = Lanes[i];
                float t = LaneTime(i, now);
                float side = lane.FromLeft ? -1f : 1f;
                Transform f = _fish[i];
                Transform s = _splash[i];
                // 물보라 예고
                if (t > -WarnTime && t < 0f)
                {
                    float w = 1f + (t + WarnTime) / WarnTime;
                    s.gameObject.SetActive(true);
                    s.position = new Vector3(side * HalfWidth, WaterY + 0.1f, lane.Z);
                    s.localScale = new Vector3(1.2f * w, 0.35f * w * (1f + 0.3f * Mathf.Sin(now * 30f)), 1.2f * w);
                }
                else
                {
                    s.gameObject.SetActive(false);
                }
                if (t < 0f || t > FlyTime)
                {
                    f.gameObject.SetActive(false);
                    continue;
                }
                f.gameObject.SetActive(true);
                float u = t / FlyTime;
                f.position = PosAt(lane, u);
                Vector3 vel = PosAt(lane, Mathf.Min(1f, u + 0.02f)) - PosAt(lane, Mathf.Max(0f, u - 0.02f));
                if (vel.sqrMagnitude > 1e-6f)
                {
                    f.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up);
                }
            }
        }

        /// <summary>물에서 솟아 → 부리 높이로 평평하게 → 반대편 물로. u = 0~1.</summary>
        private Vector3 PosAt(Lane lane, float u)
        {
            float side = lane.FromLeft ? -1f : 1f;
            float x = Mathf.Lerp(side * HalfWidth, -side * HalfWidth, u);
            float rise = Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.15f); // 처음·끝 15%만 오르내려요
            float y = WaterY - 0.8f + (FlyHeight + 0.8f) * Mathf.Sin(rise * Mathf.PI * 0.5f);
            return new Vector3(x, y, lane.Z);
        }

        private void FixedUpdate()
        {
            float now = NetClock.Now; // 친구와 플레이: 방장 시계
            List<SushiCharacter> all = SushiCharacter.All;
            for (int i = 0; i < Lanes.Count; i++)
            {
                float t = LaneTime(i, now);
                if (t < 0f || t > FlyTime)
                {
                    continue;
                }
                Lane lane = Lanes[i];
                Vector3 tip = PosAt(lane, t / FlyTime);
                float dirX = lane.FromLeft ? 1f : -1f;
                for (int k = 0; k < all.Count; k++)
                {
                    SushiCharacter c = all[k];
                    if (c == null || c.IsDespawned || c.IsDown)
                    {
                        continue;
                    }
                    Vector3 feet = c.transform.position;
                    // 몸 높이: 서 있으면 0.95 m, 다이브·엎드림이면 0.45 m
                    float h = c.Mode == MotorMode.Diving || c.Mode == MotorMode.Prone ? 0.45f : c.Height;
                    if (tip.y < feet.y + 0.05f || tip.y > feet.y + h)
                    {
                        continue;
                    }
                    // 부리~꼬리 (x 방향 2.4 m) 와 몸 반지름
                    float dx = (feet.x - tip.x) * dirX; // 앞(+)·뒤(-)
                    if (dx > 0.5f || dx < -2.0f || Mathf.Abs(feet.z - lane.Z) > c.Radius + 0.3f)
                    {
                        continue;
                    }
                    float last;
                    if (_lastHit.TryGetValue(c, out last) && now - last < 1f)
                    {
                        continue;
                    }
                    _lastHit[c] = now;
                    c.Knock(new Vector3(dirX * KnockHorizontal, KnockUp, 0f), Stun);
                }
            }
        }

        /// <summary>코드 도형 청새치 (남색 몸·은빛 배·긴 부리·돛 같은 등지느러미). 길이 약 2.4 m, 앞 = +Z.</summary>
        private Transform MakeMarlin(Transform parent, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            ProtoMaterials.VisualPart(root, "Body", PrimitiveType.Capsule, new Vector3(0f, 0f, -0.9f), new Vector3(0.38f, 0.75f, 0.45f), Quaternion.Euler(90f, 0f, 0f), _body);
            ProtoMaterials.VisualPart(root, "Belly", PrimitiveType.Capsule, new Vector3(0f, -0.08f, -0.85f), new Vector3(0.3f, 0.62f, 0.33f), Quaternion.Euler(90f, 0f, 0f), _belly, false);
            ProtoMaterials.VisualPart(root, "Bill", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.06f, 0.42f, 0.06f), Quaternion.Euler(90f, 0f, 0f), _body);
            ProtoMaterials.VisualPart(root, "Sail", PrimitiveType.Cube, new Vector3(0f, 0.38f, -0.85f), new Vector3(0.05f, 0.5f, 0.95f), Quaternion.identity, _body);
            ProtoMaterials.VisualPart(root, "Tail", PrimitiveType.Cube, new Vector3(0f, 0f, -1.75f), new Vector3(0.05f, 0.7f, 0.22f), Quaternion.identity, _body);
            root.gameObject.SetActive(false);
            return root;
        }
    }
}
