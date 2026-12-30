// 시제품 OnGUI 공용 스타일 — 불투명한 어두운 패널 + 밝은 글씨 + 그림자.
// 크림색 장면 위에서도 읽히도록 대비를 맞춰요 (반투명 기본 상자 금지).
using UnityEngine;

namespace SushiRun.Runtime
{
    public static class UiKit
    {
        // ── 색 ──
        // 알파는 높게: 리니어 색 공간에서 IMGUI가 반투명을 더 옅게 그려요 (0.8 → 눈으로는 절반쯤)
        public static readonly Color PanelBg = new Color(0.07f, 0.055f, 0.05f, 1f);
        public static readonly Color CardBg = new Color(0.07f, 0.055f, 0.05f, 0.93f);
        public static readonly Color Text = new Color(1f, 0.97f, 0.90f);
        public static readonly Color SubText = new Color(0.86f, 0.80f, 0.70f);
        public static readonly Color Accent = new Color(1f, 0.74f, 0.30f);
        public static readonly Color Good = new Color(0.55f, 0.92f, 0.55f);
        public static readonly Color Warn = new Color(1f, 0.55f, 0.45f);
        private static readonly Color ButtonBg = new Color(0.27f, 0.22f, 0.19f, 1f);
        private static readonly Color ButtonHover = new Color(0.36f, 0.29f, 0.24f, 1f);
        private static readonly Color ButtonActive = new Color(0.45f, 0.35f, 0.25f, 1f);
        private static readonly Color PrimaryBg = new Color(0.86f, 0.55f, 0.16f, 1f);
        private static readonly Color PrimaryHover = new Color(0.95f, 0.64f, 0.22f, 1f);
        private static readonly Color Shadow = new Color(0.18f, 0.09f, 0.05f, 1f);

        // ── 스타일 ──
        public static GUIStyle Panel;
        public static GUIStyle Card;
        public static GUIStyle Title;
        public static GUIStyle Section;
        public static GUIStyle Body;
        public static GUIStyle Sub;
        public static GUIStyle Key;
        public static GUIStyle Button;
        public static GUIStyle Primary;
        public static GUIStyle Arrow;
        public static GUIStyle Toggle;
        public static GUIStyle Pill;
        public static GUIStyle Center;
        public static GUIStyle Big;
        public static GUIStyle Field;
        public static GUIStyle Slider;
        public static GUIStyle Thumb;

        private static bool s_ready;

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

            Panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 14, 14), margin = new RectOffset(0, 0, 0, 0), border = new RectOffset(0, 0, 0, 0) };
            SetBg(Panel, PanelBg);
            Card = new GUIStyle(Panel) { padding = new RectOffset(14, 14, 10, 10) };
            SetBg(Card, CardBg);

            Body = Label(18, Text, FontStyle.Normal);
            Sub = Label(16, SubText, FontStyle.Normal);
            Title = Label(26, Text, FontStyle.Bold);
            Section = Label(19, Accent, FontStyle.Bold);
            Section.margin = new RectOffset(0, 0, 12, 4);
            Key = Label(16, Accent, FontStyle.Bold);
            Center = Label(18, Text, FontStyle.Bold);
            Center.alignment = TextAnchor.MiddleCenter;
            Big = Label(48, new Color(1f, 0.97f, 0.88f), FontStyle.Bold);
            Big.alignment = TextAnchor.MiddleCenter;

            Button = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold, fixedHeight = 38f, padding = new RectOffset(12, 12, 6, 6), margin = new RectOffset(4, 4, 4, 4), border = new RectOffset(0, 0, 0, 0) };
            SetButton(Button, ButtonBg, ButtonHover, ButtonActive, Text);
            Primary = new GUIStyle(Button);
            SetButton(Primary, PrimaryBg, PrimaryHover, ButtonActive, new Color(0.12f, 0.08f, 0.04f));
            Arrow = new GUIStyle(Button) { fontSize = 20, fixedWidth = 44f, padding = new RectOffset(0, 0, 0, 2) };

            Toggle = new GUIStyle(Button) { alignment = TextAnchor.MiddleCenter, fixedWidth = 110f };
            SetButton(Toggle, ButtonBg, ButtonHover, ButtonActive, Text);
            Toggle.onNormal.background = Tex(new Color(0.30f, 0.52f, 0.30f, 1f));
            Toggle.onHover.background = Tex(new Color(0.36f, 0.60f, 0.36f, 1f));
            Toggle.onActive.background = Toggle.onHover.background;
            Toggle.onNormal.textColor = Text;
            Toggle.onHover.textColor = Text;
            Toggle.onActive.textColor = Text;

            Pill = new GUIStyle(Body) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(14, 14, 6, 6), wordWrap = false };
            SetBg(Pill, CardBg);

            Field = new GUIStyle(GUI.skin.textField) { fontSize = 17, fixedHeight = 32f, padding = new RectOffset(8, 8, 5, 5) };
            Field.normal.textColor = Text;
            Field.focused.textColor = Text;
            Field.hover.textColor = Text;
            Field.normal.background = Tex(new Color(0.05f, 0.04f, 0.04f, 1f));
            Field.hover.background = Field.normal.background;
            Field.focused.background = Tex(new Color(0.02f, 0.02f, 0.02f, 1f));

            Slider = new GUIStyle(GUI.skin.horizontalSlider) { fixedHeight = 8f, margin = new RectOffset(4, 4, 14, 10), border = new RectOffset(0, 0, 0, 0) };
            Slider.normal.background = Tex(new Color(0.35f, 0.30f, 0.26f, 1f));
            Thumb = new GUIStyle(GUI.skin.horizontalSliderThumb) { fixedWidth = 18f, fixedHeight = 22f, margin = new RectOffset(0, 0, -7, 0), border = new RectOffset(0, 0, 0, 0) };
            Thumb.normal.background = Tex(Accent);
            Thumb.hover.background = Tex(new Color(1f, 0.82f, 0.45f));
            Thumb.active.background = Thumb.hover.background;
        }

        /// <summary>진한 외곽선 글씨 (패널 없이 밝은 장면 위에 바로 쓸 때 — 큰 안내 글씨·이름표).</summary>
        public static void ShadowLabel(Rect r, string text, GUIStyle style)
        {
            Color c = style.normal.textColor;
            style.normal.textColor = Shadow;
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
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }

        /// <summary>장면 위 짧은 알림 (어두운 알약 모양).</summary>
        public static void PillLabel(Rect r, string text)
        {
            GUI.Label(r, text, Pill);
        }

        /// <summary>단축키 + 설명 한 줄 ("[F] 공격").</summary>
        public static string KeyText(string key, string what)
        {
            return "<color=#FFBD4D><b>" + key + "</b></color> " + what;
        }

        /// <summary>스케일된 OnGUI 좌표계를 맞추고 (논리 폭, 높이)를 돌려줘요.</summary>
        public static Vector2 BeginScaled()
        {
            float scale = GameSettings.GuiScale();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            return new Vector2(Screen.width / scale, Screen.height / scale);
        }

        private static GUIStyle Label(int size, Color color, FontStyle fs)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, richText = true, wordWrap = true, margin = new RectOffset(0, 0, 2, 2) };
            s.normal.textColor = color;
            s.hover.textColor = color;
            return s;
        }

        private static void SetBg(GUIStyle s, Color c)
        {
            Texture2D t = Tex(c);
            s.normal.background = t;
            s.hover.background = t;
            s.normal.textColor = Text;
        }

        private static void SetButton(GUIStyle s, Color bg, Color hover, Color active, Color text)
        {
            s.normal.background = Tex(bg);
            s.hover.background = Tex(hover);
            s.active.background = Tex(active);
            s.focused.background = s.normal.background;
            s.normal.textColor = text;
            s.hover.textColor = text;
            s.active.textColor = text;
            s.focused.textColor = text;
        }

        private static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
