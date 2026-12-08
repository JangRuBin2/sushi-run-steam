// 미사일 스킬의 탄 — 김말이 롤 모양(코드 도형)이 앞으로 곧게 날아가고, 처음 닿은 상대를 넘어뜨려요.
// 판정은 Core/Combat/SkillLogic.MissileHit (이번 틱에 지나간 선분으로 봐서 빠르게 날아도 안 빠져요). 벽·바닥에 닿으면 터져요.
using SushiRun.Core;
using SushiRun.Core.Combat;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class MissileProjectile : MonoBehaviour
    {
        private int _ownerId;
        private Vector3 _dir;
        private SkillConfig _config;
        private float _travelled;
        private Transform _spin;
        private float _puffAt;

        public static MissileProjectile Launch(int ownerId, Vector3 position, Vector3 dir, SkillConfig config)
        {
            var go = new GameObject("MissileProjectile");
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            var m = go.AddComponent<MissileProjectile>();
            m._ownerId = ownerId;
            m._dir = dir;
            m._config = config;
            m.BuildVisual();
            return m;
        }

        private void BuildVisual()
        {
            // 김(검정) 원통 + 앞쪽 밥(흰색) + 가운데 연어(주황) — 앞이 +Z가 되게 눕혀요
            _spin = new GameObject("Spin").transform;
            _spin.SetParent(transform, false);
            Quaternion lie = Quaternion.Euler(90f, 0f, 0f);
            ProtoMaterials.VisualPart(_spin, "Nori", PrimitiveType.Cylinder, Vector3.zero,
                new Vector3(0.32f, 0.3f, 0.32f), lie, ProtoMaterials.Opaque(new Color(0.08f, 0.12f, 0.08f), 0.45f));
            ProtoMaterials.VisualPart(_spin, "Rice", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.3f),
                new Vector3(0.29f, 0.02f, 0.29f), lie, ProtoMaterials.Opaque(new Color(1f, 0.99f, 0.95f), 0.35f));
            ProtoMaterials.VisualPart(_spin, "Fish", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.31f),
                new Vector3(0.12f, 0.021f, 0.12f), lie, ProtoMaterials.Opaque(new Color(1f, 0.5f, 0.3f), 0.75f));
        }

        private void FixedUpdate()
        {
            float step = _config.MissileSpeed * Time.fixedDeltaTime;
            Vector3 from = transform.position;
            Vector3 to = from + _dir * step;

            // 1) 캐릭터에 맞았나 (캐릭터는 Ignore Raycast 레이어라 아래 Linecast에는 안 걸려요)
            int hitId = SkillLogic.MissileHit(_ownerId, SkillAbility.ToVec(from), SkillAbility.ToVec(to),
                SkillAbility.Candidates(Time.time), _config.MissileHitRadius);
            if (hitId >= 0)
            {
                SushiCharacter target = SkillAbility.FindById(hitId);
                if (target != null)
                {
                    Vec3 knock = SkillLogic.KnockAlong(SkillAbility.ToVec(_dir), _config.MissileKnockHorizontal, _config.MissileKnockUp);
                    target.Knock(new Vector3(knock.X, knock.Y, knock.Z), _config.MissileStun);
                    Explode(target.Center);
                    return;
                }
            }

            // 2) 벽·바닥 (트리거는 무시)
            RaycastHit wall;
            if (Physics.Linecast(from, to, out wall, ~SushiCharacter.CharacterMask, QueryTriggerInteraction.Ignore))
            {
                Explode(wall.point);
                return;
            }

            transform.position = to;
            _travelled += step;
            if (_travelled >= _config.MissileRange)
            {
                Explode(to);
            }
        }

        private void Update()
        {
            if (_spin != null)
            {
                _spin.Rotate(0f, 0f, 720f * Time.deltaTime, Space.Self); // 빙글빙글
            }
            if (Time.time >= _puffAt)
            {
                _puffAt = Time.time + 0.05f;
                SoyPuff.Spawn(transform.position - _dir * 0.35f, new Color(1f, 0.97f, 0.9f, 0.7f), 0.18f, -_dir * 0.6f, 0.35f);
            }
        }

        private void Explode(Vector3 at)
        {
            AttackBurstFx.Spawn(at, 1.2f);
            Destroy(gameObject);
        }
    }
}
