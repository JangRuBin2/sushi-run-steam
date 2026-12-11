// 게임 아이콘 (exe·Mac 앱): 로블록스판 퍼블리시 아이콘을 그대로 써요 (Assets/SushiRun/Icon/app_icon.png, 512×512).
// 빌드 전에 매번 맞추고, 메뉴로도 넣을 수 있어요. 배치 모드: -executeMethod SushiRun.Editor.AppIcon.Apply
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SushiRun.Editor
{
    public sealed class AppIcon : IPreprocessBuildWithReport
    {
        public const string IconPath = "Assets/SushiRun/Icon/app_icon.png";

        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            Apply();
        }

        [MenuItem("SushiRun/Build/Apply App Icon")]
        public static void Apply()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (tex == null)
            {
                Debug.LogWarning("[AppIcon] 아이콘 그림이 없어요: " + IconPath);
                return;
            }
            Texture2D[] now = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (now != null && now.Length > 0 && now[0] == tex)
            {
                return;
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[AppIcon] 기본 아이콘 설정: " + IconPath);
        }
    }
}
