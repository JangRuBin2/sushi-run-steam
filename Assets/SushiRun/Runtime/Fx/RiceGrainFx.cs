// 밥알 튀기 (밥풀이 터질 때·몸에서 뗄 때·눈처럼 흩날릴 때). 알 하나 = 작은 캡슐, 중력 받으며 날다가 작아져 사라져요.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class RiceGrainFx : MonoBehaviour
    {
        private static Material s_mat;

        private Vector3 _vel;
        private Vector3 _spin;
        private float _life;
        private float _age;
        private Vector3 _size;

        public static Material GrainMat
        {
            get
            {
                if (s_mat == null)
                {
                    s_mat = ProtoMaterials.Opaque(new Color(0.98f, 0.98f, 0.95f), 0.55f);
                }
                return s_mat;
            }
        }

        /// <summary>pos에서 밥알 count개를 사방으로 (speed m/s 안팎, up은 위로 더 튀는 정도).</summary>
        public static void Burst(Vector3 pos, int count, float speed, float up, float scale = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * up + 0.2f;
                Spawn(pos, dir.normalized * speed * Random.Range(0.5f, 1.1f), Random.Range(0.45f, 0.8f), scale);
            }
        }

        public static void Spawn(Vector3 pos, Vector3 velocity, float life, float scale = 1f)
        {
            Vector3 size = new Vector3(0.05f, 0.075f, 0.05f) * scale;
            GameObject go = ProtoMaterials.VisualPart(null, "RiceGrain", PrimitiveType.Capsule, pos, size, Random.rotation, GrainMat, false);
            var fx = go.AddComponent<RiceGrainFx>();
            fx._vel = velocity;
            fx._life = life;
            fx._size = size;
            fx._spin = Random.insideUnitSphere * 720f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            _vel += Physics.gravity * dt;
            transform.position += _vel * dt;
            transform.Rotate(_spin * dt, Space.Self);
            float t = _age / _life;
            transform.localScale = _size * (t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f));
            if (_age >= _life)
            {
                Destroy(gameObject);
            }
        }
    }
}
