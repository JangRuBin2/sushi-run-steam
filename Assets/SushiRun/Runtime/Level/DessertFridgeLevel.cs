// Race 맵 — "디저트 냉장고" (로블록스판 dessert-fridge를 미터로 옮겨 다시 짠 코스). 거대한 냉장고 안 디저트 칸을 달려 문으로 탈출해요.
// 출발 → 마카롱 징검다리 5개 → 체크포인트 1 → 케이크 선반(좌우로 미는 케이크 조각 3개) → 체크포인트 2
// → 출렁이는 젤리 4개 → 체크포인트 3 → 체리 길(좌우로 구르는 체리 4개) → 결승(냉장고 문). 약 118 m, +Z 방향.
// 아래로 떨어지면 3초 뒤 마지막 체크포인트에서 부활. 텍스처·배경 그림은 Resources/Dessert (Codex), 소품은 DecorKit.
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
                new Color(0.86f, 0.93f, 0.99f), 220f, 700f);

            Material fridge = SinkKit.TexMat("Dessert/frosted_glass", 0.12f, new Color(0.96f, 0.98f, 1f), 0.8f);
            Material steel = SinkKit.Mat(new Color(0.74f, 0.79f, 0.84f), 0.85f, 0.5f);
            Material shelfFloor = SinkKit.Mat(new Color(0.72f, 0.86f, 0.95f), 0.9f);
            Material outside = SinkKit.TexMat("Dessert/frosted_glass", 0.05f, new Color(0.80f, 0.86f, 0.92f), 0.6f);
            CourseKit.Tray(root, -12f, 130f, 15f, -9f, 2.5f, fridge, shelfFloor, outside, null, 0f, steel);
            DecorKit.Backdrop3(root, "Dessert/fridge_backdrop", -12f, 130f, -6f, Owned);

            Material glass = SinkKit.TexMat("Dessert/frosted_glass", 0.2f, Color.white, 0.9f);
            Material cream = SinkKit.TexMat("Dessert/whipped_cream", 0.4f, Color.white, 0.5f);
            Material sponge = SinkKit.TexMat("Dessert/sponge_cake", 0.5f, Color.white, 0.3f);
            Material berry = SinkKit.Mat(new Color(0.90f, 0.16f, 0.26f), 0.85f);
            Material choco = SinkKit.TexMat("Dessert/chocolate_bar", 0.5f, Color.white, 0.6f);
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
                Material shell = SinkKit.TexMat("Dessert/macaron_shell", 2f, macaron[i], 0.4f);
                Transform t = CourseKit.Disc(root, "Macaron" + i, new Vector3(mx[i], 0f, mz[i]), 1.6f, 1.1f, shell, SinkKit.TexMat("Dessert/macaron_shell", 0.5f, macaron[i], 0.4f));
                // 가운데 크림 층 + 아래위 껍질의 주름 (보이기만)
                DecorKit.Ring(t, "Cream", new Vector3(0f, -0.55f, 0f), 1.5f, 0.2f, cream, Quaternion.identity, true);
                DecorKit.Ring(t, "FootTop", new Vector3(0f, -0.36f, 0f), 1.58f, 0.07f, shell, Quaternion.identity);
                DecorKit.Ring(t, "FootBottom", new Vector3(0f, -0.74f, 0f), 1.58f, 0.07f, shell, Quaternion.identity);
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

            Decorate(root, cream, sponge, berry, choco, steel);
            BuildBotPath();
        }

        /// <summary>장식 (판정 없음): 선반 레일·조명 띠, 젤리 속 과일, 초콜릿 길의 체리 꼭지·가루,
        /// 양옆 선반의 케이크·푸딩·도넛·우유병·아이스크림·딸기·얼음.</summary>
        private void Decorate(Transform root, Material cream, Material sponge, Material berry, Material choco, Material steel)
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);
            var rnd = new System.Random(33);
            Material leaf = SinkKit.Mat(new Color(0.30f, 0.66f, 0.30f), 0.4f);
            Material caramel = SinkKit.Mat(new Color(0.62f, 0.34f, 0.12f), 0.9f);
            Material pudding = SinkKit.Mat(new Color(1f, 0.88f, 0.52f), 0.8f);
            Material pinkIcing = SinkKit.Mat(new Color(0.98f, 0.62f, 0.74f), 0.8f);
            Material dough = SinkKit.Mat(new Color(0.90f, 0.70f, 0.42f), 0.4f);
            Material waffle = SinkKit.Mat(new Color(0.86f, 0.66f, 0.38f), 0.3f);
            Material milk = SinkKit.Mat(new Color(0.98f, 0.98f, 0.96f), 0.9f);
            Material capBlue = SinkKit.Mat(new Color(0.34f, 0.60f, 0.92f), 0.7f);
            Material mint = SinkKit.Mat(new Color(0.62f, 0.90f, 0.78f), 0.6f);
            Material vanilla = SinkKit.Mat(new Color(1f, 0.95f, 0.80f), 0.6f);
            Material light = SinkKit.Glow(SinkKit.Mat(new Color(0.90f, 0.97f, 1f), 0.6f), new Color(0.80f, 0.93f, 1f), 1.5f, Owned);
            Material ice = ProtoMaterials.Transparent(new Color(0.80f, 0.93f, 1f, 0.45f));
            Owned.Add(ice);
            Color[] sprinkle = { new Color(0.98f, 0.42f, 0.52f), new Color(0.98f, 0.84f, 0.30f), new Color(0.46f, 0.80f, 0.94f), new Color(0.62f, 0.86f, 0.50f), Color.white };

            // 냉장고 벽: 선반 레일 + 위쪽 조명 띠
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 3; k++)
                {
                    DecorKit.Box(deco, "ShelfRail", new Vector3(s * 14.9f, -5.5f + k * 3f, 59f), new Vector3(0.3f, 0.3f, 138f), 0.12f, steel, Quaternion.identity, false);
                }
                DecorKit.Box(deco, "LightStrip", new Vector3(s * 15.4f, 3.2f, 59f), new Vector3(0.5f, 0.3f, 136f), 0.12f, light, Quaternion.identity, false);
            }
            // 젤리 속 과일 조각 (젤리와 같이 움직이게 젤리 자식으로)
            for (int i = 0; i < 4; i++)
            {
                Transform jelly = root.Find("Jelly" + i);
                if (jelly == null)
                {
                    continue;
                }
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = new Vector3(((float)rnd.NextDouble() - 0.5f) * 1.8f, 1.02f, ((float)rnd.NextDouble() - 0.5f) * 1.8f);
                    DecorKit.Ball(jelly, "Fruit", p, new Vector3(0.42f, 0.14f, 0.42f), k % 2 == 0 ? berry : vanilla);
                }
                DecorKit.Ball(jelly, "Shine", new Vector3(-0.7f, 1.02f, 0.7f), new Vector3(0.7f, 0.05f, 0.3f), milk);
            }
            // 체리: 꼭지 + 잎 (체리와 같이 움직이게)
            for (int i = 0; i < 4; i++)
            {
                Transform cherry = root.Find("Cherry" + i);
                if (cherry == null)
                {
                    continue;
                }
                DecorKit.Box(cherry, "Stem", new Vector3(0.1f, 1.1f, 0f), new Vector3(0.07f, 0.9f, 0.07f), 0.03f, leaf, Quaternion.Euler(0f, 0f, -12f), false);
                DecorKit.Box(cherry, "Leaf", new Vector3(0.36f, 1.5f, 0f), new Vector3(0.5f, 0.05f, 0.26f), 0.02f, leaf, Quaternion.Euler(0f, 0f, 20f), false);
            }
            // 초콜릿 길 가장자리 알록달록 가루 + 케이크 선반 위 크림 방울
            for (int i = 0; i < 70; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = new Vector3(side * (2.9f + (float)rnd.NextDouble() * 0.5f), 0.03f, 84f + (float)rnd.NextDouble() * 24f);
                DecorKit.Box(deco, "Sprinkle", p, new Vector3(0.09f, 0.09f, 0.34f), 0.04f, SinkKit.Mat(sprinkle[i % sprinkle.Length], 0.6f), Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f), false);
            }
            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = new Vector3(side * 2.2f, 0f, 34.5f + i * 1.8f);
                DecorKit.Ball(deco, "CreamDot", p + Vector3.up * 0.12f, new Vector3(0.5f, 0.3f, 0.5f), cream);
                DecorKit.Ball(deco, "CreamTip", p + Vector3.up * 0.3f, new Vector3(0.24f, 0.26f, 0.24f), cream);
            }

            // 양옆 선반 위 디저트 (크게)
            for (int s = -1; s <= 1; s += 2)
            {
                // 홀케이크
                Vector3 cake = new Vector3(s * 27f, 2.5f, 20f + s * 4f);
                DecorKit.Cyl(deco, "CakeBody", cake + Vector3.up * 3f, 15f, 6f, sponge, Quaternion.identity, true);
                DecorKit.Cyl(deco, "CakeCream", cake + Vector3.up * 6.3f, 15.4f, 0.8f, cream, Quaternion.identity, true);
                DecorKit.Cyl(deco, "CakeMid", cake + Vector3.up * 3f, 15.2f, 0.7f, cream, Quaternion.identity);
                for (int k = 0; k < 10; k++)
                {
                    float a = k / 10f * Mathf.PI * 2f;
                    Vector3 p = cake + new Vector3(Mathf.Cos(a) * 6f, 6.7f, Mathf.Sin(a) * 6f);
                    DecorKit.Ball(deco, "CreamPuff", p, new Vector3(1.6f, 1.2f, 1.6f), cream, true);
                    DecorKit.Ball(deco, "Strawberry", p + Vector3.up * 1.1f, new Vector3(1.1f, 1.4f, 1.1f), berry, true);
                    DecorKit.Ball(deco, "StrawLeaf", p + Vector3.up * 1.8f, new Vector3(0.8f, 0.15f, 0.8f), leaf);
                }
                // 푸딩 세 개
                for (int k = 0; k < 3; k++)
                {
                    Vector3 pd = new Vector3(s * (24f + k * 7f), 2.5f, 48f + k * 3f);
                    Vector2[] pp = { new Vector2(0f, 5f), new Vector2(2.2f, 5f), new Vector2(2.5f, 4.6f), new Vector2(3.6f, 0.4f), new Vector2(3.4f, 0f), new Vector2(0f, 0f) };
                    SinkKit.Part(deco, "Pudding", MeshKit.Lathe(pp, 36), pd, Quaternion.identity, pudding);
                    DecorKit.Cyl(deco, "Caramel", pd + Vector3.up * 5.05f, 4.6f, 0.3f, caramel, Quaternion.identity);
                    DecorKit.Ball(deco, "PuddingCream", pd + Vector3.up * 5.6f, new Vector3(1.6f, 1.1f, 1.6f), cream);
                    DecorKit.Ball(deco, "PuddingCherry", pd + Vector3.up * 6.4f, new Vector3(0.9f, 0.9f, 0.9f), berry);
                }
                // 도넛 탑
                for (int k = 0; k < 4; k++)
                {
                    Vector3 dn = new Vector3(s * 30f + (k % 2) * 0.5f, 3.8f + k * 2.3f, 74f);
                    DecorKit.Ring(deco, "Donut", dn, 3.2f, 1.25f, dough, Quaternion.Euler(k * 3f, 0f, 0f), true);
                    DecorKit.Ring(deco, "DonutIcing", dn + Vector3.up * 0.45f, 3.2f, 1.05f, k % 2 == 0 ? pinkIcing : choco, Quaternion.Euler(k * 3f, 0f, 0f));
                    for (int j = 0; j < 14; j++)
                    {
                        float a = j / 14f * Mathf.PI * 2f + k;
                        DecorKit.Box(deco, "DonutSprinkle", dn + new Vector3(Mathf.Cos(a) * 3.2f, 1.5f, Mathf.Sin(a) * 3.2f), new Vector3(0.16f, 0.16f, 0.6f), 0.07f,
                            SinkKit.Mat(sprinkle[j % sprinkle.Length], 0.6f), Quaternion.Euler(0f, j * 47f, 0f), false);
                    }
                }
                // 우유병 줄
                for (int k = 0; k < 3; k++)
                {
                    DecorKit.Bottle(deco, "Milk", new Vector3(s * (24f + k * 5.5f), 2.5f, 96f + (k % 2) * 3f), 2.3f, 12f, milk, capBlue);
                }
                // 아이스크림 콘 (거꾸로 세운 콘 = 받침 위에 서 있는 모양)
                for (int k = 0; k < 2; k++)
                {
                    Vector3 ic = new Vector3(s * (25f + k * 8f), 2.5f, 118f - k * 5f);
                    DecorKit.Cone(deco, "IceCone", ic, 2.6f, 6f, waffle, true, true);
                    DecorKit.Ball(deco, "Scoop1", ic + Vector3.up * 6.6f, Vector3.one * 4.4f, k == 0 ? mint : pinkIcing, true);
                    DecorKit.Ball(deco, "Scoop2", ic + Vector3.up * 9.4f, Vector3.one * 3.6f, vanilla, true);
                    DecorKit.Ball(deco, "ScoopCherry", ic + Vector3.up * 11.5f, Vector3.one * 1.0f, berry);
                }
                // 얼음 조각 (선반 바닥과 벽 쪽)
                for (int k = 0; k < 9; k++)
                {
                    float sz = 1.6f + (float)rnd.NextDouble() * 1.4f;
                    Vector3 p = new Vector3(s * (9.5f + (float)rnd.NextDouble() * 4f), -8.9f + sz * 0.5f, -6f + k * 15f + (float)rnd.NextDouble() * 5f);
                    DecorKit.Box(deco, "IceCube", p, Vector3.one * sz, 0.3f, ice, Quaternion.Euler(0f, (float)rnd.NextDouble() * 90f, 0f), false);
                }
            }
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
