// Race 맵 — "방방 미로" (로블록스판 bouncy-castle-maze를 미터로 옮겨 다시 짠 코스). 공기 넣은 방방 놀이터 위를 달려요.
// 출발 → 미로(가로 벽 4개의 틈을 찾아 지나가기, 막다른 벽 2개) → 체크포인트 1
// → 튀는 발판으로 높은 단 2개 넘기(첫 단 위에 휘두르는 막대) → 체크포인트 2 → 출렁이는 쿠션 3개 → 체크포인트 3
// → 좌우로 미는 쿠션 2개 → 결승. 약 119 m, +Z 방향. 아래 볼풀로 떨어지면 3초 뒤 마지막 체크포인트에서 부활.
// 1차 아트(색 재질 + 코드 메시), 그림 텍스처는 아직 없어요.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class BouncyCastleLevel : RaceLevelBase
    {
        private const float WallH = 2.4f;

        public override string Title => "방방 미로 (Race)";

        public override void Build()
        {
            KillY = -4f;
            BotEdgeJumps = true;
            FinishZ = 115f;
            Transform root = transform;

            CourseKit.Lighting(new Color(1f, 0.98f, 0.92f), 1.35f, new Vector3(55f, -30f, 0f),
                new Color(0.80f, 0.90f, 1f), new Color(0.78f, 0.80f, 0.86f), new Color(0.52f, 0.50f, 0.56f),
                new Color(0.78f, 0.90f, 1f), 120f, 380f);

            Material red = SinkKit.Mat(new Color(0.96f, 0.32f, 0.30f), 0.6f);
            Material yellow = SinkKit.Mat(new Color(1f, 0.84f, 0.26f), 0.6f);
            Material blue = SinkKit.Mat(new Color(0.30f, 0.60f, 0.96f), 0.6f);
            Material green = SinkKit.Mat(new Color(0.42f, 0.82f, 0.46f), 0.6f);
            Material purple = SinkKit.Mat(new Color(0.66f, 0.48f, 0.92f), 0.6f);
            Material white = SinkKit.Mat(new Color(0.98f, 0.98f, 0.96f), 0.6f);
            Material grass = SinkKit.Mat(new Color(0.56f, 0.80f, 0.46f), 0.2f);
            CourseKit.Tray(root, -12f, 131f, 16f, -6f, 2.5f, blue, white, grass, null, 0f);
            BallPit(root, -5.4f, new Material[] { red, yellow, blue, green, purple });

            // 1. 출발대
            CourseKit.Pad(root, "StartPad", new Vector3(0f, 0f, 3f), new Vector2(12f, 10f), yellow, 1.2f);

            // 2. 미로 — 가로 벽의 틈으로만 지나갈 수 있어요 (벽은 점프로 못 넘는 높이)
            CourseKit.Pad(root, "MazeFloor", new Vector3(0f, 0f, 23f), new Vector2(16f, 30f), white, 1.2f);
            MazeWall(root, "W1", -8f, 3f, 13f, red);
            MazeWall(root, "W2", -3f, 8f, 19f, blue);
            MazeWall(root, "W3a", -8f, -1f, 25f, green);
            MazeWall(root, "W3b", 4f, 8f, 25f, green);
            MazeWall(root, "W4", -8f, 3f, 31f, purple);
            // 막다른 벽 (세로)
            CourseKit.Wall(root, "Stub1", new Vector3(-3f, 0f, 20.9f), new Vector3(0.9f, WallH, 3f), yellow);
            CourseKit.Wall(root, "Stub2", new Vector3(4f, 0f, 27f), new Vector3(0.9f, WallH, 3f), yellow);
            // 바깥 울타리 (옆으로 떨어지지 않게)
            for (int s = -1; s <= 1; s += 2)
            {
                CourseKit.Wall(root, "Fence", new Vector3(s * 8.4f, 0f, 23f), new Vector3(0.8f, WallH, 30f), red);
            }

            // 3. 체크포인트 1
            CourseKit.Checkpoint(this, root, 0, new Vector3(0f, 0f, 40.5f), new Vector2(8f, 5f), yellow, white);

            // 4. 튀는 발판 → 높은 단 → 튀는 발판 → 높은 단
            CourseKit.Bounce(root, "Bounce1", new Vector3(0f, 0f, 46f), new Vector2(4f, 4f), 12f, blue, yellow);
            CourseKit.Pad(root, "High1", new Vector3(0f, 2.2f, 53f), new Vector2(8f, 8f), red, 4f);
            CourseKit.Sweeper(root, "High1Bar", new Vector3(0f, 2.2f, 53f), 6.6f, 75f, white, purple);
            CourseKit.Bounce(root, "Bounce2", new Vector3(0f, 0f, 61f), new Vector2(4f, 4f), 12f, blue, yellow);
            CourseKit.Pad(root, "High2", new Vector3(0f, 2.2f, 67f), new Vector2(8f, 6f), green, 4f);

            // 5. 체크포인트 2
            CourseKit.Checkpoint(this, root, 1, new Vector3(0f, 0f, 74.5f), new Vector2(8f, 5f), yellow, white);

            // 6. 출렁이는 쿠션
            CourseKit.BobBox(root, "Pillow1", new Vector3(-1.5f, 0f, 80.5f), new Vector3(3f, 1.6f, 3f), 0.4f, 2.8f, 0f, purple);
            CourseKit.BobBox(root, "Pillow2", new Vector3(1.5f, 0f, 84.7f), new Vector3(3f, 1.6f, 3f), 0.4f, 2.8f, 0.33f, red);
            CourseKit.BobBox(root, "Pillow3", new Vector3(-1.5f, 0f, 88.9f), new Vector3(3f, 1.6f, 3f), 0.4f, 2.8f, 0.66f, green);

            // 7. 체크포인트 3
            CourseKit.Checkpoint(this, root, 2, new Vector3(0f, 0f, 94.5f), new Vector2(8f, 5f), yellow, white);

            // 8. 좌우로 미는 쿠션
            CourseKit.Pad(root, "LastWalk", new Vector3(0f, 0f, 103f), new Vector2(7f, 12f), white, 1.2f);
            CourseKit.Pusher(root, "Bumper1", new Vector3(0f, 0f, 100.5f), new Vector3(2f, 1.4f, 2.2f), 2.4f, 4.5f, 0f, blue);
            CourseKit.Pusher(root, "Bumper2", new Vector3(0f, 0f, 105.5f), new Vector3(2f, 1.4f, 2.2f), 2.4f, 4f, 0.5f, red);

            // 9. 결승
            CourseKit.Finish(this, root, new Vector3(0f, 0f, 114f), FinishZ, yellow, red);

            BuildBotPath();
        }

        /// <summary>미로 가로 벽 (x0 → x1, z 위치).</summary>
        private static void MazeWall(Transform root, string name, float x0, float x1, float z, Material mat)
        {
            CourseKit.Wall(root, name, new Vector3((x0 + x1) * 0.5f, 0f, z), new Vector3(x1 - x0, WallH, 0.9f), mat);
        }

        /// <summary>아래 볼풀 (장식).</summary>
        private static void BallPit(Transform root, float y, Material[] mats)
        {
            var pit = new GameObject("BallPit").transform;
            pit.SetParent(root, false);
            var rnd = new System.Random(11);
            for (int i = 0; i < 260; i++)
            {
                float x = -14f + (float)rnd.NextDouble() * 28f;
                float z = -10f + (float)rnd.NextDouble() * 139f;
                float s = 1.2f + (float)rnd.NextDouble() * 0.8f;
                ProtoMaterials.VisualPart(pit, "Ball", PrimitiveType.Sphere, new Vector3(x, y + (float)rnd.NextDouble() * 0.5f, z), Vector3.one * s, Quaternion.identity, mats[i % mats.Length], false);
            }
        }

        private void BuildBotPath()
        {
            BotPath.Clear();
            Way(0f, 6f, 1.5f);
            Way(5.5f, 10.5f, 1.2f);
            Way(5.5f, 15.5f, 1.2f);
            Way(-5.5f, 16.5f, 1.2f);
            Way(-5.5f, 23.5f, 1.0f);
            Way(1.5f, 23.5f, 1.0f);
            Way(1.5f, 29.5f, 1.0f);
            Way(5.8f, 29.5f, 1.0f);
            Way(5.8f, 33.5f, 1.2f);
            Way(0f, 36.5f, 1.4f);
            Way(0f, 40.5f, 1.6f);
            Hop(0f, 42.4f);
            Way(0f, 46f, 1.2f);
            Way(1.8f, 53f, 1.6f, 2.2f);
            Way(0f, 57.5f, 1.2f, 2.2f);
            Way(0f, 61f, 1.2f);
            Way(0f, 67f, 1.5f, 2.2f);
            Way(0f, 74.5f, 1.6f);
            Hop(-0.8f, 76.4f);
            Way(-1.5f, 80.5f, 1.0f);
            Hop(-0.6f, 81.6f);
            Way(1.5f, 84.7f, 1.0f);
            Hop(0.6f, 85.8f);
            Way(-1.5f, 88.9f, 1.0f);
            Hop(-0.8f, 90f);
            Way(0f, 94.5f, 1.6f);
            Way(0f, 103f, 1.4f);
            Way(0f, FinishZ + 1.5f, 1.5f);
        }
    }
}
