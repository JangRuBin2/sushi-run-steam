// 고래 소용돌이 바닥 — 입을 벌린 거대 고래 쪽(가운데 구멍)으로 위에 선 캐릭터를 빨아들여요.
// 발판 속도(IPlatformMotion)로 끌어당기므로 캐릭터 이동 코드는 그대로예요. 가운데 구멍에 빠지면 낙하 = 부활.
// 끄는 힘은 가장자리에서 약하고 구멍 쪽으로 갈수록 세져요. 소용돌이처럼 옆으로도 돌려요.
using UnityEngine;

namespace SushiRun.Runtime
{
    [DisallowMultipleComponent]
    public sealed class WhirlpoolSurface : MonoBehaviour, IPlatformMotion
    {
        public float OuterRadius = 11f;
        public float HoleRadius = 2.6f;

        [Tooltip("가장자리에서 안쪽으로 끄는 속도 (m/s)")]
        public float PullEdge = 1.2f;

        [Tooltip("구멍 바로 옆에서 안쪽으로 끄는 속도 (m/s)")]
        public float PullHole = 5f;

        [Tooltip("옆으로 도는 속도 (m/s, +면 위에서 볼 때 시계 반대)")]
        public float Swirl = 2.4f;

        [Tooltip("물결 무늬처럼 돌릴 자식 (보이기만)")]
        public Transform SpinVisual;

        public Vector3 GetPointVelocity(Vector3 worldPoint)
        {
            Vector3 c = transform.position;
            Vector3 d = worldPoint - c;
            d.y = 0f;
            float r = d.magnitude;
            if (r < 1e-3f || r > OuterRadius + 0.5f)
            {
                return Vector3.zero;
            }
            float k = Mathf.Clamp01((OuterRadius - r) / Mathf.Max(0.1f, OuterRadius - HoleRadius)); // 가장자리 0 → 구멍 1
            float pull = Mathf.Lerp(PullEdge, PullHole, k * k);
            Vector3 inward = -d / r;
            Vector3 tangent = Vector3.Cross(Vector3.up, inward); // 위에서 볼 때 시계 반대
            return inward * pull + tangent * (Swirl * (0.5f + k));
        }

        public float YawRateDeg => 0f; // 캐릭터 방향은 돌리지 않아요 (조작이 헷갈리지 않게)

        private void Update()
        {
            if (SpinVisual != null)
            {
                float degPerSec = Swirl / Mathf.Max(1f, (OuterRadius + HoleRadius) * 0.5f) * Mathf.Rad2Deg;
                SpinVisual.Rotate(0f, -degPerSec * Time.deltaTime, 0f, Space.Self);
            }
        }
    }
}
