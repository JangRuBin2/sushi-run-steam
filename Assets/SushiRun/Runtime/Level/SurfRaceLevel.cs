// Race 맵 — "파도타기" (2026-12-08 사용자 기획). 모두 자기 토핑 생선을 보드 삼아 타고 바다 위를 달려요.
// 출발 해변 → 출렁이는 너울(오르내리는 물판 5개) → 파도 구간(앞으로 밀어 주는 물길 + 거꾸로 밀려오는 파도 둔덕, 점프)
// → 체크포인트 1 → 범고래 만(범고래 2마리가 가장 가까운 캐릭터를 쫓아와 잡아먹음 = 체크포인트로)
// → 체크포인트 2 → 청새치 해협(청새치 떼가 정해진 순서로 가슴 높이를 가로질러 찌름, 점프·다이브로 피함)
// → 체크포인트 3 → 고래 소용돌이(입을 벌린 거대 고래 쪽 가운데 구멍으로 빨려 들어감, 가장자리로 돌아가요) → 결승.
// 약 150 m, +Z 방향. 물판 밖 바다에 빠지면 3초 뒤 마지막 체크포인트에서 부활. 텍스처는 Resources/Surf (Codex).
using System.Collections.Generic;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class SurfRaceLevel : RaceLevelBase
    {
        private const float SeaY = -0.15f;
        private static readonly Vector3 WhaleCenter = new Vector3(0f, 0f, 134f);
        private const float WhaleRadius = 11f;
        private const float WhaleHole = 2.6f;

        private readonly Dictionary<SushiCharacter, string> _eatenBy = new Dictionary<SushiCharacter, string>();
        private readonly Dictionary<SushiCharacter, float> _safeUntil = new Dictionary<SushiCharacter, float>();

        /// <summary>부활한 지 3초 안 = 범고래가 노리지 않아요 (부활하자마자 또 먹히지 않게).</summary>
        public bool IsSafe(SushiCharacter ch)
        {
            float t;
            return ch != null && _safeUntil.TryGetValue(ch, out t) && Time.time < t;
        }

        public override string Title => "파도타기 (Race)";

        public override void Build()
        {
            KillY = -3f;
            BotEdgeJumps = true;
            FinishZ = 150f;
            Transform root = transform;

            CourseKit.Lighting(new Color(1f, 0.97f, 0.90f), 1.35f, new Vector3(48f, -30f, 0f),
                new Color(0.62f, 0.82f, 0.98f), new Color(0.70f, 0.86f, 0.92f), new Color(0.30f, 0.52f, 0.60f),
                new Color(0.72f, 0.88f, 0.98f), 180f, 700f);

            Material sea = SinkKit.TexMat("Surf/foam", 0.05f, new Color(0.30f, 0.72f, 0.86f), 0.9f);
            Material lane = SinkKit.TexMat("Surf/foam", 0.12f, new Color(0.78f, 0.97f, 1f), 0.85f);
            Material swell = SinkKit.TexMat("Surf/foam", 0.12f, new Color(0.62f, 0.92f, 0.98f), 0.85f);
            Material sand = SinkKit.TexMat("Surf/sand", 0.12f, Color.white, 0.25f);
            Material foam = SinkKit.Mat(new Color(0.97f, 1f, 1f), 0.7f);
            Material wave = SinkKit.Mat(new Color(0.36f, 0.78f, 0.92f), 0.9f);
            Material pole = SinkKit.Mat(GreyboxKit.WoodDark, 0.4f);
            Material orcaBlack = SinkKit.TexMat("Surf/orca_skin", 0.4f, Color.white, 0.8f);
            Material orcaWhite = SinkKit.Mat(new Color(0.97f, 0.97f, 0.95f), 0.7f);
            Material pink = SinkKit.Mat(new Color(0.92f, 0.45f, 0.52f), 0.5f);
            Material whale = SinkKit.TexMat("Surf/whale_skin", 0.2f, Color.white, 0.75f);
            Material marlin = SinkKit.Mat(new Color(0.16f, 0.26f, 0.55f), 0.85f);
            Material silver = SinkKit.Mat(new Color(0.86f, 0.90f, 0.94f), 0.9f, 0.3f);

            // 바다 (고래 소용돌이 자리만 비운 큰 고리 — 구멍 안을 덮지 않게)
            SinkKit.Part(root, "Sea", FlatRing(WhaleRadius - 0.2f, 420f, 96), new Vector3(WhaleCenter.x, SeaY, WhaleCenter.z), Quaternion.identity, sea, false);
            DecorKit.Backdrop3(root, "Surf/ocean_backdrop", -40f, 170f, -10f, Owned);

            // 1. 출발 해변
            CourseKit.Pad(root, "StartBeach", new Vector3(0f, 0f, 3f), new Vector2(12f, 10f), sand);

            // 2. 출렁이는 너울 — 물판 5개가 차례로 오르내려요 (파도가 밀려가는 것처럼)
            for (int i = 0; i < 5; i++)
            {
                Transform p = CourseKit.BobBox(root, "Swell" + i, new Vector3(0f, -0.05f, 9.8f + i * 3.6f), new Vector3(9f, 0.8f, 3.5f), 0.32f, 3f, i * 0.18f, swell);
                EdgeFoam(p, 9f, 3.5f, 0.4f, foam);
            }

            // 3. 파도 구간 — 물길이 앞으로 2 m/s 밀어 주고, 파도 둔덕이 거꾸로 밀려와요 (무릎 높이 = 점프)
            GameObject surf = CourseKit.Pad(root, "SurfLane", new Vector3(0f, 0f, 34f), new Vector2(9f, 16f), lane);
            Flow(surf, 2f);
            EdgeFoam(surf.transform, 9f, 16f, 0.4f, foam);
            for (int i = 0; i < 2; i++)
            {
                WaveCrest(root, "Wave" + i, new Vector3(0f, 0f, 41.5f), 9f, 15f, 4f, i / 2f, wave, foam); // 2초마다 하나
            }

            // 4. 체크포인트 1 (모래섬)
            CourseKit.Checkpoint(this, root, 0, new Vector3(0f, 0f, 45f), new Vector2(10f, 6f), sand, pole);

            // 5. 범고래 만 — 넓은 물판, 범고래 2마리
            GameObject bay = CourseKit.Pad(root, "OrcaBay", new Vector3(0f, 0f, 65f), new Vector2(12f, 34f), lane);
            Flow(bay, 1.5f);
            EdgeFoam(bay.transform, 12f, 34f, 0.4f, foam);
            for (int i = 0; i < 2; i++)
            {
                OrcaChaser orca = OrcaChaser.Create(root, "Orca" + i, new Vector3(i == 0 ? -4f : 4f, SeaY - 1f, i == 0 ? 56f : 74f), orcaBlack, orcaWhite, pink);
                orca.Level = this;
                orca.ZoneMin = new Vector2(-6f, 49f);
                orca.ZoneMax = new Vector2(6f, 81f);
                orca.WaterY = SeaY;
            }

            // 6. 체크포인트 2
            CourseKit.Checkpoint(this, root, 1, new Vector3(0f, 0f, 85f), new Vector2(10f, 6f), sand, pole);

            // 7. 청새치 해협 — 좁은 물판 위를 청새치 떼가 정해진 순서로 가로질러요
            GameObject strait = CourseKit.Pad(root, "MarlinStrait", new Vector3(0f, 0f, 102.5f), new Vector2(8f, 29f), lane);
            Flow(strait, 1.5f);
            EdgeFoam(strait.transform, 8f, 29f, 0.4f, foam);
            var schoolGo = new GameObject("MarlinSchool");
            schoolGo.transform.SetParent(root, false);
            MarlinSchool school = schoolGo.AddComponent<MarlinSchool>();
            school.WaterY = SeaY;
            school.HalfWidth = 7f;
            float[] lz = { 92f, 95.5f, 99f, 102.5f, 106f, 109.5f, 113f };
            for (int i = 0; i < lz.Length; i++)
            {
                // 홀수 줄·짝수 줄이 3초 엇갈려 나와요 (방향도 반대)
                school.Lanes.Add(new MarlinSchool.Lane { Z = lz[i], Delay = i % 2 == 0 ? 0f : 3f, FromLeft = i % 2 == 0 });
            }
            school.Init(marlin, silver, foam);

            // 8. 체크포인트 3
            CourseKit.Checkpoint(this, root, 2, new Vector3(0f, 0f, 120f), new Vector2(10f, 6f), sand, pole);

            // 9. 고래 소용돌이 + 입 벌린 거대 고래
            BuildWhale(root, lane, foam, whale, pink);

            // 10. 결승
            CourseKit.Pad(root, "FinishBridge", new Vector3(0f, 0f, 146f), new Vector2(10f, 2.4f), sand);
            CourseKit.Finish(this, root, new Vector3(0f, 0f, 152f), FinishZ, sand, pole);

            Decorate(root, sand, foam);
            BuildBotPath();
        }

        protected override void OnRegistered(Runner r)
        {
            base.OnRegistered(r);
            SurfBoard.Attach(r.Ch); // 자기 토핑을 보드로
        }

        /// <summary>범고래에게 먹힘 = 떨어진 것과 같아요 (마지막 체크포인트에서 부활).</summary>
        public void Eaten(SushiCharacter ch, string by)
        {
            Runner r = Find(ch);
            if (r == null || r.Out || r.RespawnAt >= 0f || ch.IsDespawned)
            {
                return;
            }
            _eatenBy[ch] = by;
            r.Fell = true;
            ScheduleRespawn(r, RespawnDelay, true);
            Debug.Log("SURF_EATEN " + ch.name + " by " + by);
        }

        protected override void OnFell(Runner r)
        {
            Vector3 p = r.Ch.transform.position;
            if (new Vector2(p.x - WhaleCenter.x, p.z - WhaleCenter.z).magnitude < WhaleHole + 1f)
            {
                _eatenBy[r.Ch] = "고래";
                Debug.Log("SURF_SWALLOWED " + r.Ch.name);
            }
        }

        protected override void OnRespawned(Runner r)
        {
            base.OnRespawned(r);
            _eatenBy.Remove(r.Ch);
            _safeUntil[r.Ch] = Time.time + 3f;
        }

        public override string CenterText(SushiCharacter player)
        {
            string by;
            float c = RespawnCountdown(player);
            if (c >= 0f && player != null && _eatenBy.TryGetValue(player, out by))
            {
                return (by == "고래" ? "고래가 꿀꺽!" : by + "에게 먹혔어요!") + "\n" + Mathf.CeilToInt(c);
            }
            return base.CenterText(player);
        }

        private static void Flow(GameObject pad, float speed)
        {
            var flow = pad.AddComponent<ConveyorSurface>();
            flow.LocalDirection = Vector3.forward;
            flow.Speed = speed;
        }

        /// <summary>물판 가장자리 하얀 거품 (보이기만).</summary>
        private static void EdgeFoam(Transform pad, float w, float l, float size, Material foam)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(l / 0.9f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < n; i++)
                {
                    float z = -l * 0.5f + (i + 0.5f) * l / n;
                    float k = 0.8f + 0.4f * Mathf.Abs(Mathf.Sin(i * 1.7f + s));
                    ProtoMaterials.VisualPart(pad, "Foam", PrimitiveType.Sphere, new Vector3(s * w * 0.5f, 0.42f, z),
                        new Vector3(size * 1.6f * k, size * 0.5f, size * 1.5f * k), Quaternion.identity, foam, false);
                }
            }
        }

        /// <summary>거꾸로(-Z) 밀려오는 파도 둔덕: 무릎 높이 물기둥 + 거품 갈기. 닿으면 뒤로 넘어져요 (점프로 넘기).</summary>
        private static void WaveCrest(Transform root, string name, Vector3 from, float width, float travel, float period, float phase, Material water, Material foam)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = from;
            ProtoMaterials.VisualPart(go.transform, "Water", PrimitiveType.Capsule, new Vector3(0f, 0.22f, 0f), new Vector3(0.75f, width * 0.5f, 0.75f), Quaternion.Euler(0f, 0f, 90f), water);
            for (int i = 0; i < 12; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * width / 12f;
                ProtoMaterials.VisualPart(go.transform, "Crest", PrimitiveType.Sphere, new Vector3(x, 0.55f, -0.12f), new Vector3(0.95f, 0.38f, 0.6f), Quaternion.Euler(-20f, 0f, 0f), foam, false);
            }
            var mover = go.AddComponent<LoopMover>(); // 자리를 잡은 뒤에, 판정보다 먼저 붙여요 (넘어뜨리는 방향 = 파도가 오는 방향)
            mover.Travel = Vector3.back * travel;
            mover.Period = period;
            mover.Phase = phase;
            var push = new GameObject("Push");
            push.transform.SetParent(go.transform, false);
            var box = push.AddComponent<BoxCollider>();
            box.size = new Vector3(width, 0.55f, 0.6f);
            box.center = new Vector3(0f, 0.28f, 0f);
            box.enabled = false; // 크기만 씀 (KnockHazard가 OverlapBox로 직접 찾아요)
            var hazard = push.AddComponent<KnockHazard>();
            hazard.Box = box;
            hazard.Low = true;
            hazard.KnockHorizontal = 7f;
            hazard.KnockUp = 3.5f;
            hazard.Stun = 0.8f;
        }

        /// <summary>소용돌이 바닥(가운데 구멍 = 고래 입) + 입을 벌린 고래 머리(뒤쪽) + 아래턱·수염판·목구멍.</summary>
        private void BuildWhale(Transform root, Material water, Material foam, Material whale, Material pink)
        {
            var poolGo = new GameObject("Whirlpool");
            poolGo.transform.SetParent(root, false);
            poolGo.transform.localPosition = WhaleCenter;
            Mesh ring = FlatRing(WhaleHole, WhaleRadius, 72);
            SinkKit.Part(poolGo.transform, "Water", ring, Vector3.zero, Quaternion.identity, water, false);
            poolGo.AddComponent<MeshCollider>().sharedMesh = ring;
            WhirlpoolSurface pool = poolGo.AddComponent<WhirlpoolSurface>();
            pool.OuterRadius = WhaleRadius;
            pool.HoleRadius = WhaleHole;

            // 도는 거품 나선 4줄 (보이기만)
            var spin = new GameObject("Swirl").transform;
            spin.SetParent(poolGo.transform, false);
            for (int arm = 0; arm < 4; arm++)
            {
                for (int i = 0; i < 14; i++)
                {
                    float u = i / 13f;
                    float r = Mathf.Lerp(WhaleRadius - 0.6f, WhaleHole + 0.4f, u);
                    float a = arm * Mathf.PI * 0.5f + u * 2.4f;
                    ProtoMaterials.VisualPart(spin, "SwirlFoam", PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r),
                        new Vector3(0.9f - u * 0.4f, 0.06f, 0.5f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), foam, false);
                }
            }
            pool.SpinVisual = spin;
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                ProtoMaterials.VisualPart(poolGo.transform, "RimFoam", PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * WhaleRadius, 0.05f, Mathf.Sin(a) * WhaleRadius),
                    new Vector3(1.4f, 0.35f, 1.0f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), foam, false);
            }

            // 고래 입속 (구멍 아래): 분홍 목구멍 + 혀, 아래턱 테두리, 수염판
            Transform w = new GameObject("Whale").transform;
            w.SetParent(root, false);
            w.localPosition = WhaleCenter;
            Material throat = SinkKit.Mat(new Color(0.45f, 0.10f, 0.16f), 0.5f);
            DecorKit.Cyl(w, "Throat", new Vector3(0f, -2.4f, 0f), WhaleHole * 2f, 1.6f, throat, Quaternion.identity);
            DecorKit.Ball(w, "Tongue", new Vector3(0f, -1.55f, -0.4f), new Vector3(3.2f, 0.6f, 2.6f), pink);
            DecorKit.Ring(w, "LowerLip", new Vector3(0f, -0.05f, 0f), WhaleHole + 0.15f, 0.32f, whale, Quaternion.identity);
            Material baleen = SinkKit.Mat(new Color(0.96f, 0.93f, 0.84f), 0.4f);
            for (int i = 0; i < 18; i++)
            {
                float a = Mathf.PI * (0.15f + 0.7f * i / 17f); // 먼 쪽(+Z) 반원
                Vector3 p = new Vector3(Mathf.Cos(a) * (WhaleHole - 0.1f), -0.55f, Mathf.Sin(a) * (WhaleHole - 0.1f));
                DecorKit.Box(w, "Baleen", p, new Vector3(0.28f, 1.1f, 0.12f), 0.04f, baleen, Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f), false);
            }

            // 위턱·머리 (구멍 뒤에 솟은 거대한 머리, 입을 위로 벌린 모양) — 부딪히는 벽
            Transform head = new GameObject("Head").transform;
            head.SetParent(w, false);
            head.localPosition = new Vector3(0f, 2.8f, 5.6f);
            head.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            head.localScale = new Vector3(1.35f, 1.7f, 1.0f); // 거대하게: 옆·위로 키워요 (앞뒤로 키우면 결승 길을 막아요)
            DecorKit.Ball(head, "Skull", Vector3.zero, new Vector3(8.5f, 5.2f, 7.5f), whale, true);
            DecorKit.Ball(head, "UpperJaw", new Vector3(0f, -0.6f, -3.0f), new Vector3(7.2f, 2.0f, 4.6f), whale, true);
            DecorKit.Ball(head, "Mouth", new Vector3(0f, -1.45f, -3.1f), new Vector3(6.2f, 0.7f, 3.9f), throat);
            for (int i = 0; i < 14; i++)
            {
                float x = -2.8f + i * (5.6f / 13f);
                float z = -3.0f - 1.7f * (1f - Mathf.Pow(x / 3f, 2f));
                DecorKit.Box(head, "UpperBaleen", new Vector3(x, -1.75f, z), new Vector3(0.3f, 0.9f, 0.12f), 0.04f, baleen, Quaternion.identity, false);
            }
            Material eyeWhite = SinkKit.Mat(Color.white, 0.6f);
            Material eyeBlack = SinkKit.Mat(new Color(0.05f, 0.05f, 0.08f), 0.95f);
            for (int s = -1; s <= 1; s += 2)
            {
                DecorKit.Ball(head, "Eye", new Vector3(s * 3.9f, 0.3f, -1.4f), new Vector3(0.6f, 1.3f, 1.3f), eyeWhite);
                DecorKit.Ball(head, "Pupil", new Vector3(s * 4.15f, 0.3f, -1.6f), new Vector3(0.3f, 0.75f, 0.75f), eyeBlack);
            }
            for (int i = 0; i < 6; i++)
            {
                DecorKit.Ball(head, "Spout", new Vector3(0f, 2.9f + i * 0.7f, 0.6f + i * 0.1f), Vector3.one * (0.9f + i * 0.25f), foam);
            }
            var wall = new GameObject("HeadCollider");
            wall.transform.SetParent(w, false);
            wall.transform.localPosition = new Vector3(0f, 2.5f, 6f);
            wall.AddComponent<BoxCollider>().size = new Vector3(10f, 5f, 5.5f);
        }

        /// <summary>장식 (판정 없음): 야자수 섬, 부표, 갈매기 대신 구름.</summary>
        private void Decorate(Transform root, Material sand, Material foam)
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);
            Material trunk = SinkKit.Mat(new Color(0.62f, 0.44f, 0.28f), 0.3f);
            Material leaf = SinkKit.Mat(new Color(0.30f, 0.70f, 0.32f), 0.5f);
            Material cloud = SinkKit.Mat(Color.white, 0.2f);
            Material buoyRed = SinkKit.Mat(new Color(0.92f, 0.25f, 0.20f), 0.6f);
            var rnd = new System.Random(8);
            for (int i = 0; i < 7; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = new Vector3(side * (26f + (float)rnd.NextDouble() * 16f), SeaY, 10f + i * 22f);
                DecorKit.Ball(deco, "Island", p, new Vector3(14f, 3.2f, 11f), sand, true);
                DecorKit.Tree(deco, p + Vector3.up * 1.2f, 0.8f, trunk, leaf, i);
            }
            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = new Vector3(side * (8.5f + (float)rnd.NextDouble() * 3f), SeaY + 0.2f, 6f + i * 12f);
                DecorKit.Ball(deco, "Buoy", p, new Vector3(0.9f, 1.1f, 0.9f), buoyRed);
                DecorKit.Ball(deco, "BuoyRing", p + Vector3.up * 0.1f, new Vector3(1.1f, 0.25f, 1.1f), foam);
            }
            for (int i = 0; i < 9; i++)
            {
                DecorKit.Cloud(deco, new Vector3(((float)rnd.NextDouble() - 0.5f) * 160f, 32f + (float)rnd.NextDouble() * 18f, 40f + i * 25f), 7f + (float)rnd.NextDouble() * 5f, cloud, i);
            }
        }

        /// <summary>위를 보는 평평한 고리 (r0~r1). UV = 위에서 본 x, z (미터) — 텍스처가 늘어나지 않아요.</summary>
        private static Mesh FlatRing(float r0, float r1, int segments)
        {
            var verts = new Vector3[(segments + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var norms = new Vector3[verts.Length];
            var tris = new int[segments * 6];
            for (int s = 0; s <= segments; s++)
            {
                float a = s * Mathf.PI * 2f / segments;
                float c = Mathf.Cos(a);
                float sn = Mathf.Sin(a);
                verts[s * 2] = new Vector3(c * r0, 0f, sn * r0);
                verts[s * 2 + 1] = new Vector3(c * r1, 0f, sn * r1);
                uvs[s * 2] = new Vector2(verts[s * 2].x, verts[s * 2].z);
                uvs[s * 2 + 1] = new Vector2(verts[s * 2 + 1].x, verts[s * 2 + 1].z);
                norms[s * 2] = Vector3.up;
                norms[s * 2 + 1] = Vector3.up;
            }
            for (int s = 0; s < segments; s++)
            {
                int i0 = s * 2;
                int t = s * 6;
                // 위에서 볼 때 시계 방향 = 위를 보는 면 (Unity 왼손 좌표계)
                tris[t] = i0;
                tris[t + 1] = i0 + 2;
                tris[t + 2] = i0 + 1;
                tris[t + 3] = i0 + 1;
                tris[t + 4] = i0 + 2;
                tris[t + 5] = i0 + 3;
            }
            var mesh = new Mesh { name = "FlatRing" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildBotPath()
        {
            BotPath.Clear();
            Way(0f, 7f, 1.5f);
            Way(0f, 26f, 1.6f);
            Way(0f, 42f, 1.6f);
            Way(0f, 48f, 1.6f);
            Way(-2f, 64f, 1.8f);
            Way(0f, 82f, 1.6f);
            Way(0f, 88f, 1.6f);
            Way(0f, 116f, 1.6f);
            Way(0f, 122f, 1.4f);
            Way(-7.5f, 126f, 1.4f);
            Way(-9.3f, 134f, 1.4f);
            Way(-7.5f, 142f, 1.4f);
            Way(0f, 146f, 1.4f);
            Way(0f, FinishZ + 1.5f, 1.5f);
        }
    }
}
