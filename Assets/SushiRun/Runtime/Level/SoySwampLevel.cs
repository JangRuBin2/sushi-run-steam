// Race 맵 — "간장 늪 & 와사비 산" (로블록스판 soy-swamp를 미터로 옮겨 다시 짠 코스). 간장이 담긴 옻칠 쟁반 위를 달려요.
// 출발 → 간장 늪(지그재그 마른 과자 징검다리) → 체크포인트 1 → 와사비 산(계단으로 넘기 / 옆 좁은 길로 돌기, 꼭대기에 젓가락)
// → 체크포인트 2 → 날치알 길(굴러오는 날치알) → 체크포인트 3 → 김 징검다리 → 젓가락 하나 → 결승. 약 120 m, +Z 방향.
// 간장에 빠지면 3초 뒤 마지막 체크포인트에서 부활. 텍스처·배경 그림은 Resources/Soy (Codex), 소품은 DecorKit.
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class SoySwampLevel : RaceLevelBase
    {
        private const float SoyY = -1.2f;

        public override string Title => "간장 늪 & 와사비 산 (Race)";

        public override void Build()
        {
            KillY = -3f;
            BotEdgeJumps = true;
            FinishZ = 117f;
            Transform root = transform;

            CourseKit.Lighting(new Color(1f, 0.93f, 0.82f), 1.3f, new Vector3(50f, -30f, 0f),
                new Color(0.82f, 0.76f, 0.68f), new Color(0.66f, 0.56f, 0.46f), new Color(0.34f, 0.24f, 0.18f),
                new Color(0.93f, 0.85f, 0.74f), 220f, 700f);

            Material lacquer = SinkKit.TexMat("Soy/lacquer_black", 0.2f, new Color(0.75f, 0.72f, 0.72f), 0.85f);
            Material gold = SinkKit.Mat(new Color(0.86f, 0.68f, 0.30f), 0.8f, 0.6f);
            Material lacquerRed = SinkKit.Mat(new Color(0.62f, 0.12f, 0.10f), 0.8f);
            Material soy = SinkKit.Mat(new Color(0.17f, 0.08f, 0.04f), 0.96f);
            Material table = SinkKit.TexMat("wood_board", 0.06f, new Color(0.95f, 0.90f, 0.84f), 0.35f);
            CourseKit.Tray(root, -12f, 132f, 15f, -8f, 2.5f, lacquer, lacquerRed, table, soy, SoyY, gold);
            DecorKit.Backdrop3(root, "Soy/soy_backdrop", -12f, 132f, -6f, Owned);

            Material wood = SinkKit.TexMat("wood_board", 0.15f, Color.white, 0.35f);
            Material cracker = SinkKit.TexMat("Soy/rice_cracker", 0.3f, Color.white, 0.25f);
            Material wasabi = SinkKit.TexMat("Soy/wasabi_paste", 0.25f, Color.white, 0.35f);
            Material wasabiDark = SinkKit.TexMat("Soy/wasabi_paste", 0.25f, new Color(0.82f, 0.88f, 0.78f), 0.35f);
            Material tobiko = SinkKit.TexMat("Soy/tobiko", 3f, Color.white, 0.9f);
            Material nori = SinkKit.TexMat("Soy/nori_sheet", 0.4f, Color.white, 0.3f);
            Material rice = SinkKit.Mat(new Color(0.97f, 0.96f, 0.92f), 0.4f);
            Material stick = SinkKit.Mat(GreyboxKit.Chopstick, 0.45f);
            Material pole = SinkKit.Mat(GreyboxKit.WoodDark, 0.4f);

            // 1. 출발대
            CourseKit.Pad(root, "StartPad", new Vector3(0f, 0f, 3f), new Vector2(12f, 10f), wood);

            // 2. 간장 늪 — 지그재그 마른 과자 징검다리
            float[] sx = { -2.4f, 2.0f, -2.0f, 2.4f, 0f };
            float[] sz = { 10.8f, 14.6f, 18.8f, 22.8f, 27f };
            for (int i = 0; i < sx.Length; i++)
            {
                CourseKit.Pad(root, "Cracker" + i, new Vector3(sx[i], 0f, sz[i]), new Vector2(3.2f, 3.2f), cracker, 0.6f);
            }

            // 3. 체크포인트 1
            CourseKit.Checkpoint(this, root, 0, new Vector3(0f, 0f, 32.5f), new Vector2(8f, 5f), rice, pole);

            // 4. 와사비 산 — 계단으로 넘거나(빠름) 왼쪽 좁은 길로 돌아가요(안전). 꼭대기에 젓가락
            float[] top = { 0.8f, 1.6f, 2.4f, 1.6f, 0.8f };
            float[] z0 = { 35f, 38f, 41f, 46f, 49f };
            float[] z1 = { 38f, 41f, 46f, 49f, 52f };
            for (int i = 0; i < top.Length; i++)
            {
                float len = z1[i] - z0[i];
                CourseKit.Pad(root, "Wasabi" + i, new Vector3(0.8f, top[i], (z0[i] + z1[i]) * 0.5f), new Vector2(6.4f, len), i % 2 == 0 ? wasabi : wasabiDark, top[i] + 6f);
            }
            CourseKit.Sweeper(root, "SummitChopstick", new Vector3(0.8f, 2.4f, 43.5f), 5.4f, 70f, pole, stick);
            CourseKit.Pad(root, "SidePath", new Vector3(-4.6f, 0f, 43.5f), new Vector2(2.2f, 17f), cracker, 0.6f);

            // 5. 체크포인트 2
            CourseKit.Checkpoint(this, root, 1, new Vector3(0f, 0f, 54.5f), new Vector2(8f, 5f), rice, pole);

            // 6. 날치알 길 — 결승 쪽에서 날치알이 굴러와요
            CourseKit.Pad(root, "TobikoLane", new Vector3(0f, 0f, 67f), new Vector2(7f, 20f), wood);
            CourseKit.RollerLoop(root, "TobikoL", new Vector3(-2.3f, 0f, 76f), new Vector3(0f, 0f, -18f), 0.8f, 4.5f, 0f, tobiko);
            CourseKit.RollerLoop(root, "TobikoR", new Vector3(2.3f, 0f, 76f), new Vector3(0f, 0f, -18f), 0.8f, 4.5f, 0.5f, tobiko);
            CourseKit.RollerLoop(root, "TobikoC", new Vector3(0f, 0f, 76f), new Vector3(0f, 0f, -18f), 0.7f, 8f, 0.25f, tobiko);

            // 7. 체크포인트 3
            CourseKit.Checkpoint(this, root, 2, new Vector3(0f, 0f, 79.5f), new Vector2(8f, 5f), rice, pole);

            // 8. 김 징검다리
            float[] nx = { -1.5f, 1.5f, -1.5f, 1.5f };
            float[] nz = { 85.2f, 88.8f, 92.4f, 96f };
            for (int i = 0; i < nx.Length; i++)
            {
                CourseKit.Pad(root, "Nori" + i, new Vector3(nx[i], 0f, nz[i]), new Vector2(2.4f, 2.4f), nori, 0.4f);
            }

            // 9. 마지막 길 + 젓가락
            CourseKit.Pad(root, "LastWalk", new Vector3(0f, 0f, 104.4f), new Vector2(7f, 13.2f), wood);
            CourseKit.Sweeper(root, "LastChopstick", new Vector3(0f, 0f, 104.4f), 7.2f, 85f, pole, stick);

            // 10. 결승
            CourseKit.Finish(this, root, new Vector3(0f, 0f, 116f), FinishZ, rice, lacquerRed);

            Decorate(root, sx, sz, gold, wasabi);
            BuildBotPath();
        }

        /// <summary>장식 (판정 없음): 깨·와사비 덩이·초생강, 간장 위 기름방울, 양옆 상 위의 거대 초밥·젓가락·간장병·찻잔.</summary>
        private void Decorate(Transform root, float[] sx, float[] sz, Material gold, Material wasabi)
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);
            var rnd = new System.Random(7);
            Material sesame = SinkKit.Mat(new Color(0.98f, 0.93f, 0.78f), 0.3f);
            Material sesameDark = SinkKit.Mat(new Color(0.16f, 0.13f, 0.12f), 0.4f);
            Material ginger = SinkKit.Mat(new Color(0.98f, 0.72f, 0.74f), 0.6f);
            Material shiso = SinkKit.Mat(new Color(0.24f, 0.56f, 0.26f), 0.4f);
            Material rice = SinkKit.Mat(new Color(0.97f, 0.96f, 0.92f), 0.35f);
            Material soyGloss = SinkKit.Mat(new Color(0.30f, 0.16f, 0.08f), 0.98f);
            Material stick = SinkKit.Mat(GreyboxKit.Chopstick, 0.45f);
            Material tip = SinkKit.Mat(GreyboxKit.ChopstickTip, 0.5f);
            Material ceramic = SinkKit.Mat(new Color(0.95f, 0.94f, 0.90f), 0.85f);
            Material teaGreen = SinkKit.Mat(new Color(0.36f, 0.56f, 0.42f), 0.8f);
            Material tea = SinkKit.Mat(new Color(0.52f, 0.60f, 0.22f), 0.95f);

            // 과자 위 깨
            for (int i = 0; i < sx.Length; i++)
            {
                for (int k = 0; k < 9; k++)
                {
                    Vector3 p = new Vector3(sx[i] + ((float)rnd.NextDouble() - 0.5f) * 2.6f, 0.02f, sz[i] + ((float)rnd.NextDouble() - 0.5f) * 2.6f);
                    DecorKit.Ball(deco, "Sesame", p, new Vector3(0.16f, 0.07f, 0.10f), k % 3 == 0 ? sesameDark : sesame);
                }
            }
            // 와사비 산 둘레의 와사비 덩이 + 잎
            for (int i = 0; i < 10; i++)
            {
                float z = 35.5f + i * 1.75f;
                float side = i % 2 == 0 ? 4.3f : -2.7f;
                float s = 0.7f + (float)rnd.NextDouble() * 0.6f;
                DecorKit.Ball(deco, "WasabiBlob", new Vector3(side, -0.9f, z), new Vector3(s * 1.3f, s, s * 1.3f), wasabi, true);
            }
            DecorKit.Box(deco, "Shiso", new Vector3(3.2f, 2.42f, 44.8f), new Vector3(1.6f, 0.04f, 1.1f), 0.02f, shiso, Quaternion.Euler(0f, 30f, 0f), false);
            // 초생강 더미 (꼭대기 한쪽 + 체크포인트 옆)
            Ginger(deco, new Vector3(3.0f, 2.4f, 42.2f), ginger, 5);
            Ginger(deco, new Vector3(-3.1f, 0f, 55.6f), ginger, 4);
            Ginger(deco, new Vector3(3.1f, 0f, 31.4f), ginger, 4);
            // 간장 위 기름방울·떠다니는 깨
            for (int i = 0; i < 46; i++)
            {
                float x = ((float)rnd.NextDouble() - 0.5f) * 27f;
                float z = -9f + (float)rnd.NextDouble() * 138f;
                if (Mathf.Abs(x) < 5.5f)
                {
                    x += x < 0f ? -5.5f : 5.5f;
                }
                float r = 0.3f + (float)rnd.NextDouble() * 0.9f;
                SinkKit.Ring(deco, "OilRing", r * 0.86f, r, SoyY + 0.004f, soyGloss);
                deco.GetChild(deco.childCount - 1).localPosition = new Vector3(x, 0f, z);
            }
            // 체크포인트 밥 발판 가장자리 밥알
            float[] cpz = { 32.5f, 54.5f, 79.5f };
            for (int c = 0; c < cpz.Length; c++)
            {
                for (int k = 0; k < 22; k++)
                {
                    float a = k / 22f * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 4.05f, -0.25f + (float)rnd.NextDouble() * 0.2f, cpz[c] + Mathf.Sin(a) * 2.55f);
                    DecorKit.Ball(deco, "RiceGrain", p, new Vector3(0.34f, 0.22f, 0.22f), rice);
                }
            }

            // 양옆 상 위: 거대 초밥 접시, 젓가락, 간장병, 찻잔, 간장 종지
            string[] tex = { "Characters/salmon", "Characters/tuna", "Characters/ebi", "Characters/tamago", "Characters/hamachi", "Characters/mackerel_skin" };
            Color[] fall = { new Color(1f, 0.55f, 0.38f), new Color(0.82f, 0.16f, 0.20f), new Color(1f, 0.70f, 0.56f), new Color(1f, 0.86f, 0.36f), new Color(0.98f, 0.86f, 0.78f), new Color(0.56f, 0.66f, 0.76f) };
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = 4f + i * 21f + (s > 0 ? 9f : 0f);
                    float x = s * (24f + (i % 2) * 5f);
                    Plate(deco, new Vector3(x, 2.5f, z), 6.2f, ceramic, gold);
                    int t0 = (i + (s > 0 ? 3 : 0)) % tex.Length;
                    DecorKit.Nigiri(deco, "Nigiri", new Vector3(x - 1.5f, 2.85f, z), 20f * s, 4.2f, tex[t0], fall[t0]);
                    DecorKit.Nigiri(deco, "Nigiri", new Vector3(x + 1.6f, 2.85f, z + 0.4f), 34f * s, 4.2f, tex[(t0 + 1) % tex.Length], fall[(t0 + 1) % tex.Length]);
                }
                DecorKit.Chopsticks(deco, new Vector3(s * 38f, 3.1f, 46f), Quaternion.Euler(0f, s * 8f, 0f), 46f, 0.9f, stick, tip);
                DecorKit.Box(deco, "ChopstickRest", new Vector3(s * 38f, 2.8f, 28f), new Vector3(5f, 1f, 2f), 0.4f, teaGreen, Quaternion.identity);
                DecorKit.Bottle(deco, "SoyBottle", new Vector3(s * 34f, 2.5f, 96f + s * 10f), 3.4f, 15f, SinkKit.Mat(new Color(0.20f, 0.09f, 0.05f), 0.9f), SinkKit.Mat(new Color(0.80f, 0.14f, 0.10f), 0.6f));
                // 찻잔
                Vector3 cup = new Vector3(s * 44f, 2.5f, 78f - s * 14f);
                Vector2[] cupP = { new Vector2(0f, 6.2f), new Vector2(3.4f, 6.2f), new Vector2(3.8f, 6.6f), new Vector2(4f, 6.4f), new Vector2(3.6f, 0.6f), new Vector2(2.6f, 0f), new Vector2(0f, 0f) };
                SinkKit.Part(deco, "Teacup", MeshKit.Lathe(cupP, 40), cup, Quaternion.identity, teaGreen);
                SinkKit.Part(deco, "Tea", MeshKit.Disc(3.5f), cup + Vector3.up * 6.25f, Quaternion.identity, tea, false);
                // 간장 종지 + 와사비
                Vector3 dish = new Vector3(s * 23f, 2.5f, 118f);
                Plate(deco, dish, 3f, ceramic, gold);
                SinkKit.Part(deco, "DishSoy", MeshKit.Disc(2.3f), dish + Vector3.up * 0.34f, Quaternion.identity, soyGloss, false);
                DecorKit.Ball(deco, "DishWasabi", dish + new Vector3(1.2f, 0.7f, 0.8f), new Vector3(1.3f, 0.9f, 1.3f), wasabi, true);
            }
        }

        /// <summary>얇게 겹친 초생강 (바닥 = pos).</summary>
        private static void Ginger(Transform parent, Vector3 pos, Material mat, int count)
        {
            for (int i = 0; i < count; i++)
            {
                DecorKit.Cyl(parent, "Ginger", pos + new Vector3(i * 0.12f, 0.05f + i * 0.07f, i * 0.09f), 1.3f - i * 0.1f, 0.06f, mat, Quaternion.Euler(6f * i, 25f * i, 4f * i), true);
            }
        }

        /// <summary>둥근 접시 (바닥 = pos, 반지름 r) + 금테.</summary>
        private static void Plate(Transform parent, Vector3 pos, float r, Material ceramic, Material rim)
        {
            Vector2[] p = { new Vector2(0f, 0.3f), new Vector2(r * 0.78f, 0.3f), new Vector2(r * 0.95f, 0.5f), new Vector2(r, 0.48f), new Vector2(r * 0.8f, 0.05f), new Vector2(r * 0.5f, 0f), new Vector2(0f, 0f) };
            SinkKit.Part(parent, "Plate", MeshKit.Lathe(p, 48), pos, Quaternion.identity, ceramic);
            DecorKit.Ring(parent, "PlateRim", pos + Vector3.up * 0.5f, r * 0.97f, 0.05f, rim, Quaternion.identity);
        }

        private void BuildBotPath()
        {
            BotPath.Clear();
            Way(0f, 6f, 1.5f);
            Hop(-1.6f, 7.4f);
            Way(-2.4f, 10.8f, 1.2f);
            Hop(-1.2f, 11.8f);
            Way(2.0f, 14.6f, 1.2f);
            Hop(0.8f, 15.8f);
            Way(-2.0f, 18.8f, 1.2f);
            Hop(-0.8f, 19.9f);
            Way(2.4f, 22.8f, 1.2f);
            Hop(1.6f, 24f);
            Way(0f, 27f, 1.2f);
            Hop(0f, 28f);
            Way(0.8f, 32.5f, 1.6f);
            Hop(0.8f, 34.4f);
            Way(0.8f, 36.5f, 1.2f, 0.8f);
            Hop(0.8f, 37.4f, 0.8f);
            Way(0.8f, 39.5f, 1.2f, 1.6f);
            Hop(0.8f, 40.4f, 1.6f);
            Way(2.6f, 43.5f, 1.3f, 2.4f);
            Way(0.8f, 47.5f, 1.3f, 1.6f);
            Way(0.8f, 50.5f, 1.3f, 0.8f);
            Way(0f, 54.5f, 1.6f);
            Way(1.15f, 62f, 1.2f);
            Way(1.15f, 72f, 1.2f);
            Way(0f, 79.5f, 1.6f);
            Hop(-0.8f, 81.4f);
            Way(-1.5f, 85.2f, 1.0f);
            Hop(-0.6f, 86f);
            Way(1.5f, 88.8f, 1.0f);
            Hop(0.6f, 89.6f);
            Way(-1.5f, 92.4f, 1.0f);
            Hop(-0.6f, 93.2f);
            Way(1.5f, 96f, 1.0f);
            Hop(1.0f, 96.8f);
            Way(1.8f, 104.4f, 1.5f);
            Way(0f, FinishZ + 1.5f, 1.5f);
        }
    }
}
