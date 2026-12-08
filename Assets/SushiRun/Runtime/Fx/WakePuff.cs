// 물보라 방울 하나 (파도타기 보드 뒤 꼬리). 날아가며 커졌다가 작아지고 사라져요. 재질은 색별 공유.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class WakePuff : MonoBehaviour
    {
        private Vector3 _vel;
        private float _life;
        private float _age;
        private float _size;

        public static void Spawn(Vector3 pos, Color color, float size, Vector3 velocity, float life)
        {
            GameObject go = ProtoMaterials.VisualPart(null, "WakePuff", PrimitiveType.Sphere, pos, Vector3.one * size,
                Quaternion.identity, ProtoMaterials.Opaque(color, 0.85f), false);
            var p = go.AddComponent<WakePuff>();
            p._vel = velocity;
            p._life = Mathf.Max(0.05f, life);
            p._size = size;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            _vel += Physics.gravity * (0.6f * dt);
            transform.position += _vel * dt;
            float t = _age / _life;
            float s = _size * (t < 0.3f ? Mathf.Lerp(0.6f, 1.2f, t / 0.3f) : Mathf.Lerp(1.2f, 0f, (t - 0.3f) / 0.7f));
            transform.localScale = Vector3.one * Mathf.Max(0f, s);
            if (_age >= _life)
            {
                Destroy(gameObject);
            }
        }
    }
}
