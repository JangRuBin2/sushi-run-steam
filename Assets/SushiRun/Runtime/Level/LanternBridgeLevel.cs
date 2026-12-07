// Race 맵 — "등불 다리 건너기" (로블록스판 lantern-bridge를 미터로 옮겨 다시 짠 코스). 해 질 녘 축제, 강 위 좁은 다리 7개를 건너요.
// 다리는 번갈아: 가만히 있는 다리(좌우로 흔들리는 등불이 밀어요) ↔ 좌우로 흔들리는 다리. 사이사이 쉼터 섬·체크포인트 3개.
// 마지막 다리는 가운데 널빤지가 빠져 있어요(점프). 약 117 m, +Z 방향. 강에 빠지면 3초 뒤 마지막 체크포인트에서 부활.
// 1차 아트(색 재질 + 코드 메시), 그림 텍스처는 아직 없어요.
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
                new Color(0.90f, 0.62f, 0.52f), 90f, 320f);

            Material bank = SinkKit.Mat(new Color(0.34f, 0.40f, 0.30f), 0.2f);
            Material bed = SinkKit.Mat(new Color(0.16f, 0.22f, 0.34f), 0.4f);
            Material river = SinkKit.Mat(new Color(0.16f, 0.30f, 0.52f), 0.96f);
            CourseKit.Tray(root, -12f, 129f, 16f, -8f, 2.5f, bank, bed, bank, river, RiverY);

            _plank = SinkKit.TexMat("wood_board", 0.2f, new Color(0.86f, 0.70f, 0.52f), 0.3f);
            _rail = SinkKit.Mat(new Color(0.74f, 0.16f, 0.12f), 0.6f);
            _lantern = SinkKit.Glow(SinkKit.Mat(new Color(1f, 0.62f, 0.30f), 0.5f), new Color(1f, 0.55f, 0.2f), 1.6f, Owned);
            _lanternCap = SinkKit.Mat(new Color(0.14f, 0.10f, 0.10f), 0.5f);
            Material stone = SinkKit.Mat(new Color(0.62f, 0.60f, 0.58f), 0.25f);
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

            // 길 양옆 등불 줄 (장식)
            for (int i = 0; i < 14; i++)
            {
                float z = 2f + i * 9f;
                for (int s = -1; s <= 1; s += 2)
                {
                    SinkKit.Part(root, "LampPost", MeshKit.RoundedBox(new Vector3(0.3f, 9f, 0.3f), 0.12f), new Vector3(s * 9f, 0f, z), Quaternion.identity, pole);
                    HangLantern(root, new Vector3(s * 9f, 4.9f, z), 1.1f);
                }
            }

            BuildBotPath();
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

        private void HangLantern(Transform root, Vector3 center, float size)
        {
            ProtoMaterials.VisualPart(root, "HangLantern", PrimitiveType.Sphere, center, new Vector3(size, size * 1.2f, size), Quaternion.identity, _lantern, false);
            ProtoMaterials.VisualPart(root, "HangCap", PrimitiveType.Cylinder, center + Vector3.up * (size * 0.62f), new Vector3(size * 0.5f, 0.06f, size * 0.5f), Quaternion.identity, _lanternCap, false);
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
