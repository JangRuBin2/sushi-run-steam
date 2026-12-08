// 작은 공 연출 (간장 방울·미사일 연기 공용).
using UnityEngine;

namespace SushiRun.Runtime
{
    /// <summary>작은 공 하나가 날아가며 커졌다가 사라지는 연출 (간장 방울·미사일 연기 공용). 재질은 색별 공유.</summary>
    public sealed class SoyPuff : MonoBehaviour
    {
        private Vector3 _vel;
        private float _life;
        private float _age;
        private float _size;

        public static void Spawn(Vector3 pos, Color color, float size, Vector3 velocity, float life)
        {
            Color opaque = color;
            opaque.a = 1f;
            GameObject go = ProtoMaterials.VisualPart(null, "SoyPuff", PrimitiveType.Sphere, pos, Vector3.one * size,
                Quaternion.identity, ProtoMaterials.Opaque(opaque, 0.85f), false);
            var p = go.AddComponent<SoyPuff>();
            p._vel = velocity;
            p._life = life;
            p._size = size;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            _vel *= Mathf.Max(0f, 1f - 2.5f * dt);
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
