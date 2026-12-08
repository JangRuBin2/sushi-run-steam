// 맵 장식 소품 (판정 없음): 도넛 고리·원뿔·거대 초밥·젓가락·병·깃발 줄·등불 줄·나무·구름·배경 그림.
// 2차 레이스 맵의 디테일용. 모두 콜라이더가 없어서 게임 판정에 영향이 없어요.
using System.Collections.Generic;
using UnityEngine;

namespace SushiRun.Runtime
{
    public static class DecorKit
    {
        public static GameObject Ball(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool shadows = false)
        {
            return ProtoMaterials.VisualPart(parent, name, PrimitiveType.Sphere, pos, size, Quaternion.identity, mat, shadows);
        }

        /// <summary>원기둥 (가운데 = pos, 지름·높이 m).</summary>
        public static GameObject Cyl(Transform parent, string name, Vector3 pos, float diameter, float height, Material mat, Quaternion rot, bool shadows = false)
        {
            return ProtoMaterials.VisualPart(parent, name, PrimitiveType.Cylinder, pos, new Vector3(diameter, height * 0.5f, diameter), rot, mat, shadows);
        }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, float radius, Material mat, Quaternion rot, bool shadows = true)
        {
            float r = Mathf.Min(radius, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.45f);
            return SinkKit.Part(parent, name, MeshKit.RoundedBox(size, r), pos, rot, mat, shadows);
        }

