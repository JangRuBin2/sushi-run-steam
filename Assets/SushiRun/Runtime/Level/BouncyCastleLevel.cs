// Race 맵 — "방방 미로" (로블록스판 bouncy-castle-maze를 미터로 옮겨 다시 짠 코스). 공기 넣은 방방 놀이터 위를 달려요.
// 출발 → 미로(가로 벽 4개의 틈을 찾아 지나가기, 막다른 벽 2개) → 체크포인트 1
// → 튀는 발판으로 높은 단 2개 넘기(첫 단 위에 휘두르는 막대) → 체크포인트 2 → 출렁이는 쿠션 3개 → 체크포인트 3
// → 좌우로 미는 쿠션 2개 → 결승. 약 119 m, +Z 방향. 아래 볼풀로 떨어지면 3초 뒤 마지막 체크포인트에서 부활.
// 텍스처·배경 그림은 Resources/Bouncy (Codex), 소품은 DecorKit.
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
                new Color(0.78f, 0.90f, 1f), 220f, 700f);

            Material red = Vinyl(new Color(0.96f, 0.32f, 0.30f));
            Material yellow = Vinyl(new Color(1f, 0.84f, 0.26f));
            Material blue = Vinyl(new Color(0.30f, 0.60f, 0.96f));
            Material green = Vinyl(new Color(0.42f, 0.82f, 0.46f));
            Material purple = Vinyl(new Color(0.66f, 0.48f, 0.92f));
            Material white = SinkKit.TexMat("Bouncy/vinyl_stars", 0.2f, Color.white, 0.6f);
            Material stripes = SinkKit.TexMat("Bouncy/vinyl_stripes", 0.25f, Color.white, 0.6f);
            Material grass = SinkKit.TexMat("Bouncy/grass_toy", 0.08f, Color.white, 0.2f);
            CourseKit.Tray(root, -12f, 131f, 16f, -6f, 2.5f, blue, white, grass, null, 0f, yellow);
            DecorKit.Backdrop3(root, "Bouncy/bouncy_backdrop", -12f, 131f, -4f, Owned);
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
                CourseKit.Wall(root, "Fence", new Vector3(s * 8.4f, 0f, 23f), new Vector3(0.8f, WallH, 30f), stripes);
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

            Decorate(root, new Material[] { red, yellow, blue, green, purple }, stripes);
            BuildBotPath();
        }

        /// <summary>공기 넣은 비닐 재질 (색을 입힌 흰 비닐 텍스처).</summary>
        private static Material Vinyl(Color color)
        {
            return SinkKit.TexMat("Bouncy/vinyl_white", 0.3f, color, 0.6f);
        }

        /// <summary>장식 (판정 없음): 미로 벽 끝 공 모자, 모서리 탑과 깃발, 깃발 줄, 무지개 문, 풍선, 구름, 잔디 위 천막.</summary>
        private void Decorate(Transform root, Material[] c, Material stripes)
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);
            var rnd = new System.Random(5);
            Material cloud = SinkKit.Mat(new Color(1f, 1f, 1f), 0.3f);
            Material rope = SinkKit.Mat(new Color(0.96f, 0.96f, 0.94f), 0.3f);
            Material pole = SinkKit.Mat(new Color(0.98f, 0.98f, 0.96f), 0.6f);
            Material stripesUv = SinkKit.TexMat("Bouncy/vinyl_stripes", 2f, Color.white, 0.6f); // 원기둥·원뿔은 UV가 0~1이라 반복 수를 따로

            // 미로 벽 끝·모서리의 공 모자
            float[,] caps = { { 3f, 13f }, { -3f, 19f }, { -1f, 25f }, { 4f, 25f }, { 3f, 31f }, { -3f, 22.4f }, { 4f, 28.5f } };
            for (int i = 0; i < caps.GetLength(0); i++)
            {
                DecorKit.Ball(deco, "WallCap", new Vector3(caps[i, 0], WallH + 0.25f, caps[i, 1]), Vector3.one * 1.3f, c[(i + 1) % c.Length], true);
            }
            // 모서리 탑 (미로 네 귀퉁이 + 출발·결승 양옆) + 깃발
            float[,] towers = { { -8.4f, 8.4f }, { 8.4f, 8.4f }, { -8.4f, 37.6f }, { 8.4f, 37.6f }, { -6.6f, -1.6f }, { 6.6f, -1.6f }, { -6.6f, 118.6f }, { 6.6f, 118.6f } };
            for (int i = 0; i < towers.GetLength(0); i++)
            {
                Tower(deco, new Vector3(towers[i, 0], 0f, towers[i, 1]), c[i % c.Length], c[(i + 2) % c.Length], stripesUv, pole);
            }
            // 코스를 가로지르는 깃발 줄 (높은 기둥 사이)
            float[] bz = { 6f, 40.5f, 74.5f, 94.5f, 109f };
            for (int i = 0; i < bz.Length; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    DecorKit.Box(deco, "BuntingPole", new Vector3(s * 11f, 3.5f, bz[i]), new Vector3(0.4f, 12f, 0.4f), 0.15f, pole, Quaternion.identity);
                    DecorKit.Ball(deco, "BuntingPoleCap", new Vector3(s * 11f, 9.7f, bz[i]), Vector3.one * 0.9f, c[(i + (s > 0 ? 1 : 3)) % c.Length]);
                }
                DecorKit.Bunting(deco, new Vector3(-11f, 9.2f, bz[i]), new Vector3(11f, 9.2f, bz[i]), 14, 1.6f, c, rope);
            }
            // 무지개 문 (체크포인트 2 앞)
            for (int band = 0; band < 5; band++)
            {
                float r = 6.2f - band * 0.55f;
                for (int k = 0; k <= 16; k++)
                {
                    float a = k / 16f * Mathf.PI;
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.4f, 71.2f);
                    DecorKit.Ball(deco, "Rainbow", p, new Vector3(1.3f, 1.3f, 1.1f), c[band], band == 0);
                }
            }
            // 풍선 다발 (양옆 잔디와 쟁반 모서리)
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 b = new Vector3(side * (18.5f + (i % 3) * 6f), 2.5f, -4f + i * 9.6f);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 top = b + new Vector3((k - 1) * 0.9f, 6.5f + k * 0.9f + (float)rnd.NextDouble(), (k % 2) * 0.7f);
                    DecorKit.Ball(deco, "Balloon", top, new Vector3(1.7f, 2.1f, 1.7f), c[(i + k) % c.Length], true);
                    Vector3 mid = (b + top) * 0.5f;
                    ProtoMaterials.VisualPart(deco, "BalloonString", PrimitiveType.Cube, mid, new Vector3(0.04f, 0.04f, (top - b).magnitude), Quaternion.LookRotation((top - b).normalized), rope, false);
                }
                DecorKit.Box(deco, "BalloonWeight", b + Vector3.up * 0.3f, new Vector3(0.9f, 0.6f, 0.9f), 0.25f, c[(i + 2) % c.Length], Quaternion.identity);
            }
            // 구름
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                DecorKit.Cloud(deco, new Vector3(side * (30f + (i % 4) * 14f), 26f + (i % 3) * 7f, -10f + i * 22f), 9f + (i % 3) * 3f, cloud, i);
            }
            // 잔디 위 천막 (줄무늬 지붕)
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 t = new Vector3(side * (31f + (i % 3) * 5f), 2.5f, 8f + i * 21f);
                DecorKit.Cyl(deco, "TentBody", t + Vector3.up * 2.5f, 9f, 5f, c[(i + 1) % c.Length], Quaternion.identity, true);
                DecorKit.Cone(deco, "TentRoof", t + Vector3.up * 5f, 5.6f, 5f, stripesUv, true);
                DecorKit.Ball(deco, "TentTop", t + Vector3.up * 10.2f, Vector3.one * 1.1f, c[(i + 3) % c.Length]);
            }
            // 높은 단의 바느질 띠 + 별 (공기 넣은 놀이기구처럼)
            float[] hz = { 53f, 67f };
            float[] hl = { 8f, 6f };
            for (int i = 0; i < hz.Length; i++)
            {
                DecorKit.Box(deco, "Seam", new Vector3(0f, 1.1f, hz[i]), new Vector3(8.12f, 0.22f, hl[i] + 0.12f), 0.1f, c[1], Quaternion.identity, false);
                DecorKit.Box(deco, "Seam", new Vector3(0f, 0.2f, hz[i]), new Vector3(8.12f, 0.22f, hl[i] + 0.12f), 0.1f, c[1], Quaternion.identity, false);
            }
        }

        /// <summary>공기 넣은 탑: 줄무늬 기둥 + 원뿔 지붕 + 깃발.</summary>
        private static void Tower(Transform parent, Vector3 floor, Material body, Material roof, Material stripes, Material pole)
        {
            DecorKit.Cyl(parent, "TowerBody", floor + Vector3.up * 2.2f, 2.2f, 4.4f, stripes, Quaternion.identity, true);
            DecorKit.Ring(parent, "TowerRing", floor + Vector3.up * 4.3f, 1.15f, 0.3f, body, Quaternion.identity);
            DecorKit.Ring(parent, "TowerBase", floor + Vector3.up * 0.3f, 1.15f, 0.3f, body, Quaternion.identity);
            DecorKit.Cone(parent, "TowerRoof", floor + Vector3.up * 4.5f, 1.6f, 2.4f, roof, true);
            DecorKit.Box(parent, "FlagPole", floor + Vector3.up * 7.6f, new Vector3(0.08f, 1.6f, 0.08f), 0.03f, pole, Quaternion.identity, false);
            DecorKit.Box(parent, "Flag", floor + new Vector3(0.4f, 8.1f, 0f), new Vector3(0.8f, 0.5f, 0.05f), 0.02f, body, Quaternion.identity, false);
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
