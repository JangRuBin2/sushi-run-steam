// 설정 화면 (O 키) — 시제품 OnGUI. 화면 모드·해상도는 [화면 적용] 뒤 15초 안에 [유지]를 안 누르면 되돌려요.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SushiRun.Runtime
{
    public sealed class SettingsMenu : MonoBehaviour
    {
        private const float ConfirmSeconds = 15f;

        public bool IsOpen { get; private set; }

        private Vector2 _scroll;
        private GUIStyle _label;
        private GUIStyle _small;
        private GUIStyle _title;

        // 화면: 고르는 중 (적용 전)
        private FullScreenMode _pendingMode;
        private Vector2Int _pendingRes;
        private readonly List<Vector2Int> _resList = new List<Vector2Int>();

        // 적용 뒤 확인
        private bool _confirming;
        private float _confirmUntil;
        private FullScreenMode _prevMode;
        private Vector2Int _prevRes;

        private static readonly FullScreenMode[] Modes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        private static readonly float[] UiScales = { 0f, 0.5f, 0.6f, 0.75f, 0.9f, 1.25f, 1.5f };

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void Open()
        {
            IsOpen = true;
            _pendingMode = GameSettings.ScreenMode;
            _pendingRes = new Vector2Int(GameSettings.Width, GameSettings.Height);
            RebuildResList();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Close()
        {
            if (_confirming)
            {
                KeepDisplay(); // 닫으면 지금 화면 유지
            }
            IsOpen = false;
            GameSettings.Save();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.oKey.wasPressedThisFrame)
                {
                    Toggle();
                }
                else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    Close();
                }
            }

            if (_confirming && Time.unscaledTime >= _confirmUntil)
            {
                RevertDisplay();
            }

#if !UNITY_EDITOR
            // 창 모서리를 끌어 크기를 바꾸면 그 크기를 기억해요
            if (!_confirming && Screen.fullScreenMode == FullScreenMode.Windowed && GameSettings.ScreenMode == FullScreenMode.Windowed
                && (Screen.width != GameSettings.Width || Screen.height != GameSettings.Height)
                && Screen.width >= GameSettings.MinWidth && Screen.height >= GameSettings.MinHeight)
            {
                GameSettings.Width = Screen.width;
                GameSettings.Height = Screen.height;
                _pendingRes = new Vector2Int(Screen.width, Screen.height);
                GameSettings.Save();
            }
#endif
        }

        // ───────────── 화면 적용 · 확인 ─────────────

        private void ApplyDisplay()
        {
            _prevMode = GameSettings.ScreenMode;
            _prevRes = new Vector2Int(GameSettings.Width, GameSettings.Height);
            if (_prevMode == _pendingMode && _prevRes == _pendingRes)
            {
                return;
            }
            GameSettings.ScreenMode = _pendingMode;
            GameSettings.Width = _pendingRes.x;
            GameSettings.Height = _pendingRes.y;
            GameSettings.ApplyDisplay();
            _confirming = true;
            _confirmUntil = Time.unscaledTime + ConfirmSeconds;
        }

        private void KeepDisplay()
        {
            _confirming = false;
            GameSettings.Save();
        }

        private void RevertDisplay()
        {
            _confirming = false;
            GameSettings.ScreenMode = _prevMode;
            GameSettings.Width = _prevRes.x;
            GameSettings.Height = _prevRes.y;
            _pendingMode = _prevMode;
            _pendingRes = _prevRes;
            GameSettings.ApplyDisplay();
            RebuildResList();
        }

        private void RebuildResList()
        {
            _resList.Clear();
            int maxW = Screen.currentResolution.width;
            int maxH = Screen.currentResolution.height;
            if (_pendingMode == FullScreenMode.Windowed)
            {
                foreach (Vector2Int p in GameSettings.WindowPresets)
                {
                    if (p.x <= maxW && p.y <= maxH)
                    {
                        AddRes(p);
                    }
                }
            }
            foreach (Resolution r in Screen.resolutions)
            {
                AddRes(new Vector2Int(r.width, r.height));
            }
            AddRes(_pendingRes); // 지금 크기 (창을 끌어 바꾼 크기 포함)
            _resList.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }

        private void AddRes(Vector2Int r)
        {
            if (r.x >= GameSettings.MinWidth && r.y >= GameSettings.MinHeight && !_resList.Contains(r))
            {
                _resList.Add(r);
            }
        }

        // ───────────── 화면 (OnGUI) ─────────────

        private void EnsureStyles()
        {
            if (_label != null)
            {
                return;
            }
            _label = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, wordWrap = true };
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(_label) { fontSize = 13 };
            _small.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
            _title = new GUIStyle(_label) { fontSize = 20, fontStyle = FontStyle.Bold };
        }

        private void OnGUI()
        {
            if (!IsOpen && !_confirming)
            {
                return;
            }
            EnsureStyles();
            float scale = GameSettings.GuiScale();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            GUI.depth = -10;

            if (!IsOpen)
            {
                DrawConfirm(new Rect(w * 0.5f - 200f, 12f, 400f, 90f));
                return;
            }

            float pw = Mathf.Min(520f, w - 16f);
            float ph = h - 16f;
            GUILayout.BeginArea(new Rect((w - pw) * 0.5f, 8f, pw, ph), GUI.skin.box);
            GUILayout.Label("설정", _title);
            _scroll = GUILayout.BeginScrollView(_scroll);

            Section("화면");
            int mi = System.Array.IndexOf(Modes, _pendingMode);
            if (mi < 0)
            {
                mi = 1;
            }
            int nmi = Choice("화면 모드", mi, Modes.Length, i => ModeName(Modes[i]));
            if (nmi != mi)
            {
                _pendingMode = Modes[nmi];
                RebuildResList();
            }
            int ri = Mathf.Max(0, _resList.IndexOf(_pendingRes));
            if (_resList.Count > 0)
            {
                int nri = Choice(_pendingMode == FullScreenMode.Windowed ? "창 크기" : "해상도", ri, _resList.Count, i => _resList[i].x + " × " + _resList[i].y);
                _pendingRes = _resList[nri];
            }
            bool changed = _pendingMode != GameSettings.ScreenMode || _pendingRes != new Vector2Int(GameSettings.Width, GameSettings.Height);
            GUI.enabled = changed && !_confirming;
            if (GUILayout.Button("화면 적용"))
            {
                ApplyDisplay();
            }
            GUI.enabled = true;
            if (_confirming)
            {
                DrawConfirmInline();
            }
#if UNITY_EDITOR
            GUILayout.Label("에디터에서는 화면 모드·크기가 바뀌지 않아요 (빌드에서 확인).", _small);
#else
            GUILayout.Label("창 모드에서는 창 모서리를 끌어서도 크기를 바꿀 수 있어요.", _small);
#endif
            bool vs = Toggle("수직 동기화", GameSettings.VSync);
            if (vs != GameSettings.VSync)
            {
                GameSettings.VSync = vs;
                GameSettings.ApplyFrameRate();
            }
            int fi = System.Array.IndexOf(GameSettings.FpsChoices, GameSettings.FpsLimit);
            if (fi < 0)
            {
                fi = GameSettings.FpsChoices.Length - 1;
            }
            GUI.enabled = !GameSettings.VSync;
            int nfi = Choice("최대 FPS", fi, GameSettings.FpsChoices.Length, i => GameSettings.FpsChoices[i] > 0 ? GameSettings.FpsChoices[i].ToString() : "제한 없음");
            GUI.enabled = true;
            if (nfi != fi)
            {
                GameSettings.FpsLimit = GameSettings.FpsChoices[nfi];
                GameSettings.ApplyFrameRate();
            }
            if (GameSettings.VSync)
            {
                GUILayout.Label("수직 동기화가 켜져 있으면 모니터 주사율에 맞춰요.", _small);
            }

            Section("그래픽");
            float rs = Slider("렌더 해상도", GameSettings.RenderScale, 0.5f, 1f, v => Mathf.RoundToInt(v * 100f) + "%");
            int ai = System.Array.IndexOf(GameSettings.MsaaChoices, GameSettings.Msaa);
            if (ai < 0)
            {
                ai = 0;
            }
            int nai = Choice("안티에일리어싱", ai, GameSettings.MsaaChoices.Length, i => GameSettings.MsaaChoices[i] <= 1 ? "끔" : GameSettings.MsaaChoices[i] + "x");
            float sd = Slider("그림자 거리", GameSettings.ShadowDistance, 0f, 150f, v => v < 1f ? "그림자 끔" : Mathf.RoundToInt(v) + " m");
            if (!Mathf.Approximately(rs, GameSettings.RenderScale) || nai != ai || !Mathf.Approximately(sd, GameSettings.ShadowDistance))
            {
                GameSettings.RenderScale = Mathf.Round(rs * 20f) / 20f; // 5% 단위
                GameSettings.Msaa = GameSettings.MsaaChoices[nai];
                GameSettings.ShadowDistance = Mathf.Round(sd / 5f) * 5f;
                GameSettings.ApplyGraphics();
            }
            GameSettings.Fov = Mathf.Round(Slider("시야각", GameSettings.Fov, 50f, 90f, v => Mathf.RoundToInt(v) + "°"));

            Section("조작");
            GameSettings.MouseSensitivity = Mathf.Round(Slider("마우스 감도", GameSettings.MouseSensitivity, 0.1f, 3f, v => v.ToString("0.0") + "x") * 10f) / 10f;
            GameSettings.PadSensitivity = Mathf.Round(Slider("패드 시점 감도", GameSettings.PadSensitivity, 0.1f, 3f, v => v.ToString("0.0") + "x") * 10f) / 10f;
            GameSettings.InvertY = Toggle("시점 상하 반전", GameSettings.InvertY);

            Section("소리");
            float vol = Slider("전체 음량", GameSettings.MasterVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%");
            if (!Mathf.Approximately(vol, GameSettings.MasterVolume))
            {
                GameSettings.MasterVolume = Mathf.Round(vol * 20f) / 20f;
                GameSettings.ApplyAudio();
            }
            GUILayout.Label("효과음·배경음은 아직 없어요 (들어오면 이 값을 따라요).", _small);

            Section("화면 글씨");
            int ui = System.Array.IndexOf(UiScales, GameSettings.UiScale);
            if (ui < 0)
            {
                ui = 0;
            }
            int nui = Choice("글씨 크기", ui, UiScales.Length, i => UiScales[i] <= 0f ? "자동" : Mathf.RoundToInt(UiScales[i] * 100f) + "%");
            GameSettings.UiScale = UiScales[nui];
            GUILayout.Label("작은 창에서는 50~75%가 잘 맞아요.", _small);

            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("기본값으로"))
            {
                GameSettings.ResetToDefaults();
                GameSettings.ApplyAll();
                _confirming = false;
                _pendingMode = GameSettings.ScreenMode;
                _pendingRes = new Vector2Int(GameSettings.Width, GameSettings.Height);
                RebuildResList();
            }
            if (GUILayout.Button("닫기 (O / Esc)"))
            {
                Close();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawConfirm(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            DrawConfirmInline();
            GUILayout.EndArea();
        }

        private void DrawConfirmInline()
        {
            float left = Mathf.Max(0f, _confirmUntil - Time.unscaledTime);
            GUILayout.Label(string.Format("이 화면을 유지할까요? {0:0}초 뒤 되돌려요.", Mathf.Ceil(left)), _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("유지"))
            {
                KeepDisplay();
            }
            if (GUILayout.Button("되돌리기"))
            {
                RevertDisplay();
            }
            GUILayout.EndHorizontal();
        }

        private void Section(string title)
        {
            GUILayout.Space(8f);
            GUILayout.Label("<b>" + title + "</b>", _label);
        }

        private int Choice(string label, int index, int count, System.Func<int, string> name)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _small, GUILayout.Width(130f));
            if (GUILayout.Button("◀", GUILayout.Width(32f)))
            {
                index = (index - 1 + count) % count;
            }
            GUILayout.Label(name(index), _label, GUILayout.MinWidth(120f));
            if (GUILayout.Button("▶", GUILayout.Width(32f)))
            {
                index = (index + 1) % count;
            }
            GUILayout.EndHorizontal();
            return index;
        }

        private float Slider(string label, float value, float min, float max, System.Func<float, string> text)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _small, GUILayout.Width(130f));
            value = GUILayout.HorizontalSlider(value, min, max, GUILayout.MinWidth(120f));
            GUILayout.Label(text(value), _small, GUILayout.Width(80f));
            GUILayout.EndHorizontal();
            return value;
        }

        private bool Toggle(string label, bool value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _small, GUILayout.Width(130f));
            value = GUILayout.Toggle(value, value ? " 켜짐" : " 꺼짐");
            GUILayout.EndHorizontal();
            return value;
        }

        private static string ModeName(FullScreenMode m)
        {
            switch (m)
            {
                case FullScreenMode.ExclusiveFullScreen:
                    return "전체 화면";
                case FullScreenMode.Windowed:
                    return "창 모드";
                default:
                    return "테두리 없는 전체 화면";
            }
        }
    }
}
