// Race 맵 — "디저트 냉장고" (로블록스판 dessert-fridge를 미터로 옮겨 다시 짠 코스). 거대한 냉장고 안 디저트 칸을 달려 문으로 탈출해요.
// 출발 → 마카롱 징검다리 5개 → 체크포인트 1 → 케이크 선반(좌우로 미는 케이크 조각 3개) → 체크포인트 2
// → 출렁이는 젤리 4개 → 체크포인트 3 → 체리 길(좌우로 구르는 체리 4개) → 결승(냉장고 문). 약 118 m, +Z 방향.
// 아래로 떨어지면 3초 뒤 마지막 체크포인트에서 부활. 1차 아트(색 재질 + 코드 메시), 그림 텍스처는 아직 없어요.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class DessertFridgeLevel : RaceLevelBase
    {
        public override string Title => "디저트 냉장고 (Race)";

        public override void Build()
        {
            KillY = -4f;
            BotEdgeJumps = true;
            FinishZ = 114.5f;
            Transform root = transform;

            CourseKit.Lighting(new Color(0.92f, 0.97f, 1f), 1.25f, new Vector3(58f, -20f, 0f),
                new Color(0.82f, 0.90f, 0.98f), new Color(0.70f, 0.78f, 0.88f), new Color(0.46f, 0.54f, 0.64f),
                new Color(0.86f, 0.93f, 0.99f), 110f, 340f);

            Material fridge = SinkKit.Mat(new Color(0.93f, 0.96f, 0.98f), 0.8f);
            Material shelfFloor = SinkKit.Mat(new Color(0.72f, 0.86f, 0.95f), 0.9f);
            Material outside = SinkKit.Mat(new Color(0.88f, 0.92f, 0.96f), 0.6f);
            CourseKit.Tray(root, -12f, 130f, 15f, -9f, 2.5f, fridge, shelfFloor, outside, null, 0f);

            Material glass = SinkKit.Mat(new Color(0.84f, 0.93f, 0.98f), 0.9f);
            Material cream = SinkKit.Mat(new Color(1f, 0.97f, 0.90f), 0.5f);
            Material sponge = SinkKit.Mat(new Color(0.98f, 0.84f, 0.56f), 0.3f);
            Material berry = SinkKit.Mat(new Color(0.90f, 0.16f, 0.26f), 0.85f);
            Material choco = SinkKit.Mat(new Color(0.36f, 0.20f, 0.12f), 0.5f);
            Material pole = SinkKit.Mat(new Color(0.60f, 0.66f, 0.72f), 0.8f, 0.35f);
            Color[] macaron =
            {
                new Color(0.98f, 0.66f, 0.76f), new Color(0.72f, 0.88f, 0.66f), new Color(0.98f, 0.88f, 0.56f),
                new Color(0.76f, 0.70f, 0.94f), new Color(0.62f, 0.86f, 0.90f),
            };

            // 1. 출발대 (유리 선반)
            CourseKit.Pad(root, "StartPad", new Vector3(0f, 0f, 3f), new Vector2(12f, 10f), glass);

            // 2. 마카롱 징검다리
            float[] mx = { -1.5f, 1.5f, -1.5f, 1.5f, 0f };
            float[] mz = { 10.8f, 14.6f, 18.4f, 22.2f, 26f };
            for (int i = 0; i < mx.Length; i++)
            {
                Transform t = CourseKit.Disc(root, "Macaron" + i, new Vector3(mx[i], 0f, mz[i]), 1.6f, 1.1f, SinkKit.Mat(macaron[i], 0.4f));
                SinkKit.Ring(t, "Cream", 1.5f, 1.66f, -0.6f, cream);
            }

            // 3. 체크포인트 1
            CourseKit.Checkpoint(this, root, 0, new Vector3(0f, 0f, 31f), new Vector2(8f, 5f), glass, pole);

            // 4. 케이크 선반 — 케이크 조각이 좌우로 밀어요
            CourseKit.Pad(root, "CakeShelf", new Vector3(0f, 0f, 44.5f), new Vector2(5f, 22f), glass);
            float[] cz = { 38.5f, 44.5f, 50.5f };
            for (int i = 0; i < cz.Length; i++)
            {
                Transform cake = CourseKit.Pusher(root, "Cake" + i, new Vector3(0f, 0f, cz[i]), new Vector3(2f, 1.4f, 2.4f), 3.4f, 6f + i * 0.7f, i * 0.33f, sponge);
                SinkKit.Part(cake, "Icing", MeshKit.RoundedBox(new Vector3(2.06f, 0.3f, 2.46f), 0.12f), new Vector3(0f, 0.6f, 0f), Quaternion.identity, cream, false);
                ProtoMaterials.VisualPart(cake, "Berry", PrimitiveType.Sphere, new Vector3(0f, 0.95f, 0f), Vector3.one * 0.5f, Quaternion.identity, berry, false);
            }

            // 5. 체크포인트 2
            CourseKit.Checkpoint(this, root, 1, new Vector3(0f, 0f, 58f), new Vector2(8f, 5f), glass, pole);

            // 6. 출렁이는 젤리
            float[] jx = { -1.3f, 1.3f, -1.3f, 1.3f };
            float[] jz = { 63.6f, 67.6f, 71.6f, 75.6f };
            Color[] jelly = { new Color(0.98f, 0.42f, 0.46f), new Color(0.98f, 0.78f, 0.30f), new Color(0.52f, 0.84f, 0.50f), new Color(0.50f, 0.70f, 0.96f) };
            for (int i = 0; i < jx.Length; i++)
            {
                CourseKit.BobBox(root, "Jelly" + i, new Vector3(jx[i], 0f, jz[i]), new Vector3(2.6f, 2f, 2.6f), 0.35f, 3f, i * 0.25f, SinkKit.Mat(jelly[i], 0.9f));
            }

            // 7. 체크포인트 3
            CourseKit.Checkpoint(this, root, 2, new Vector3(0f, 0f, 81f), new Vector2(8f, 5f), glass, pole);

            // 8. 체리 길 — 체리가 좌우로 굴러요
            CourseKit.Pad(root, "CherryLane", new Vector3(0f, 0f, 96f), new Vector2(7f, 25f), choco);
            float[] rz = { 88f, 93f, 98f, 103f };
            for (int i = 0; i < rz.Length; i++)
            {
                CourseKit.RollerSine(root, "Cherry" + i, new Vector3(0f, 0f, rz[i]), 0.75f, 2.7f, 3.6f + (i % 2) * 0.6f, i * 0.25f, berry);
            }

            // 9. 결승 — 냉장고 문
            CourseKit.Finish(this, root, new Vector3(0f, 0f, 113.5f), FinishZ, glass, fridge);

            BuildBotPath();
        }

        private void BuildBotPath()
        {
            BotPath.Clear();
            Way(0f, 6f, 1.5f);
            Hop(-1.0f, 7.4f);
            Way(-1.5f, 10.8f, 1.0f);
            Hop(-0.6f, 11.9f);
            Way(1.5f, 14.6f, 1.0f);
            Hop(0.6f, 15.7f);
            Way(-1.5f, 18.4f, 1.0f);
            Hop(-0.6f, 19.5f);
            Way(1.5f, 22.2f, 1.0f);
            Hop(0.9f, 23.4f);
            Way(0f, 26f, 1.0f);
            Hop(0f, 27f);
            Way(0f, 31f, 1.6f);
            Way(0f, 41.5f, 1.3f);
            Way(0f, 47.5f, 1.3f);
            Way(0f, 53.5f, 1.3f);
            Way(0f, 58f, 1.6f);
            Hop(-0.7f, 59.9f);
            Way(-1.3f, 63.6f, 1.0f);
            Hop(-0.5f, 64.5f);
            Way(1.3f, 67.6f, 1.0f);
            Hop(0.5f, 68.5f);
            Way(-1.3f, 71.6f, 1.0f);
            Hop(-0.5f, 72.5f);
            Way(1.3f, 75.6f, 1.0f);
            Hop(0.8f, 76.5f);
            Way(0f, 81f, 1.6f);
            Way(0f, 90.5f, 1.3f);
            Way(0f, 95.5f, 1.3f);
            Way(0f, 100.5f, 1.3f);
            Way(0f, 106f, 1.3f);
            Way(0f, FinishZ + 1.5f, 1.5f);
        }
    }
}
