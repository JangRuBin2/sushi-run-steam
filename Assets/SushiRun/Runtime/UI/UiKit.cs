// OnGUI 공용 스타일 — 로고(스시런)와 같은 재질을 창·버튼까지 이어요:
//   밥색 바탕 + 굵은 갈색 외곽선, 빨간 제목 팻말, 노란 버튼(아래 턱), 게임 위 표시는 간장색 카드.
// 글꼴은 Pretendard (OFL, Resources/Fonts). 둥근 그림은 코드로 만들어요 (9-slice).
using UnityEngine;

namespace SushiRun.Runtime
{
    public static class UiKit
    {
        // ── 색 ──
        public static readonly Color Ink = Hex(0x4A2412);
        public static readonly Color InkSoft = Hex(0x86604A);
        public static readonly Color PanelBg = Hex(0xFFF7E6);
        public static readonly Color RowBg = Hex(0xF9E8C8);
        public static readonly Color Yellow = Hex(0xFFC928);
        public static readonly Color Orange = Hex(0xD9680D);
        public static readonly Color HudBg = new Color(0.17f, 0.085f, 0.05f, 0.90f);
        public static readonly Color Cream = Hex(0xFFFAEE);
        public static readonly Color Edge = Hex(0x4A1D0E);
        public static readonly Color Red = Hex(0xDB3B2A);
        private static readonly Color CtaInk = Hex(0x5B300C);
        private static readonly Color Shadow = Hex(0x2E1208);

        // <color> 태그 색. 리니어 색 공간에서 IMGUI가 글씨 색을 한 번 더 어둡게 바꿔서 미리 밝혀 둔 값이에요 (주석이 눈에 보이는 색)
        public const string TagOrange = "#EEAB40"; // #D9680D
        public const string TagGood = "#5AC594"; // #1A8F4C
        public const string TagWarn = "#EB846D"; // #D43B27
        public const string TagSoft = "#CCB6A2"; // #9A775C
        public const string HudYellow = "#FFEA93"; // #FFD24A
        public const string HudGood = "#C4F6C4"; // #8CEB8C
        public const string HudSoft = "#E0D4C5"; // #BFA78E
        public const string HudWarn = "#FFDBD1"; // #FFB4A3

        // ── 스타일: 흰 패널 안 ──
        public static GUIStyle Panel;
        public static GUIStyle PanelIn; // BeginPanel 안쪽 여백
        public static GUIStyle Ribbon;
        public static GUIStyle Close;
        public static GUIStyle Tab;
        public static GUIStyle TabOn;
        public static GUIStyle KeyCap;
        public static GUIStyle Slot;
        public static GUIStyle SlotEmpty;
        public static GUIStyle Row;
        public static GUIStyle Title;
        public static GUIStyle Section;
        public static GUIStyle Body;
        public static GUIStyle Sub;
        public static GUIStyle RowLabel; // 줄(Row) 왼쪽 이름, 버튼 높이에 맞춰 가운데
        public static GUIStyle RowLabelSub;
        public static GUIStyle Key;
        public static GUIStyle Center;
        public static GUIStyle Button;
        public static GUIStyle Primary;
        public static GUIStyle BigButton;
        public static GUIStyle BigPrimary;
        public static GUIStyle Arrow;
        public static GUIStyle Field;
        private static GUIStyle s_sliderHit;
        private static GUIStyle s_switchOn;
        private static GUIStyle s_switchOff;
        private static Texture2D s_knob;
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

            Panel = new GUIStyle { padding = new RectOffset(28, 28, 24, 22), border = new RectOffset(48, 48, 48, 48), overflow = new RectOffset(16, 16, 16, 16) };
            Panel.normal.background = Rounded(32, 0, PanelBg, PanelBg, Color.clear, 0, Edge, 6, 16);
            PanelIn = new GUIStyle { padding = new RectOffset(30, 30, 46, 26) };
            Ribbon = Label(s_heavy, 27, Cream);
            Ribbon.alignment = TextAnchor.MiddleCenter;
            Ribbon.wordWrap = false;
            Ribbon.padding = new RectOffset(44, 44, 0, 4);
            Ribbon.border = new RectOffset(22, 22, 22, 33);
            Ribbon.normal.background = Rounded(22, 56, Hex(0xEE5440), Red, Hex(0xA32317), 5, Edge, 5, 0);
            Ribbon.hover.background = Ribbon.normal.background;

