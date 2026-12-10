// 파도타기 맵에서 캐릭터 발밑에 붙이는 보드 = 그 캐릭터 자신의 토핑(생선). 머리 위 토핑은 숨겨요.
// 보드는 물 위에 떠 있고, 보이는 몸(Visual)을 보드 높이만큼 들어 올려 보드 위에 서 있게 해요 (콜라이더는 그대로).
// 보이기만 해요 (판정·이동 없음). 앞코를 살짝 들고, 물결 따라 출렁이고, 옆으로 움직이면 기울고, 달리면 뒤로 물보라를 남겨요.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class SurfBoard : MonoBehaviour
    {
        private const float Length = 1.6f;   // 토핑 크기 대비 길이·폭 배율
        private const float Height = 0.8f;   // 두께 배율 (생선이 너무 높지 않게)
        private const float Sink = 0.06f;    // 보드 바닥이 물에 잠기는 깊이
        private const float NoseUp = 7f;     // 앞코 드는 각도

        private static readonly Color Foam = new Color(0.97f, 1f, 1f, 1f);

        private SushiCharacter _ch;
        private Transform _board;
        private Transform _lift;
        private float _baseY;
        private float _liftY;
        private float _halfLength;
        private float _seed;
        private float _nextWake;

        /// <summary>캐릭터의 Visual/Topping을 복사해 발밑에 길게(앞뒤로) 눕히고, 몸을 그 위로 올려요.</summary>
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
            b.localScale = new Vector3(Length, Height, Length);
            b.localPosition = Vector3.zero;

            // 실제 크기로 맞춰요 (토핑 모양마다 두께가 달라요): 바닥을 물에 살짝 잠기게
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
            float feet = ch.transform.position.y;
            float lift = 0.2f;
            float halfLength = 0.8f;
            if (has)
            {
                b.position += Vector3.up * (feet - Sink - bounds.min.y);
                lift = Mathf.Max(0.05f, bounds.size.y - Sink - 0.04f); // 보드 윗면 = 몸이 설 높이 (등 위에 살짝 묻히게)
                halfLength = Mathf.Max(bounds.extents.x, bounds.extents.z);
            }

            // 보이는 몸을 보드 위로: Visual을 "SurfLift" 아래로 옮겨요 (JellyBody는 Visual의 로컬 값만 바꿔서 그대로 동작해요)
            var liftGo = new GameObject("SurfLift");
            liftGo.transform.SetParent(ch.transform, false);
            liftGo.transform.localPosition = new Vector3(0f, lift, 0f);
            ch.Visual.SetParent(liftGo.transform, false);

            var sb = ch.gameObject.AddComponent<SurfBoard>();
            sb._ch = ch;
            sb._board = b;
            sb._lift = liftGo.transform;
            sb._baseY = b.localPosition.y;
            sb._liftY = lift;
            sb._halfLength = halfLength;
            sb._seed = Random.value * 10f;
            return sb;
        }

        /// <summary>보드를 떼고 몸·머리 위 토핑을 원래대로 (친구 캐릭터는 맵이 바뀌어도 남아서).</summary>
        public static void Detach(SushiCharacter ch)
        {
            SurfBoard sb = ch != null ? ch.GetComponent<SurfBoard>() : null;
            if (sb == null)
            {
                return;
            }
            if (ch.Visual != null)
            {
                ch.Visual.SetParent(ch.transform, false);
                Transform topping = ch.Visual.Find("Topping");
                if (topping != null)
                {
                    foreach (Renderer r in topping.GetComponentsInChildren<Renderer>(true))
                    {
                        r.enabled = true;
                    }
                }
            }
            if (sb._board != null)
            {
                Destroy(sb._board.gameObject);
            }
            if (sb._lift != null)
            {
                Destroy(sb._lift.gameObject);
            }
            Destroy(sb);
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
            float speed = new Vector2(v.x, v.z).magnitude;
            float roll = Mathf.Clamp(-v.x * 4f, -18f, 18f);
            float pitch = -NoseUp * Mathf.Clamp01(speed / 4f) + Mathf.Sin(t * 2.1f) * 3f;
            float bob = Mathf.Sin(t * 2.6f) * 0.04f;
            _board.localPosition = new Vector3(0f, _baseY + bob, 0f);
            _board.localRotation = Quaternion.Euler(pitch, 0f, roll) * Quaternion.Euler(0f, -90f, 0f);
            if (_lift != null)
            {
                _lift.localPosition = new Vector3(0f, _liftY + bob, 0f); // 몸도 보드와 같이 출렁
                _lift.localRotation = Quaternion.Euler(pitch * 0.6f, 0f, roll * 0.6f);
            }

            // 물보라 꼬리: 땅(물판) 위에서 달릴 때 보드 뒤 양옆으로 하얀 방울
            if (_ch.IsGrounded && speed > 1.5f && Time.time >= _nextWake)
            {
                _nextWake = Time.time + 0.05f;
                Transform root = _ch.transform;
                Vector3 back = root.position - root.forward * (_halfLength * 0.9f) + Vector3.up * 0.05f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 side = root.right * (s * 0.3f);
                    Vector3 vel = -root.forward * Random.Range(0.8f, 1.6f) + side * 2.2f + Vector3.up * Random.Range(0.8f, 1.6f);
                    WakePuff.Spawn(back + side, Foam, Random.Range(0.16f, 0.28f), vel, Random.Range(0.45f, 0.7f));
                }
            }
        }
    }
}
