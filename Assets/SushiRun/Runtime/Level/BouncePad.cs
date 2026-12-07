// 튀는 발판 (방방). 위에 닿은 캐릭터를 위로 튕겨 올려요. 판정은 발판 위 얇은 트리거 상자.
using UnityEngine;

namespace SushiRun.Runtime
{
    [DisallowMultipleComponent]
    public sealed class BouncePad : MonoBehaviour
    {
        [Tooltip("튕겨 올리는 속도 (m/s)")]
        public float Speed = 11f;

        private void OnTriggerStay(Collider other)
        {
            SushiCharacter ch = other.GetComponentInParent<SushiCharacter>();
            if (ch == null || ch.IsDespawned || ch.Body == null || ch.Body.isKinematic)
            {
                return;
            }
            Vector3 v = ch.Body.linearVelocity;
            if (v.y < Speed * 0.5f)
            {
                v.y = Speed;
                ch.Body.linearVelocity = v;
            }
        }
    }
}