            // 설정 한 줄: 칸을 치지 않고 아래 줄만
            Row = new GUIStyle { padding = new RectOffset(6, 6, 8, 10), border = new RectOffset(0, 0, 0, 2) };
            var line = new Texture2D(1, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            line.SetPixels(new[] { Hex(0xEBD5AE), Hex(0xEBD5AE), Color.clear, Color.clear });
            line.Apply();
            Row.normal.background = line;
            Slot = Box(16, RowBg, new RectOffset(16, 16, 12, 12), 0);
            SlotEmpty = new GUIStyle(Slot);
            SlotEmpty.normal.background = Rounded(16, 0, PanelBg, PanelBg, Color.clear, 0, Hex(0xEBD5AE), 2, 0);
            SlotEmpty.hover.background = SlotEmpty.normal.background;
            Card = Box(18, HudBg, new RectOffset(18, 18, 12, 12), 0);

            Title = Label(s_heavy, 30, Ink);
            Section = Label(s_heavy, 19, Ink);
            Section.margin = new RectOffset(2, 0, 16, 5);
            Body = Label(s_text, 17, Ink);
            Sub = Label(s_text, 15, InkSoft);
            RowLabel = new GUIStyle(Body) { fixedHeight = 42f, alignment = TextAnchor.MiddleLeft };
            RowLabelSub = new GUIStyle(Sub) { fixedHeight = 52f, alignment = TextAnchor.MiddleRight, wordWrap = false };
            Key = Label(s_heavy, 16, Orange);
            Center = Label(s_heavy, 17, Ink);
            Center.alignment = TextAnchor.MiddleCenter;

            HudTitle = Label(s_heavy, 18, Color.white);
            HudBody = Label(s_text, 16, Color.white);
            HudSub = Label(s_text, 15, Hex(0xEAD7BF));
            Outline = Label(s_heavy, 18, Color.white);
            Outline.alignment = TextAnchor.MiddleCenter;
            Big = Label(s_heavy, 50, Cream);
            Big.alignment = TextAnchor.MiddleCenter;

            Button = Pressable(44, 16, Color.white, Hex(0xFFF1D6), Hex(0xDDBB8C), Ink);
            Primary = Pressable(48, 18, Hex(0xFFE05C), Hex(0xFFBE17), Hex(0xE08509), CtaInk);
            BigButton = Pressable(58, 22, Color.white, Hex(0xFFF1D6), Hex(0xDDBB8C), Ink);
            BigPrimary = Pressable(72, 28, Hex(0xFFE469), Hex(0xFFB915), Hex(0xE07C08), CtaInk);
            HudButton = Pressable(40, 15, Hex(0x5A2E1C), Hex(0x45210F), Hex(0x2C1207), Color.white);
            Arrow = new GUIStyle(Button) { fontSize = 24, fixedWidth = 46f, padding = new RectOffset(0, 0, 0, 8) };
            Close = Pressable(44, 21, Hex(0xEE5440), Red, Hex(0xA32317), Color.white);
            Close.fixedWidth = 44f;
            Close.fontSize = 24;
            Close.padding = new RectOffset(0, 0, 0, 6);
            Tab = new GUIStyle(Slot) { font = s_heavy, fontSize = 17, fixedHeight = 42f, padding = new RectOffset(8, 8, 0, 0), alignment = TextAnchor.MiddleCenter };
            Tab.normal.textColor = InkSoft.gamma;
            Tab.hover.textColor = Ink.gamma;
            TabOn = new GUIStyle(Tab);
            TabOn.normal.background = Rounded(16, 0, Hex(0x5A2E1C), Hex(0x5A2E1C), Color.clear, 0, Color.clear, 0, 0);
            TabOn.hover.background = TabOn.normal.background;
            TabOn.normal.textColor = Color.white;
            TabOn.hover.textColor = Color.white;
            KeyCap = Pressable(34, 10, Color.white, Hex(0xFFF1D6), Hex(0xDDBB8C), Ink);
            KeyCap.fontSize = 15;
            KeyCap.padding = new RectOffset(12, 12, 0, 4);
            KeyCap.margin = new RectOffset(0, 6, 4, 2);

            Pill = Label(s_heavy, 17, Color.white);
            Pill.alignment = TextAnchor.MiddleCenter;
            Pill.wordWrap = false;
            Pill.padding = new RectOffset(18, 18, 4, 5);
            SetBox(Pill, 20, HudBg, 0);

            Field = new GUIStyle(Body) { fixedHeight = 40f, padding = new RectOffset(14, 14, 9, 9), alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
            SetBox(Field, 14, RowBg, 0);
            Field.focused.background = Rounded(14, 40, Color.white, Color.white, Color.clear, 0, Yellow, 3, 0);
            Field.focused.textColor = Ink.gamma;

            s_sliderHit = new GUIStyle { fixedHeight = 30f };
            Thumb = new GUIStyle { fixedWidth = 30f, fixedHeight = 30f };
            Thumb.normal.background = Rounded(15, 30, Hex(0xFFE469), Hex(0xFFB915), Color.clear, 0, Edge, 3, 0);
            Thumb.hover.background = Rounded(15, 30, Color.white, Hex(0xFFD24A), Color.clear, 0, Edge, 3, 0);
            Thumb.active.background = Thumb.hover.background;
            s_switchOn = new GUIStyle { border = new RectOffset(19, 19, 18, 18) };
            s_switchOn.normal.background = Rounded(19, 38, Hex(0x55C94F), Hex(0x6FDB62), Color.clear, 0, Edge, 3, 0);
            s_switchOff = new GUIStyle(s_switchOn);
            s_switchOff.normal.background = Rounded(19, 38, Hex(0xCDB596), Hex(0xDCC7AA), Color.clear, 0, Edge, 3, 0);
            s_knob = Rounded(13, 26, Color.white, Hex(0xFFF1D6), Color.clear, 0, Color.clear, 0, 0);

            MapCard = Box(18, RowBg, new RectOffset(0, 0, 0, 0), 0);
            MapCard.hover.background = Rounded(18, 0, Hex(0xFFDF7A), Hex(0xFFDF7A), Color.clear, 0, Edge, 3, 0);
            MapCard.active.background = Rounded(18, 0, Hex(0xFFCB3D), Hex(0xFFCB3D), Color.clear, 0, Edge, 3, 0);
            MapCardOn = new GUIStyle(MapCard);
            MapCardOn.normal.background = MapCard.hover.background;

            // 스크롤 막대: 화살표 없는 얇은 알약
            GUISkin skin = GUI.skin;
            skin.verticalScrollbar = new GUIStyle { fixedWidth = 10f, margin = new RectOffset(4, 0, 2, 2), border = new RectOffset(4, 4, 5, 5) };
            skin.verticalScrollbar.normal.background = Rounded(5, 0, RowBg, RowBg, Color.clear, 0, Color.clear, 0, 0);
            skin.verticalScrollbarThumb = new GUIStyle { fixedWidth = 10f, border = new RectOffset(4, 4, 5, 5) };
            skin.verticalScrollbarThumb.normal.background = Rounded(5, 0, Hex(0xC79F76), Hex(0xC79F76), Color.clear, 0, Color.clear, 0, 0);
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

        /// <summary>제목 팻말이 달린 창. 닫기(X)를 누르면 true. 반드시 EndPanel과 짝.</summary>
        public static bool BeginPanel(float w, float h, float pw, float ph, string title, bool canClose)
        {
            pw = Mathf.Min(pw, w - 40f);
            ph = Mathf.Min(ph, h - 60f);
            var r = new Rect(Mathf.Round((w - pw) * 0.5f), Mathf.Round((h - ph) * 0.5f + 12f), pw, ph);
            GUI.Box(r, GUIContent.none, Panel);
            float tw = Ribbon.CalcSize(new GUIContent(title)).x;
            GUI.Label(new Rect(r.center.x - tw * 0.5f, r.y - 28f, tw, 56f), title, Ribbon);
            bool close = canClose && GUI.Button(new Rect(r.xMax - 32f, r.y - 14f, 44f, 44f), "×", Close);
            GUILayout.BeginArea(r, PanelIn);
            return close;
        }

        public static void EndPanel()
        {
            GUILayout.EndArea();
        }

        /// <summary>탭 줄. 누른 탭 번호를 돌려줘요 (컨트롤 수가 바뀌므로 적용은 다음 Update에서).</summary>
        public static int Tabs(int now, string[] names)
        {
            int next = now;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < names.Length; i++)
            {
                if (i > 0)
                {
                    GUILayout.Space(8f);
                }
                if (GUILayout.Button(names[i], i == now ? TabOn : Tab, GUILayout.MinWidth(10f), GUILayout.ExpandWidth(true)))
                {
                    next = i;
                }
            }
            GUILayout.EndHorizontal();
            return next;
        }

        /// <summary>채워지는 막대 + 둥근 손잡이.</summary>
        public static float SliderBar(float value, float min, float max, params GUILayoutOption[] options)
        {
            Rect r = GUILayoutUtility.GetRect(80f, 42f, options);
            float t = Mathf.InverseLerp(min, max, value);
            var track = new Rect(r.x, r.center.y - 7f, r.width, 14f);
            RoundFill(track, new Color(0.90f, 0.79f, 0.62f), 7f);
            RoundFill(new Rect(track.x, track.y, 15f + (r.width - 30f) * t, 14f), new Color(1f, 0.55f, 0.16f), 7f);
            return GUI.HorizontalSlider(new Rect(r.x, r.center.y - 15f, r.width, 30f), value, min, max, s_sliderHit, Thumb);
        }

        /// <summary>칸 맨 위 제목 (옆 칸과 높이가 맞도록 여백 없이).</summary>
        public static void ColumnTitle(string text)
        {
            GUI.Label(GUILayoutUtility.GetRect(100f, 32f, GUILayout.ExpandWidth(true)), text, Section);
        }

        /// <summary>켜고 끄는 스위치.</summary>
        public static bool Switch(bool value)
        {
            Rect r = GUILayoutUtility.GetRect(72f, 42f, GUILayout.Width(72f));
            r = new Rect(r.x, r.center.y - 19f, 72f, 38f);
            if (GUI.Button(r, GUIContent.none, value ? s_switchOn : s_switchOff))
            {
                value = !value;
            }
            GUI.DrawTexture(new Rect(value ? r.xMax - 32f : r.x + 6f, r.y + 6f, 26f, 26f), s_knob);
            return value;
        }

        /// <summary>"Shift · E" 같은 글씨를 키 모양 여러 개로.</summary>
        public static void KeyCaps(string keys, float width)
        {
            Rect r = GUILayoutUtility.GetRect(width, 42f, GUILayout.Width(width));
            float x = r.x;
            foreach (string k in keys.Split(new[] { " · " }, System.StringSplitOptions.None))
            {
                float cw = KeyCap.CalcSize(new GUIContent(k)).x;
                GUI.Label(new Rect(x, r.center.y - 17f, cw, 34f), k, KeyCap);
                x += cw + 6f;
            }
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
            Texture2D t = Rounded(radius, 0, bg, bg, Color.clear, 0, Color.clear, 0, shadow);
            s.normal.background = t;
            s.hover.background = t;
            int b = radius + shadow;
            s.border = new RectOffset(b, b, b, b);
            s.overflow = new RectOffset(shadow, shadow, shadow, shadow);
        }

        /// <summary>아래에 턱이 있는 알약 버튼. 누르면 턱이 사라지며 내려앉아요.</summary>
        private static GUIStyle Pressable(int height, int radius, Color top, Color bottom, Color lip, Color text)
        {
            int lipH = height >= 60 ? 6 : height >= 40 ? 4 : 3;
            int ring = height >= 50 ? 4 : height >= 40 ? 3 : 2;
            var s = new GUIStyle
            {
                font = s_heavy,
                fontSize = height >= 60 ? 25 : height >= 50 ? 20 : 17,
                fixedHeight = height,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                padding = new RectOffset(18, 18, 0, lipH),
                margin = new RectOffset(0, 0, 4, 4),
                border = new RectOffset(radius, radius, radius, height - radius - 1),
            };
            s.normal.background = Rounded(radius, height, top, bottom, lip, lipH, Edge, ring, 0);
            s.hover.background = Rounded(radius, height, Color.Lerp(top, Color.white, 0.35f), Color.Lerp(bottom, Color.white, 0.25f), lip, lipH, Edge, ring, 0);
            s.active.background = Rounded(radius, height, bottom, bottom, lip, 1, Edge, ring, 0);
            s.focused.background = s.normal.background;
            s.normal.textColor = text.gamma;
            s.hover.textColor = text.gamma;
            s.active.textColor = text.gamma;
            s.focused.textColor = text.gamma;
            return s;
        }

        /// <summary>둥근 네모 그림. height 0이면 가운데 1픽셀을 늘려 쓰는 크기. lip = 아래 턱, ring = 외곽선, shadow = 바깥 부드러운 그림자.</summary>
        private static Texture2D Rounded(int radius, int height, Color top, Color bottom, Color lipColor, int lip, Color ring, int ringW, int shadow)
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
                    float inner = Dist(cx, cy, bw, body - lip - (lip > 0 ? ringW : 0), radius);
                    Color fill = Color.Lerp(top, bottom, Mathf.Clamp01(cy / Mathf.Max(1f, body - lip)));
                    Color c = lip > 0 ? Color.Lerp(lipColor, fill, Mathf.Clamp01(0.5f - inner)) : fill;
                    if (ringW > 0)
                    {
                        c = Color.Lerp(c, ring, Mathf.Clamp01(outer + ringW + 0.5f));
                    }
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
