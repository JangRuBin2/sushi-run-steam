// 스팀 연결 — 게임이 시작될 때 스팀 클라이언트에 붙고, 끝날 때 떼요.
// 스팀이 꺼져 있거나 없으면 그냥 혼자 플레이로 넘어가요 (Online == false).
// 지금은 초기화와 내 닉네임 읽기까지만. 친구 방·네트워크는 2단계에서.
using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
using System;
using Steamworks;
#endif

namespace SushiRun.Runtime
{
    public sealed class SteamSession : MonoBehaviour
    {
        // 개발용 테스트 앱(Spacewar). 본인 App ID가 나오면 이 숫자와 프로젝트 루트 steam_appid.txt를 같이 바꿔요.
        public const uint AppId = 480;

        /// <summary>스팀에 붙어 있는지. false면 스팀 기능을 부르지 않아요.</summary>
        public static bool Online { get; private set; }

        /// <summary>내 스팀 닉네임 (스팀에 안 붙었으면 빈 문자열).</summary>
        public static string PersonaName { get; private set; } = "";

        private static SteamSession _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Online = false;
            PersonaName = "";
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            // 배치 모드(스크린샷·검증)에서는 스팀을 건드리지 않아요
            if (Application.isBatchMode || _instance != null) return;
            GameObject go = new GameObject("SteamSession");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SteamSession>();
        }

#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
        private void Awake()
        {
            try
            {
                if (!Packsize.Test() || !DllCheck.Test())
                {
                    Debug.LogWarning("[Steam] Steamworks.NET 바이너리가 이 플랫폼과 맞지 않아요. 스팀 없이 진행해요.");
                    return;
                }
#if UNITY_STANDALONE_OSX
                // Mac: Finder로 실행하면 작업 폴더가 앱 밖이라 steam_appid.txt를 못 찾아요.
                // 스팀 API는 환경 변수 SteamAppId도 읽어서, 스팀이 실행한 게 아니면 여기서 넣어요 (개발용 480).
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamAppId")))
                {
                    Environment.SetEnvironmentVariable("SteamAppId", AppId.ToString());
                }
#endif
                Online = SteamAPI.Init();
            }
            catch (DllNotFoundException e)
            {
                Debug.LogWarning("[Steam] steam_api 라이브러리를 찾지 못했어요. 스팀 없이 진행해요.\n" + e.Message);
                return;
            }

            if (!Online)
            {
                Debug.Log("[Steam] 스팀에 붙지 못했어요 (스팀이 꺼져 있거나 steam_appid.txt 없음). 스팀 없이 진행해요.");
                return;
            }

            PersonaName = SteamFriends.GetPersonaName();
            Debug.Log("[Steam] 연결됨: " + PersonaName + " (" + SteamUser.GetSteamID().m_SteamID + "), app " + SteamUtils.GetAppID().m_AppId);
        }

        private void Update()
        {
            if (Online) SteamAPI.RunCallbacks();
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            _instance = null;
            if (!Online) return;
            Online = false;
            PersonaName = "";
            SteamAPI.Shutdown();
        }
#endif
    }
}