        private static readonly Dictionary<long, Mesh> s_torus = new Dictionary<long, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_torus.Clear();
        }

        /// <summary>도넛 고리 메시 (가운데 반지름 ring, 굵기 반지름 tube). 눕힌 모양 (Y축 둘레).</summary>
        public static Mesh Torus(float ring, float tube)
        {
            long key = ((long)Mathf.RoundToInt(ring * 1000f) << 32) | (uint)Mathf.RoundToInt(tube * 1000f);
            Mesh m;
            if (s_torus.TryGetValue(key, out m) && m != null)
            {
                return m;
            }
            const int n = 12;
            var profile = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * 0.5f - i * Mathf.PI * 2f / n; // 위 → 바깥 → 아래 → 안
                profile[i] = new Vector2(ring + Mathf.Cos(a) * tube, Mathf.Sin(a) * tube);
            }
            m = MeshKit.Lathe(profile, 32);
            s_torus[key] = m;
            return m;
        }

        public static GameObject Ring(Transform parent, string name, Vector3 pos, float ring, float tube, Material mat, Quaternion rot, bool shadows = false)
        {
            return SinkKit.Part(parent, name, Torus(ring, tube), pos, rot, mat, shadows);
        }

        /// <summary>원뿔 (바닥 = pos, 반지름 r, 높이 h).</summary>
        public static GameObject Cone(Transform parent, string name, Vector3 pos, float r, float h, Material mat, bool shadows = false, bool inverted = false)
        {
            Vector2[] p = inverted
                ? new[] { new Vector2(0f, h), new Vector2(r, h), new Vector2(r, h), new Vector2(r * 0.5f, h * 0.5f), new Vector2(0f, 0f) }
                : new[] { new Vector2(0f, h), new Vector2(r * 0.5f, h * 0.5f), new Vector2(r, 0f), new Vector2(r, 0f), new Vector2(0f, 0f) };
            return SinkKit.Part(parent, name, MeshKit.Lathe(p, 24), pos, Quaternion.identity, mat, shadows);
        }

        /// <summary>거대 초밥 (밥 덩어리 + 토핑). 바닥 = pos, size = 길이(m). toppingTex = Resources 경로 ("Characters/salmon").</summary>
        public static Transform Nigiri(Transform parent, string name, Vector3 pos, float yaw, float size, string toppingTex, Color fallback)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Material rice = SinkKit.Mat(new Color(0.97f, 0.96f, 0.92f), 0.35f);
            Material top = SinkKit.TexMat(toppingTex, 1f / size, Color.white, 0.6f);
            if (Resources.Load<Texture2D>(toppingTex) == null)
            {
                top = SinkKit.Mat(fallback, 0.6f);
            }
            Box(go.transform, "Rice", new Vector3(0f, size * 0.2f, 0f), new Vector3(size * 0.5f, size * 0.4f, size), size * 0.17f, rice, Quaternion.identity);
            Box(go.transform, "Topping", new Vector3(0f, size * 0.45f, 0f), new Vector3(size * 0.58f, size * 0.16f, size * 1.15f), size * 0.07f, top, Quaternion.identity);
            return go.transform;
        }

        /// <summary>젓가락 한 쌍 (가운데 = pos, 길이 length).</summary>
        public static void Chopsticks(Transform parent, Vector3 pos, Quaternion rot, float length, float thick, Material mat, Material tipMat)
        {
            var go = new GameObject("Chopsticks");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            for (int s = -1; s <= 1; s += 2)
            {
                Box(go.transform, "Stick", new Vector3(s * thick * 0.9f, 0f, 0f), new Vector3(thick, thick, length), thick * 0.3f, mat, Quaternion.Euler(0f, s * 1.5f, 0f));
                Box(go.transform, "Tip", new Vector3(s * thick * 0.9f, 0f, length * 0.44f), new Vector3(thick * 1.04f, thick * 1.04f, length * 0.12f), thick * 0.3f, tipMat, Quaternion.Euler(0f, s * 1.5f, 0f));
            }
        }

        /// <summary>병 (바닥 = pos, 높이 h, 몸통 반지름 r) + 뚜껑.</summary>
        public static void Bottle(Transform parent, string name, Vector3 pos, float r, float h, Material body, Material cap)
        {
            Vector2[] p =
            {
                new Vector2(0f, h), new Vector2(r * 0.3f, h), new Vector2(r * 0.32f, h * 0.82f), new Vector2(r * 0.9f, h * 0.66f),
                new Vector2(r, h * 0.55f), new Vector2(r, h * 0.05f), new Vector2(r * 0.9f, 0f), new Vector2(0f, 0f),
            };
            SinkKit.Part(parent, name, MeshKit.Lathe(p, 32), pos, Quaternion.identity, body);
            Cyl(parent, name + "Cap", pos + Vector3.up * (h * 1.03f), r * 0.75f, h * 0.1f, cap, Quaternion.identity, true);
        }

        /// <summary>늘어진 줄에 매단 삼각 깃발 (from → to, count개).</summary>
        public static void Bunting(Transform parent, Vector3 from, Vector3 to, int count, float sag, Material[] mats, Material rope)
        {
            Vector3 prev = from;
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 p = Vector3.Lerp(from, to, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);
                Vector3 mid = (prev + p) * 0.5f;
                Vector3 d = p - prev;
                Quaternion q = Quaternion.LookRotation(d.normalized, Vector3.up);
                ProtoMaterials.VisualPart(parent, "Rope", PrimitiveType.Cube, mid, new Vector3(0.05f, 0.05f, d.magnitude), q, rope, false);
                Material m = mats[i % mats.Length];
                // 삼각 깃발 = 얇은 상자를 45도 돌려 아래로
                ProtoMaterials.VisualPart(parent, "Flag", PrimitiveType.Cube, mid + Vector3.down * 0.42f, new Vector3(0.6f, 0.6f, 0.04f),
                    Quaternion.LookRotation(Vector3.Cross(d.normalized, Vector3.up), Vector3.up) * Quaternion.Euler(0f, 0f, 45f), m, false);
                prev = p;
            }
        }

        /// <summary>늘어진 줄에 매단 등불 (from → to, count개).</summary>
        public static void LanternString(Transform parent, Vector3 from, Vector3 to, int count, float sag, float size, Material lantern, Material cap)
        {
            Vector3 prev = from;
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 p = Vector3.Lerp(from, to, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);
                Vector3 mid = (prev + p) * 0.5f;
                Vector3 d = p - prev;
                ProtoMaterials.VisualPart(parent, "Rope", PrimitiveType.Cube, mid, new Vector3(0.04f, 0.04f, d.magnitude), Quaternion.LookRotation(d.normalized, Vector3.up), cap, false);
                if (i < count)
                {
                    PaperLantern(parent, p + Vector3.down * (size * 0.75f), size, lantern, cap);
                }
                prev = p;
            }
        }

        /// <summary>종이 등불 (가운데 = center).</summary>
        public static void PaperLantern(Transform parent, Vector3 center, float size, Material lantern, Material cap)
        {
            Ball(parent, "Lantern", center, new Vector3(size, size * 1.25f, size), lantern);
            Cyl(parent, "LanternTop", center + Vector3.up * (size * 0.6f), size * 0.5f, size * 0.1f, cap, Quaternion.identity);
            Cyl(parent, "LanternBottom", center + Vector3.down * (size * 0.6f), size * 0.5f, size * 0.1f, cap, Quaternion.identity);
        }

        /// <summary>둥근 나무 (바닥 = pos). 벚꽃이면 leaf를 분홍으로.</summary>
        public static void Tree(Transform parent, Vector3 pos, float scale, Material trunk, Material leaf, int seed)
        {
            var rnd = new System.Random(seed);
            Box(parent, "Trunk", pos + Vector3.up * (2.2f * scale), new Vector3(0.7f * scale, 4.4f * scale, 0.7f * scale), 0.3f * scale, trunk, Quaternion.Euler(0f, 0f, ((float)rnd.NextDouble() - 0.5f) * 10f));
            for (int i = 0; i < 6; i++)
            {
                float s = (2.4f + (float)rnd.NextDouble() * 1.6f) * scale;
                Vector3 off = new Vector3(((float)rnd.NextDouble() - 0.5f) * 3.4f, 4.4f + (float)rnd.NextDouble() * 2.2f, ((float)rnd.NextDouble() - 0.5f) * 3.4f) * scale;
                Ball(parent, "Leaves", pos + off, new Vector3(s, s * 0.85f, s), leaf, true);
            }
        }

        public static void Cloud(Transform parent, Vector3 center, float size, Material mat, int seed)
        {
            var rnd = new System.Random(seed);
            for (int i = 0; i < 5; i++)
            {
                float s = size * (0.6f + (float)rnd.NextDouble() * 0.6f);
                Vector3 off = new Vector3((i - 2) * size * 0.55f, ((float)rnd.NextDouble() - 0.5f) * size * 0.3f, ((float)rnd.NextDouble() - 0.5f) * size * 0.4f);
                Ball(parent, "Cloud", center + off, new Vector3(s * 1.3f, s * 0.8f, s), mat);
            }
        }

        /// <summary>배경 그림 3면 (정면 + 양옆). tex = Resources 경로. 없으면 아무것도 안 해요.</summary>
        public static void Backdrop3(Transform parent, string tex, float zFrom, float zTo, float baseY, List<Material> owned)
        {
            Material m = SinkKit.Backdrop(tex, owned);
            if (m == null)
            {
                return;
            }
            float zMid = (zFrom + zTo) * 0.5f;
            const float w = 300f;
            const float h = 169f;
            ProtoMaterials.VisualPart(parent, "Backdrop", PrimitiveType.Quad, new Vector3(0f, baseY + h * 0.5f, zTo + 75f), new Vector3(w, h, 1f), Quaternion.identity, m, false);
            for (int s = -1; s <= 1; s += 2)
            {
                ProtoMaterials.VisualPart(parent, "BackdropSide", PrimitiveType.Quad, new Vector3(s * w * 0.5f, baseY + h * 0.5f, zTo + 75f - w * 0.5f),
                    new Vector3(w, h, 1f), Quaternion.Euler(0f, s * 90f, 0f), m, false);
            }
            ProtoMaterials.VisualPart(parent, "BackdropBack", PrimitiveType.Quad, new Vector3(0f, baseY + h * 0.5f, zTo + 75f - w), new Vector3(w, h, 1f), Quaternion.Euler(0f, 180f, 0f), m, false);
        }
    }
}
