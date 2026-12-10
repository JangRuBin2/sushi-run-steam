// 키네마틱 회전체 (회전 접시·휘두르는 젓가락·꼬치). FixedUpdate에서 rb.MoveRotation으로 돌려야
// 위에 탄 캐릭터·부딪힌 캐릭터와 물리가 맞아요 (transform을 직접 돌리면 순간이동으로 처리됨).
using UnityEngine;

namespace SushiRun.Runtime
{
    [DisallowMultipleComponent]
    public sealed class Rotator : MonoBehaviour, IPlatformMotion, INetContinuous
    {
        [Tooltip("돌리는 축 (로컬)")]
        public Vector3 LocalAxis = Vector3.up;

        [Tooltip("초당 회전 (도). 음수면 반대로")]
        public float SpeedDeg = 30f;

        [Tooltip("속도 크기가 초당 이만큼 늘어요 (도/초²) — 결승 꼬치처럼 점점 빨라지게")]
        public float AccelerationDeg = 0f;

        public float MaxSpeedDeg = 720f;

        private Rigidbody _rb;
        private float _startSpeed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb == null)
            {
                _rb = gameObject.AddComponent<Rigidbody>();
            }
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        private void Start()
        {
            _startSpeed = SpeedDeg;
        }

        /// <summary>처음 속도로 되돌려요.</summary>
        public void ResetSpeed()
        {
            SpeedDeg = _startSpeed;
        }

        private float _holdUntil = -1f;
        private float _netCorrectionDeg; // 친구와 플레이: 방장 각도와의 차이 (조금씩 따라잡아요)

        /// <summary>seconds 동안 멈춰 있어요 (속도·가속도 그대로, 회전만 멈춤).</summary>
        public void Hold(float seconds)
        {
            _holdUntil = Time.time + Mathf.Max(0f, seconds);
        }

        public bool IsHolding => Time.time < _holdUntil;

        /// <summary>부모 기준 각도로 바로 옮겨요 (순간이동 — 멈춰 있을 때만 쓰기).</summary>
        public void SetAngle(float deg)
        {
            transform.localRotation = Quaternion.AngleAxis(deg, LocalAxis);
            if (_rb != null)
            {
                _rb.rotation = transform.rotation;
            }
        }

        private void FixedUpdate()
        {
            float fix = 0f;
            if (_netCorrectionDeg != 0f)
            {
                fix = Mathf.Abs(_netCorrectionDeg) < 0.05f ? _netCorrectionDeg : _netCorrectionDeg * 0.15f;
                _netCorrectionDeg -= fix;
            }
            if (IsHolding)
            {
                if (fix != 0f)
                {
                    _rb.MoveRotation(_rb.rotation * Quaternion.AngleAxis(fix, LocalAxis));
                }
                return;
            }
            float dt = Time.fixedDeltaTime;
            if (AccelerationDeg != 0f)
            {
                float sign = SpeedDeg < 0f ? -1f : 1f;
                float mag = Mathf.Min(Mathf.Abs(SpeedDeg) + AccelerationDeg * dt, MaxSpeedDeg);
                SpeedDeg = sign * Mathf.Max(0f, mag);
            }
            Quaternion step = Quaternion.AngleAxis(SpeedDeg * dt + fix, LocalAxis);
            _rb.MoveRotation(_rb.rotation * step);
        }

        // ───────────── 친구와 플레이 (방장 → 참가자) ─────────────

        /// <summary>방장: 지금 상태 6개 (회전 xyzw, 속도, 남은 멈춤 초).</summary>
        public void NetWrite(System.Collections.Generic.List<float> buf)
        {
            Quaternion r = _rb != null ? _rb.rotation : transform.rotation;
            buf.Add(r.x);
            buf.Add(r.y);
            buf.Add(r.z);
            buf.Add(r.w);
            buf.Add(SpeedDeg);
            buf.Add(Mathf.Max(0f, _holdUntil - Time.time));
        }

        public int NetFloats => 6;

        public void NetRead(float[] d, int o, float latency)
        {
            NetApply(new Quaternion(d[o], d[o + 1], d[o + 2], d[o + 3]), d[o + 4], d[o + 5], latency);
        }

        /// <summary>참가자: 방장 상태(latency초 전)에 맞춰요. 많이 어긋나면 바로, 조금이면 몇 틱에 걸쳐.</summary>
        public void NetApply(Quaternion hostRot, float speedDeg, float holdLeft, float latency)
        {
            if (_rb == null)
            {
                return;
            }
            SpeedDeg = speedDeg;
            float spin = Mathf.Max(0f, latency - holdLeft); // 받는 사이 방장 쪽이 더 돈 만큼
            _holdUntil = holdLeft > latency ? Time.time + (holdLeft - latency) : -1f;
            Quaternion predicted = hostRot * Quaternion.AngleAxis(speedDeg * spin, LocalAxis);
            Quaternion delta = Quaternion.Inverse(_rb.rotation) * predicted;
            float ang;
            Vector3 axis;
            delta.ToAngleAxis(out ang, out axis);
            if (ang > 180f)
            {
                ang -= 360f;
            }
            if (Mathf.Abs(ang) > 25f)
            {
                _netCorrectionDeg = 0f;
                _rb.rotation = predicted; // 순간이동 (늦게 들어옴·판 다시 시작)
                transform.rotation = predicted;
                return;
            }
            float sign = Vector3.Dot(axis, LocalAxis) >= 0f ? 1f : -1f;
            _netCorrectionDeg = ang * sign;
        }

        public Vector3 WorldAngularVelocity
        {
            get
            {
                if (IsHolding)
                {
                    return Vector3.zero;
                }
                Quaternion rot = _rb != null ? _rb.rotation : transform.rotation;
                return (rot * LocalAxis).normalized * (SpeedDeg * Mathf.Deg2Rad);
            }
        }

        public Vector3 GetPointVelocity(Vector3 worldPoint)
        {
            Vector3 pivot = _rb != null ? _rb.position : transform.position;
            return Vector3.Cross(WorldAngularVelocity, worldPoint - pivot);
        }

        public float YawRateDeg
        {
            get
            {
                if (IsHolding)
                {
                    return 0f;
                }
                Quaternion rot = _rb != null ? _rb.rotation : transform.rotation;
                return (rot * LocalAxis).normalized.y * SpeedDeg;
            }
        }
    }
}
