// 맵 광고판 (장식, 판정 없음). 맵마다 다른 모양: 우주선이 끌고 가는 간판·달에 박힌 간판·돛단배 돛·풍선에 매달린 간판 등.
// 그림은 Resources/Ads/ 의 모든 텍스처(2:1)를 이름 순서로 돌려 가며 보여 줘요.
// 지금은 자체 홍보와 가상 브랜드만 넣어요. 돈을 받고 거는 광고는 스팀이 허용하지 않아요 → docs/specs/s2-03-online-match-and-billboards.md
// 보상·클릭·시청 강제·추적 없음. 방장 시계를 써서 같은 방에서는 모두 같은 그림을 봐요.
using System;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class AdBoards : MonoBehaviour
    {
        public const float SecondsPerAd = 15f;
        private const float Width = 7f;
        private const float Height = 3.5f;

        private MeshRenderer[] _faces;
        private Material[] _mats;
        private int _shown = -1;

        /// <summary>맵 종류에 맞는 자리에 광고판을 세워요. 그림이 없으면 아무것도 안 해요.</summary>
        public static void Place(PrototypeLevel level, FeelPrototype.LevelKind kind)
        {
            Texture2D[] ads = Resources.LoadAll<Texture2D>("Ads");
            if (level == null || ads.Length == 0)
            {
                return;
            }
            Array.Sort(ads, (a, b) => string.CompareOrdinal(a.name, b.name));
            var go = new GameObject("AdBoards");
            go.transform.SetParent(level.transform, false);
            var boards = go.AddComponent<AdBoards>();
            boards._mats = new Material[ads.Length];
            for (int i = 0; i < ads.Length; i++)
            {
                boards._mats[i] = ProtoMaterials.UnlitTexture(ads[i], "Ad_" + ads[i].name);
            }
            boards.Build(kind);
            boards.Show();
        }

        private struct Sway
        {
            public Transform T;
            public Vector3 Home;
            public Quaternion Rot;
            public Vector3 Move; // 흔들리는 폭 (m)
            public float Roll; // 기우는 폭 (도)
            public float Period;
        }

        private readonly System.Collections.Generic.List<Sway> _sways = new System.Collections.Generic.List<Sway>();
        private int _made;
        private Mesh _onigiriFace;
        private Mesh _onigiriBody;

        private static readonly Color Wood = new Color(0.36f, 0.20f, 0.13f);
        private static readonly Color PaleWood = new Color(0.86f, 0.74f, 0.52f);
        private static readonly Color Red = new Color(0.85f, 0.18f, 0.14f);
        private static readonly Color Nori = new Color(0.07f, 0.12f, 0.09f);
        private static readonly Color Rice = new Color(0.97f, 0.96f, 0.92f);
        private static readonly Color Bamboo = new Color(0.50f, 0.68f, 0.30f);

        /// <summary>맵 종류별 자리와 모양. 레이스는 코스 양옆 세 곳, 생존·결승은 둘레 세 곳.</summary>
        private void Build(FeelPrototype.LevelKind kind)
        {
            _faces = new MeshRenderer[3];
            bool race = Array.IndexOf(MatchDirector.Races, kind) >= 0;
            float[] z = { 26f, 58f, 92f };
            for (int i = 0; i < 3; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Transform t = new GameObject("AdBoard").transform;
                t.SetParent(transform, false);
                if (race)
                {
                    float x = kind == FeelPrototype.LevelKind.SurfRace ? 14f : 11f;
                    t.localPosition = new Vector3(side * x, 4.5f, z[i]);
                    t.localRotation = Quaternion.LookRotation(new Vector3(side * 0.45f, 0f, 1f)); // 달려오는 쪽을 보게
                }
                else
                {
                    float r = kind == FeelPrototype.LevelKind.ShariFight ? 24f : 17f;
                    float first = kind == FeelPrototype.LevelKind.RiceCooker ? 0f : 30f; // 밥솥은 기대 놓은 주걱에 안 가리게
                    Vector3 dir = Quaternion.Euler(0f, first + i * 120f, 0f) * Vector3.forward;
                    t.localPosition = dir * r + Vector3.up * 5f;
                    t.localRotation = Quaternion.LookRotation(dir); // 가운데를 보게
                }
                Dress(kind, t, i);
            }
        }

        private void Dress(FeelPrototype.LevelKind kind, Transform t, int i)
        {
            switch (kind)
            {
                case FeelPrototype.LevelKind.SpaceRace:
                    if (i == 1)
                    {
                        Moon(t);
                    }
                    else
                    {
                        Spaceship(t, i);
                    }
                    break;
                case FeelPrototype.LevelKind.SurfRace:
                    Sailboat(t);
                    break;
                case FeelPrototype.LevelKind.BouncyCastle:
                    Balloons(t);
                    break;
                case FeelPrototype.LevelKind.SinkRace:
                    RubberDuck(t);
                    break;
                case FeelPrototype.LevelKind.RamenRapids:
                    NoriSheet(t);
                    break;
                case FeelPrototype.LevelKind.DessertFridge:
                    Chocolate(t);
                    break;
                case FeelPrototype.LevelKind.SoySwamp:
                    ChopstickStand(t);
                    break;
                case FeelPrototype.LevelKind.LanternBridge:
                    Torii(t);
                    break;
                case FeelPrototype.LevelKind.RiceCooker:
                    RicePaddle(t);
                    break;
                case FeelPrototype.LevelKind.FishMarket:
                    Crane(t);
                    break;
                case FeelPrototype.LevelKind.ShariFight:
                    Onigiri(t);
                    break;
                case FeelPrototype.LevelKind.SkewerShowdown:
                    Skewer(t);
                    break;
                case FeelPrototype.LevelKind.TeaGarden:
                    BambooStand(t);
                    break;
                case FeelPrototype.LevelKind.Onsen:
                    Noren(t);
                    break;
                default:
                    Screen(t, Wood);
                    Poles(t, Mat(Wood), 0.35f, 12f);
                    break;
            }
        }

        // ───────────── 부품 ─────────────

        private static Material Mat(Color c, float smooth = 0.45f)
        {
            return ProtoMaterials.Opaque(c, smooth);
        }

        /// <summary>틀 + 그림 면 (유니티 Quad는 -Z 쪽에서 보여요).</summary>
        private void Screen(Transform t, Color frame, float smooth = 0.45f)
        {
            DecorKit.Box(t, "Frame", new Vector3(0f, 0f, 0.2f), new Vector3(Width + 0.5f, Height + 0.5f, 0.3f), 0.12f, Mat(frame, smooth), Quaternion.identity);
            GameObject face = ProtoMaterials.VisualPart(t, "Face", PrimitiveType.Quad, Vector3.zero, new Vector3(Width, Height, 1f), Quaternion.identity, _mats[0], false);
            _faces[_made++] = face.GetComponent<MeshRenderer>();
        }

        private static void Poles(Transform t, Material mat, float thick, float length)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                DecorKit.Cyl(t, "Pole", new Vector3(s * Width * 0.3f, -Height * 0.5f - length * 0.5f, 0.25f), thick, length, mat, Quaternion.identity);
            }
        }

        /// <summary>두 점을 잇는 막대 (줄·밧줄).</summary>
        private static void Rod(Transform t, Vector3 a, Vector3 b, float thick, Material mat)
        {
            DecorKit.Cyl(t, "Rod", (a + b) * 0.5f, thick, (b - a).magnitude, mat, Quaternion.FromToRotation(Vector3.up, b - a));
        }

        private void AddSway(Transform t, Vector3 move, float roll, float period)
        {
            _sways.Add(new Sway { T = t, Home = t.localPosition, Rot = t.localRotation, Move = move, Roll = roll, Period = period });
        }

        // ───────────── 맵별 모양 ─────────────

        /// <summary>우주: 접시 모양 우주선이 간판을 매달고 떠 있어요.</summary>
        private void Spaceship(Transform t, int seed)
        {
            Screen(t, new Color(0.62f, 0.66f, 0.80f), 0.8f);
            Material hull = Mat(new Color(0.80f, 0.83f, 0.92f), 0.85f);
            DecorKit.Ball(t, "Hull", new Vector3(0f, 4.3f, 0.2f), new Vector3(7.5f, 1.5f, 7.5f), hull);
            DecorKit.Ball(t, "Dome", new Vector3(0f, 4.9f, 0.2f), new Vector3(3.2f, 2.4f, 3.2f), Mat(new Color(0.45f, 0.90f, 0.95f), 0.95f));
            for (int k = 0; k < 8; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                DecorKit.Ball(t, "Light", new Vector3(0f, 4.15f, 0.2f) + d * 3.4f, Vector3.one * 0.5f, Mat(k % 2 == 0 ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.35f, 0.65f), 0.9f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(t, new Vector3(s * 2.8f, 1.9f, 0.2f), new Vector3(s * 1.9f, 3.9f, 0.2f), 0.1f, hull);
            }
            AddSway(t, new Vector3(0.6f, 0.5f, 0f), 3f, 6f + seed);
        }

        /// <summary>우주: 분화구 있는 달에 간판이 깃발처럼 박혀 있어요.</summary>
        private void Moon(Transform t)
        {
            Screen(t, new Color(0.85f, 0.86f, 0.92f), 0.7f);
            Poles(t, Mat(new Color(0.75f, 0.77f, 0.85f), 0.8f), 0.25f, 3f);
            Material moon = Mat(new Color(0.93f, 0.89f, 0.72f), 0.15f);
            Material crater = Mat(new Color(0.78f, 0.73f, 0.57f), 0.1f);
            var c = new Vector3(0f, -9f, 1.5f);
            const float r = 5.5f;
            DecorKit.Ball(t, "Moon", c, Vector3.one * r * 2f, moon);
            Vector3[] at = { new Vector3(-0.5f, 0.35f, -0.8f), new Vector3(0.45f, 0.1f, -0.9f), new Vector3(0.05f, 0.6f, -0.8f), new Vector3(-0.3f, -0.4f, -0.9f), new Vector3(0.75f, 0.5f, -0.5f) };
            for (int k = 0; k < at.Length; k++)
            {
                Vector3 n = at[k].normalized;
                float d = 1.1f + (k % 3) * 0.5f;
                DecorKit.Cyl(t, "Crater", c + n * (r - 0.02f), d, 0.12f, crater, Quaternion.FromToRotation(Vector3.up, n));
            }
        }

        /// <summary>파도타기: 돛이 간판인 배.</summary>
        private void Sailboat(Transform t)
        {
            Screen(t, Color.white);
            Rod(t, new Vector3(0f, -4.4f, 0.55f), new Vector3(0f, 3.4f, 0.55f), 0.3f, Mat(Wood));
            Rod(t, new Vector3(-3.9f, 1.95f, 0.45f), new Vector3(3.9f, 1.95f, 0.45f), 0.2f, Mat(Wood));
            Rod(t, new Vector3(-3.9f, -1.95f, 0.45f), new Vector3(3.9f, -1.95f, 0.45f), 0.2f, Mat(Wood));
            DecorKit.Box(t, "Flag", new Vector3(0.7f, 3.1f, 0.55f), new Vector3(1.3f, 0.7f, 0.08f), 0.03f, Mat(Red), Quaternion.identity);
            DecorKit.Ball(t, "Hull", new Vector3(0f, -4.2f, 0.5f), new Vector3(9f, 2.6f, 3.4f), Mat(Red, 0.6f));
            DecorKit.Box(t, "Deck", new Vector3(0f, -3.3f, 0.5f), new Vector3(7.6f, 0.35f, 2.7f), 0.15f, Mat(PaleWood), Quaternion.identity);
            AddSway(t, new Vector3(0f, 0.25f, 0f), 4f, 5f);
        }

        /// <summary>방방 미로: 풍선 다발에 매달린 간판.</summary>
        private void Balloons(Transform t)
        {
            t.localPosition += Vector3.up * 1f;
            Screen(t, new Color(1f, 0.82f, 0.2f), 0.75f);
            Color[] colors = { Red, new Color(0.2f, 0.55f, 0.95f), new Color(0.35f, 0.78f, 0.35f), new Color(0.65f, 0.35f, 0.85f), new Color(1f, 0.6f, 0.15f) };
            Material rope = Mat(Color.white);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 5; k++)
                {
                    var p = new Vector3(s * 3f + (k - 2) * 0.75f, 4.2f + (k % 2) * 1.0f, 0.2f + (k % 3 - 1) * 0.7f);
                    DecorKit.Ball(t, "Balloon", p, new Vector3(1.4f, 1.7f, 1.4f), Mat(colors[(k + (s > 0 ? 2 : 0)) % colors.Length], 0.85f));
                    Rod(t, new Vector3(s * 3f, 1.95f, 0.2f), p + Vector3.down * 0.8f, 0.05f, rope);
                }
            }
            AddSway(t, new Vector3(0.4f, 0.6f, 0f), 4f, 5f);
        }

        /// <summary>설거지통: 고무 오리가 간판을 등에 지고 떠 있어요.</summary>
        private void RubberDuck(Transform t)
        {
            Screen(t, new Color(0.35f, 0.65f, 0.95f), 0.7f);
            Material yellow = Mat(new Color(1f, 0.83f, 0.16f), 0.8f);
            Poles(t, Mat(new Color(0.35f, 0.65f, 0.95f), 0.7f), 0.3f, 1.8f);
            DecorKit.Ball(t, "Body", new Vector3(0f, -4.7f, 0.4f), new Vector3(7f, 3.4f, 4.6f), yellow);
            DecorKit.Ball(t, "Tail", new Vector3(3.3f, -3.8f, 0.4f), new Vector3(1.6f, 1.2f, 1.6f), yellow);
            DecorKit.Ball(t, "Head", new Vector3(-3.4f, -2.8f, -0.9f), Vector3.one * 2.5f, yellow);
            DecorKit.Ball(t, "Beak", new Vector3(-3.7f, -3.0f, -2.2f), new Vector3(1.2f, 0.45f, 1.0f), Mat(new Color(1f, 0.45f, 0.1f), 0.7f));
            for (int s = -1; s <= 1; s += 2)
            {
                DecorKit.Ball(t, "Eye", new Vector3(-3.5f + s * 0.5f, -2.45f, -1.98f), Vector3.one * 0.32f, Mat(Color.black, 0.9f));
            }
            AddSway(t, new Vector3(0f, 0.2f, 0f), 3f, 4f);
        }

        /// <summary>라멘: 국물에 꽂힌 김에 붙은 간판, 아래는 어묵.</summary>
        private void NoriSheet(Transform t)
        {
            Screen(t, Nori, 0.2f);
            DecorKit.Box(t, "Nori", new Vector3(0f, -2.2f, 0.45f), new Vector3(Width + 1.4f, Height + 6f, 0.2f), 0.06f, Mat(Nori, 0.2f), Quaternion.Euler(0f, 0f, 2f));
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector3(s * 3.1f, -4.1f, -0.1f);
                Quaternion q = Quaternion.Euler(90f, 0f, 0f);
                DecorKit.Cyl(t, "Naruto", p, 2.6f, 0.5f, Mat(Rice, 0.5f), q);
                DecorKit.Ring(t, "Swirl", p + Vector3.back * 0.25f, 0.75f, 0.09f, Mat(new Color(0.95f, 0.42f, 0.58f), 0.5f), q);
                DecorKit.Ring(t, "Swirl", p + Vector3.back * 0.25f, 0.32f, 0.09f, Mat(new Color(0.95f, 0.42f, 0.58f), 0.5f), q);
            }
        }

        /// <summary>디저트 냉장고: 초콜릿 틀에 크림과 딸기, 막대 과자 기둥.</summary>
        private void Chocolate(Transform t)
        {
            Screen(t, new Color(0.30f, 0.15f, 0.08f), 0.7f);
            Poles(t, Mat(new Color(0.90f, 0.68f, 0.38f), 0.3f), 0.55f, 12f);
            for (int k = 0; k < 8; k++)
            {
                DecorKit.Ball(t, "Cream", new Vector3(-3.5f + k, 2.1f, 0.2f), new Vector3(1.15f, 0.8f, 0.95f), Mat(new Color(1f, 0.97f, 0.93f), 0.6f));
            }
            for (int s = -1; s <= 1; s++)
            {
                DecorKit.Cone(t, "Strawberry", new Vector3(s * 2.6f, 2.35f, 0.2f), 0.5f, 1.1f, Mat(new Color(0.93f, 0.16f, 0.22f), 0.75f));
            }
        }

        /// <summary>간장 늪: 거대 젓가락 두 벌이 집고 있는 간판.</summary>
        private void ChopstickStand(Transform t)
        {
            Screen(t, Red, 0.7f);
            Material stick = Mat(new Color(0.16f, 0.07f, 0.06f), 0.75f);
            Material band = Mat(new Color(0.95f, 0.75f, 0.25f), 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int f = -1; f <= 1; f += 2)
                {
                    var low = new Vector3(s * 3.1f, -8f, 0.2f + f * 0.45f);
                    var high = new Vector3(s * 4.3f, 4.2f, 0.2f + f * 0.45f);
                    Rod(t, low, high, 0.32f, stick);
                    Rod(t, Vector3.Lerp(low, high, 0.90f), Vector3.Lerp(low, high, 0.94f), 0.38f, band);
                }
            }
        }

        /// <summary>등불 다리: 도리이에 걸린 간판 (등불 줄보다 높게).</summary>
        private void Torii(Transform t)
        {
            t.localPosition += Vector3.up * 2.5f;
            Screen(t, new Color(0.13f, 0.08f, 0.08f));
            for (int s = -1; s <= 1; s += 2)
            {
                DecorKit.Cyl(t, "Post", new Vector3(s * 4.3f, -5f, 0.3f), 0.7f, 16f, Mat(Red, 0.55f), Quaternion.identity);
                Rod(t, new Vector3(s * 2.5f, 1.9f, 0.2f), new Vector3(s * 2.5f, 2.8f, 0.2f), 0.12f, Mat(PaleWood));
            }
            DecorKit.Box(t, "Beam", new Vector3(0f, 3.0f, 0.3f), new Vector3(10.4f, 0.6f, 0.7f), 0.1f, Mat(Red, 0.55f), Quaternion.identity);
            DecorKit.Box(t, "Roof", new Vector3(0f, 3.6f, 0.3f), new Vector3(11.6f, 0.5f, 1.1f), 0.15f, Mat(Nori), Quaternion.identity);
        }

        /// <summary>밥솥: 밥에 꽂힌 거대 주걱에 붙은 간판, 가장자리에 밥풀.</summary>
        private void RicePaddle(Transform t)
        {
            Material wood = Mat(PaleWood, 0.35f);
            DecorKit.Ball(t, "Paddle", new Vector3(0f, 0.1f, 0.75f), new Vector3(10.4f, 6.6f, 0.9f), wood);
            DecorKit.Box(t, "Handle", new Vector3(0f, -7f, 0.75f), new Vector3(1.6f, 9f, 0.6f), 0.25f, wood, Quaternion.identity);
            Screen(t, Wood);
            for (int k = 0; k < 14; k++)
            {
                float a = k * 360f / 14f * Mathf.Deg2Rad;
                DecorKit.Ball(t, "Grain", new Vector3(Mathf.Cos(a) * 4.1f, 0.1f + Mathf.Sin(a) * 2.35f, 0.05f), new Vector3(0.75f, 0.42f, 0.42f), Mat(Rice, 0.4f));
            }
        }

        /// <summary>수산시장: 부두 크레인 갈고리에 매달린 간판, 구명 튜브 장식.</summary>
        private void Crane(Transform t)
        {
            var hang = new GameObject("Hang").transform;
            hang.SetParent(t, false);
            Screen(hang, new Color(0.12f, 0.30f, 0.52f), 0.6f);
            Material steel = Mat(new Color(0.96f, 0.68f, 0.12f), 0.6f);
            Material rope = Mat(PaleWood);
            Rod(t, new Vector3(6f, -12f, 1.2f), new Vector3(6f, 5.6f, 1.2f), 0.7f, steel);
            Rod(t, new Vector3(6.4f, 5.4f, 1.2f), new Vector3(-1f, 5.4f, 0.2f), 0.5f, steel);
            Rod(t, new Vector3(6f, 2.4f, 1.2f), new Vector3(3f, 5.4f, 0.75f), 0.3f, steel);
            Rod(t, new Vector3(0f, 5.4f, 0.3f), new Vector3(0f, 3.6f, 0.2f), 0.1f, rope);
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(hang, new Vector3(0f, 3.6f, 0.2f), new Vector3(s * 3f, 1.95f, 0.2f), 0.1f, rope);
                DecorKit.Ring(hang, "Lifebuoy", new Vector3(s * 3.6f, -1.8f, -0.1f), 0.6f, 0.2f, Mat(s > 0 ? Red : Color.white, 0.6f), Quaternion.Euler(90f, 0f, 0f));
            }
            AddSway(hang, new Vector3(0.25f, 0f, 0f), 3f, 4.5f);
        }

        /// <summary>샤리싸움: 거대 주먹밥이 안고 있는 간판.</summary>
        private void Onigiri(Transform t)
        {
            Screen(t, Nori, 0.2f);
            Material rice = Mat(Rice, 0.3f);
            if (_onigiriFace == null)
            {
                ShariFightLevel.OnigiriMeshes(7f, 2.2f, 3f, out _onigiriFace, out _onigiriBody);
            }
            Material snow = SinkKit.TexMat("Shari/rice_snow", 0.3f, Color.white, 0.35f);
            Quaternion stand = Quaternion.LookRotation(Vector3.up, Vector3.back); // 꼭짓점이 위, 넓은 면이 간판 쪽
            var at = new Vector3(0f, -0.6f, 0.6f);
            SinkKit.Part(t, "RiceFace", _onigiriFace, at, stand, snow, false);
            SinkKit.Part(t, "RiceBody", _onigiriBody, at, stand, snow, false);
            for (int s = -1; s <= 1; s += 2)
            {
                DecorKit.Ball(t, "Hand", new Vector3(s * 3.8f, -0.4f, 0f), new Vector3(1.2f, 1.2f, 1.0f), rice);
                DecorKit.Ball(t, "Eye", new Vector3(s * 0.75f, 3.1f, 0.55f), new Vector3(0.45f, 0.55f, 0.3f), Mat(Color.black, 0.9f));
                DecorKit.Ball(t, "Cheek", new Vector3(s * 1.4f, 2.6f, 0.55f), new Vector3(0.6f, 0.35f, 0.2f), Mat(new Color(1f, 0.6f, 0.6f), 0.3f));
            }
        }

        /// <summary>꼬치 쇼다운: 꼬치 두 개에 음식과 함께 꿰인 간판.</summary>
        private void Skewer(Transform t)
        {
            Screen(t, new Color(0.55f, 0.28f, 0.12f), 0.6f);
            Color[] foods = { new Color(1f, 0.52f, 0.32f), new Color(0.40f, 0.70f, 0.32f), new Color(1f, 0.82f, 0.25f) };
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * Width * 0.3f;
                Rod(t, new Vector3(x, -12f, 0.25f), new Vector3(x, 5.4f, 0.25f), 0.2f, Mat(PaleWood));
                for (int k = 0; k < 3; k++)
                {
                    Color c = foods[(k + (s > 0 ? 1 : 0)) % 3];
                    DecorKit.Ball(t, "Food", new Vector3(x, 2.6f + k * 0.95f, 0.25f), new Vector3(1.3f, 0.95f, 1.3f), Mat(c, 0.7f));
                    DecorKit.Ball(t, "Food", new Vector3(x, -2.6f - k * 0.95f, 0.25f), new Vector3(1.3f, 0.95f, 1.3f), Mat(c, 0.7f));
                }
            }
        }

        /// <summary>찻잎 정원: 대나무를 엮은 간판과 찻잎.</summary>
        private void BambooStand(Transform t)
        {
            Screen(t, new Color(0.80f, 0.72f, 0.45f));
            Material bamboo = Mat(Bamboo, 0.55f);
            Material knot = Mat(new Color(0.36f, 0.52f, 0.20f), 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 3.95f;
                Rod(t, new Vector3(x, -12f, 0.2f), new Vector3(x, 4f, 0.2f), 0.5f, bamboo);
                Rod(t, new Vector3(-4.8f, s * 2.05f, 0.2f), new Vector3(4.8f, s * 2.05f, 0.2f), 0.4f, bamboo);
                for (float y = -9f; y <= 3.5f; y += 2.5f)
                {
                    DecorKit.Cyl(t, "Knot", new Vector3(x, y, 0.2f), 0.6f, 0.14f, knot, Quaternion.identity);
                }
                for (int k = 0; k < 3; k++)
                {
                    ProtoMaterials.VisualPart(t, "Leaf", PrimitiveType.Sphere, new Vector3(x + s * (0.5f + k * 0.35f), 3.7f - k * 0.7f, 0.1f), new Vector3(1.7f, 0.5f, 0.12f), Quaternion.Euler(0f, 0f, s * (35f - k * 30f)), knot, false);
                }
            }
        }

        /// <summary>온천탕: 통나무 기둥에 걸린 간판, 아래로 늘어진 노렌 천.</summary>
        private void Noren(Transform t)
        {
            t.localPosition += Vector3.up * 0.8f;
            Screen(t, Wood);
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(t, new Vector3(s * 4.2f, -12f, 0.3f), new Vector3(s * 4.2f, 2.6f, 0.3f), 0.55f, Mat(Wood));
            }
            Rod(t, new Vector3(-5f, 2.2f, 0.3f), new Vector3(5f, 2.2f, 0.3f), 0.4f, Mat(Wood));
            for (int k = 0; k < 4; k++)
            {
                var cloth = new GameObject("Cloth").transform;
                cloth.SetParent(t, false);
                cloth.localPosition = new Vector3(-2.7f + k * 1.8f, -2f, 0.15f);
                DecorKit.Box(cloth, "Noren", new Vector3(0f, -0.75f, 0f), new Vector3(1.7f, 1.5f, 0.08f), 0.03f, Mat(k % 2 == 0 ? new Color(0.16f, 0.24f, 0.52f) : Red, 0.2f), Quaternion.identity);
                AddSway(cloth, Vector3.zero, 5f, 3f + k * 0.3f);
            }
        }

        private void Update()
        {
            Show();
            for (int i = 0; i < _sways.Count; i++)
            {
                Sway w = _sways[i];
                float a = Time.time * Mathf.PI * 2f / w.Period;
                w.T.localPosition = w.Home + new Vector3(w.Move.x * Mathf.Sin(a * 0.5f), w.Move.y * Mathf.Sin(a), w.Move.z * Mathf.Sin(a));
                w.T.localRotation = w.Rot * Quaternion.Euler(0f, 0f, w.Roll * Mathf.Sin(a + 0.8f));
            }
        }

        private void Show()
        {
            int turn = Mathf.Max(0, Mathf.FloorToInt(NetClock.Now / SecondsPerAd));
            if (turn == _shown || _faces == null)
            {
                return;
            }
            _shown = turn;
            for (int i = 0; i < _faces.Length; i++)
            {
                _faces[i].sharedMaterial = _mats[(turn + i) % _mats.Length];
            }
        }

        private void OnDestroy()
        {
            if (_mats == null)
            {
                return;
            }
            foreach (Material m in _mats)
            {
                Kill(m);
            }
            Kill(_onigiriFace);
            Kill(_onigiriBody);
        }

        private static void Kill(UnityEngine.Object o)
        {
            if (o == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Destroy(o);
            }
            else
            {
                DestroyImmediate(o);
            }
        }
    }
}
