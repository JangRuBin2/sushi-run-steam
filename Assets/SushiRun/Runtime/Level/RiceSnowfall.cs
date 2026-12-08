// 샤리싸움 하늘에서 내리는 "눈" — 자세히 보면 밥알이에요. 알을 돌려 쓰고(바닥 아래로 가면 위로), 판정 없음.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class RiceSnowfall : MonoBehaviour
    {
        public int Count = 160;
        public float HalfSize = 22f;
        public float Top = 18f;
        public float Bottom = -6f;

        private Transform[] _grains;
        private Vector3[] _spin;
        private float[] _fall;
        private float[] _phase;

        private void Start()
        {
            _grains = new Transform[Count];
            _spin = new Vector3[Count];
            _fall = new float[Count];
            _phase = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = new Vector3(Random.Range(-HalfSize, HalfSize), Random.Range(Bottom, Top), Random.Range(-HalfSize, HalfSize));
                GameObject go = ProtoMaterials.VisualPart(transform, "SnowGrain", PrimitiveType.Capsule, p, new Vector3(0.06f, 0.09f, 0.06f), Random.rotation, RiceGrainFx.GrainMat, false);
                _grains[i] = go.transform;
                _spin[i] = Random.insideUnitSphere * 120f;
                _fall[i] = Random.Range(1.1f, 2.2f);
                _phase[i] = Random.value * 10f;
            }
        }

        private void Update()
        {
            if (_grains == null)
            {
                return;
            }
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < _grains.Length; i++)
            {
                Transform g = _grains[i];
                Vector3 p = g.localPosition;
                p.y -= _fall[i] * dt;
                p.x += Mathf.Sin(t * 0.9f + _phase[i]) * 0.4f * dt;
                p.z += Mathf.Cos(t * 0.7f + _phase[i]) * 0.4f * dt;
                if (p.y < Bottom)
                {
                    p = new Vector3(Random.Range(-HalfSize, HalfSize), Top, Random.Range(-HalfSize, HalfSize));
                }
                g.localPosition = p;
                g.Rotate(_spin[i] * dt, Space.Self);
            }
        }
    }
}
