// 설정 화면 (O 키) — 시제품 OnGUI. 바꾸면 바로 적용되고 자동 저장돼요.
// 화면 모드·해상도만 [화면 적용] 뒤 15초 안에 [유지]를 안 누르면 되돌려요.
// 열고 닫기·Esc는 FeelPrototype이 한곳에서 처리해요 (다른 창과 겹치지 않게).
using System.Collections.Generic;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class SettingsMenu : MonoBehaviour
    {
        private const float ConfirmSeconds = 15f;
        private const float AutoSaveDelay = 0.4f;

        public bool IsOpen { get; private set; }

        private Vector2 _scroll;
        public int Tab; // 0 화면 · 1 그래픽 · 2 조작 · 3 소리와 글씨
        private static readonly string[] TabNames = { "화면", "그래픽", "조작", "소리 · 글씨" };

        // 화면: 고르는 중 (적용 전)
        private FullScreenMode _pendingMode;
        private Vector2Int _pendingRes;
        private readonly List<Vector2Int> _resList = new List<Vector2Int>();

        // 적용 뒤 확인
        private bool _confirming;
        private float _confirmUntil;
        private FullScreenMode _prevMode;
        private Vector2Int _prevRes;

        // 자동 저장
        private string _savedSig;
        private float _saveAt = -1f;
        private float _savedNoticeUntil;

        // 화면 구조를 바꾸는 버튼은 OnGUI 이벤트 도중이 아니라 다음 Update에서 처리해요
        // (같은 이벤트 안에서 컨트롤 수가 바뀌면 IMGUI가 레이아웃 예외를 내요)
        private System.Action _deferred;

        private static readonly FullScreenMode[] WindowsModes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        // macOS는 독점 전체 화면이 없어요
        private static readonly FullScreenMode[] MacModes = { FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        private static readonly float[] UiScales = { 0f, 0.75f, 0.9f, 1.1f, 1.25f, 1.5f };

        private static bool IsMac => Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor;
        private static FullScreenMode[] Modes => IsMac ? MacModes : WindowsModes;

        private void Start()
        {
            _savedSig = GameSettings.Signature();
        }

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

        public void Open()
        {
            IsOpen = true;
            _scroll = Vector2.zero;
            _pendingMode = GameSettings.ScreenMode;
            _pendingRes = new Vector2Int(GameSettings.Width, GameSettings.Height);
            RebuildResList();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            if (_confirming)
            {
                KeepDisplay(); // 닫으면 지금 화면 유지
            }
            IsOpen = false;
            SaveNow();
        }

        private void SaveNow()
        {
            GameSettings.Save();
            _savedSig = GameSettings.Signature();
            _saveAt = -1f;
        }

        private void OnApplicationQuit()
        {
            GameSettings.Save(); // 설정 창을 연 채로 게임을 꺼도 저장
        }

        private void Update()
        {
            if (_deferred != null)
            {
                System.Action a = _deferred;
                _deferred = null;
                a();
            }

            if (_confirming && Time.unscaledTime >= _confirmUntil)
            {
                RevertDisplay();
            }

            // 바뀐 값은 잠깐 뒤 자동 저장 (슬라이더를 끄는 동안 매 프레임 쓰지 않게)
            if (!_confirming)
            {
                string sig = GameSettings.Signature();
                if (sig != _savedSig)
                {
                    if (_saveAt < 0f)
                    {
                        _saveAt = Time.unscaledTime + AutoSaveDelay;
                    }
                    else if (Time.unscaledTime >= _saveAt)
                    {
                        SaveNow();
                        _savedNoticeUntil = Time.unscaledTime + 1.5f;
                    }
                }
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
            SaveNow();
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

        private void ResetAll()
        {
            GameSettings.ResetToDefaults();
            GameSettings.ApplyAll();
            _confirming = false;
            _pendingMode = GameSettings.ScreenMode;
            _pendingRes = new Vector2Int(GameSettings.Width, GameSettings.Height);
            RebuildResList();
            SaveNow();
            _savedNoticeUntil = Time.unscaledTime + 1.5f;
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

        private void OnGUI()
        {
            if (!IsOpen && !_confirming)
            {
                return;
            }
            UiKit.Ensure();
            GUI.depth = -10; // 다른 시제품 글씨보다 위
            Vector2 size = UiKit.BeginScaled();
            float w = size.x;
            float h = size.y;

            if (!IsOpen)
            {
                GUILayout.BeginArea(new Rect(w * 0.5f - 240f, 20f, 480f, 140f), UiKit.Panel);
                DrawConfirmInline();
                GUILayout.EndArea();
                return;
            }

            if (UiKit.BeginPanel(w, h, 720f, 580f, "설정", true))
            {
                _deferred = Close;
            }
            int tab = UiKit.Tabs(Tab, TabNames);
            if (tab != Tab)
            {
                _deferred = () =>
                {
                    Tab = tab;
                    _scroll = Vector2.zero;
                };
            }
            GUILayout.Space(10f);
            _scroll = GUILayout.BeginScrollView(_scroll, false, false);
            switch (Tab)
            {
                case 0:
                    DrawDisplay();
                    break;
                case 1:
                    DrawGraphics();
                    break;
                case 2:
                    DrawControls();
                    break;
                default:
                    DrawSoundAndText();
                    break;
            }
            GUILayout.EndScrollView();
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("기본값으로", UiKit.Button, GUILayout.Width(150f)))
            {
                _deferred = ResetAll;
            }
            GUILayout.FlexibleSpace();
            bool saved = Time.unscaledTime < _savedNoticeUntil;
            GUILayout.Label(saved ? "<color=" + UiKit.TagGood + ">저장됨 ✓</color>" : "바꾸면 바로 저장돼요", UiKit.RowLabelSub, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();
            UiKit.EndPanel();
        }

        private void DrawDisplay()
        {
            FullScreenMode[] modes = Modes;
            int mi = System.Array.IndexOf(modes, _pendingMode);
            if (mi < 0)
            {
                mi = System.Array.IndexOf(modes, FullScreenMode.FullScreenWindow);
            }
            int nmi = Choice("화면 모드", mi, modes.Length, i => ModeName(modes[i]));
            if (nmi != mi)
            {
                _pendingMode = modes[nmi];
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
            if (GUILayout.Button(changed ? "화면 적용" : "화면 적용 (바뀐 것 없음)", UiKit.Button))
            {
                _deferred = ApplyDisplay;
            }
            GUI.enabled = true;
            DrawConfirmRow();
#if UNITY_EDITOR
            Hint("에디터에서는 화면 모드·크기가 바뀌지 않아요 (빌드에서 확인).");
#else
            Hint("창 모드에서는 창 모서리를 끌어서도 크기를 바꿀 수 있어요.");
#endif
            bool vs = OnOff("수직 동기화", GameSettings.VSync);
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
            Hint(GameSettings.VSync ? "수직 동기화가 켜져 있으면 모니터 주사율에 맞춰요." : " ");
        }

        private void DrawGraphics()
        {
            float rs = Slider("렌더 해상도", GameSettings.RenderScale, 0.5f, 1f, v => Mathf.RoundToInt(v * 100f) + "%");
            int ai = System.Array.IndexOf(GameSettings.MsaaChoices, GameSettings.Msaa);
            if (ai < 0)
            {
                ai = 0;
            }
            int nai = Choice("안티에일리어싱", ai, GameSettings.MsaaChoices.Length, i => GameSettings.MsaaChoices[i] <= 1 ? "끔" : GameSettings.MsaaChoices[i] + "x");
            float sd = Slider("그림자 거리", GameSettings.ShadowDistance, 0f, 150f, v => v < 1f ? "끔" : Mathf.RoundToInt(v) + " m");
            if (!Mathf.Approximately(rs, GameSettings.RenderScale) || nai != ai || !Mathf.Approximately(sd, GameSettings.ShadowDistance))
            {
                GameSettings.RenderScale = Mathf.Round(rs * 20f) / 20f; // 5% 단위
                GameSettings.Msaa = GameSettings.MsaaChoices[nai];
                GameSettings.ShadowDistance = Mathf.Round(sd / 5f) * 5f;
                GameSettings.ApplyGraphics();
            }
            GameSettings.Fov = Mathf.Round(Slider("시야각", GameSettings.Fov, 50f, 90f, v => Mathf.RoundToInt(v) + "°"));
        }

        private void DrawControls()
        {
            GameSettings.MouseSensitivity = Mathf.Round(Slider("마우스 감도", GameSettings.MouseSensitivity, 0.1f, 3f, v => v.ToString("0.0") + "x") * 10f) / 10f;
            GameSettings.PadSensitivity = Mathf.Round(Slider("패드 시점 감도", GameSettings.PadSensitivity, 0.1f, 3f, v => v.ToString("0.0") + "x") * 10f) / 10f;
            GameSettings.InvertY = OnOff("시점 상하 반전", GameSettings.InvertY);
        }

        private void DrawSoundAndText()
        {
            float vol = Slider("전체 음량", GameSettings.MasterVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%");
            if (!Mathf.Approximately(vol, GameSettings.MasterVolume))
            {
                GameSettings.MasterVolume = Mathf.Round(vol * 20f) / 20f;
                GameSettings.ApplyAudio();
            }
            Hint("효과음·배경음은 아직 없어요 (들어오면 이 값을 따라요).");

            int ui = NearestScale(GameSettings.UiScale);
            int nui = Choice("글씨 크기", ui, UiScales.Length, i => UiScales[i] <= 0f ? "자동" : Mathf.RoundToInt(UiScales[i] * 100f) + "%");
            if (nui != ui)
            {
                float next = UiScales[nui];
                _deferred = () => GameSettings.UiScale = next; // 배율이 바뀌면 레이아웃이 달라져서 다음 프레임에
            }
            Hint("작은 창에서 글씨가 넘치면 75~90%로 줄여요.");
        }

        /// <summary>적용 확인 줄. _confirming은 Update에서만 바뀌어서 한 프레임 안에서는 컨트롤 수가 같아요.</summary>
        private void DrawConfirmRow()
        {
            if (!_confirming)
            {
                return;
            }
            DrawConfirmInline();
        }

        private void DrawConfirmInline()
        {
            float left = Mathf.Max(0f, _confirmUntil - Time.unscaledTime);
            GUILayout.Label(string.Format("이 화면을 유지할까요? <color=" + UiKit.TagOrange + ">{0:0}초</color> 뒤 되돌려요.", Mathf.Ceil(left)), UiKit.Body);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("유지", UiKit.Primary))
            {
                _deferred = KeepDisplay;
            }
            GUILayout.Space(8f);
            if (GUILayout.Button("되돌리기", UiKit.Button))
            {
                _deferred = RevertDisplay;
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>예전 버전에 저장된 배율(50%·60%)도 가장 가까운 칸으로 보여요.</summary>
        private static int NearestScale(float v)
        {
            if (v <= 0f)
            {
                return 0;
            }
            int best = 1;
            for (int i = 1; i < UiScales.Length; i++)
            {
                if (Mathf.Abs(UiScales[i] - v) < Mathf.Abs(UiScales[best] - v))
                {
                    best = i;
                }
            }
            return best;
        }

        private static void Hint(string text)
        {
            GUILayout.Label(text, UiKit.Sub);
        }

        private const float LabelWidth = 170f;

        private static int Choice(string label, int index, int count, System.Func<int, string> name)
        {
            GUILayout.BeginHorizontal(UiKit.Row);
            GUILayout.Label(label, UiKit.RowLabel, GUILayout.Width(LabelWidth));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("‹", UiKit.Arrow))
            {
                index = (index - 1 + count) % count;
            }
            GUILayout.Label(name(index), UiKit.Center, GUILayout.Width(220f), GUILayout.Height(46f));
            if (GUILayout.Button("›", UiKit.Arrow))
            {
                index = (index + 1) % count;
            }
            GUILayout.EndHorizontal();
            return index;
        }

        private static float Slider(string label, float value, float min, float max, System.Func<float, string> text)
        {
            GUILayout.BeginHorizontal(UiKit.Row);
            GUILayout.Label(label, UiKit.RowLabel, GUILayout.Width(LabelWidth));
            value = UiKit.SliderBar(value, min, max, GUILayout.ExpandWidth(true));
            GUILayout.Label(text(value), UiKit.Center, GUILayout.Width(80f), GUILayout.Height(42f));
            GUILayout.EndHorizontal();
            return value;
        }

        private static bool OnOff(string label, bool value)
        {
            GUILayout.BeginHorizontal(UiKit.Row);
            GUILayout.Label(label, UiKit.RowLabel, GUILayout.Width(LabelWidth));
            GUILayout.FlexibleSpace();
            value = UiKit.Switch(value);
            GUILayout.EndHorizontal();
            return value;
        }

        private static string ModeName(FullScreenMode m)
        {
            switch (m)
            {
                case FullScreenMode.ExclusiveFullScreen:
                    return "전체 화면 (독점)";
                case FullScreenMode.Windowed:
                    return "창 모드";
                default:
                    return IsMac ? "전체 화면" : "테두리 없는 전체 화면";
            }
        }
    }
}
