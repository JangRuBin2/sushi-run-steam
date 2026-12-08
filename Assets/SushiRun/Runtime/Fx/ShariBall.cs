// 던진 밥풀 덩어리 — 포물선으로 날아가 사람에 닿으면 맞음(판정은 ShariLogic), 벽·바닥에 닿으면 철퍽 터져요.
using System.Collections.Generic;
using SushiRun.Core;
using SushiRun.Core.Combat;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class ShariBall : MonoBehaviour
    {
        private ShariFightLevel _level;
        private SushiCharacter _owner;
        private ShariConfig _cfg;
        private Vector3 _vel;
        private float _age;

        public static void Throw(ShariFightLevel level, SushiCharacter owner, Vector3 pos, Vector3 velocity, ShariConfig cfg)
        {
            var go = new GameObject("ShariBall");
            go.transform.position = pos;
            float d = cfg.BallRadius * 2f;
            ProtoMaterials.VisualPart(go.transform, "Clump", PrimitiveType.Sphere, Vector3.zero, Vector3.one * d, Quaternion.identity, RiceGrainFx.GrainMat, true);
            // 겉에 붙은 밥알 몇 개 (덩어리가 밥인 게 보이게)
            for (int i = 0; i < 7; i++)
            {
                Vector3 n = Quaternion.Euler(i * 51f, i * 97f, 0f) * Vector3.forward;
                ProtoMaterials.VisualPart(go.transform, "Grain", PrimitiveType.Capsule, n * cfg.BallRadius * 0.95f,
                    new Vector3(0.07f, 0.1f, 0.07f), Quaternion.LookRotation(n) * Quaternion.Euler(90f, 0f, 0f), RiceGrainFx.GrainMat, false);
            }
            var b = go.AddComponent<ShariBall>();
            b._level = level;
            b._owner = owner;
            b._cfg = cfg;
            b._vel = velocity;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            _age += dt;
            Vector3 a = transform.position;
            _vel += Vector3.down * (_cfg.BallGravity * dt);
            Vector3 b = a + _vel * dt;

            if (_level != null)
            {
                List<SushiCharacter> targets = _level.InCharacters();
                Vec3 va = V(a), vb = V(b);
                for (int i = 0; i < targets.Count; i++)
                {
                    SushiCharacter t = targets[i];
                    if (t == _owner || t.IsDespawned || !_level.CanBeHit(t))
                    {
                        continue;
                    }
                    if (ShariLogic.SegmentHits(va, vb, V(_level.HurtCenter(t)), _level.HurtRadius(t), _cfg))
                    {
                        _level.BallHit(t, _owner, _vel, b);
                        Pop(b, 14);
                        return;
                    }
                }
            }

            // 벽·바닥 (캐릭터 말고)
            RaycastHit hit;
            if (Physics.Linecast(a, b, out hit, ~SushiCharacter.CharacterMask, QueryTriggerInteraction.Ignore))
            {
                Pop(hit.point, 10);
                return;
            }
            transform.position = b;
            transform.Rotate(new Vector3(400f, 230f, 0f) * dt, Space.Self);
            if (_age >= _cfg.BallLife || b.y < -20f)
            {
                Destroy(gameObject);
            }
        }

        private void Pop(Vector3 at, int grains)
        {
            RiceGrainFx.Burst(at, grains, 3.2f, 1.2f);
            Destroy(gameObject);
        }

        private static Vec3 V(Vector3 v)
        {
            return new Vec3(v.x, v.y, v.z);
        }
    }
}
