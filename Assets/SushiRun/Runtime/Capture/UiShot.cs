// UI 확인용 자동 캡처 (빌드에서). 화면을 차례로 열어 PNG로 저장하고 꺼요.
//   SushiRun.exe -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -ui-shot <폴더>
//   SushiRun.exe ... -ui-shot-at <폴더> 12,20,30     켜고 나서 몇 초 뒤의 화면 (한 판 도중 확인용)
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class UiShot : MonoBehaviour
    {
        private string _dir;
        private string _times;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                bool at = args[i] == "-ui-shot-at" && i + 2 < args.Length;
                if (args[i] == "-ui-shot" || at)
                {
                    Application.runInBackground = true;
                    var s = new GameObject("UiShot").AddComponent<UiShot>();
                    s._dir = args[i + 1];
                    s._times = at ? args[i + 2] : null;
                    Directory.CreateDirectory(s._dir);
                    return;
                }
            }
        }

        private IEnumerator Start()
        {
            if (_times != null)
            {
                foreach (string t in _times.Split(','))
                {
                    float at = float.Parse(t, CultureInfo.InvariantCulture);
                    while (Time.realtimeSinceStartup < at)
                    {
                        yield return null;
                    }
                    yield return Save("at_" + t);
                }
                yield break;
            }
            var game = FindAnyObjectByType<FeelPrototype>();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Save("title");
            foreach (FeelPrototype.Menu m in new[] { FeelPrototype.Menu.Net, FeelPrototype.Menu.Maps, FeelPrototype.Menu.Settings, FeelPrototype.Menu.Help, FeelPrototype.Menu.Pause, FeelPrototype.Menu.Tuning })
            {
                bool fromTitle = m == FeelPrototype.Menu.Net || m == FeelPrototype.Menu.Maps || m == FeelPrototype.Menu.Settings;
                game.OpenFrom(m, fromTitle ? FeelPrototype.Menu.Title : FeelPrototype.Menu.None);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Save(m.ToString().ToLowerInvariant());
                for (int t = 1; t < 4 && (m == FeelPrototype.Menu.Settings || m == FeelPrototype.Menu.Help); t++)
                {
                    game.HelpTab = t;
                    FindAnyObjectByType<SettingsMenu>().Tab = t;
                    yield return new WaitForSecondsRealtime(0.2f);
                    yield return Save(m.ToString().ToLowerInvariant() + t);
                }
                game.HelpTab = 0;
            }
            game.EnterGame();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Save("hud");
            game.Net.Session.HostLocal((byte)game.CurrentKind, 7795);
            yield return new WaitForSecondsRealtime(1.5f);
            game.OpenFrom(FeelPrototype.Menu.Net, FeelPrototype.Menu.None);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Save("room");
            Application.Quit();
        }

        private IEnumerator Save(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
