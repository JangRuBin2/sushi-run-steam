// 한 방향으로 굴러가다 끝에서 처음 자리로 돌아오는 물체 (굴러 내려오는 날치알).
// FixedUpdate에서 rb.MovePosition으로 옮기고, 처음으로 돌아갈 때만 순간이동해요 (닿은 캐릭터를 끌고 가지 않게).
using UnityEngine;

namespace SushiRun.Runtime
{
    [DisallowMultipleComponent]
    public sealed class LoopMover : MonoBehaviour, IPlatformMotion
    {
        [Tooltip("처음 자리에서 끝까지 (월드, m)")]
        public Vector3 Travel = Vector3.back * 10f;

        [Tooltip("한 번 가는 시간 (초)")]
        public float Period = 4f;

        [Tooltip("시작 위상 (0~1)")]
        public float Phase;

        [Tooltip("구르는 것처럼 돌릴 자식 (없어도 됨)")]
        public Transform Roll;

        public float Radius = 1f;

        private Rigidbody _rb;
        private Vector3 _origin;
        private float _lastT = -1f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb == null)
            {
                _rb = gameObject.AddComponent<Rigidbody>();
            }
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.None;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _origin = transform.position; // 자리를 잡은 뒤에 붙여요
        }

        private void FixedUpdate()
        {
            float period = Mathf.Max(0.1f, Period);
            float t = Mathf.Repeat(NetClock.FixedNow / period + Phase, 1f);
            Vector3 pos = _origin + Travel * t;
            if (t < _lastT)
            {
                _rb.position = pos; // 처음으로 (순간이동)
            }
            else
            {
                _rb.MovePosition(pos);
            }
            _lastT = t;
            if (Roll != null && Radius > 0.01f)
            {
                Vector3 dir = Travel.normalized;
                Vector3 axis = Vector3.Cross(Vector3.up, dir);
                float deg = Travel.magnitude / period * Time.fixedDeltaTime / Radius * Mathf.Rad2Deg;
                Roll.Rotate(axis, deg, Space.World);
            }
        }

        public Vector3 GetPointVelocity(Vector3 worldPoint)
        {
            return Travel / Mathf.Max(0.1f, Period);
        }

        public float YawRateDeg => 0f;
    }
}
