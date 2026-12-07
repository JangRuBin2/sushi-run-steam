// Race 맵 — "간장 늪 & 와사비 산" (로블록스판 soy-swamp를 미터로 옮겨 다시 짠 코스). 간장이 담긴 옻칠 쟁반 위를 달려요.
// 출발 → 간장 늪(지그재그 마른 과자 징검다리) → 체크포인트 1 → 와사비 산(계단으로 넘기 / 옆 좁은 길로 돌기, 꼭대기에 젓가락)
// → 체크포인트 2 → 날치알 길(굴러오는 날치알) → 체크포인트 3 → 김 징검다리 → 젓가락 하나 → 결승. 약 120 m, +Z 방향.
// 간장에 빠지면 3초 뒤 마지막 체크포인트에서 부활. 1차 아트(색 재질 + 코드 메시), 그림 텍스처는 아직 없어요.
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
                new Color(0.93f, 0.85f, 0.74f), 120f, 380f);

            Material lacquer = SinkKit.Mat(new Color(0.13f, 0.09f, 0.08f), 0.85f);
            Material lacquerRed = SinkKit.Mat(new Color(0.62f, 0.12f, 0.10f), 0.8f);
            Material soy = SinkKit.Mat(new Color(0.17f, 0.08f, 0.04f), 0.96f);
            Material table = SinkKit.TexMat("wood_board", 0.08f, new Color(0.80f, 0.66f, 0.50f), 0.35f);
            CourseKit.Tray(root, -12f, 132f, 15f, -8f, 2.5f, lacquer, lacquerRed, table, soy, SoyY);

            Material wood = SinkKit.TexMat("wood_board", 0.15f, Color.white, 0.35f);
            Material cracker = SinkKit.Mat(new Color(0.90f, 0.76f, 0.50f), 0.25f);
            Material wasabi = SinkKit.Mat(new Color(0.55f, 0.76f, 0.30f), 0.35f);
            Material wasabiDark = SinkKit.Mat(new Color(0.40f, 0.62f, 0.22f), 0.35f);
            Material tobiko = SinkKit.Mat(new Color(1f, 0.48f, 0.12f), 0.9f);
            Material nori = SinkKit.Mat(new Color(0.10f, 0.20f, 0.14f), 0.3f);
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

            BuildBotPath();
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
