// 맵 확인용 스크린샷 — Unity를 창 없이(배치 모드) 실행해 맵을 만들고 몇 장 찍어요. 사용법: docs/ASSET-PIPELINE.md
//   Unity.exe -batchmode -projectPath <프로젝트> -executeMethod SushiRun.Editor.MapShot.Sink -shotDir <폴더> -logFile <로그>
// 컴파일 오류가 있으면 로그에 error CS가 남고 사진이 안 나와요. 끝나면 로그에 MAPSHOT_DONE.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SushiRun.Runtime;

namespace SushiRun.Editor
{
    public static class MapShot
    {
        public static void Sink()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            SinkRaceLevel lvl = NewScene().AddComponent<SinkRaceLevel>();
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 6f, -9f), new Vector3(0f, 0f, 22f), Path.Combine(dir, "sink_start.png"));
            Shot(new Vector3(8f, 8f, 44f), new Vector3(0f, 0.5f, 57f), Path.Combine(dir, "sink_sponges.png"));
            Shot(new Vector3(-7f, 7f, 70f), new Vector3(0f, 0f, 90f), Path.Combine(dir, "sink_cups.png"));
            Shot(new Vector3(0f, 5f, 98f), new Vector3(0f, 1f, 118f), Path.Combine(dir, "sink_finish.png"));
            Shot(new Vector3(-30f, 45f, -20f), new Vector3(0f, 0f, 60f), Path.Combine(dir, "sink_overview.png"));
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        public static void Space()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            SpaceRaceLevel lvl = NewScene().AddComponent<SpaceRaceLevel>();
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 6f, -9f), new Vector3(0f, 0f, 24f), Path.Combine(dir, "space_start.png"));
            Shot(new Vector3(9f, 9f, 32f), new Vector3(0f, 0f, 55f), Path.Combine(dir, "space_rails.png"));
            Shot(new Vector3(-8f, 8f, 80f), new Vector3(0f, 0f, 100f), Path.Combine(dir, "space_meteors.png"));
            Shot(new Vector3(0f, 5f, 106f), new Vector3(0f, 1.5f, 126f), Path.Combine(dir, "space_finish.png"));
            Shot(new Vector3(-35f, 45f, -15f), new Vector3(0f, 0f, 65f), Path.Combine(dir, "space_overview.png"));
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        public static void Cooker()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            RiceCookerLevel lvl = NewScene().AddComponent<RiceCookerLevel>();
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 9f, -16f), new Vector3(0f, 0f, 0f), Path.Combine(dir, "cooker_front.png"));
            Shot(new Vector3(-5f, 4f, -7f), new Vector3(3f, 0.5f, 3f), Path.Combine(dir, "cooker_close.png"));
            Shot(new Vector3(-25f, 22f, -25f), new Vector3(0f, -3f, 0f), Path.Combine(dir, "cooker_overview.png"));
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        public static void Garden()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            TeaGardenLevel lvl = NewScene().AddComponent<TeaGardenLevel>();
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 10f, -20f), new Vector3(0f, 0f, 0f), Path.Combine(dir, "garden_front.png"));
            Shot(new Vector3(-6f, 4f, -8f), new Vector3(1f, 0.8f, 1f), Path.Combine(dir, "garden_close.png"));
            Shot(new Vector3(-28f, 26f, -28f), new Vector3(0f, -2f, 0f), Path.Combine(dir, "garden_overview.png"));
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        public static void FishMarket()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            FishMarketLevel lvl = NewScene().AddComponent<FishMarketLevel>();
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 10f, -17f), new Vector3(0f, 0f, 0f), Path.Combine(dir, "fish_front.png"));
            Shot(new Vector3(-26f, 24f, -26f), new Vector3(0f, -2f, 0f), Path.Combine(dir, "fish_overview.png"));
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        public static void Onsen()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            OnsenLevel lvl = NewScene().AddComponent<OnsenLevel>();
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 9f, -15f), new Vector3(0f, 1.5f, 0f), Path.Combine(dir, "onsen_front.png"));
            Shot(new Vector3(-22f, 20f, -22f), new Vector3(0f, 1f, 0f), Path.Combine(dir, "onsen_overview.png"));
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        /// <summary>2차 레이스 맵 5개 (간장 늪·라멘 급류·디저트 냉장고·방방 미로·등불 다리)를 한 번에. 맵마다 4장.</summary>
        public static void Races2()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            RaceShots(NewScene().AddComponent<SoySwampLevel>(), dir, "soy");
            RaceShots(NewScene().AddComponent<RamenRapidsLevel>(), dir, "ramen");
            RaceShots(NewScene().AddComponent<DessertFridgeLevel>(), dir, "dessert");
            RaceShots(NewScene().AddComponent<BouncyCastleLevel>(), dir, "bouncy");
            RaceShots(NewScene().AddComponent<LanternBridgeLevel>(), dir, "lantern");
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        /// <summary>파도타기 맵: 출발·파도·범고래 만·청새치 해협·고래 소용돌이·전체.</summary>
        public static void Surf()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            PrototypeLevel lvl = NewScene().AddComponent<SurfRaceLevel>();
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 6f, -9f), new Vector3(0f, 0f, 22f), Path.Combine(dir, "surf_start.png"));
            Shot(new Vector3(9f, 7f, 20f), new Vector3(0f, 0f, 40f), Path.Combine(dir, "surf_waves.png"));
            Shot(new Vector3(-10f, 9f, 50f), new Vector3(0f, 0f, 70f), Path.Combine(dir, "surf_orca.png"));
            Shot(new Vector3(10f, 8f, 90f), new Vector3(0f, 0.5f, 105f), Path.Combine(dir, "surf_marlin.png"));
            Shot(new Vector3(0f, 14f, 112f), new Vector3(0f, 0f, 136f), Path.Combine(dir, "surf_whale.png"));
            Shot(new Vector3(-40f, 50f, -20f), new Vector3(0f, 0f, 75f), Path.Combine(dir, "surf_overview.png"));
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        /// <summary>광고판 확인: 맵 15개를 광고판과 함께 만들어, 달리는 눈높이에서 찍어요 (레이스 3장, 생존·결승 2장). -only ShariFight,RiceCooker 로 일부만.</summary>
        public static void Ads()
        {
            string dir = Arg("-shotDir", "shots");
            Directory.CreateDirectory(dir);
            Ad<RotatingBeltLevel>(dir, FeelPrototype.LevelKind.RotatingBelt);
            Ad<SinkRaceLevel>(dir, FeelPrototype.LevelKind.SinkRace);
            Ad<SpaceRaceLevel>(dir, FeelPrototype.LevelKind.SpaceRace);
            Ad<SoySwampLevel>(dir, FeelPrototype.LevelKind.SoySwamp);
            Ad<RamenRapidsLevel>(dir, FeelPrototype.LevelKind.RamenRapids);
            Ad<DessertFridgeLevel>(dir, FeelPrototype.LevelKind.DessertFridge);
            Ad<BouncyCastleLevel>(dir, FeelPrototype.LevelKind.BouncyCastle);
            Ad<LanternBridgeLevel>(dir, FeelPrototype.LevelKind.LanternBridge);
            Ad<SurfRaceLevel>(dir, FeelPrototype.LevelKind.SurfRace);
            Ad<RiceCookerLevel>(dir, FeelPrototype.LevelKind.RiceCooker);
            Ad<FishMarketLevel>(dir, FeelPrototype.LevelKind.FishMarket);
            Ad<ShariFightLevel>(dir, FeelPrototype.LevelKind.ShariFight);
            Ad<SkewerShowdownLevel>(dir, FeelPrototype.LevelKind.SkewerShowdown);
            Ad<TeaGardenLevel>(dir, FeelPrototype.LevelKind.TeaGarden);
            Ad<OnsenLevel>(dir, FeelPrototype.LevelKind.Onsen);
            Debug.Log("MAPSHOT_DONE");
            EditorApplication.Exit(0);
        }

        private static void Ad<T>(string dir, FeelPrototype.LevelKind kind) where T : PrototypeLevel
        {
            string only = Arg("-only", "");
            if (only.Length > 0 && !only.Contains(kind.ToString()))
            {
                return;
            }
            PrototypeLevel lvl = NewScene().AddComponent<T>();
            lvl.Build();
            AdBoards.Place(lvl, kind);
            PlaceCharacters(lvl);
            string file = Path.Combine(dir, "ads_" + kind);
            if (System.Array.IndexOf(MatchDirector.Races, kind) >= 0)
            {
                Shot(new Vector3(0f, 4f, 4f), new Vector3(0f, 2f, 24f), file + "_1.png");
                Shot(new Vector3(0f, 4f, 36f), new Vector3(0f, 2f, 56f), file + "_2.png");
                Shot(new Vector3(0f, 4f, 70f), new Vector3(0f, 2f, 90f), file + "_3.png");
            }
            else
            {
                Shot(new Vector3(-3f, 4f, -9f), new Vector3(3f, 2f, 5f), file + "_1.png");
                Shot(new Vector3(0f, 4f, 9f), new Vector3(0f, 2f, -5f), file + "_2.png");
            }
        }

        private static void RaceShots(PrototypeLevel lvl, string dir, string prefix)
        {
            lvl.Build();
            PlaceCharacters(lvl);
            Shot(new Vector3(0f, 6f, -9f), new Vector3(0f, 0f, 22f), Path.Combine(dir, prefix + "_start.png"));
            Shot(new Vector3(9f, 9f, 30f), new Vector3(0f, 0.5f, 50f), Path.Combine(dir, prefix + "_mid1.png"));
            Shot(new Vector3(-9f, 9f, 64f), new Vector3(0f, 0.5f, 86f), Path.Combine(dir, prefix + "_mid2.png"));
            Shot(new Vector3(-34f, 46f, -18f), new Vector3(0f, 0f, 60f), Path.Combine(dir, prefix + "_overview.png"));
        }

        private static string Arg(string name, string fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }
            return fallback;
        }

        /// <summary>빈 씬 + 해 하나, 레벨을 붙일 오브젝트를 돌려줘요.</summary>
        private static GameObject NewScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            return new GameObject("Level");
        }

        /// <summary>크기 비교용 캐릭터 (출발점 4명).</summary>
        private static void PlaceCharacters(PrototypeLevel lvl)
        {
            SushiPalette[] pals = SushiPalette.BotPalettes;
            for (int i = 0; i < 4; i++)
            {
                var c = new GameObject("Char" + i);
                float yaw;
                c.transform.position = lvl.SpawnPoint(i, out yaw);
                Transform topping;
                SushiToyBuilder.Build(c.transform, pals[i % pals.Length], out topping);
            }
        }

        private static void Shot(Vector3 pos, Vector3 look, string file)
        {
            var cam = new GameObject("ShotCam").AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            cam.fieldOfView = 50f;
            cam.farClipPlane = 800f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(cam.gameObject);
        }
    }
}
