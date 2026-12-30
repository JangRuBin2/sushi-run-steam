// 게임 설정 (화면·그래픽·조작·소리) — PlayerPrefs에 저장하고 시작할 때 적용해요.
// 기본값은 지금 프로젝트 설정 그대로라, 사용자가 바꾸기 전에는 화면이 달라지지 않아요.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SushiRun.Runtime
{
    public static class GameSettings
    {
        private const string Prefix = "sushi.settings.";

        // ── 화면 ──
        public static FullScreenMode ScreenMode = FullScreenMode.FullScreenWindow;
        public static int Width = 1920;
        public static int Height = 1080;
        public static bool VSync;
        /// <summary>최대 FPS. 0 = 제한 없음 (수직 동기화가 켜져 있으면 무시돼요).</summary>
        public static int FpsLimit;

        // ── 그래픽 ──
        public static float RenderScale = 1f;
        /// <summary>안티에일리어싱 (MSAA) 1 = 끔, 2·4·8.</summary>
        public static int Msaa = 1;
        public static float ShadowDistance = 50f;
        public const float DefaultFov = 60f;
        public static float Fov = DefaultFov;

        // ── 조작 ──
        /// <summary>마우스 시점 감도 배율 (1 = 기본).</summary>
        public static float MouseSensitivity = 1f;
        /// <summary>패드 오른스틱 시점 감도 배율 (1 = 기본).</summary>
        public static float PadSensitivity = 1f;
        public static bool InvertY;

        // ── 소리 ──
        public static float MasterVolume = 1f;

        // ── 화면 글씨 ──
        /// <summary>화면 글씨 크기. 0 = 자동 (세로 900px 기준, 작아지지는 않음), 그 밖은 배율.</summary>
        public static float UiScale;

        /// <summary>작은 창 (회사에서 몰래 등) — 창 모드에서 고를 수 있는 크기.</summary>
        public static readonly Vector2Int[] WindowPresets =
        {
            new Vector2Int(480, 270), new Vector2Int(640, 360), new Vector2Int(800, 450), new Vector2Int(960, 540),
            new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080),
        };

        public const int MinWidth = 480;
        public const int MinHeight = 270;

        /// <summary>OnGUI 배율 (FeelPrototype·NetPlay·스크린샷 안내가 같이 써요).</summary>
        public static float GuiScale()
        {
            float auto = Mathf.Max(1f, Screen.height / 900f);
            return UiScale > 0f ? auto * UiScale : auto;
        }

        public static float FovOffset => Fov - DefaultFov;

        public static readonly int[] FpsChoices = { 30, 60, 120, 144, 165, 240, 0 };
        public static readonly int[] MsaaChoices = { 1, 2, 4, 8 };

        private static bool s_loaded;
        private static UniversalRenderPipelineAsset s_rp; // 런타임 복사본 (프로젝트 에셋은 안 건드려요)
        private static RenderPipelineAsset s_original; // 복사본을 끼우기 전 품질 단계의 에셋

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_loaded = false;
            s_rp = null;
            s_original = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitOnStart()
        {
            Load();
            ApplyAll();
        }

        public static void Load()
        {
            // 기본값 = 지금 상태
            ScreenMode = Screen.fullScreenMode;
            Width = Screen.fullScreen ? Screen.currentResolution.width : Screen.width;
            Height = Screen.fullScreen ? Screen.currentResolution.height : Screen.height;
            VSync = true; // 기본은 켜짐 — 꺼져 있으면 메뉴에서도 수천 FPS로 돌아 노트북이 뜨거워져요
            FpsLimit = Application.targetFrameRate > 0 ? Application.targetFrameRate : 0;
            UniversalRenderPipelineAsset src = SourceAsset();
            if (src != null)
            {
                RenderScale = src.renderScale;
                Msaa = src.msaaSampleCount;
                ShadowDistance = src.shadowDistance;
            }
            Fov = DefaultFov;
            MouseSensitivity = 1f;
            PadSensitivity = 1f;
            InvertY = false;
            MasterVolume = 1f;
            UiScale = 0f;

            // 저장된 값이 있으면 덮어써요
            ScreenMode = (FullScreenMode)PlayerPrefs.GetInt(Prefix + "screenMode", (int)ScreenMode);
            Width = PlayerPrefs.GetInt(Prefix + "width", Width);
            Height = PlayerPrefs.GetInt(Prefix + "height", Height);
            VSync = PlayerPrefs.GetInt(Prefix + "vsync", VSync ? 1 : 0) != 0;
            FpsLimit = PlayerPrefs.GetInt(Prefix + "fpsLimit", FpsLimit);
            RenderScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "renderScale", RenderScale), 0.5f, 1f);
            Msaa = PlayerPrefs.GetInt(Prefix + "msaa", Msaa);
            ShadowDistance = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "shadowDistance", ShadowDistance), 0f, 150f);
            Fov = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "fov", Fov), 50f, 90f);
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "mouseSens", MouseSensitivity), 0.1f, 3f);
            PadSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "padSens", PadSensitivity), 0.1f, 3f);
            InvertY = PlayerPrefs.GetInt(Prefix + "invertY", 0) != 0;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "volume", MasterVolume));
            UiScale = PlayerPrefs.GetFloat(Prefix + "uiScale", 0f);
            if (UiScale != 0f)
            {
                UiScale = Mathf.Clamp(UiScale, 0.5f, 1.5f);
            }
            Width = Mathf.Max(MinWidth, Width);
            Height = Mathf.Max(MinHeight, Height);
            s_loaded = true;
        }

        /// <summary>저장할 값 전체를 한 줄로 (바뀌었는지 비교용 — 설정 화면이 자동 저장할 때 써요).</summary>
        public static string Signature()
        {
            return string.Join("|", (int)ScreenMode, Width, Height, VSync, FpsLimit, RenderScale, Msaa, ShadowDistance, Fov,
                MouseSensitivity, PadSensitivity, InvertY, MasterVolume, UiScale);
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(Prefix + "screenMode", (int)ScreenMode);
            PlayerPrefs.SetInt(Prefix + "width", Width);
            PlayerPrefs.SetInt(Prefix + "height", Height);
            PlayerPrefs.SetInt(Prefix + "vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "fpsLimit", FpsLimit);
            PlayerPrefs.SetFloat(Prefix + "renderScale", RenderScale);
            PlayerPrefs.SetInt(Prefix + "msaa", Msaa);
            PlayerPrefs.SetFloat(Prefix + "shadowDistance", ShadowDistance);
            PlayerPrefs.SetFloat(Prefix + "fov", Fov);
            PlayerPrefs.SetFloat(Prefix + "mouseSens", MouseSensitivity);
            PlayerPrefs.SetFloat(Prefix + "padSens", PadSensitivity);
            PlayerPrefs.SetInt(Prefix + "invertY", InvertY ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "volume", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "uiScale", UiScale);
            PlayerPrefs.Save();
        }

        /// <summary>저장된 설정을 모두 지우고 프로젝트 기본값으로.</summary>
        public static void ResetToDefaults()
        {
            foreach (string k in new[] { "screenMode", "width", "height", "vsync", "fpsLimit", "renderScale", "msaa", "shadowDistance", "fov", "mouseSens", "padSens", "invertY", "volume", "uiScale" })
            {
                PlayerPrefs.DeleteKey(Prefix + k);
            }
            PlayerPrefs.Save();
            if (s_rp != null)
            {
                UniversalRenderPipelineAsset copy = s_rp;
                QualitySettings.renderPipeline = s_original; // 원래 에셋으로
                s_rp = null;
                s_original = null;
                Object.Destroy(copy);
            }
            Load();
        }

        public static void ApplyAll()
        {
            if (!s_loaded)
            {
                Load();
            }
            ApplyDisplay();
            ApplyFrameRate();
            ApplyGraphics();
            ApplyAudio();
        }

        public static void ApplyDisplay()
        {
#if !UNITY_EDITOR
            if (Screen.fullScreenMode != ScreenMode || Screen.width != Width || Screen.height != Height)
            {
                Screen.SetResolution(Width, Height, ScreenMode);
            }
#endif
        }

        public static void ApplyFrameRate()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FpsLimit > 0 ? FpsLimit : -1;
        }

        public static void ApplyGraphics()
        {
            UniversalRenderPipelineAsset src = SourceAsset();
            if (src == null)
            {
                return;
            }
            bool same = s_rp == null && Mathf.Approximately(src.renderScale, RenderScale) && src.msaaSampleCount == Msaa && Mathf.Approximately(src.shadowDistance, ShadowDistance);
            if (s_rp == null)
            {
                if (same)
                {
                    return; // 기본값이면 프로젝트 에셋 그대로
                }
                s_original = QualitySettings.renderPipeline;
                s_rp = Object.Instantiate(src);
                s_rp.name = src.name + " (Settings)";
                QualitySettings.renderPipeline = s_rp;
            }
            s_rp.renderScale = RenderScale;
            s_rp.msaaSampleCount = Msaa;
            s_rp.shadowDistance = ShadowDistance;
        }

        public static void ApplyAudio()
        {
            AudioListener.volume = MasterVolume;
        }

        /// <summary>지금 품질 단계의 원래 URP 에셋 (설정 복사본이 아닌 것).</summary>
        private static UniversalRenderPipelineAsset SourceAsset()
        {
            RenderPipelineAsset rp = s_rp != null ? s_original : QualitySettings.renderPipeline;
            if (rp == null)
            {
                rp = GraphicsSettings.defaultRenderPipeline;
            }
            return rp as UniversalRenderPipelineAsset;
        }
    }
}
