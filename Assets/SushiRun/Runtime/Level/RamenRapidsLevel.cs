// Race 맵 — "라멘 국물 급류" (로블록스판 ramen-rapids를 미터로 옮겨 다시 짠 코스). 커다란 라멘 그릇 속 국물 위를 달려요.
// 출발 → 급류 미끄럼틀(앞으로 실어 나르는 길, 면발 턱 3개, 좌우로 미는 어묵 2개) → 체크포인트 1
// → 토핑 건너기(가라앉는 차슈 3개, 가만히 있는 나루토 2개) → 체크포인트 2 → 젓가락이 도는 원판 2개 → 체크포인트 3
// → 젓가락 하나 → 결승. 약 120 m, +Z 방향. 국물에 빠지면 3초 뒤 마지막 체크포인트에서 부활.
// 텍스처·배경 그림은 Resources/Ramen (Codex), 소품은 DecorKit.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class RamenRapidsLevel : RaceLevelBase
    {
        private const float BrothY = -1.2f;

        public override string Title => "라멘 국물 급류 (Race)";

        public override void Build()
        {
            KillY = -3f;
            BotEdgeJumps = true;
            FinishZ = 117f;
            Transform root = transform;

            CourseKit.Lighting(new Color(1f, 0.92f, 0.80f), 1.3f, new Vector3(52f, -25f, 0f),
                new Color(0.86f, 0.78f, 0.68f), new Color(0.70f, 0.58f, 0.46f), new Color(0.40f, 0.28f, 0.18f),
                new Color(0.96f, 0.86f, 0.72f), 220f, 700f);

            Material bowl = SinkKit.TexMat("Ramen/bowl_ceramic", 0.12f, Color.white, 0.85f);
            Material bowlRim = SinkKit.Mat(new Color(0.78f, 0.20f, 0.14f), 0.8f);
            Material bowlIn = SinkKit.Mat(new Color(0.78f, 0.20f, 0.14f), 0.8f);
            Material broth = SinkKit.TexMat("Ramen/broth_surface", 0.07f, Color.white, 0.95f);
            Material table = SinkKit.TexMat("wood_board", 0.06f, new Color(0.86f, 0.76f, 0.66f), 0.35f);
            CourseKit.Tray(root, -12f, 132f, 15f, -8f, 2.5f, bowl, bowlIn, table, broth, BrothY, bowlRim);
            DecorKit.Backdrop3(root, "Ramen/ramen_backdrop", -12f, 132f, -6f, Owned);

            Material wood = SinkKit.TexMat("wood_board", 0.15f, Color.white, 0.35f);
            Material chute = SinkKit.Mat(new Color(0.94f, 0.80f, 0.52f), 0.6f);
            Material noodle = SinkKit.TexMat("Ramen/noodles", 0.5f, Color.white, 0.45f);
            Material chashu = SinkKit.Mat(new Color(0.70f, 0.42f, 0.32f), 0.4f);
            Material chashuTop = SinkKit.TexMat("Ramen/chashu", 0.28f, Color.white, 0.4f);
            Material naruto = SinkKit.Mat(new Color(0.98f, 0.96f, 0.94f), 0.5f);
            Material pink = SinkKit.Mat(new Color(0.96f, 0.50f, 0.62f), 0.5f);
            Material egg = SinkKit.Mat(new Color(0.99f, 0.97f, 0.90f), 0.6f);
            Material nori = SinkKit.TexMat("Soy/nori_sheet", 0.4f, Color.white, 0.3f);
            Material stick = SinkKit.Mat(GreyboxKit.Chopstick, 0.45f);
            Material pole = SinkKit.Mat(GreyboxKit.WoodDark, 0.4f);

            // 1. 출발대
            CourseKit.Pad(root, "StartPad", new Vector3(0f, 0f, 3f), new Vector2(12f, 10f), wood);

            // 2. 급류 미끄럼틀 — 앞으로 3 m/s 실어 날라요. 면발 턱은 점프, 어묵은 옆에서 밀어요
            GameObject rapids = CourseKit.Pad(root, "Rapids", new Vector3(0f, 0f, 24.25f), new Vector2(7f, 32.5f), chute);
            var flow = rapids.AddComponent<ConveyorSurface>();
            flow.LocalDirection = Vector3.forward;
            flow.Speed = 3f;
            var stripeRoot = new GameObject("RapidsStripes");
            stripeRoot.transform.SetParent(root, false);
            stripeRoot.transform.localPosition = new Vector3(0f, 0.004f, 24.25f);
            var stripes = stripeRoot.AddComponent<ConveyorSurface>();
            stripes.LocalDirection = Vector3.forward;
            stripes.Speed = 3f;
            stripes.StripeSpan = 32f;
            Material stripeMat = SinkKit.Mat(new Color(0.99f, 0.92f, 0.70f), 0.7f);
            for (int i = 0; i < 16; i++)
            {
                GameObject s = ProtoMaterials.VisualPart(stripeRoot.transform, "Stripe", PrimitiveType.Cube,
                    new Vector3(i % 2 == 0 ? -1.6f : 1.6f, 0f, -16f + i * 2f + 1f), new Vector3(2.2f, 0.008f, 0.3f), Quaternion.identity, stripeMat, false);
                stripes.Stripes.Add(s.transform);
            }
            CourseKit.LowBar(root, "Noodle1", new Vector3(0f, 0f, 16f), 7f, noodle);
            CourseKit.LowBar(root, "Noodle2", new Vector3(0f, 0f, 24f), 7f, noodle);
            CourseKit.LowBar(root, "Noodle3", new Vector3(0f, 0f, 32f), 7f, noodle);
            CourseKit.Pusher(root, "Kamaboko1", new Vector3(0f, 0f, 20f), new Vector3(1.8f, 1.3f, 2.2f), 2.4f, 5f, 0f, pink);
            CourseKit.Pusher(root, "Kamaboko2", new Vector3(0f, 0f, 28f), new Vector3(1.8f, 1.3f, 2.2f), 2.4f, 5.5f, 0.5f, pink);

            // 3. 체크포인트 1
            CourseKit.Checkpoint(this, root, 0, new Vector3(0f, 0f, 43f), new Vector2(8f, 5f), egg, pole);

            // 4. 토핑 건너기 — 차슈는 가라앉았다 떠오르고, 나루토는 가만히 있어요
            CourseKit.BobDisc(root, "Chashu1", new Vector3(-1.2f, -0.3f, 49f), 1.8f, 0.7f, 0.5f, 4.2f, 0f, chashu, chashuTop);
            Naruto(root, "Naruto1", new Vector3(1.2f, 0f, 53.5f), naruto, pink);
            CourseKit.BobDisc(root, "Chashu2", new Vector3(-1.2f, -0.3f, 58f), 1.8f, 0.7f, 0.5f, 4.2f, 0.4f, chashu, chashuTop);
            Naruto(root, "Naruto2", new Vector3(1.2f, 0f, 62.5f), naruto, pink);
            CourseKit.BobDisc(root, "Chashu3", new Vector3(0f, -0.3f, 67f), 1.8f, 0.7f, 0.5f, 4.2f, 0.8f, chashu, chashuTop);

            // 5. 체크포인트 2
            CourseKit.Checkpoint(this, root, 1, new Vector3(0f, 0f, 72.5f), new Vector2(8f, 5f), egg, pole);

            // 6. 젓가락이 도는 원판 2개
            CourseKit.SpinDisc(root, "Bowl1", new Vector3(0f, 0f, 81.5f), 4.5f, 0.6f, 20f, naruto, pink);
            CourseKit.Sweeper(root, "Bowl1Chopstick", new Vector3(0f, 0f, 81.5f), 8.4f, 70f, pole, stick);
            CourseKit.SpinDisc(root, "Bowl2", new Vector3(0f, 0f, 92.5f), 4.5f, 0.6f, -24f, naruto, pink);
            CourseKit.Sweeper(root, "Bowl2Chopstick", new Vector3(0f, 0f, 92.5f), 8.4f, -80f, pole, stick);

            // 7. 체크포인트 3 + 김 길 + 젓가락
            CourseKit.Checkpoint(this, root, 2, new Vector3(0f, 0f, 101.5f), new Vector2(8f, 5f), egg, pole);
            CourseKit.Pad(root, "NoriWalk", new Vector3(0f, 0f, 107.5f), new Vector2(7f, 7f), nori, 0.5f);
            CourseKit.Sweeper(root, "LastChopstick", new Vector3(0f, 0f, 107.5f), 6.6f, 90f, pole, stick);

            // 8. 결승
            CourseKit.Finish(this, root, new Vector3(0f, 0f, 116f), FinishZ, egg, bowlIn);

            Decorate(root, noodle, nori, naruto, pink, egg);
            BuildBotPath();
        }

        /// <summary>장식 (판정 없음): 국물 위 파·옥수수·기름방울·반숙 달걀·멘마·김, 그릇에 걸친 젓가락, 김, 양옆 상의 그릇·양념통.</summary>
        private void Decorate(Transform root, Material noodle, Material nori, Material white, Material pink, Material egg)
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);
            var rnd = new System.Random(21);
            Material scallion = SinkKit.Mat(new Color(0.44f, 0.76f, 0.30f), 0.5f);
            Material scallionPale = SinkKit.Mat(new Color(0.80f, 0.92f, 0.62f), 0.5f);
            Material corn = SinkKit.Mat(new Color(1f, 0.84f, 0.22f), 0.6f);
            Material oil = SinkKit.Mat(new Color(0.98f, 0.74f, 0.36f), 0.98f);
            Material yolk = SinkKit.Mat(new Color(1f, 0.62f, 0.12f), 0.8f);
            Material menma = SinkKit.TexMat("Ramen/menma_wood", 0.5f, new Color(0.96f, 0.86f, 0.66f), 0.3f);
            Material stick = SinkKit.Mat(GreyboxKit.Chopstick, 0.45f);
            Material tip = SinkKit.Mat(GreyboxKit.ChopstickTip, 0.5f);
            Material ceramic = SinkKit.TexMat("Ramen/bowl_ceramic", 0.1f, Color.white, 0.85f);
            Material red = SinkKit.Mat(new Color(0.78f, 0.20f, 0.14f), 0.8f);

            // 면발 턱: 한 가닥이 아니라 꼬인 면 다발처럼 (보이기만)
            float[] nz = { 16f, 24f, 32f };
            for (int i = 0; i < nz.Length; i++)
            {
                for (int k = 0; k < 7; k++)
                {
                    float x = -3.1f + k * 1.03f;
                    DecorKit.Ball(deco, "NoodleBump", new Vector3(x, 0.5f, nz[i] + (k % 2 == 0 ? 0.12f : -0.12f)), new Vector3(1.1f, 0.34f, 0.5f), noodle, true);
                }
            }
            // 국물 위에 떠 있는 것들 (코스 바로 아래는 비워요)
            for (int i = 0; i < 90; i++)
            {
                float x = ((float)rnd.NextDouble() - 0.5f) * 27f;
                float z = -9f + (float)rnd.NextDouble() * 138f;
                if (Mathf.Abs(x) < 5.2f)
                {
                    x += x < 0f ? -5.2f : 5.2f;
                }
                int kind = i % 5;
                if (kind < 2)
                {
                    DecorKit.Ring(deco, "Scallion", new Vector3(x, BrothY + 0.06f, z), 0.32f + (float)rnd.NextDouble() * 0.2f, 0.09f, kind == 0 ? scallion : scallionPale, Quaternion.Euler((float)rnd.NextDouble() * 20f, 0f, (float)rnd.NextDouble() * 20f));
                }
                else if (kind == 2)
                {
                    DecorKit.Ball(deco, "Corn", new Vector3(x, BrothY + 0.08f, z), new Vector3(0.4f, 0.3f, 0.34f), corn);
                }
                else
                {
                    float r = 0.4f + (float)rnd.NextDouble() * 1.1f;
                    SinkKit.Part(deco, "Oil", MeshKit.Disc(r, 0.05f, 24, 2), new Vector3(x, BrothY + 0.004f, z), Quaternion.identity, oil, false);
                }
            }
            // 반숙 달걀 (반으로 가른 것) — 큰 것 여섯 개
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = new Vector3(side * (9f + (i % 3) * 1.6f), BrothY, 10f + i * 20f);
                DecorKit.Ball(deco, "EggWhite", p, new Vector3(4.2f, 1.6f, 5.4f), egg, true);
                DecorKit.Ball(deco, "EggYolk", p + Vector3.up * 0.55f, new Vector3(2.3f, 0.7f, 2.6f), yolk);
            }
            // 큰 나루토 두 장, 멘마 묶음, 벽에 기댄 김
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = new Vector3(i % 2 == 0 ? 10.5f : -10.5f, BrothY + 0.3f, 22f + i * 38f);
                Transform n = new GameObject("BigNaruto").transform;
                n.SetParent(deco, false);
                n.localPosition = p;
                Vector2[] np = { new Vector2(0f, 0f), new Vector2(2.6f, 0f), new Vector2(2.8f, -0.1f), new Vector2(2.8f, -0.5f), new Vector2(2.6f, -0.6f), new Vector2(0f, -0.6f) };
                SinkKit.Part(n, "Body", MeshKit.Lathe(np, 48), Vector3.zero, Quaternion.identity, white);
                SinkKit.Ring(n, "Swirl1", 0.6f, 1.0f, 0.004f, pink);
                SinkKit.Ring(n, "Swirl2", 1.6f, 1.95f, 0.004f, pink);
                for (int k = 0; k < 16; k++)
                {
                    float a = k / 16f * Mathf.PI * 2f;
                    DecorKit.Ball(n, "Frill", new Vector3(Mathf.Cos(a) * 2.8f, -0.3f, Mathf.Sin(a) * 2.8f), new Vector3(0.9f, 0.6f, 0.9f), white, true);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                for (int k = 0; k < 4; k++)
                {
                    DecorKit.Box(deco, "Menma", new Vector3(side * (8f + k * 0.9f), BrothY + 0.15f + k * 0.12f, 46f + i * 22f + k * 0.5f), new Vector3(0.9f, 0.3f, 4.6f), 0.1f, menma, Quaternion.Euler(0f, side * (14f + k * 9f), 0f));
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    DecorKit.Box(deco, "NoriSheet", new Vector3(s * 13.6f, 2.2f, 30f + i * 40f + s * 6f), new Vector3(0.12f, 9f, 8f), 0.05f, nori, Quaternion.Euler(0f, 0f, s * 12f));
                }
                // 그릇에 걸친 거대한 젓가락, 상 위 양념통·작은 그릇·렝게
                DecorKit.Chopsticks(deco, new Vector3(s * 30f, 5.2f, 62f), Quaternion.Euler(0f, s * 6f, -s * 7f), 60f, 1.1f, stick, tip);
                Vector2[] bowlP = { new Vector2(0f, 0.8f), new Vector2(4.4f, 1.2f), new Vector2(6.6f, 5.2f), new Vector2(7f, 5.2f), new Vector2(5f, 0.6f), new Vector2(3f, 0f), new Vector2(0f, 0f) };
                Vector3 b = new Vector3(s * 34f, 2.5f, 108f - s * 8f);
                SinkKit.Part(deco, "SideBowl", MeshKit.Lathe(bowlP, 48), b, Quaternion.identity, ceramic);
                DecorKit.Ring(deco, "SideBowlRim", b + Vector3.up * 5.2f, 6.8f, 0.2f, red, Quaternion.identity);
                DecorKit.Bottle(deco, "Shichimi", new Vector3(s * 26f, 2.5f, 18f + s * 6f), 2.2f, 9f, SinkKit.Mat(new Color(0.86f, 0.30f, 0.16f), 0.8f), SinkKit.Mat(new Color(0.16f, 0.14f, 0.14f), 0.6f));
                DecorKit.Bottle(deco, "Vinegar", new Vector3(s * 31f, 2.5f, 12f - s * 4f), 1.9f, 11f, SinkKit.Mat(new Color(0.92f, 0.88f, 0.66f), 0.9f), red);
            }
        }

        /// <summary>나루토(소용돌이 어묵) 발판 — 흰 원판 + 분홍 소용돌이.</summary>
        private static void Naruto(Transform root, string name, Vector3 topCenter, Material white, Material pink)
        {
            Transform t = CourseKit.Disc(root, name, topCenter, 1.5f, 0.6f, white);
            SinkKit.Ring(t, "Swirl1", 0.35f, 0.55f, 0.004f, pink);
            SinkKit.Ring(t, "Swirl2", 0.85f, 1.02f, 0.004f, pink);
        }

        private void BuildBotPath()
        {
            BotPath.Clear();
            Way(0f, 6f, 1.5f);
            Way(-2.2f, 12f, 1.2f);
            Hop(-2.2f, 15f);
            Way(2.4f, 20f, 1.2f);
            Hop(2.2f, 23f);
            Way(-2.4f, 28f, 1.2f);
            Hop(-2.2f, 31f);
            Way(0f, 36f, 1.4f);
            Way(0f, 43f, 1.6f);
            Hop(-0.6f, 44.9f);
            Way(-1.2f, 49f, 1.0f);
            Hop(-0.4f, 50.3f);
            Way(1.2f, 53.5f, 1.0f);
            Hop(0.5f, 54.6f);
            Way(-1.2f, 58f, 1.0f);
            Hop(-0.4f, 59.3f);
            Way(1.2f, 62.5f, 1.0f);
            Hop(0.8f, 63.6f);
            Way(0f, 67f, 1.0f);
            Hop(0f, 68.2f);
            Way(0f, 72.5f, 1.6f);
            Hop(0f, 74.4f);
            Way(1.8f, 81.5f, 1.6f);
            Hop(0f, 85.4f);
            Way(-1.8f, 92.5f, 1.6f);
            Hop(0f, 96.4f);
            Way(0f, 101.5f, 1.6f);
            Way(1.8f, 107.5f, 1.4f);
            Way(0f, FinishZ + 1.5f, 1.5f);
        }
    }
}
