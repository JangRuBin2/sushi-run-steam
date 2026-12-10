// 범고래 — 구역(만) 안에 들어온 캐릭터 중 가장 가까운 하나를 쫓아와 잡아먹어요(= 마지막 체크포인트에서 부활).
// 쫓는 동안 등지느러미만 물 위로 보이고, 가까워지면 물 위로 뛰어올라 덮쳐요. 먹은 뒤에는 잠수해서 잠깐 쉬어요.
// 캐릭터보다 조금 느려서(달리기 6.2 m/s) 곧게 달리면 따돌릴 수 있고, 넘어지거나 멈추면 잡혀요.
using System.Collections.Generic;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class OrcaChaser : MonoBehaviour, INetContinuous
    {
        private enum State
        {
            Patrol,
            Chase,
            Lunge,
            Rest,
        }

        public SurfRaceLevel Level;

        [Tooltip("사냥 구역 (월드 x·z 최소/최대)")]
        public Vector2 ZoneMin = new Vector2(-6f, 50f);
        public Vector2 ZoneMax = new Vector2(6f, 82f);

        public float WaterY = 0f;
        public float ChaseSpeed = 5.4f;
        public float PatrolSpeed = 3f;
        public float LungeRange = 2.2f;
        public float LungeTime = 0.55f;
        public float RestTime = 4f;

        private State _state = State.Patrol;
        private SushiCharacter _target;
        private float _stateUntil;
        private Vector3 _pos;
        private Vector3 _heading = Vector3.forward;
        private Vector3 _lungeFrom;
        private Vector3 _lungeTo;
        private bool _ate;
        private Vector2 _patrolPoint;
        private Transform _body;
        private Transform _tail;

        // 친구와 플레이: 참가자는 방장이 보낸 위치·상태를 따라가요 (먹기 판정은 각자 자기 캐릭터만)
        private Vector3 _netPos;
        private Vector3 _netHeading = Vector3.forward;
        private bool _netHas;

        private void Start()
        {
            _pos = transform.position;
            _patrolPoint = RandomPoint();
            _body = transform.Find("Body");
            _tail = _body != null ? _body.Find("Tail") : null;
        }

        private Vector2 RandomPoint()
        {
            return new Vector2(Random.Range(ZoneMin.x, ZoneMax.x), Random.Range(ZoneMin.y, ZoneMax.y));
        }

        private bool InZone(Vector3 p)
        {
            return p.x >= ZoneMin.x - 1f && p.x <= ZoneMax.x + 1f && p.z >= ZoneMin.y && p.z <= ZoneMax.y;
        }

        private SushiCharacter Nearest()
        {
            SushiCharacter best = null;
            float bestD = float.MaxValue;
            List<SushiCharacter> all = SushiCharacter.All;
            for (int i = 0; i < all.Count; i++)
            {
                SushiCharacter c = all[i];
                if (c == null || c.IsDespawned || !InZone(c.transform.position) || c.transform.position.y < WaterY - 0.6f || (Level != null && Level.IsSafe(c)))
                {
                    continue;
                }
                float d = (c.transform.position - _pos).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = c;
                }
            }
            return best;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float now = Time.fixedTime;
            if (NetClock.Follower)
            {
                FollowHost(now, dt);
                Pose(now);
                return;
            }
            switch (_state)
            {
                case State.Rest:
                    if (now >= _stateUntil)
                    {
                        _state = State.Patrol;
                    }
                    Swim(new Vector3(_patrolPoint.x, WaterY, _patrolPoint.y), PatrolSpeed * 0.6f, dt);
                    break;
                case State.Patrol:
                {
                    _target = Nearest();
                    if (_target != null)
                    {
                        _state = State.Chase;
                        break;
                    }
                    Vector3 goal = new Vector3(_patrolPoint.x, WaterY, _patrolPoint.y);
                    if ((goal - _pos).sqrMagnitude < 1f)
                    {
                        _patrolPoint = RandomPoint();
                    }
                    Swim(goal, PatrolSpeed, dt);
                    break;
                }
                case State.Chase:
                {
                    if (_target == null || _target.IsDespawned || !InZone(_target.transform.position))
                    {
                        _target = null;
                        _state = State.Patrol;
                        break;
                    }
                    SushiCharacter closer = Nearest();
                    if (closer != null && closer != _target
                        && (closer.transform.position - _pos).sqrMagnitude < (_target.transform.position - _pos).sqrMagnitude * 0.6f)
                    {
                        _target = closer; // 훨씬 가까운 먹잇감으로 바꿔요
                    }
                    Vector3 tp = _target.transform.position;
                    Vector3 flat = new Vector3(tp.x - _pos.x, 0f, tp.z - _pos.z);
                    if (flat.magnitude <= LungeRange)
                    {
                        _state = State.Lunge;
                        _lungeFrom = _pos;
                        _lungeTo = new Vector3(tp.x, WaterY, tp.z) + flat.normalized * 1.2f;
                        _stateUntil = now + LungeTime;
                        _ate = false;
                        break;
                    }
                    Swim(new Vector3(tp.x, WaterY, tp.z), ChaseSpeed, dt);
                    break;
                }
                case State.Lunge:
                {
                    float u = 1f - Mathf.Clamp01((_stateUntil - now) / LungeTime);
                    _pos = Vector3.Lerp(_lungeFrom, _lungeTo, u);
                    if (!_ate && u >= 0.45f)
                    {
                        _ate = true;
                        TryEat();
                    }
                    if (u >= 1f)
                    {
                        _state = State.Rest;
                        _stateUntil = now + RestTime;
                        _patrolPoint = RandomPoint();
                    }
                    break;
                }
            }
            Pose(now);
        }

        // ───────────── 친구와 플레이 ─────────────

        public int NetFloats => 12;

        /// <summary>방장: 위치(3)·방향(x,z)·상태·상태 남은 초·덮치기 시작(3)·끝(2: x,z).</summary>
        public void NetWrite(List<float> buf)
        {
            float now = Time.fixedTime;
            buf.Add(_pos.x);
            buf.Add(_pos.y);
            buf.Add(_pos.z);
            buf.Add(_heading.x);
            buf.Add(_heading.z);
            buf.Add((float)(int)_state);
            buf.Add(Mathf.Max(0f, _stateUntil - now));
            buf.Add(_lungeFrom.x);
            buf.Add(_lungeFrom.y);
            buf.Add(_lungeFrom.z);
            buf.Add(_lungeTo.x);
            buf.Add(_lungeTo.z);
        }

        public void NetRead(float[] d, int o, float latency)
        {
            float now = Time.fixedTime;
            var state = (State)Mathf.RoundToInt(d[o + 5]);
            _netPos = new Vector3(d[o], d[o + 1], d[o + 2]);
            Vector3 h = new Vector3(d[o + 3], 0f, d[o + 4]);
            if (h.sqrMagnitude > 1e-4f)
            {
                _netHeading = h.normalized;
            }
            if (state != _state)
            {
                if (state == State.Lunge)
                {
                    _ate = false; // 새로 덮쳐요 → 내 캐릭터를 먹을 수 있어요
                }
                _state = state;
            }
            _stateUntil = now + d[o + 6] - latency;
            _lungeFrom = new Vector3(d[o + 7], d[o + 8], d[o + 9]);
            _lungeTo = new Vector3(d[o + 10], WaterY, d[o + 11]);
            if (!_netHas)
            {
                _pos = _netPos; // 처음엔 바로
                _heading = _netHeading;
                _netHas = true;
            }
        }

        /// <summary>참가자: 방장 위치로 부드럽게, 덮칠 때는 방장과 같은 궤적으로 + 내 캐릭터 먹기 판정.</summary>
        private void FollowHost(float now, float dt)
        {
            if (!_netHas)
            {
                return;
            }
            if (_state == State.Lunge)
            {
                float u = 1f - Mathf.Clamp01((_stateUntil - now) / LungeTime);
                _pos = Vector3.Lerp(_lungeFrom, _lungeTo, u);
                if (!_ate && u >= 0.45f)
                {
                    _ate = true;
                    TryEat(); // 원격 캐릭터는 Eaten이 무시해요 → 내 캐릭터만
                }
                return;
            }
            float speed = _state == State.Chase ? ChaseSpeed : PatrolSpeed;
            Vector3 ahead = _netPos + _netHeading * (speed * 0.1f); // 받은 뒤 조금 더 갔을 자리
            _pos = Vector3.Lerp(_pos, ahead, 1f - Mathf.Exp(-8f * dt));
            _heading = Vector3.Slerp(_heading, _netHeading, 1f - Mathf.Exp(-8f * dt));
            _heading.y = 0f;
            if (_heading.sqrMagnitude < 1e-4f)
            {
                _heading = Vector3.forward;
            }
            _heading.Normalize();
        }

        private void TryEat()
        {
            // 덮친 자리 근처(입 둘레 1.6 m)에 있는 캐릭터를 하나 먹어요 (뛰어서 피하면 살아요)
            Vector3 mouth = _pos;
            SushiCharacter best = null;
            float bestD = 1.6f * 1.6f;
            List<SushiCharacter> all = SushiCharacter.All;
            for (int i = 0; i < all.Count; i++)
            {
                SushiCharacter c = all[i];
                if (c == null || c.IsDespawned || (Level != null && Level.IsSafe(c)))
                {
                    continue;
                }
                Vector3 p = c.transform.position;
                if (p.y > WaterY + 1.6f)
                {
                    continue; // 높이 뛰어 있으면 못 잡아요
                }
                float d = new Vector2(p.x - mouth.x, p.z - mouth.z).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = c;
                }
            }
            if (best != null && Level != null)
            {
                Level.Eaten(best, "범고래");
            }
        }

        private void Swim(Vector3 goal, float speed, float dt)
        {
            Vector3 to = goal - _pos;
            to.y = 0f;
            if (to.sqrMagnitude > 1e-4f)
            {
                Vector3 want = to.normalized;
                _heading = Vector3.RotateTowards(_heading, want, 2.8f * dt, 0f); // 급하게 못 돌아요
                _heading.y = 0f;
                _heading.Normalize();
            }
            _pos += _heading * (speed * dt);
            _pos.x = Mathf.Clamp(_pos.x, ZoneMin.x - 2f, ZoneMax.x + 2f);
            _pos.z = Mathf.Clamp(_pos.z, ZoneMin.y - 2f, ZoneMax.y + 2f);
            _pos.y = WaterY;
        }

        /// <summary>보이는 자세: 쫓을 땐 지느러미만 물 위, 덮칠 땐 포물선으로 뛰어올라요, 쉴 땐 깊이 잠수.</summary>
        private void Pose(float now)
        {
            float y;
            float pitch = 0f;
            if (_state == State.Lunge)
            {
                float u = 1f - Mathf.Clamp01((_stateUntil - now) / LungeTime);
                y = WaterY - 0.6f + Mathf.Sin(u * Mathf.PI) * 2.2f;
                pitch = Mathf.Lerp(-35f, 35f, u);
                Vector3 dir = _lungeTo - _lungeFrom;
                dir.y = 0f;
                if (dir.sqrMagnitude > 1e-4f)
                {
                    _heading = dir.normalized;
                }
            }
            else if (_state == State.Rest)
            {
                y = WaterY - 2.6f;
            }
            else if (_state == State.Chase)
            {
                y = WaterY - 0.75f + Mathf.Sin(now * 5f) * 0.06f; // 등지느러미만 보여요
            }
            else
            {
                y = WaterY - 1.0f + Mathf.Sin(now * 2f) * 0.1f;
            }
            transform.position = new Vector3(_pos.x, y, _pos.z);
            transform.rotation = Quaternion.LookRotation(_heading, Vector3.up) * Quaternion.Euler(pitch, 0f, 0f);
            if (_tail != null)
            {
                float f = _state == State.Chase ? 9f : 4f;
                _tail.localRotation = Quaternion.Euler(Mathf.Sin(now * f) * 18f, 0f, 0f);
            }
        }

        /// <summary>코드 도형 범고래 (검은 몸·흰 배·눈 옆 흰 점·큰 등지느러미). 길이 약 4.4 m. 앞 = +Z.</summary>
        public static OrcaChaser Create(Transform parent, string name, Vector3 pos, Material black, Material white, Material pink)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Transform body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            ProtoMaterials.VisualPart(body, "Torso", PrimitiveType.Capsule, Vector3.zero, new Vector3(1.35f, 2.2f, 1.2f), Quaternion.Euler(90f, 0f, 0f), black);
            ProtoMaterials.VisualPart(body, "Belly", PrimitiveType.Capsule, new Vector3(0f, -0.28f, 0.2f), new Vector3(1.05f, 1.75f, 0.85f), Quaternion.Euler(90f, 0f, 0f), white, false);
            ProtoMaterials.VisualPart(body, "Fin", PrimitiveType.Cube, new Vector3(0f, 0.95f, -0.15f), new Vector3(0.14f, 1.2f, 0.7f), Quaternion.Euler(-22f, 0f, 0f), black);
            for (int s = -1; s <= 1; s += 2)
            {
                ProtoMaterials.VisualPart(body, "EyePatch", PrimitiveType.Sphere, new Vector3(s * 0.55f, 0.2f, 1.25f), new Vector3(0.12f, 0.28f, 0.6f), Quaternion.identity, white, false);
                ProtoMaterials.VisualPart(body, "Flipper", PrimitiveType.Capsule, new Vector3(s * 0.75f, -0.35f, 0.6f), new Vector3(0.18f, 0.55f, 0.35f), Quaternion.Euler(0f, 0f, s * 70f), black);
            }
            ProtoMaterials.VisualPart(body, "Mouth", PrimitiveType.Cube, new Vector3(0f, -0.12f, 2.0f), new Vector3(0.75f, 0.06f, 0.5f), Quaternion.identity, pink, false);
            Transform tail = new GameObject("Tail").transform;
            tail.SetParent(body, false);
            tail.localPosition = new Vector3(0f, 0f, -1.9f);
            ProtoMaterials.VisualPart(tail, "Stock", PrimitiveType.Capsule, new Vector3(0f, 0f, -0.35f), new Vector3(0.5f, 0.45f, 0.45f), Quaternion.Euler(90f, 0f, 0f), black);
            for (int s = -1; s <= 1; s += 2)
            {
                ProtoMaterials.VisualPart(tail, "Fluke", PrimitiveType.Cube, new Vector3(s * 0.45f, 0f, -0.85f), new Vector3(0.9f, 0.08f, 0.45f), Quaternion.Euler(0f, s * 25f, 0f), black);
            }
            return go.AddComponent<OrcaChaser>();
        }
    }
}
