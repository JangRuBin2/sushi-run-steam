// 파도타기 맵에서 캐릭터 발밑에 붙이는 보드 = 그 캐릭터 자신의 토핑(생선). 머리 위 토핑은 숨겨요.
// 보이기만 해요 (판정·이동 없음). 물결 따라 살짝 출렁이고, 옆으로 움직이면 기울어요.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class SurfBoard : MonoBehaviour
    {
        private const float Scale = 1.25f;

        private SushiCharacter _ch;
        private Transform _board;
        private float _baseY;
        private float _seed;

        /// <summary>캐릭터의 Visual/Topping을 복사해 발밑에 길게(앞뒤로) 눕혀요.</summary>
        public static SurfBoard Attach(SushiCharacter ch)
        {
            if (ch == null || ch.Visual == null || ch.GetComponent<SurfBoard>() != null)
            {
                return null;
            }
            Transform topping = ch.Visual.Find("Topping");
            if (topping == null)
            {
                return null;
            }
            GameObject clone = Instantiate(topping.gameObject, ch.transform);
            clone.name = "SurfBoard";
            foreach (Renderer r in topping.GetComponentsInChildren<Renderer>())
            {
                r.enabled = false; // 머리 위 토핑은 숨겨요 (보드가 됐어요)
            }
            Transform b = clone.transform;
            b.localRotation = Quaternion.Euler(0f, -90f, 0f); // 토핑 긴 쪽(X)을 앞뒤(Z)로, 고등어 머리는 앞으로
            b.localScale = Vector3.one * Scale;
            b.localPosition = Vector3.zero;
            // 보드 윗면이 발바닥 바로 아래에 오게 (토핑 모양마다 두께가 달라서 실제 크기로 맞춰요)
            Bounds bounds = new Bounds();
            bool has = false;
            foreach (Renderer r in clone.GetComponentsInChildren<Renderer>())
            {
                r.enabled = true;
                if (!has)
                {
                    bounds = r.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
            if (has)
            {
                b.position += Vector3.up * (ch.transform.position.y + 0.02f - bounds.max.y);
            }
            var sb = ch.gameObject.AddComponent<SurfBoard>();
            sb._ch = ch;
            sb._board = b;
            sb._baseY = b.localPosition.y;
            sb._seed = Random.value * 10f;
            return sb;
        }

        private void LateUpdate()
        {
            if (_board == null || _ch == null)
            {
                return;
            }
            bool show = !_ch.IsDespawned; // 먹히거나 떨어져 사라지면 보드도 같이 숨겨요
            if (_board.gameObject.activeSelf != show)
            {
                _board.gameObject.SetActive(show);
            }
            if (!show)
            {
                return;
            }
            float t = Time.time + _seed;
            Vector3 v = _ch.transform.InverseTransformDirection(_ch.RelativeVelocity);
            float roll = Mathf.Clamp(-v.x * 4f, -18f, 18f);
            float pitch = Mathf.Sin(t * 2.1f) * 4f - Mathf.Clamp(v.z * 0.8f, -4f, 6f);
            _board.localPosition = new Vector3(0f, _baseY + Mathf.Sin(t * 2.6f) * 0.03f, 0f);
            _board.localRotation = Quaternion.Euler(pitch, -90f, 0f) * Quaternion.Euler(roll, 0f, 0f);
        }
    }
}
