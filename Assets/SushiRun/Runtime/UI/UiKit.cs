// OnGUI 공용 스타일 — 콘셉트 시트(docs/reference/concept-draw-ui.png)의 UI 언어:
//   흰 둥근 패널 + 남색 글씨, 노란 알약 버튼(아래 턱), 게임 위 표시는 짙은 남색 둥근 카드.
// 글꼴은 Pretendard (OFL, Resources/Fonts). 둥근 그림은 코드로 만들어요 (9-slice).
using UnityEngine;

namespace SushiRun.Runtime
{
    public static class UiKit
    {
        // ── 색 ──
        public static readonly Color Ink = Hex(0x22304F);
        public static readonly Color InkSoft = Hex(0x5D6A86);
        public static readonly Color PanelBg = Hex(0xFCFBF8);
        public static readonly Color RowBg = Hex(0xEDF1F8);
        public static readonly Color Yellow = Hex(0xFFC928);
        public static readonly Color Orange = Hex(0xD9680D);
        public static readonly Color HudBg = new Color(0.09f, 0.12f, 0.22f, 0.90f);
        public static readonly Color Cream = Hex(0xFFFAEE);
        private static readonly Color CtaInk = Hex(0x5B300C);
        private static readonly Color Shadow = Hex(0x1C2540);

        // <color> 태그 색. 리니어 색 공간에서 IMGUI가 글씨 색을 한 번 더 어둡게 바꿔서 미리 밝혀 둔 값이에요 (주석이 눈에 보이는 색)
        public const string TagOrange = "#EEAB40"; // #D9680D
        public const string TagGood = "#5AC594"; // #1A8F4C
        public const string TagWarn = "#EB846D"; // #D43B27
        public const string TagSoft = "#B5BED1"; // #7684A2
        public const string HudYellow = "#FFEA93"; // #FFD24A
        public const string HudGood = "#C4F6C4"; // #8CEB8C
        public const string HudSoft = "#C8D1E3"; // #93A2C4
        public const string HudWarn = "#FFDBD1"; // #FFB4A3

        // ── 스타일: 흰 패널 안 ──
        public static GUIStyle Panel;
        public static GUIStyle Row;
        public static GUIStyle Title;
        public static GUIStyle Section;
        public static GUIStyle Body;
        public static GUIStyle Sub;
        public static GUIStyle RowLabel; // 줄(Row) 왼쪽 이름, 버튼 높이에 맞춰 가운데
        public static GUIStyle Key;
        public static GUIStyle Center;
        public static GUIStyle Button;
        public static GUIStyle Primary;
        public static GUIStyle BigButton;
        public static GUIStyle BigPrimary;
        public static GUIStyle Arrow;
        public static GUIStyle Toggle;
        public static GUIStyle Field;
        public static GUIStyle Slider;
        public static GUIStyle Thumb;
        public static GUIStyle MapCard;
        public static GUIStyle MapCardOn;

        // ── 스타일: 게임 장면 위 ──
        public static GUIStyle Card;
        public static GUIStyle HudTitle;
        public static GUIStyle HudBody;
        public static GUIStyle HudSub;
        public static GUIStyle HudButton;
        public static GUIStyle Pill;
        public static GUIStyle Big;
        public static GUIStyle Outline; // ShadowLabel용 가운데 흰 글씨

        private static bool s_ready;
        private static Font s_text;
        private static Font s_heavy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_ready = false;
        }

