// 간장 브레스 연출 — 캐릭터 입에서 부채꼴로 간장 방울이 뿜어져 나가요. 판정과는 상관없어요 (판정은 SkillAbility).
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class SoyBreathFx : MonoBehaviour
    {
        private static readonly Color Soy = new Color(0.32f, 0.13f, 0.05f, 0.85f);

        private float _range;
        private float _halfAngle;
        private float _nextAt;
        private bool _stopped;

        public static SoyBreathFx Spawn(Transform owner, float range, float halfAngle)
        {
            var go = new GameObject("SoyBreathFx");
            go.transform.SetParent(owner, false);
            go.transform.localPosition = new Vector3(0f, 0.55f, 0.4f); // 입 높이쯤
            var fx = go.AddComponent<SoyBreathFx>();
            fx._range = range;
            fx._halfAngle = halfAngle;
            return fx;
        }

        public void Stop()
        {
            _stopped = true;
            Destroy(gameObject);
        }

        private void Update()
        {
            if (_stopped || Time.time < _nextAt)
            {
                return;
            }
            _nextAt = Time.time + 0.025f;
            // 방울 3개씩: 부채꼴 안 무작위 방향, 사거리 끝에서 사라지게 속도·수명 맞춤
            for (int i = 0; i < 3; i++)
            {
                float yaw = Random.Range(-_halfAngle, _halfAngle);
                float pitch = Random.Range(-6f, 10f);
                Vector3 dir = transform.rotation * (Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward);
                float life = Random.Range(0.3f, 0.42f);
                float speed = _range / life;
                SoyPuff.Spawn(transform.position, Soy, Random.Range(0.14f, 0.26f), dir * speed, life);
            }
        }
    }
}
