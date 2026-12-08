// 플레이 화면 캡처 — 배치 모드(창 없이)로 게임을 실제로 돌리면서 프레임을 연속으로 찍어요. 사용법: docs/ASSET-PIPELINE.md
//   Unity.exe -batchmode -projectPath <프로젝트> -executeMethod SushiRun.Editor.PlayShot.Run
//       -shotDir <폴더> -level SinkRace -seconds 20 -logFile <로그>
// 사람 입력이 없어서 플레이어는 서 있고, 카메라는 가장 앞선 봇을 따라가요. 화면 글씨(OnGUI)는 안 찍혀요.
// 초당 10장(frame_0000.jpg ...)이 나오고, 끝나면 로그에 PLAYSHOT_DONE.
// 스킬 모드 확인: -roomMode Skill -forceSkills → 봇이 맞힐 상대가 보이면 쿨다운이 끝나는 대로 스킬을 써요. 로그에 PLAYSHOT_SKILL·PLAYSHOT_KNOCK.
using System;
using System.IO;
using SushiRun.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SushiRun.Editor
{
    [InitializeOnLoad]
    public static class PlayShot
    {
        private const string DirKey = "SushiRun.PlayShot.Dir";
        private const string SecondsKey = "SushiRun.PlayShot.Seconds";
        private const string ShotsKey = "SushiRun.PlayShot.Shots"; // 스크립트가 다시 로드돼도 번호가 이어지게
        private const string ForceSkillsKey = "SushiRun.PlayShot.ForceSkills";
        private const int Fps = 30;       // 게임 시간 기준 (실제 속도와 무관하게 일정)
        private const int EveryNth = 3;   // 3프레임마다 1장 = 초당 10장
        private const int Width = 960;
        private const int Height = 540;

        private static bool s_started;
        private static int s_startFrame;
        private static int s_shots;
        private static float s_nextRetarget;
        private static RenderTexture s_rt;
        private static Texture2D s_tex;

        static PlayShot()
        {
            // 플레이 모드에 들어가면 스크립트가 다시 로드돼요. 진행 중이면 다시 붙어요.
            if (!string.IsNullOrEmpty(SessionState.GetString(DirKey, "")))
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
        }

        public static void Run()
        {
            string dir = Arg("-shotDir", "shots");
            string level = Arg("-level", "SinkRace");
            float seconds = float.Parse(Arg("-seconds", "20"), System.Globalization.CultureInfo.InvariantCulture);
            Directory.CreateDirectory(dir);
            SessionState.SetString(DirKey, dir);
            SessionState.SetFloat(SecondsKey, seconds);
            SessionState.SetInt(ShotsKey, 0);
            SessionState.SetBool(ForceSkillsKey, HasArg("-forceSkills"));

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var proto = new GameObject("FeelPrototype").AddComponent<FeelPrototype>();
            proto.StartLevel = (FeelPrototype.LevelKind)Enum.Parse(typeof(FeelPrototype.LevelKind), level, true);
            proto.ShowHelp = false;
            proto.RoomMode = (SushiRun.Core.Combat.MatchMode)Enum.Parse(typeof(SushiRun.Core.Combat.MatchMode), Arg("-roomMode", "Normal"), true);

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
            if (!s_started)
            {
                s_started = true;
                // 캐시가 없는 첫 실행에서는 플레이 도중 스크립트 재컴파일이 끝나 재로드가 걸려요 (게임 상태가 끊김). 끝날 때까지 막아요.
                EditorApplication.LockReloadAssemblies();
                Time.captureFramerate = Fps;
                s_startFrame = Time.frameCount;
                s_shots = SessionState.GetInt(ShotsKey, 0);
                s_startFrame -= s_shots * EveryNth;
                s_nextRetarget = 0f;
                Debug.Log("PLAYSHOT_START t=" + Time.time + " shots=" + s_shots);
                HookLogs();
                return;
            }
            if (SessionState.GetBool(ForceSkillsKey, false))
            {
                foreach (SkillAbility s in UnityEngine.Object.FindObjectsByType<SkillAbility>(FindObjectsSortMode.None))
                {
                    if (s.GetComponent<WanderBot>() != null && s.CanUseNow && s.WouldHitSomeone())
                    {
                        s.TryUse();
                    }
                }
            }
            var cam = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
            if (cam == null || cam.Cam == null)
            {
                return;
            }
            if (cam.Target == null || cam.Target.IsDespawned || Time.time >= s_nextRetarget)
            {
                SushiCharacter lead = LeadingBot();
                if (lead != null && lead != cam.Target)
                {
                    cam.SetTarget(lead);
                    cam.SnapToTarget(); // 벽을 뚫고 훑어 가지 않게 바로 옮겨요
                }
                s_nextRetarget = Time.time + 4f;
            }

            int frame = Time.frameCount - s_startFrame;
            if (frame / EveryNth >= s_shots)
            {
                Capture(cam.Cam, Path.Combine(SessionState.GetString(DirKey, "shots"), "frame_" + s_shots.ToString("0000") + ".jpg"));
                s_shots++;
                SessionState.SetInt(ShotsKey, s_shots);
            }
            if (Time.time >= SessionState.GetFloat(SecondsKey, 20f))
            {
                SessionState.EraseString(DirKey);
                Debug.Log("PLAYSHOT_DONE frames=" + s_shots);
                EditorApplication.Exit(0);
            }
        }

        /// <summary>스킬 사용·넘어짐을 로그로 (스킬이 실제로 맞는지 숫자로 확인).</summary>
        private static void HookLogs()
        {
            foreach (SushiCharacter c in UnityEngine.Object.FindObjectsByType<SushiCharacter>(FindObjectsSortMode.None))
            {
                SushiCharacter ch = c;
                ch.KnockedDown += v => Debug.Log(string.Format("PLAYSHOT_KNOCK t={0:0.00} {1} v={2}", Time.time, ch.name, v));
                SkillAbility s = ch.GetComponent<SkillAbility>();
                if (s != null)
                {
                    Debug.Log("PLAYSHOT_ASSIGN " + ch.name + " " + s.Kind);
                    s.Used += k => Debug.Log(string.Format("PLAYSHOT_SKILL t={0:0.00} {1} {2}", Time.time, ch.name, k));
                }
            }
        }

        /// <summary>플레이어가 아닌 캐릭터 중 가장 앞(+Z)에 있는 봇. 떨어지는 중·탈락한 봇은 빼요 (카메라가 맵 밑으로 따라가요).</summary>
        private static SushiCharacter LeadingBot()
        {
            var game = UnityEngine.Object.FindFirstObjectByType<FeelPrototype>();
            SushiCharacter player = game != null ? game.PlayerCharacter : null;
            SushiCharacter best = null;
            foreach (SushiCharacter c in UnityEngine.Object.FindObjectsByType<SushiCharacter>(FindObjectsSortMode.None))
            {
                if (c == player || c.IsDespawned || !c.IsGrounded)
                {
                    continue;
                }
                if (best == null || c.transform.position.z > best.transform.position.z)
                {
                    best = c;
                }
            }
            return best;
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

        private static bool HasArg(string name)
        {
            return Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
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