        /// <summary>OnGUI 안에서 처음 그리기 전에 불러요 (GUI.skin은 OnGUI 안에서만 써요).</summary>
        public static void Ensure()
        {
            if (s_ready && Panel != null && Panel.normal.background != null)
            {
                return;
            }
            s_ready = true;
            s_text = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
            s_heavy = Resources.Load<Font>("Fonts/Pretendard-ExtraBold");

            Panel = Box(28, PanelBg, new RectOffset(28, 28, 24, 22), 16);
            Row = Box(14, RowBg, new RectOffset(16, 12, 7, 7), 0);
            Row.margin = new RectOffset(0, 8, 3, 3);
            Card = Box(18, HudBg, new RectOffset(18, 18, 12, 12), 0);

            Title = Label(s_heavy, 30, Ink);
            Section = Label(s_heavy, 19, Ink);
            Section.margin = new RectOffset(2, 0, 16, 5);
            Body = Label(s_text, 17, Ink);
            Sub = Label(s_text, 15, InkSoft);
            RowLabel = new GUIStyle(Body) { fixedHeight = 42f, alignment = TextAnchor.MiddleLeft };
            Key = Label(s_heavy, 16, Orange);
            Center = Label(s_heavy, 17, Ink);
            Center.alignment = TextAnchor.MiddleCenter;

            HudTitle = Label(s_heavy, 18, Color.white);
            HudBody = Label(s_text, 16, Color.white);
            HudSub = Label(s_text, 15, Hex(0xC9D3EA));
            Outline = Label(s_heavy, 18, Color.white);
            Outline.alignment = TextAnchor.MiddleCenter;
            Big = Label(s_heavy, 50, Cream);
            Big.alignment = TextAnchor.MiddleCenter;

            Button = Pressable(42, 16, Hex(0xE4EAF5), Hex(0xD6DFEF), Hex(0xB9C5DC), Ink);
            Primary = Pressable(42, 16, Hex(0xFFDD55), Hex(0xFFC21F), Hex(0xDE930D), CtaInk);
            BigButton = Pressable(54, 20, Color.white, Hex(0xEFF3FA), Hex(0xB9C5DC), Ink);
            BigPrimary = Pressable(66, 26, Hex(0xFFE05C), Hex(0xFFBE17), Hex(0xDE8A0A), CtaInk);
            HudButton = Pressable(40, 15, new Color(0.15f, 0.20f, 0.34f, 0.95f), new Color(0.11f, 0.15f, 0.27f, 0.95f), new Color(0.05f, 0.07f, 0.14f, 0.95f), Color.white);
            Arrow = new GUIStyle(Button) { fontSize = 22, fixedWidth = 46f, padding = new RectOffset(0, 0, 0, 6) };

            Toggle = new GUIStyle(Button) { fixedWidth = 104f };
            GUIStyle on = Pressable(42, 16, Hex(0x5CD08A), Hex(0x35B368), Hex(0x1F8549), Color.white);
            Toggle.onNormal = on.normal;
            Toggle.onHover = on.hover;
            Toggle.onActive = on.active;
            Toggle.onFocused = on.normal;

            Pill = Label(s_heavy, 17, Color.white);
            Pill.alignment = TextAnchor.MiddleCenter;
            Pill.wordWrap = false;
            Pill.padding = new RectOffset(18, 18, 4, 5);
            SetBox(Pill, 20, HudBg, 0);

            Field = new GUIStyle(Body) { fixedHeight = 40f, padding = new RectOffset(14, 14, 9, 9), alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
            SetBox(Field, 14, RowBg, 0);
            Field.focused.background = Rounded(14, 40, Color.white, Color.white, Yellow, 0, 3, 0);
            Field.focused.textColor = Ink.gamma;

            Slider = new GUIStyle { fixedHeight = 10f, margin = new RectOffset(6, 10, 23, 10), border = new RectOffset(5, 5, 4, 4) };
            Slider.normal.background = Rounded(5, 10, Hex(0xC9D3E6), Hex(0xC9D3E6), Color.clear, 0, 0, 0);
            Thumb = new GUIStyle { fixedWidth = 26f, fixedHeight = 26f, margin = new RectOffset(0, 0, 0, 0), overflow = new RectOffset(0, 0, 0, 0), contentOffset = Vector2.zero };
            Thumb.normal.background = Rounded(13, 26, Hex(0xFFDD55), Hex(0xFFC21F), Hex(0xDE930D), 0, 3, 0);
            Thumb.hover.background = Rounded(13, 26, Hex(0xFFE98A), Hex(0xFFD24A), Hex(0xDE930D), 0, 3, 0);
            Thumb.active.background = Thumb.hover.background;
            Slider.padding = new RectOffset(0, 0, -8, -8); // 손잡이가 막대보다 커서 위아래로 넘쳐요

            MapCard = Box(18, RowBg, new RectOffset(0, 0, 0, 0), 0);
            MapCard.hover.background = Rounded(18, 0, Hex(0xFFF0BF), Hex(0xFFF0BF), Yellow, 0, 3, 0);
            MapCard.active.background = Rounded(18, 0, Hex(0xFFE08A), Hex(0xFFE08A), Yellow, 0, 3, 0);
            MapCardOn = new GUIStyle(MapCard);
            MapCardOn.normal.background = MapCard.hover.background;

            // 스크롤 막대: 화살표 없는 얇은 알약
            GUISkin skin = GUI.skin;
            skin.verticalScrollbar = new GUIStyle { fixedWidth = 10f, margin = new RectOffset(4, 0, 2, 2), border = new RectOffset(4, 4, 5, 5) };
            skin.verticalScrollbar.normal.background = Rounded(5, 0, RowBg, RowBg, Color.clear, 0, 0, 0);
            skin.verticalScrollbarThumb = new GUIStyle { fixedWidth = 10f, border = new RectOffset(4, 4, 5, 5) };
            skin.verticalScrollbarThumb.normal.background = Rounded(5, 0, Hex(0xA9B6D0), Hex(0xA9B6D0), Color.clear, 0, 0, 0);
            skin.verticalScrollbarUpButton = GUIStyle.none;
            skin.verticalScrollbarDownButton = GUIStyle.none;
            skin.horizontalScrollbar = GUIStyle.none;
            skin.settings.cursorColor = Ink;
            skin.settings.selectionColor = new Color(1f, 0.79f, 0.16f, 0.5f);
        }

        /// <summary>진한 외곽선 글씨 (패널 없이 밝은 장면 위에 바로 쓸 때 — 큰 안내 글씨·이름표).</summary>
        public static void ShadowLabel(Rect r, string text, GUIStyle style)
        {
            Color c = style.normal.textColor;
            Color hover = style.hover.textColor;
            style.normal.textColor = Shadow;
            style.hover.textColor = Shadow;
            float o = style.fontSize >= 30 ? 3f : 1.5f;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx != 0 || dy != 0)
                    {
                        GUI.Label(new Rect(r.x + dx * o, r.y + dy * o, r.width, r.height), text, style);
                    }
                }
            }
            if (style.fontSize >= 30)
            {
                GUI.Label(new Rect(r.x, r.y + 6f, r.width, r.height), text, style); // 큰 글씨는 아래로 한 겹 더 (도톰하게)
            }
            style.normal.textColor = c;
            style.hover.textColor = hover;
            GUI.Label(r, text, style);
        }

        /// <summary>장면 위 짧은 알림 (어두운 알약 모양).</summary>
        public static void PillLabel(Rect r, string text)
        {
            GUI.Label(r, text, Pill);
        }

        /// <summary>단축키 + 설명 한 줄, 어두운 카드 위 ("[F] 공격").</summary>
        public static string KeyText(string key, string what)
        {
            return "<color=" + HudYellow + ">" + key + "</color> " + what;
        }

        /// <summary>둥근 모서리 그림 (맵 사진).</summary>
        public static void RoundImage(Rect r, Texture tex, float radius)
        {
            GUI.DrawTexture(r, tex, ScaleMode.ScaleAndCrop, true, 0f, Color.white, Vector4.zero, Vector4.one * radius);
        }

        /// <summary>둥근 색 칸 (꼬리표).</summary>
        public static void RoundFill(Rect r, Color color, float radius)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero, Vector4.one * radius);
        }

        /// <summary>스케일된 OnGUI 좌표계를 맞추고 (논리 폭, 높이)를 돌려줘요.</summary>
        public static Vector2 BeginScaled()
        {
            float scale = GameSettings.GuiScale();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            return new Vector2(Screen.width / scale, Screen.height / scale);
        }

        // ───────────── 스타일 만들기 ─────────────

        private static Color Hex(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        private static GUIStyle Label(Font font, int size, Color color)
        {
            var s = new GUIStyle { font = font, fontSize = size, richText = true, wordWrap = true, margin = new RectOffset(0, 0, 2, 2) };
            s.normal.textColor = color.gamma; // 리니어 색 공간 보정
            s.hover.textColor = color.gamma;
            return s;
        }

        private static GUIStyle Box(int radius, Color bg, RectOffset padding, int shadow)
        {
            var s = new GUIStyle { padding = padding };
            SetBox(s, radius, bg, shadow);
            return s;
        }

        private static void SetBox(GUIStyle s, int radius, Color bg, int shadow)
        {
            Texture2D t = Rounded(radius, 0, bg, bg, Color.clear, 0, 0, shadow);
            s.normal.background = t;
            s.hover.background = t;
            int b = radius + shadow;
            s.border = new RectOffset(b, b, b, b);
            s.overflow = new RectOffset(shadow, shadow, shadow, shadow);
        }

        /// <summary>아래에 턱이 있는 알약 버튼. 누르면 턱이 사라지며 내려앉아요.</summary>
        private static GUIStyle Pressable(int height, int radius, Color top, Color bottom, Color lip, Color text)
        {
            int lipH = height >= 60 ? 6 : 4;
            var s = new GUIStyle
            {
                font = s_heavy,
                fontSize = height >= 60 ? 25 : height >= 50 ? 20 : 17,
                fixedHeight = height,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                padding = new RectOffset(18, 18, 0, lipH),
                margin = new RectOffset(4, 4, 4, 4),
                border = new RectOffset(radius, radius, radius, height - radius - 1),
            };
            s.normal.background = Rounded(radius, height, top, bottom, lip, lipH, 0, 0);
            s.hover.background = Rounded(radius, height, Color.Lerp(top, Color.white, 0.35f), Color.Lerp(bottom, Color.white, 0.25f), lip, lipH, 0, 0);
            s.active.background = Rounded(radius, height, bottom, bottom, lip, 1, 0, 0);
            s.focused.background = s.normal.background;
            s.normal.textColor = text.gamma;
            s.hover.textColor = text.gamma;
            s.active.textColor = text.gamma;
            s.focused.textColor = text.gamma;
            return s;
        }

        /// <summary>둥근 네모 그림. height 0이면 가운데 1픽셀을 늘려 쓰는 크기. lip = 아래 턱, line = 테두리, shadow = 바깥 부드러운 그림자.</summary>
        private static Texture2D Rounded(int radius, int height, Color top, Color bottom, Color edge, int lip, int line, int shadow)
        {
            int w = radius * 2 + 1 + shadow * 2;
            int body = height > 0 ? height : radius * 2 + 1;
            int h = body + shadow * 2;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = x + 0.5f - shadow;
                    float cy = h - y - 0.5f - shadow; // 위에서부터
                    float bw = w - shadow * 2;
                    float outer = Dist(cx, cy, bw, body, radius);
                    float inner = Dist(cx, cy, bw, body - lip, radius);
                    Color fill = Color.Lerp(top, bottom, Mathf.Clamp01(cy / Mathf.Max(1f, body - lip)));
                    if (line > 0)
                    {
                        fill = Color.Lerp(fill, edge, Mathf.Clamp01(inner + line + 0.5f));
                    }
                    Color c = lip > 0 ? Color.Lerp(edge, fill, Mathf.Clamp01(0.5f - inner)) : fill;
                    float a = Mathf.Clamp01(0.5f - outer);
                    if (shadow > 0 && a < 1f)
                    {
                        float k = Mathf.Clamp01(1f - Mathf.Max(0f, Dist(cx, cy - shadow * 0.3f, bw, body, radius)) / (shadow * 0.7f));
                        float sa = 0.30f * k * k;
                        float total = a + sa * (1f - a);
                        Color mixed = total > 0f ? (c * a + Shadow * (sa * (1f - a))) / total : c;
                        mixed.a = total;
                        px[y * w + x] = mixed;
                        continue;
                    }
                    c.a *= a;
                    px[y * w + x] = c;
                }
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>둥근 네모 테두리까지의 거리 (안쪽이 음수).</summary>
        private static float Dist(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w * 0.5f) - w * 0.5f + r;
            float qy = Mathf.Abs(y - h * 0.5f) - h * 0.5f + r;
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}
