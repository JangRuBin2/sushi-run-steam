// Race 맵 — "등불 다리 건너기" (로블록스판 lantern-bridge를 미터로 옮겨 다시 짠 코스). 해 질 녘 축제, 강 위 좁은 다리 7개를 건너요.
// 다리는 번갈아: 가만히 있는 다리(좌우로 흔들리는 등불이 밀어요) ↔ 좌우로 흔들리는 다리. 사이사이 쉼터 섬·체크포인트 3개.
// 마지막 다리는 가운데 널빤지가 빠져 있어요(점프). 약 117 m, +Z 방향. 강에 빠지면 3초 뒤 마지막 체크포인트에서 부활.
// 텍스처·배경 그림은 Resources/Lantern (Codex), 소품은 DecorKit.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class LanternBridgeLevel : RaceLevelBase
    {
        private const float RiverY = -1.4f;

        private Material _plank;
        private Material _rail;
        private Material _lantern;
        private Material _lanternCap;

        public override string Title => "등불 다리 건너기 (Race)";

        public override void Build()
        {
            KillY = -3.2f;
            BotEdgeJumps = true;
            FinishZ = 113f;
            Transform root = transform;

            CourseKit.Lighting(new Color(1f, 0.74f, 0.52f), 1.15f, new Vector3(28f, -40f, 0f),
                new Color(0.62f, 0.52f, 0.70f), new Color(0.74f, 0.52f, 0.46f), new Color(0.26f, 0.22f, 0.32f),
                new Color(0.90f, 0.62f, 0.52f), 220f, 700f);

            Material bank = SinkKit.TexMat("Lantern/mossy_stone", 0.08f, new Color(0.72f, 0.78f, 0.66f), 0.2f);
            Material bed = SinkKit.Mat(new Color(0.16f, 0.22f, 0.34f), 0.4f);
            Material river = SinkKit.TexMat("Lantern/river_dusk", 0.06f, Color.white, 0.96f);
            CourseKit.Tray(root, -12f, 129f, 16f, -8f, 2.5f, bank, bed, bank, river, RiverY);
            DecorKit.Backdrop3(root, "Lantern/festival_backdrop", -12f, 129f, -6f, Owned);

            _plank = SinkKit.TexMat("Lantern/bridge_planks", 0.35f, Color.white, 0.3f);
            _rail = SinkKit.TexMat("Lantern/red_lacquer_wood", 0.3f, Color.white, 0.6f);
            _lantern = SinkKit.Glow(SinkKit.TexMat("Lantern/washi_lantern", 2f, Color.white, 0.5f), new Color(1f, 0.55f, 0.2f), 1.1f, Owned);
            _lanternCap = SinkKit.Mat(new Color(0.14f, 0.10f, 0.10f), 0.5f);
            Material stone = SinkKit.TexMat("Lantern/mossy_stone", 0.3f, Color.white, 0.25f);
            Material pole = SinkKit.Mat(GreyboxKit.WoodDark, 0.4f);

            // 1. 출발대
            CourseKit.Pad(root, "StartPad", new Vector3(0f, 0f, 3f), new Vector2(12f, 10f), _plank);

            // 2. 다리 1 (가만히) → 섬 → 다리 2 (흔들림) → 체크포인트 1
            Bridge(root, "Bridge1", 8f, 18f);
            Island(root, "Island1", 20f, stone);
            Sway(root, "Bridge2", 22f, 32f, 5f, 0f);
            CourseKit.Checkpoint(this, root, 0, new Vector3(0f, 0f, 34.5f), new Vector2(8f, 5f), stone, pole);

            // 3. 다리 3 (등불 1개) → 섬 → 다리 4 (흔들림) → 체크포인트 2
            Bridge(root, "Bridge3", 37f, 47f);
            Lantern(root, "Lantern3", 42f, 4.4f, 0f);
            Island(root, "Island2", 49f, stone);
            Sway(root, "Bridge4", 51f, 61f, 4.6f, 0.5f);
            CourseKit.Checkpoint(this, root, 1, new Vector3(0f, 0f, 63.5f), new Vector2(8f, 5f), stone, pole);

            // 4. 다리 5 (등불 2개) → 섬 → 다리 6 (빠르게 흔들림) → 체크포인트 3
            Bridge(root, "Bridge5", 66f, 76f);
            Lantern(root, "Lantern5a", 69.5f, 4f, 0f);
            Lantern(root, "Lantern5b", 73f, 4f, 0.5f);
            Island(root, "Island3", 78f, stone);
            Sway(root, "Bridge6", 80f, 90f, 3.6f, 0.25f);
            CourseKit.Checkpoint(this, root, 2, new Vector3(0f, 0f, 92.5f), new Vector2(8f, 5f), stone, pole);

            // 5. 다리 7 — 가운데 널빤지가 빠져 있어요 (점프) + 등불
            Bridge(root, "Bridge7a", 95f, 100f);
            Bridge(root, "Bridge7b", 102f, 107f);
            Lantern(root, "Lantern7", 104.5f, 3.6f, 0.3f);

            // 6. 결승 (붉은 문)
            CourseKit.Finish(this, root, new Vector3(0f, 0f, 112f), FinishZ, stone, _rail);

            Decorate(root, stone, pole);

            BuildBotPath();
        }

        /// <summary>장식 (판정 없음): 등불 줄, 섬 위 도리이·석등, 강 위 떠내려가는 등불·연잎, 강둑의 벚나무·노점, 하늘의 달·불꽃.</summary>
        private void Decorate(Transform root, Material stone, Material pole)
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);
            var rnd = new System.Random(17);
            Material trunk = SinkKit.Mat(new Color(0.30f, 0.20f, 0.16f), 0.3f);
            Material blossom = SinkKit.Mat(new Color(1f, 0.74f, 0.82f), 0.3f);
            Material blossomPale = SinkKit.Mat(new Color(1f, 0.86f, 0.90f), 0.3f);
            Material lotus = SinkKit.Mat(new Color(0.24f, 0.50f, 0.30f), 0.5f);
            Material lotusFlower = SinkKit.Mat(new Color(1f, 0.80f, 0.88f), 0.5f);
            Material white = SinkKit.Mat(new Color(0.97f, 0.96f, 0.93f), 0.3f);
            Material awningRed = SinkKit.Mat(new Color(0.84f, 0.22f, 0.18f), 0.3f);
            Material awningBlue = SinkKit.Mat(new Color(0.22f, 0.36f, 0.66f), 0.3f);
            Material moon = SinkKit.Glow(SinkKit.Mat(new Color(1f, 0.96f, 0.84f), 0.3f), new Color(1f, 0.94f, 0.78f), 1.3f, Owned);
            Material[] spark =
            {
                SinkKit.Glow(SinkKit.Mat(new Color(1f, 0.50f, 0.50f), 0.3f), new Color(1f, 0.40f, 0.40f), 2f, Owned),
                SinkKit.Glow(SinkKit.Mat(new Color(1f, 0.88f, 0.45f), 0.3f), new Color(1f, 0.82f, 0.30f), 2f, Owned),
                SinkKit.Glow(SinkKit.Mat(new Color(0.55f, 0.80f, 1f), 0.3f), new Color(0.45f, 0.72f, 1f), 2f, Owned),
            };

            // 길 양옆 기둥 + 기둥 사이 늘어진 등불 줄
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 14; i++)
                {
                    float z = 2f + i * 9f;
                    DecorKit.Box(deco, "LampPost", new Vector3(s * 9f, 0.5f, z), new Vector3(0.3f, 9f, 0.3f), 0.12f, pole, Quaternion.identity);
                    DecorKit.Box(deco, "LampPostCap", new Vector3(s * 9f, 5.1f, z), new Vector3(0.7f, 0.2f, 0.7f), 0.08f, _rail, Quaternion.identity, false);
                    if (i < 13)
                    {
                        DecorKit.LanternString(deco, new Vector3(s * 9f, 4.9f, z), new Vector3(s * 9f, 4.9f, z + 9f), 4, 1.0f, 0.8f, _lantern, _lanternCap);
                    }
                }
            }
            // 다리 양 끝 난간 기둥 (붉은 기둥 + 금빛 머리)
            float[] ends = { 8f, 18f, 37f, 47f, 66f, 76f, 95f, 100f, 102f, 107f };
            Material gold = SinkKit.Mat(new Color(0.88f, 0.70f, 0.30f), 0.8f, 0.6f);
            for (int i = 0; i < ends.Length; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    DecorKit.Box(deco, "BridgePost", new Vector3(s * 1.34f, 0.25f, ends[i]), new Vector3(0.24f, 1.1f, 0.24f), 0.08f, _rail, Quaternion.identity);
                    DecorKit.Ball(deco, "BridgePostCap", new Vector3(s * 1.34f, 0.9f, ends[i]), new Vector3(0.34f, 0.4f, 0.34f), gold);
                }
            }
            // 섬마다 도리이 + 석등
            float[] islands = { 20f, 49f, 78f };
            for (int i = 0; i < islands.Length; i++)
            {
                Torii(deco, new Vector3(0f, 0f, islands[i]), 5.2f, 4.6f);
                for (int s = -1; s <= 1; s += 2)
                {
                    StoneLantern(deco, new Vector3(s * 2.5f, 0f, islands[i] + 1.4f), stone);
                }
            }
            // 강 위: 떠내려가는 등불 + 연잎
            for (int i = 0; i < 34; i++)
            {
                float x = ((float)rnd.NextDouble() - 0.5f) * 29f;
                float z = -9f + (float)rnd.NextDouble() * 135f;
                if (Mathf.Abs(x) < 3.6f)
                {
                    x += x < 0f ? -3.6f : 3.6f;
                }
                if (i % 2 == 0)
                {
                    DecorKit.Box(deco, "FloatBase", new Vector3(x, RiverY + 0.05f, z), new Vector3(0.9f, 0.1f, 0.9f), 0.04f, pole, Quaternion.Euler(0f, (float)rnd.NextDouble() * 90f, 0f), false);
                    DecorKit.Box(deco, "FloatLantern", new Vector3(x, RiverY + 0.5f, z), new Vector3(0.6f, 0.8f, 0.6f), 0.12f, _lantern, Quaternion.Euler(0f, (float)rnd.NextDouble() * 90f, 0f), false);
                }
                else
                {
                    float r = 0.7f + (float)rnd.NextDouble() * 0.6f;
                    SinkKit.Part(deco, "LotusPad", MeshKit.Disc(r, 0.04f, 20, 2), new Vector3(x, RiverY + 0.01f, z), Quaternion.identity, lotus, false);
                    if (i % 4 == 1)
                    {
                        DecorKit.Ball(deco, "LotusFlower", new Vector3(x + 0.2f, RiverY + 0.22f, z), new Vector3(0.5f, 0.36f, 0.5f), lotusFlower);
                    }
                }
            }
            // 강둑: 벚나무, 노점, 떨어진 꽃잎
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 9; i++)
                {
                    float z = -6f + i * 16.5f;
                    DecorKit.Tree(deco, new Vector3(s * (20.5f + (i % 2) * 2.5f), 2.5f, z), 1.25f + (i % 3) * 0.2f, trunk, i % 2 == 0 ? blossom : blossomPale, i * 3 + (s > 0 ? 50 : 0));
                }
                for (int i = 0; i < 5; i++)
                {
                    Stall(deco, new Vector3(s * 28f, 2.5f, 6f + i * 26f), s, i % 2 == 0 ? awningRed : awningBlue, white, pole);
                }
                for (int i = 0; i < 60; i++)
                {
                    Vector3 p = new Vector3(s * (17.5f + (float)rnd.NextDouble() * 9f), 2.52f, -8f + (float)rnd.NextDouble() * 136f);
                    DecorKit.Ball(deco, "Petal", p, new Vector3(0.3f, 0.03f, 0.2f), blossom);
                }
            }
            // 하늘: 달 + 불꽃 세 송이
            DecorKit.Ball(deco, "Moon", new Vector3(-70f, 95f, 195f), Vector3.one * 22f, moon);
            Vector3[] bursts = { new Vector3(48f, 70f, 180f), new Vector3(-18f, 88f, 190f), new Vector3(20f, 58f, 185f) };
            for (int b = 0; b < bursts.Length; b++)
            {
                for (int k = 0; k < 40; k++)
                {
                    Vector3 dir = new Vector3(Mathf.Sin(k * 2.4f) * Mathf.Cos(k * 0.61f), Mathf.Cos(k * 2.4f), Mathf.Sin(k * 2.4f) * Mathf.Sin(k * 0.61f));
                    float d = 9f + (k % 3) * 4f;
                    DecorKit.Ball(deco, "Spark", bursts[b] + dir * d, Vector3.one * (1.5f - (k % 3) * 0.3f), spark[b]);
                }
            }
        }

        /// <summary>도리이 (붉은 문). 바닥 가운데 = floor.</summary>
        private void Torii(Transform parent, Vector3 floor, float width, float height)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                DecorKit.Box(parent, "ToriiPillar", floor + new Vector3(s * width * 0.5f, height * 0.5f, 0f), new Vector3(0.36f, height, 0.36f), 0.14f, _rail, Quaternion.Euler(0f, 0f, -s * 2f));
                DecorKit.Box(parent, "ToriiFoot", floor + new Vector3(s * width * 0.5f, 0.2f, 0f), new Vector3(0.6f, 0.4f, 0.6f), 0.1f, _lanternCap, Quaternion.identity);
            }
            DecorKit.Box(parent, "ToriiTie", floor + Vector3.up * (height * 0.78f), new Vector3(width + 0.8f, 0.26f, 0.26f), 0.1f, _rail, Quaternion.identity);
            DecorKit.Box(parent, "ToriiBeam", floor + Vector3.up * (height + 0.1f), new Vector3(width + 1.8f, 0.36f, 0.44f), 0.12f, _rail, Quaternion.identity);
            DecorKit.Box(parent, "ToriiRoof", floor + Vector3.up * (height + 0.42f), new Vector3(width + 2.4f, 0.22f, 0.6f), 0.08f, _lanternCap, Quaternion.identity);
            DecorKit.PaperLantern(parent, floor + Vector3.up * (height * 0.78f - 0.7f), 0.7f, _lantern, _lanternCap);
        }

        /// <summary>석등 (불 켜진 돌 등).</summary>
        private void StoneLantern(Transform parent, Vector3 floor, Material stone)
        {
            DecorKit.Box(parent, "ToroBase", floor + Vector3.up * 0.12f, new Vector3(0.6f, 0.24f, 0.6f), 0.08f, stone, Quaternion.identity);
            DecorKit.Box(parent, "ToroPost", floor + Vector3.up * 0.6f, new Vector3(0.24f, 0.8f, 0.24f), 0.08f, stone, Quaternion.identity);
            DecorKit.Box(parent, "ToroLight", floor + Vector3.up * 1.2f, new Vector3(0.44f, 0.4f, 0.44f), 0.08f, _lantern, Quaternion.identity, false);
            DecorKit.Cone(parent, "ToroRoof", floor + Vector3.up * 1.4f, 0.5f, 0.36f, stone, true);
        }

        /// <summary>축제 노점: 판매대 + 줄무늬 천막 + 등불 줄. side = 강을 보는 방향의 반대 (+1이면 오른쪽 둑).</summary>
        private void Stall(Transform parent, Vector3 floor, int side, Material awning, Material white, Material wood)
        {
            DecorKit.Box(parent, "StallCounter", floor + Vector3.up * 1.4f, new Vector3(4f, 2.8f, 8f), 0.3f, wood, Quaternion.identity);
            for (int k = 0; k < 4; k++)
            {
                float z = -3.6f + k * 2.4f;
                DecorKit.Box(parent, "StallPost", floor + new Vector3(-side * 2.6f, 3f, z * 1.1f), new Vector3(0.24f, 6f, 0.24f), 0.08f, wood, Quaternion.identity);
            }
            for (int k = 0; k < 8; k++)
            {
                DecorKit.Box(parent, "Awning", floor + new Vector3(-side * 0.6f, 6.4f, -3.94f + k * 1.125f), new Vector3(5.6f, 0.22f, 1.125f), 0.08f, k % 2 == 0 ? awning : white,
                    Quaternion.Euler(0f, 0f, -side * 12f));
            }
            DecorKit.LanternString(parent, floor + new Vector3(-side * 3.2f, 5.6f, -4.4f), floor + new Vector3(-side * 3.2f, 5.6f, 4.4f), 5, 0.5f, 0.7f, _lantern, _lanternCap);
        }

        /// <summary>가만히 있는 다리 (폭 2.4) + 붉은 난간 줄 (장식).</summary>
        private void Bridge(Transform root, string name, float z0, float z1)
        {
            float len = z1 - z0;
            float zc = (z0 + z1) * 0.5f;
            CourseKit.Pad(root, name, new Vector3(0f, 0f, zc), new Vector2(2.4f, len), _plank, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                SinkKit.Part(root, name + "Rail", MeshKit.RoundedBox(new Vector3(0.16f, 0.16f, len), 0.06f), new Vector3(s * 1.28f, -0.1f, zc), Quaternion.identity, _rail, false);
            }
        }

        /// <summary>좌우로 흔들리는 다리 (폭 2.4, ±0.9 m).</summary>
        private void Sway(Transform root, string name, float z0, float z1, float period, float phase)
        {
            float len = z1 - z0;
            Transform t = CourseKit.SwayPad(root, name, new Vector3(0f, 0f, (z0 + z1) * 0.5f), new Vector3(2.4f, 0.5f, len), 0.9f, period, phase, _plank);
            for (int s = -1; s <= 1; s += 2)
            {
                SinkKit.Part(t, "Rail", MeshKit.RoundedBox(new Vector3(0.16f, 0.16f, len), 0.06f), new Vector3(s * 1.28f, 0.15f, 0f), Quaternion.identity, _rail, false);
            }
        }

        private static void Island(Transform root, string name, float zc, Material stone)
        {
            CourseKit.Pad(root, name, new Vector3(0f, 0f, zc), new Vector2(6f, 4f), stone, 1f);
        }

        /// <summary>다리 위를 좌우로 가로지르며 미는 등불.</summary>
        private void Lantern(Transform root, string name, float z, float period, float phase)
        {
            Transform t = CourseKit.RollerSine(root, name, new Vector3(0f, 0.25f, z), 0.7f, 3f, period, phase, _lantern);
            ProtoMaterials.VisualPart(t, "Cap", PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(0.7f, 0.08f, 0.7f), Quaternion.identity, _lanternCap, false);
            ProtoMaterials.VisualPart(t, "Base", PrimitiveType.Cylinder, new Vector3(0f, -0.72f, 0f), new Vector3(0.7f, 0.08f, 0.7f), Quaternion.identity, _lanternCap, false);
            ProtoMaterials.VisualPart(t, "String", PrimitiveType.Cube, new Vector3(0f, 3.8f, 0f), new Vector3(0.05f, 6f, 0.05f), Quaternion.identity, _lanternCap, false);
        }

        private void BuildBotPath()
        {
            BotPath.Clear();
            Way(0f, 6f, 1.5f);
            Way(0f, 13f, 1.0f);
            Way(0f, 20f, 1.4f);
            Way(0f, 27f, 1.0f);
            Way(0f, 34.5f, 1.6f);
            Way(0f, 42f, 1.0f);
            Way(0f, 49f, 1.4f);
            Way(0f, 56f, 1.0f);
            Way(0f, 63.5f, 1.6f);
            Way(0f, 71f, 1.0f);
            Way(0f, 78f, 1.4f);
            Way(0f, 85f, 1.0f);
            Way(0f, 92.5f, 1.6f);
            Way(0f, 97.5f, 1.0f);
            Hop(0f, 99.3f);
            Way(0f, 104.5f, 1.0f);
            Way(0f, FinishZ + 1.5f, 1.5f);
        }
    }
}
