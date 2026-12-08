// 스킬 확인 영상 — 배치 모드로 게임을 돌려, 플레이어 바로 뒤 카메라로 스킬 한 번을 찍어요.
//   Unity.exe -batchmode -projectPath <프로젝트> -executeMethod SushiRun.Editor.SkillShot.Run
//       -shotDir <폴더> -skill Missile|SoyBreath [-level SinkRace] -logFile <로그>
// 봇 3마리를 플레이어 앞에 세워 두고(움직이지 않음) 1초에 스킬을 써요. 초당 20장(frame_0000.jpg ...), 끝나면 SKILLSHOT_DONE.
using System;
using System.IO;
using SushiRun.Core.Combat;
using SushiRun.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SushiRun.Editor
{
    [InitializeOnLoad]
    public static class SkillShot
    {
        private const string DirKey = "SushiRun.SkillShot.Dir";
        private const string SkillKey = "SushiRun.SkillShot.Skill";
        private const int Fps = 40;      // 게임 시간 기준
        private const int EveryNth = 2;  // 초당 20장
        private const float FireAt = 1.0f;
        private const float EndAt = 3.4f;
        private const int Width = 960;
        private const int Height = 540;

        private static int s_phase;
        private static float s_t0;
        private static int s_shots;
        private static int s_startFrame;
        private static RenderTexture s_rt;
        private static Texture2D s_tex;

        static SkillShot()
        {
            if (!string.IsNullOrEmpty(SessionState.GetString(DirKey, "")))
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
        }

        public static void Run()
        {
            string dir = Arg("-shotDir", "skillshot");
            Directory.CreateDirectory(dir);
            SessionState.SetString(DirKey, dir);
            SessionState.SetString(SkillKey, Arg("-skill", "Missile"));

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var proto = new GameObject("FeelPrototype").AddComponent<FeelPrototype>();
            proto.StartLevel = (FeelPrototype.LevelKind)Enum.Parse(typeof(FeelPrototype.LevelKind), Arg("-level", "SinkRace"), true);
            proto.ShowHelp = false;
            proto.BotCount = 3;
            proto.TroublemakerBots = 0;

            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                return;
            }
            var game = UnityEngine.Object.FindFirstObjectByType<FeelPrototype>();
            var cam = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
            if (game == null || game.PlayerCharacter == null || cam == null || cam.Cam == null)
            {
                return;
            }
            SushiCharacter player = game.PlayerCharacter;

            if (s_phase == 0)
            {
                EditorApplication.LockReloadAssemblies();
                Time.captureFramerate = Fps;
                s_phase = 1;
                s_t0 = Time.time;
                s_startFrame = Time.frameCount;
                Setup(player, cam);
                return;
            }

            float t = Time.time - s_t0;
            if (s_phase == 1 && t >= FireAt)
            {
                s_phase = 2;
                var kind = (SkillKind)Enum.Parse(typeof(SkillKind), SessionState.GetString(SkillKey, "Missile"), true);
                SkillAbility skill = player.GetComponent<SkillAbility>();
                skill.SetKind(kind);
                Debug.Log("SKILLSHOT_FIRE t=" + t.ToString("0.00") + " " + kind + " used=" + skill.TryUse());
            }

            int frame = Time.frameCount - s_startFrame;
            if (frame / EveryNth >= s_shots)
            {
                Capture(cam.Cam, Path.Combine(SessionState.GetString(DirKey, "skillshot"), "frame_" + s_shots.ToString("0000") + ".jpg"));
                s_shots++;
            }
            if (t >= EndAt)
            {
                SessionState.EraseString(DirKey);
                Debug.Log("SKILLSHOT_DONE frames=" + s_shots);
                EditorApplication.Exit(0);
            }
        }

        /// <summary>플레이어는 +Z를 보고, 봇 3마리는 앞에 부채꼴로 서서 가만히 있어요 (입력 없음).</summary>
        private static void Setup(SushiCharacter player, FollowCamera cam)
        {
            Vector3 p = player.transform.position;
            player.Respawn(p, 0f);
            Vector3[] offsets = { new Vector3(-1.3f, 0f, 3.6f), new Vector3(0f, 0f, 4.6f), new Vector3(1.3f, 0f, 3.6f) };
            int k = 0;
            foreach (SushiCharacter c in UnityEngine.Object.FindObjectsByType<SushiCharacter>(FindObjectsSortMode.None))
            {
                if (c == player)
                {
                    continue;
                }
                c.Input = null;
                if (k < offsets.Length)
                {
                    c.Respawn(p + offsets[k] + Vector3.up * 0.2f, 180f); // 플레이어 쪽을 봐요
                }
                c.KnockedDown += v => Debug.Log(string.Format("SKILLSHOT_KNOCK t={0:0.00} {1} v={2}", Time.time - s_t0, c.name, v));
                k++;
            }
            cam.Distance = 4.6f;
            cam.Pitch = 20f;
            cam.Yaw = 0f;
            cam.SnapToTarget();
        }

        private static void Capture(Camera cam, string file)
        {
            if (s_rt == null)
            {
                s_rt = new RenderTexture(Width, Height, 24);
                s_tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            }
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            cam.targetTexture = s_rt;
            cam.Render();
            RenderTexture.active = s_rt;
            s_tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            s_tex.Apply();
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            File.WriteAllBytes(file, s_tex.EncodeToJPG(88));
        }

        private static string Arg(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }
            return fallback;
        }
    }
}
