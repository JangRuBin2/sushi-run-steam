// 창 없이 Windows 개발 빌드 만들기.
//   Unity.exe -batchmode -quit -projectPath <프로젝트> -executeMethod SushiRun.Editor.DevBuild.Windows -buildOut <폴더> -logFile <로그>
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SushiRun.Editor
{
    public static class DevBuild
    {
        public static void Windows()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-buildOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Builds/SushiRun";
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path),
                locationPathName = Path.Combine(dir, "SushiRun.exe"),
                target = BuildTarget.StandaloneWindows64,
            });
            Debug.Log("DEVBUILD_" + report.summary.result);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("빌드 실패: " + report.summary.totalErrors);
            }
        }
    }
}
