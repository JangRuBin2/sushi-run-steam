// 빌드 뒤 프로젝트 루트의 steam_appid.txt를 exe 옆에 복사해요.
// 개발 빌드(App 480)는 이 파일이 있어야 스팀 밖에서 실행해도 스팀에 붙어요. 본인 App ID로 스팀에 올릴 때는 빼요.
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SushiRun.Editor
{
    public sealed class SteamAppIdPostBuild : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            BuildTarget target = report.summary.platform;
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows
                && target != BuildTarget.StandaloneLinux64)
            {
                return;
            }
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string source = Path.Combine(projectRoot, "steam_appid.txt");
            if (!File.Exists(source))
            {
                Debug.LogWarning("[Steam] steam_appid.txt가 프로젝트 루트에 없어요. 빌드가 스팀에 못 붙을 수 있어요.");
                return;
            }
            string outDir = Path.GetDirectoryName(report.summary.outputPath);
            try
            {
                File.Copy(source, Path.Combine(outDir, "steam_appid.txt"), true);
                Debug.Log("[Steam] steam_appid.txt → " + outDir);
            }
            catch (IOException e)
            {
                Debug.LogWarning("[Steam] steam_appid.txt 복사 실패: " + e.Message);
            }
        }
    }
}
