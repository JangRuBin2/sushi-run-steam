// 조작감 시제품 시작점 — 씬에 이 컴포넌트 하나만 두면 Start에서 전부 코드로 만들어요
// (맵·플레이어·봇·카메라·조명). 1/2 키로 맵을 다시 만들고, Tab으로 튜닝 패널(실행 중 슬라이더).
// 화면 글씨는 시제품용 OnGUI예요 (진짜 UI는 나중 단계).
using System.Collections.Generic;
using SushiRun.Core.Combat;
using SushiRun.Core.Motion;
using SushiRun.Core.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SushiRun.Runtime
{
    public sealed class FeelPrototype : MonoBehaviour
    {
        public enum LevelKind
        {
            RotatingBelt,
            SkewerShowdown,
            SinkRace,
            SpaceRace,
            RiceCooker,
            TeaGarden,
            FishMarket,
            Onsen,
            SoySwamp,
            RamenRapids,
            DessertFridge,
            BouncyCastle,
            LanternBridge,
            SurfRace,
            ShariFight,
        }

        public LevelKind StartLevel = LevelKind.RotatingBelt;

        [Tooltip("있으면 이 에셋의 값을 쓰고, 슬라이더로 바꾼 값도 여기에 들어가요 (프로필 저장 버튼으로 디스크에)")]
        public TuningProfile Profile;

        [Range(0, 6)]
        public int BotCount = 5;
        [Range(0f, 1f)] public float BotSkillBest = 0.9f;
        [Range(0f, 1f)] public float BotSkillWorst = 0.55f;
        [Tooltip("방해꾼 봇 수 (마지막 봇부터). 실력 단계는 그대로")]
        public int TroublemakerBots = 1;
        public float TroublemakerAttackChance = 1.2f;

        public bool ShowHelp = true;

        [Tooltip("방 설정: 일반(공격만) / 스킬(라운드마다 모두에게 스킬 하나를 무작위로). 실행 중에는 K로 바꿔요 (한 판 도중엔 못 바꿈)")]
        public MatchMode RoomMode = MatchMode.Normal;

        public SkillConfig Skill = new SkillConfig();

        // 네트워크(친구와 플레이) — NetPlay가 정해요. 혼자 플레이에서는 기본값 그대로
        [System.NonSerialized] public bool NoBots;
        [System.NonSerialized] public int PlayerSpawnIndex = 1;
        [System.NonSerialized] public SushiPalette? PlayerPaletteOverride;

        /// <summary>맵을 다시 만들 때마다 (네트워크가 원격 캐릭터를 다시 이어 붙여요).</summary>
        public event System.Action RunBuilt;

        public NetPlay Net { get; private set; }
        public SettingsMenu Settings { get; private set; }
        public LevelKind CurrentKind { get; private set; }

        // 프로필이 없을 때 쓰는 값
        private MoveTuning _localMove;
        private JellyTuning _localJelly;
        private AttackConfig _localAttack;
        private float _localGravity = 2.2f;

        private GameObject _runRoot;
        private PrototypeLevel _level;
        private SushiCharacter _player;
        private AttackAbility _playerAttack;
        private SkillAbility _playerSkill;
        private PlayerInputReader _input;
        private FollowCamera _cam;
        private Light _sun;
        private readonly List<SushiCharacter> _bots = new List<SushiCharacter>();
        private readonly List<int> _botIndex = new List<int>(); // _bots[k]가 몇 번 봇인지 (한 판 흐름에서 같은 봇을 이어 가요)

        public PrototypeLevel CurrentLevel => _level;
        public SushiCharacter PlayerCharacter => _player;
        public SkillKind PlayerSkill => _playerSkill != null ? _playerSkill.Kind : SkillKind.None;
        public int BotSlots => Mathf.Clamp(BotCount, 0, 6);

        /// <summary>한 판 흐름(MatchDirector)이 라운드 맵을 만들 때: 남은 봇만, 떨어지면 탈락·완주하면 빠지는 모드로.</summary>
        public void BuildRound(LevelKind kind, ICollection<int> bots)
        {
            Build(kind, bots, true);
        }

        /// <summary>자유 연습 (숫자 키와 같음).</summary>
        public void BuildFree(LevelKind kind)
        {
            Build(kind);
        }

        /// <summary>친구와 한 판에서 먼저 끝난 사람: 카메라만 친구를 따라가요 (다음 맵을 만들면 내 캐릭터로 돌아와요).</summary>
        public void Spectate(SushiCharacter target)
        {
            if (_cam != null && _cam.Target != target)
            {
                _cam.SetTarget(target);
            }
        }

        /// <summary>이 캐릭터가 몇 번 봇인지 (플레이어·모르는 캐릭터는 -1).</summary>
        public int BotIndexOf(SushiCharacter ch)
        {
            int k = _bots.IndexOf(ch);
            return k >= 0 ? _botIndex[k] : -1;
        }

        private bool _showTuning;
        private bool _helpOpen;
        private bool _titleOpen;
        private bool _pauseOpen;
        private bool _mapsOpen;
        private Menu _returnTo = Menu.None; // 시작 화면·Esc 메뉴에서 연 창을 닫으면 돌아갈 곳
        private Vector2 _mapsScroll;
        private Vector2 _helpScroll;
        private float _fps = 60f;
        private Vector2 _scroll;

        private MoveTuning Move => Profile != null ? Profile.Move : _localMove;
        private JellyTuning Jelly => Profile != null ? Profile.Jelly : _localJelly;
        private AttackConfig Attack => Profile != null ? Profile.Attack : _localAttack;

        private float Gravity
        {
            get => Profile != null ? Profile.GravityScale : _localGravity;
            set
            {
                if (Profile != null)
                {
                    Profile.GravityScale = value;
                }
                else
                {
                    _localGravity = value;
                }
            }
        }

        private void Awake()
        {
            _localMove = new MoveTuning();
            _localJelly = new JellyTuning();
            _localAttack = new AttackConfig();
            if (Profile != null)
            {
                // 예전 에셋에 빈 칸이 있으면 기본값으로
                if (Profile.Move == null)
                {
                    Profile.Move = new MoveTuning();
                }
                if (Profile.Jelly == null)
                {
                    Profile.Jelly = new JellyTuning();
                }
                if (Profile.Attack == null)
                {
                    Profile.Attack = new AttackConfig();
                }
            }
        }

        private void Start()
        {
            Time.fixedDeltaTime = 1f / 60f; // 물리 60Hz (보간으로 화면은 부드럽게)
            _sun = GreyboxKit.SetupLighting(_sun);
            _sun.transform.SetParent(transform, true);
            CreateCamera();
            Net = gameObject.AddComponent<NetPlay>();
            Net.Game = this;
            Settings = gameObject.AddComponent<SettingsMenu>();
            Build(StartLevel);
            // 시작 화면 — 창 없는 캡처 도구(배치 모드)·자동 접속 명령줄에서는 건너뛰어요
            if (!Application.isBatchMode && !HasNetCommandLine())
            {
                _titleOpen = true;
                UnlockCursor();
            }
        }

        private static bool HasNetCommandLine()
        {
            foreach (string a in System.Environment.GetCommandLineArgs())
            {
                if (a.StartsWith("-net-"))
                {
                    return true;
                }
            }
            return false;
        }

        private void CreateCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GreyboxKit.Sky;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 800f;
            cam.fieldOfView = 60f;
            _cam = cam.GetComponent<FollowCamera>();
            if (_cam == null)
            {
                _cam = cam.gameObject.AddComponent<FollowCamera>();
            }
        }

        private void Clear()
        {
            if (_runRoot != null)
            {
                _runRoot.SetActive(false); // OnDisable이 바로 불려 목록(SushiCharacter.All 등)에서 빠져요
                Destroy(_runRoot);
            }
            _runRoot = null;
            _level = null;
            _player = null;
            _playerAttack = null;
            _playerSkill = null;
            _input = null;
            _bots.Clear();
            _botIndex.Clear();
            AttackAbility.Book = new AttackBook();
            if (_cam != null)
            {
                _cam.LookInput = null;
                _cam.SetTarget(null);
            }
        }

        private void Build(LevelKind kind, ICollection<int> onlyBots = null, bool matchMode = false)
        {
            Clear();
            CurrentKind = kind;
            _runRoot = new GameObject("Run_" + kind);

            var levelGo = new GameObject(kind.ToString());
            levelGo.transform.SetParent(_runRoot.transform, false);
            if (kind == LevelKind.RotatingBelt)
            {
                _level = levelGo.AddComponent<RotatingBeltLevel>();
            }
            else if (kind == LevelKind.SinkRace)
            {
                _level = levelGo.AddComponent<SinkRaceLevel>();
            }
            else if (kind == LevelKind.SpaceRace)
            {
                _level = levelGo.AddComponent<SpaceRaceLevel>();
            }
            else if (kind == LevelKind.RiceCooker)
            {
                _level = levelGo.AddComponent<RiceCookerLevel>();
            }
            else if (kind == LevelKind.TeaGarden)
            {
                _level = levelGo.AddComponent<TeaGardenLevel>();
            }
            else if (kind == LevelKind.FishMarket)
            {
                _level = levelGo.AddComponent<FishMarketLevel>();
            }
            else if (kind == LevelKind.Onsen)
            {
                _level = levelGo.AddComponent<OnsenLevel>();
            }
            else if (kind == LevelKind.SoySwamp)
            {
                _level = levelGo.AddComponent<SoySwampLevel>();
            }
            else if (kind == LevelKind.RamenRapids)
            {
                _level = levelGo.AddComponent<RamenRapidsLevel>();
            }
            else if (kind == LevelKind.DessertFridge)
            {
                _level = levelGo.AddComponent<DessertFridgeLevel>();
            }
            else if (kind == LevelKind.BouncyCastle)
            {
                _level = levelGo.AddComponent<BouncyCastleLevel>();
            }
            else if (kind == LevelKind.LanternBridge)
            {
                _level = levelGo.AddComponent<LanternBridgeLevel>();
            }
            else if (kind == LevelKind.SurfRace)
            {
                _level = levelGo.AddComponent<SurfRaceLevel>();
            }
            else if (kind == LevelKind.ShariFight)
            {
                _level = levelGo.AddComponent<ShariFightLevel>();
            }
            else
            {
                _level = levelGo.AddComponent<SkewerShowdownLevel>();
            }
            _level.MatchMode = matchMode;
            _level.Build();
            AdBoards.Place(_level, kind);

            // 플레이어 (계란초밥) — 튜닝 객체를 그대로 써서 슬라이더가 바로 반영
            _player = CreateCharacter("Player", PlayerPaletteOverride ?? SushiPalette.Tamago, Move, Jelly);
            _playerAttack = _player.GetComponent<AttackAbility>();
            _playerSkill = _player.GetComponent<SkillAbility>();
            _input = _player.gameObject.AddComponent<PlayerInputReader>();
            _input.View = _cam;
            _player.Input = _input;
            _level.Player = _player;
            _level.Register(_player, PlayerSpawnIndex);

            // 봇 — 튜닝은 복사본 (슬라이더는 플레이어만)
            SushiPalette[] palettes = SushiPalette.BotPalettes;
            int botCount = NoBots ? 0 : Mathf.Clamp(BotCount, 0, 6);
            for (int i = 0; i < botCount; i++)
            {
                if (onlyBots != null && !onlyBots.Contains(i))
                {
                    continue; // 한 판 흐름: 앞 라운드에서 떨어진 봇은 안 나와요
                }
                SushiPalette p = palettes[i % palettes.Length];
                SushiCharacter bot = CreateCharacter("Bot" + (i + 1) + "_" + p.Name, p, Copy(Move), Copy(Jelly));
                var brain = bot.gameObject.AddComponent<WanderBot>();
                brain.Level = _level;
                // 실력은 고르게 나눠요 (Bot1 가장 잘함 → 마지막 봇 가장 못함): 측정할 때 봇마다 실력이 같게
                brain.Skill = botCount > 1 ? Mathf.Lerp(BotSkillBest, BotSkillWorst, i / (float)(botCount - 1)) : BotSkillBest;
                if (i >= botCount - Mathf.Clamp(TroublemakerBots, 0, botCount))
                {
                    brain.Troublemaker = true;
                    brain.AttackChancePerSecond = TroublemakerAttackChance;
                    bot.name += "_방해꾼";
                }
                bot.Input = brain;
                _level.Register(bot, i == 0 ? 0 : i + 1);
                _bots.Add(bot);
                _botIndex.Add(i);
            }

            AssignSkills();

            if (_cam != null)
            {
                _cam.LookInput = _input;
                _cam.SetTarget(_player);
            }

            RunBuilt?.Invoke();
        }

        /// <summary>맵을 만들 때마다(= 라운드 시작마다) 방 설정대로 스킬을 나눠요. 캐릭터·스킨과 상관없이 무작위.</summary>
        private void AssignSkills()
        {
            var ids = new List<int>();
            var abilities = new List<SkillAbility>();
            if (_player != null)
            {
                ids.Add(_player.Id);
                abilities.Add(_player.GetComponent<SkillAbility>());
            }
            foreach (SushiCharacter bot in _bots)
            {
                ids.Add(bot.Id);
                abilities.Add(bot.GetComponent<SkillAbility>());
            }
            Dictionary<int, SkillKind> given = SkillLogic.Assign(ids, RoomMode, Random.Range(int.MinValue, int.MaxValue));
            for (int i = 0; i < ids.Count; i++)
            {
                if (abilities[i] != null)
                {
                    abilities[i].SetKind(given[ids[i]]);
                }
            }
        }

        private SushiCharacter CreateCharacter(string name, SushiPalette palette, MoveTuning move, JellyTuning jelly)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_runRoot.transform, false);
            var ch = go.AddComponent<SushiCharacter>();
            ch.Tuning = move;
            ch.GravityScale = Gravity;
            ch.DisplayName = palette.Name;

            Transform topping;
            Transform visual = SushiToyBuilder.Build(go.transform, palette, out topping);
            ch.Visual = visual;

            var attack = go.AddComponent<AttackAbility>();
            attack.Config = Attack;

            var skill = go.AddComponent<SkillAbility>();
            skill.Config = Skill;

            var body = go.AddComponent<JellyBody>(); // AttackAbility 다음에 (Bind가 공격 이벤트도 구독)
            body.Tuning = jelly;
            body.Bind(ch, visual, topping);
            return ch;
        }

        /// <summary>네트워크: 다른 사람 캐릭터 (원격). 맵을 다시 만들어도 남도록 parent 아래에.</summary>
        public SushiCharacter CreateRemoteCharacter(string name, SushiPalette palette, Transform parent)
        {
            SushiCharacter ch = CreateCharacter(name, palette, Copy(Move), Copy(Jelly));
            ch.transform.SetParent(parent, false);
            ch.MakeRemote();
            return ch;
        }

        private static T Copy<T>(T source) where T : class, new()
        {
            if (source == null)
            {
                return new T();
            }
            return JsonUtility.FromJson<T>(JsonUtility.ToJson(source));
        }

        private void Update()
        {
            if (Time.unscaledDeltaTime > 0f)
            {
                _fps = Mathf.Lerp(_fps, 1f / Time.unscaledDeltaTime, 0.05f);
            }

            Keyboard kb = Keyboard.current;
            // 입력창(친구와 플레이의 주소·포트)에 글씨를 치는 중이면 게임 단축키를 막아요
            bool typing = GUIUtility.keyboardControl != 0;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (typing)
                    {
                        GUIUtility.keyboardControl = 0;
                    }
                    else
                    {
                        OnEscape();
                    }
                }
                else if (!typing && (OpenMenu == Menu.Title || OpenMenu == Menu.Pause))
                {
                    // 시작 화면·Esc 메뉴에서는 단축키 대신 버튼으로 (게임 단축키도 막아요)
                }
                else if (!typing)
                {
                    if (kb.oKey.wasPressedThisFrame)
                    {
                        ToggleMenu(Menu.Settings);
                    }
                    else if (kb.nKey.wasPressedThisFrame)
                    {
                        ToggleMenu(Menu.Net);
                    }
                    else if (kb.tabKey.wasPressedThisFrame)
                    {
                        ToggleMenu(Menu.Tuning);
                    }
                    else if (kb.hKey.wasPressedThisFrame)
                    {
                        ToggleMenu(Menu.Help);
                    }
                    else if (OpenMenu == Menu.None)
                    {
                        GameHotkeys(kb);
                    }
                }
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.selectButton.wasPressedThisFrame)
                {
                    ToggleMenu(Menu.Tuning);
                }
                if (pad.startButton.wasPressedThisFrame && OpenMenu == Menu.None && _level != null && _player != null)
                {
                    _level.ForceRespawn(_player);
                }
            }

            // 시작 화면·Esc 메뉴에서 연 창(설정·친구와 플레이 등)을 닫으면 그 화면으로 돌아가요
            if (_returnTo != Menu.None && OpenMenu == Menu.None)
            {
                Menu back = _returnTo;
                _returnTo = Menu.None;
                if (back == Menu.Title && !(Net != null && Net.Online))
                {
                    _titleOpen = true;
                }
                else if (back == Menu.Pause)
                {
                    _pauseOpen = true;
                }
            }

            Mouse mouse = Mouse.current;
            bool menuOpen = OpenMenu != Menu.None;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !menuOpen && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (_player != null)
            {
                _player.GravityScale = Gravity;
            }
            if (_input != null)
            {
                // 메뉴(설정·친구와 플레이·튜닝·도움말)가 열려 있으면 캐릭터 조작을 막아요 (맵을 다시 만들어도 매 프레임 맞춤)
                _input.InputEnabled = !menuOpen;
            }
        }

        /// <summary>숫자·F 키로 맵 고르기: 혼자면 바로, 친구와 플레이 중이면 NetPlay가 맡아요 (방장만 바꿈).</summary>
        private void RequestLevel(LevelKind kind)
        {
            if (Net != null && Net.InterceptLevelRequest(kind))
            {
                return;
            }
            Build(kind);
        }

        private void ToggleRoomMode()
        {
            MatchDirector director = GetComponent<MatchDirector>();
            if (director != null && director.Active)
            {
                return; // 방 설정은 한 판 도중에 못 바꿔요
            }
            if (Net != null && Net.Online)
            {
                Net.Notice("친구와 플레이 중에는 일반 모드만 돼요 (스킬은 다음 단계)");
                return;
            }
            RoomMode = RoomMode == MatchMode.Skill ? MatchMode.Normal : MatchMode.Skill;
            AssignSkills(); // 지금 맵에서 바로 써 볼 수 있게
        }

        /// <summary>한 번에 하나만 열리는 창.</summary>
        public enum Menu
        {
            None,
            Settings,
            Net,
            Tuning,
            Help,
            Maps,  // 맵 고르기 · 한 판
            Pause, // Esc 메뉴
            Title, // 시작 화면
        }

        /// <summary>지금 열린 창 (없으면 None).</summary>
        public Menu OpenMenu
        {
            get
            {
                if (Settings != null && Settings.IsOpen)
                {
                    return Menu.Settings;
                }
                if (Net != null && Net.PanelOpen)
                {
                    return Menu.Net;
                }
                if (_showTuning)
                {
                    return Menu.Tuning;
                }
                if (_helpOpen)
                {
                    return Menu.Help;
                }
                if (_mapsOpen)
                {
                    return Menu.Maps;
                }
                if (_pauseOpen)
                {
                    return Menu.Pause;
                }
                return _titleOpen ? Menu.Title : Menu.None;
            }
        }

        /// <summary>시작 화면·Esc 메뉴의 버튼으로 창 열기 — 닫으면 그 화면으로 돌아와요.</summary>
        public void OpenFrom(Menu menu, Menu returnTo)
        {
            CloseAllMenus();
            ShowMenu(menu);
            _returnTo = returnTo;
        }

        /// <summary>게임으로 들어가기 — 모든 창을 닫고 돌아갈 곳도 지워요 (맵 시작·방 게임 시작).</summary>
        public void EnterGame()
        {
            _returnTo = Menu.None;
            CloseAllMenus();
        }

        /// <summary>창 열기/닫기 — 다른 창은 닫아요 (겹치면 글씨가 섞여 읽을 수 없어요).</summary>
        public void ToggleMenu(Menu menu)
        {
            bool wasOpen = OpenMenu == menu;
            Menu back = _returnTo;
            CloseAllMenus();
            _returnTo = wasOpen ? back : Menu.None; // 단축키로 닫으면 원래 화면으로, 새로 열면 게임으로
            if (wasOpen)
            {
                return;
            }
            ShowMenu(menu);
        }

        private void ShowMenu(Menu menu)
        {
            switch (menu)
            {
                case Menu.Settings:
                    Settings.Open();
                    break;
                case Menu.Net:
                    Net.SetPanel(true);
                    break;
                case Menu.Tuning:
                    _showTuning = true;
                    break;
                case Menu.Help:
                    _helpOpen = true;
                    _helpScroll = Vector2.zero;
                    break;
                case Menu.Maps:
                    _mapsOpen = true;
                    _mapsScroll = Vector2.zero;
                    break;
                case Menu.Pause:
                    _pauseOpen = true;
                    break;
                case Menu.Title:
                    _titleOpen = true;
                    break;
            }
            UnlockCursor();
            if (_input != null)
            {
                _input.ClearPresses();
            }
        }

        private void CloseAllMenus()
        {
            _titleOpen = false;
            _pauseOpen = false;
            _mapsOpen = false;
            if (Settings != null && Settings.IsOpen)
            {
                Settings.Close();
            }
            if (Net != null && Net.PanelOpen)
            {
                Net.SetPanel(false);
            }
            _showTuning = false;
            _helpOpen = false;
            GUIUtility.keyboardControl = 0;
        }

        /// <summary>Esc: 게임 중이면 Esc 메뉴, 창이 열려 있으면 닫기(연 화면으로 돌아감), Esc 메뉴면 게임으로. 시작 화면에서는 그대로.</summary>
        private void OnEscape()
        {
            Menu open = OpenMenu;
            if (open == Menu.None)
            {
                ShowMenu(Menu.Pause);
            }
            else if (open == Menu.Pause)
            {
                EnterGame();
            }
            else if (open != Menu.Title)
            {
                Menu back = _returnTo;
                CloseAllMenus();
                _returnTo = back;
            }
        }

        /// <summary>혼자 한 판 (레이스 → 생존 → 결승, 봇과 함께).</summary>
        private void StartSoloMatch()
        {
            if (Net != null && Net.Online)
            {
                Net.Match.HostStart(); // 친구와 한 판 (방장만)
                return;
            }
            MatchDirector director = GetComponent<MatchDirector>();
            if (director == null)
            {
                director = gameObject.AddComponent<MatchDirector>();
            }
            director.Game = this;
            director.StartMatch();
        }

        /// <summary>맵 고르기 창·로비에서: 혼자면 한 판을 멈추고 그 맵으로, 방장이면 모두 같이.</summary>
        public void PickMap(LevelKind kind)
        {
            if (!(Net != null && Net.Online))
            {
                MatchDirector director = GetComponent<MatchDirector>();
                if (director != null && director.Active)
                {
                    director.Stop();
                }
            }
            RequestLevel(kind);
        }

        /// <summary>Esc 메뉴의 "메인 화면으로": 한 판·방을 그만두고 시작 화면.</summary>
        private void GoToTitle()
        {
            MatchDirector director = GetComponent<MatchDirector>();
            if (director != null && director.Active)
            {
                director.Stop();
                Build(CurrentKind);
            }
            if (Net != null && Net.Online)
            {
                Net.LeaveRoom();
            }
            EnterGame();
            ShowMenu(Menu.Title);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>창이 모두 닫혀 있을 때만 받는 게임 단축키 (맵·한 판·방 모드·체크포인트).</summary>
        private void GameHotkeys(Keyboard kb)
        {
            for (int i = 0; i < DigitMaps.Length; i++)
            {
                if (kb[DigitKeys[i]].wasPressedThisFrame)
                {
                    RequestLevel(DigitMaps[i]);
                    return;
                }
            }
            for (int i = 0; i < FKeyMaps.Length; i++)
            {
                if (kb[FKeys[i]].wasPressedThisFrame)
                {
                    RequestLevel(FKeyMaps[i]);
                    return;
                }
            }
            if (kb.mKey.wasPressedThisFrame)
            {
                // 한 판 흐름: 레이스 → 생존 → 결승 (봇과 함께, 통과 인원은 RoundRules)
                StartSoloMatch();
            }
            if (kb.rKey.wasPressedThisFrame && _level != null && _player != null)
            {
                _level.ForceRespawn(_player);
            }
            if (kb.kKey.wasPressedThisFrame)
            {
                ToggleRoomMode();
            }
        }

        private static readonly Key[] DigitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };
        private static readonly LevelKind[] DigitMaps =
        {
            LevelKind.RotatingBelt, LevelKind.SkewerShowdown, LevelKind.SinkRace, LevelKind.SpaceRace,
            LevelKind.RiceCooker, LevelKind.TeaGarden, LevelKind.FishMarket, LevelKind.Onsen,
        };
        private static readonly Key[] FKeys = { Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7 };
        private static readonly LevelKind[] FKeyMaps =
        {
            LevelKind.SoySwamp, LevelKind.RamenRapids, LevelKind.DessertFridge, LevelKind.BouncyCastle,
            LevelKind.LanternBridge, LevelKind.SurfRace, LevelKind.ShariFight,
        };

        /// <summary>맵 고르기 창·로비 순서 (도움말 목록과 같은 순서).</summary>
        public static readonly LevelKind[] MenuMaps =
        {
            LevelKind.RotatingBelt, LevelKind.SkewerShowdown, LevelKind.SinkRace, LevelKind.SpaceRace,
            LevelKind.RiceCooker, LevelKind.TeaGarden, LevelKind.FishMarket, LevelKind.Onsen,
            LevelKind.SoySwamp, LevelKind.RamenRapids, LevelKind.DessertFridge, LevelKind.BouncyCastle,
            LevelKind.LanternBridge, LevelKind.SurfRace, LevelKind.ShariFight,
        };

        public static string MapName(LevelKind kind)
        {
            int i = System.Array.IndexOf(MenuMaps, kind);
            return i >= 0 ? MapKeys[i, 1] : kind.ToString();
        }

        /// <summary>도움말 창의 맵 목록 (키, 이름).</summary>
        private static readonly string[,] MapKeys =
        {
            { "1", "회전 벨트" }, { "2", "꼬치 쇼다운" }, { "3", "설거지통" }, { "4", "우주" }, { "5", "밥솥" },
            { "6", "찻잎 정원" }, { "7", "수산시장" }, { "8", "온천탕" }, { "F1", "간장 늪" }, { "F2", "라멘 급류" },
            { "F3", "디저트 냉장고" }, { "F4", "방방 미로" }, { "F5", "등불 다리" }, { "F6", "파도타기" }, { "F7", "샤리싸움" },
        };

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable()
        {
            UnlockCursor();
        }

        // ───────────── 화면 글씨 (시제품 OnGUI) ─────────────

        private static string ModeName(MotorMode mode)
        {
            switch (mode)
            {
                case MotorMode.Diving:
                    return "다이브";
                case MotorMode.Prone:
                    return "엎드림";
                case MotorMode.Down:
                    return "넘어짐";
                case MotorMode.GettingUp:
                    return "일어나는 중";
                default:
                    return "달리기";
            }
        }

        private void OnGUI()
        {
            UiKit.Ensure();
            GUI.depth = 5; // 창 뒤 배경을 여기서 그려서 다른 창(설정·친구와 플레이)보다 뒤
            Vector2 size = UiKit.BeginScaled();
            float w = size.x;
            float h = size.y;
            Menu open = OpenMenu;

            // 가운데 큰 글씨 (떨어짐·탈락·완주) — 창이 열려 있으면 숨겨요
            bool matchOut = Net != null && Net.Online && _level != null && _level.IsOut(_player); // NetMatch가 결과를 보여 줘요
            if (_level != null && open == Menu.None && !matchOut)
            {
                string center = _level.CenterText(_player);
                if (!string.IsNullOrEmpty(center))
                {
                    UiKit.ShadowLabel(new Rect(0f, h * 0.28f, w, 200f), center, UiKit.Big);
                }
            }

            // 큰 창(설정·친구와 플레이·도움말)이 열려 있으면 HUD는 그리지 않아요 — 글씨가 겹치지 않게
            if (open == Menu.Settings || open == Menu.Net || open == Menu.Help || open == Menu.Maps || open == Menu.Pause || open == Menu.Title)
            {
                if (open != Menu.Title)
                {
                    if (_returnTo == Menu.Title)
                    {
                        DrawTitleArt(w, h); // 시작 화면에서 연 창은 뒤에 시작 화면 그림
                    }
                    Dim(w, h, 0.45f);
                }
                if (open == Menu.Help)
                {
                    DrawHelp(w, h);
                }
                else if (open == Menu.Maps)
                {
                    DrawMaps(w, h);
                }
                else if (open == Menu.Pause)
                {
                    DrawPause(w, h);
                }
                else if (open == Menu.Title)
                {
                    DrawTitle(w, h);
                }
                return;
            }

            DrawStatus(w);
            if (open == Menu.Tuning)
            {
                DrawTuning(w, h);
            }
            else if (ShowHelp)
            {
                DrawHintBar(w, h);
            }
        }

        /// <summary>왼쪽 위: 맵 이름·기록 + 공격·스킬 상태.</summary>
        private void DrawStatus(float w)
        {
            if (_level == null)
            {
                return;
            }
            GUILayout.BeginArea(new Rect(12f, 12f, Mathf.Min(400f, w - 24f), 400f));
            GUILayout.BeginVertical(UiKit.Card);
            string status = _level.StatusText(_player);
            int nl = status.IndexOf('\n');
            string title = nl >= 0 ? status.Substring(0, nl) : status;
            string rest = nl >= 0 ? status.Substring(nl + 1) : "";
            GUILayout.Label(title, UiKit.HudTitle);
            if (rest.Length > 0)
            {
                GUILayout.Label(rest, UiKit.HudSub);
            }
            if (_player != null)
            {
                string line = "";
                if (_playerAttack != null)
                {
                    float cd = _playerAttack.CooldownRemaining;
                    line = cd > 0f ? string.Format("공격 {0:0.0}초", cd) : "<color=" + UiKit.HudGood + ">공격 준비</color> " + UiKit.KeyText("F", "");
                }
                if (_playerSkill != null && _playerSkill.HasSkill)
                {
                    float scd = _playerSkill.CooldownRemaining;
                    string sname = SkillAbility.NameOf(_playerSkill.Kind);
                    line += "   " + (scd > 0f ? string.Format("{0} {1:0.0}초", sname, scd) : "<color=" + UiKit.HudGood + ">" + sname + "</color> " + UiKit.KeyText("Q", ""));
                }
                if (RoomMode == MatchMode.Skill)
                {
                    line += "   <color=" + UiKit.HudYellow + ">스킬 모드</color>";
                }
                if (line.Length > 0)
                {
                    GUILayout.Label(line, UiKit.HudBody);
                }
            }
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        /// <summary>아래 왼쪽: 꼭 필요한 조작만 두 줄 (전체는 H 도움말).</summary>
        private void DrawHintBar(float w, float h)
        {
            string l1 = UiKit.KeyText("WASD", "이동") + "   " + UiKit.KeyText("Space", "점프") + "   " + UiKit.KeyText("Shift", "다이브") + "   " + UiKit.KeyText("F", "공격") + "   " + UiKit.KeyText("R", "체크포인트");
            string l2 = UiKit.KeyText("Esc", "메뉴 (친구와 플레이 · 맵 고르기 · 설정)") + "   " + UiKit.KeyText("H", "도움말");
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                l2 += "   <color=" + UiKit.HudSoft + ">화면 클릭 = 마우스 시점</color>";
            }
            float bw = Mathf.Min(620f, w - 24f);
            GUILayout.BeginArea(new Rect(12f, h - 92f, bw, 84f));
            GUILayout.FlexibleSpace();
            GUILayout.BeginVertical(UiKit.Card);
            GUILayout.Label(l1, UiKit.HudSub);
            GUILayout.Label(l2, UiKit.HudSub);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        // ───────────── 시작 화면 · Esc 메뉴 · 맵 고르기 ─────────────

        private Texture2D _titleBg;
        private Texture2D _titleLogo;
        private readonly Dictionary<LevelKind, Texture2D> _thumbs = new Dictionary<LevelKind, Texture2D>();

        private static void Dim(float w, float h, float alpha)
        {
            Color c = GUI.color;
            GUI.color = new Color(0.13f, 0.06f, 0.03f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = c;
        }

        private void DrawTitleArt(float w, float h)
        {
            if (_titleBg == null)
            {
                _titleBg = Resources.Load<Texture2D>("Title/title_bg"); // Codex 그림 (원본 C:\hobby\_assets\sushi-run-key-art)
                _titleLogo = Resources.Load<Texture2D>("Title/logo_ko");
            }
            if (_titleBg != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, w, h), _titleBg, ScaleMode.ScaleAndCrop); // 화면 비율이 달라도 꽉 채움
            }
            else
            {
                Dim(w, h, 0.45f);
            }
        }

        /// <summary>시작 화면: 혼자 연습 · 한 판 · 친구와 하기 · 설정 · 종료. 그림 속 초밥들을 가리지 않게 가운데 위쪽에만 놓아요.</summary>
        private void DrawTitle(float w, float h)
        {
            DrawTitleArt(w, h);
            float top = h * 0.035f;
            float logoH = h * 0.25f;
            if (_titleLogo != null)
            {
                GUI.DrawTexture(new Rect(0f, top, w, logoH), _titleLogo, ScaleMode.ScaleToFit);
            }
            else
            {
                UiKit.ShadowLabel(new Rect(0f, top, w, logoH), "스시런", UiKit.Big);
            }

            float bw = Mathf.Min(430f, w - 24f);
            float x = (w - bw) * 0.5f;
            float y = top + logoH + h * 0.02f;
            if (GUI.Button(new Rect(x, y, bw, 72f), "친구와 하기", UiKit.BigPrimary))
            {
                OpenFrom(Menu.Net, Menu.Title);
            }
            y += 80f;
            if (GUI.Button(new Rect(x, y, bw, 58f), "혼자 하기 (봇과 한 판)", UiKit.BigButton))
            {
                EnterGame();
                StartSoloMatch();
            }
            y += 66f;
            if (GUI.Button(new Rect(x, y, bw, 58f), "연습 (맵 고르기)", UiKit.BigButton))
            {
                OpenFrom(Menu.Maps, Menu.Title);
            }

            // 덜 쓰는 것은 구석으로
            if (GUI.Button(new Rect(w - 268f, h - 62f, 104f, 44f), "설정", UiKit.Button))
            {
                OpenFrom(Menu.Settings, Menu.Title);
            }
            if (GUI.Button(new Rect(w - 156f, h - 62f, 138f, 44f), "게임 종료", UiKit.Button))
            {
                Quit();
            }
            string steam = SteamSession.Online ? "스팀: " + SteamSession.PersonaName : "<color=" + UiKit.HudWarn + ">스팀 꺼짐</color> — 친구와 하려면 스팀을 켜고 게임을 다시 실행하세요";
            float sw = Mathf.Min(UiKit.Pill.CalcSize(new GUIContent(steam)).x, w - 300f);
            UiKit.PillLabel(new Rect(18f, h - 58f, sw, 40f), steam);
        }

        /// <summary>Esc 메뉴. 게임은 멈추지 않아요 (친구와 플레이 중에도 같은 메뉴).</summary>
        private void DrawPause(float w, float h)
        {
            bool online = Net != null && Net.Online;
            UiKit.BeginPanel(w, h, 400f, 476f, "메뉴", false);
            GUILayout.Label(MapName(CurrentKind) + (online ? " · 친구와 플레이 중" : ""), UiKit.Center);
            GUILayout.Space(6f);
            if (GUILayout.Button("계속하기  (Esc)", UiKit.BigPrimary))
            {
                EnterGame();
            }
            GUILayout.Space(6f);
            if (GUILayout.Button(online ? "방 · 친구 초대" : "친구와 플레이", UiKit.Button))
            {
                OpenFrom(Menu.Net, Menu.Pause);
            }
            if (GUILayout.Button("맵 고르기", UiKit.Button))
            {
                OpenFrom(Menu.Maps, Menu.Pause);
            }
            if (GUILayout.Button("설정", UiKit.Button))
            {
                OpenFrom(Menu.Settings, Menu.Pause);
            }
            if (GUILayout.Button("도움말 · 조작법", UiKit.Button))
            {
                OpenFrom(Menu.Help, Menu.Pause);
            }
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(online ? "방 나가고 메인 화면으로" : "메인 화면으로", UiKit.Button))
            {
                GoToTitle();
            }
            GUILayout.Space(8f);
            if (GUILayout.Button("게임 종료", UiKit.Button, GUILayout.Width(112f)))
            {
                Quit();
            }
            GUILayout.EndHorizontal();
            UiKit.EndPanel();
        }

        private static string RoundName(LevelKind kind, out Color color)
        {
            if (System.Array.IndexOf(MatchDirector.Races, kind) >= 0)
            {
                color = new Color(0.16f, 0.47f, 0.86f);
                return "레이스";
            }
            if (System.Array.IndexOf(MatchDirector.Survivals, kind) >= 0)
            {
                color = new Color(0.12f, 0.58f, 0.33f);
                return "생존";
            }
            color = new Color(0.86f, 0.30f, 0.20f);
            return "결승";
        }

        public Texture2D MapThumb(LevelKind kind)
        {
            Texture2D tex;
            if (!_thumbs.TryGetValue(kind, out tex))
            {
                tex = Resources.Load<Texture2D>("MapThumbs/" + kind);
                _thumbs[kind] = tex;
            }
            return tex;
        }

        private bool MapCard(LevelKind kind, float cw, float ch)
        {
            Rect r = GUILayoutUtility.GetRect(cw, ch, GUILayout.Width(cw), GUILayout.Height(ch));
            bool hit = GUI.Button(r, GUIContent.none, kind == CurrentKind ? UiKit.MapCardOn : UiKit.MapCard);
            Texture2D tex = MapThumb(kind);
            const float pad = 6f;
            const float nameH = 34f;
            if (tex != null)
            {
                UiKit.RoundImage(new Rect(r.x + pad, r.y + pad, r.width - pad * 2f, r.height - nameH - pad), tex, 13f);
            }
            Color tag;
            string round = RoundName(kind, out tag);
            var tr = new Rect(r.x + pad + 7f, r.y + pad + 7f, 58f, 25f);
            UiKit.RoundFill(tr, tag, 12f);
            GUI.Label(tr, "<size=14><color=#FFFFFF>" + round + "</color></size>", UiKit.Center);
            GUI.Label(new Rect(r.x, r.yMax - nameH, r.width, nameH), MapName(kind), UiKit.Center);
            return hit;
        }

        private void DrawMaps(float w, float h)
        {
            bool online = Net != null && Net.Online;
            bool canPick = !online || Net.Session.IsServer;
            float pw = Mathf.Min(1060f, w - 40f);
            const float gap = 12f;
            int cols = pw > 900f ? 5 : pw > 640f ? 4 : 3;
            int rows = (MenuMaps.Length + cols - 1) / cols;
            float cw = Mathf.Floor((pw - 60f - gap * (cols - 1)) / cols);
            float ch = Mathf.Round(cw * 0.56f) + 40f;
            float need = canPick ? (online ? 116f : 172f) + rows * (ch + gap) : 130f;
            float ph = Mathf.Min(need, h - 60f);
            if (ph < need)
            {
                cw -= Mathf.Ceil(16f / cols); // 스크롤 막대 자리
            }
            bool close = UiKit.BeginPanel(w, h, pw, ph, "맵 고르기", true);
            if (!canPick)
            {
                GUILayout.Label("친구와 플레이 중에는 방장이 맵을 골라요.", UiKit.Body);
            }
            else
            {
                if (!online)
                {
                    GUILayout.Space(4f);
                    if (GUILayout.Button("봇과 한 판 하기 (레이스 → 생존 → 결승)", UiKit.Primary))
                    {
                        EnterGame();
                        StartSoloMatch();
                    }
                }
                GUILayout.Label(online ? "방 맵 (모두 같이 바뀌어요)" : "연습할 맵", UiKit.Section);
                _mapsScroll = GUILayout.BeginScrollView(_mapsScroll, false, false);
                for (int i = 0; i < MenuMaps.Length; i += cols)
                {
                    GUILayout.BeginHorizontal();
                    for (int c = 0; c < cols && i + c < MenuMaps.Length; c++)
                    {
                        if (c > 0)
                        {
                            GUILayout.Space(gap);
                        }
                        LevelKind kind = MenuMaps[i + c];
                        if (MapCard(kind, cw, ch))
                        {
                            EnterGame();
                            PickMap(kind);
                        }
                    }
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.Space(gap);
                }
                GUILayout.EndScrollView();
            }
            UiKit.EndPanel();
            if (close)
            {
                Menu back = _returnTo;
                CloseAllMenus();
                _returnTo = back;
            }
        }

        /// <summary>H: 전체 조작법 · 맵 목록.</summary>
        private void DrawHelp(float w, float h)
        {
            bool close = UiKit.BeginPanel(w, h, 760f, 580f, "도움말", true);
            int tab = UiKit.Tabs(HelpTab, HelpTabs);
            GUILayout.Space(10f);
            _helpScroll = GUILayout.BeginScrollView(_helpScroll, false, false);
            switch (HelpTab)
            {
                case 0:
                    HelpRow("WASD · 방향키", "이동");
                    HelpRow("마우스", "시점 (화면을 클릭하면 잠기고, Esc로 풀어요)");
                    HelpRow("Space", "점프");
                    HelpRow("Shift · E", "다이브");
                    HelpRow("F", "공격 (샤리싸움에서는 밥풀 던지기)");
                    HelpRow("Q", "스킬 (스킬 모드일 때)");
                    HelpRow("R", "체크포인트로 돌아가기");
                    break;
                case 1:
                    HelpRow("M", "한 판 (혼자면 봇과, 방에서는 친구와 · 방장만)");
                    HelpRow("N", "친구와 플레이");
                    HelpRow("O", "설정");
                    HelpRow("K", "방 모드 바꾸기 (일반 / 스킬)");
                    HelpRow("F12", "스크린샷");
                    HelpRow("Tab", "튜닝 패널 (개발용)");
                    HelpRow("Esc", "메뉴 열기 · 열린 창 닫기");
                    break;
                case 2:
                    DrawMapKeys();
                    break;
                default:
                    HelpRow("왼스틱 · 오른스틱", "이동 · 시점");
                    HelpRow("A · X", "점프 · 다이브");
                    HelpRow("LT · Y", "공격");
                    HelpRow("RB", "스킬");
                    HelpRow("Start · Select", "체크포인트 · 튜닝");
                    break;
            }
            GUILayout.EndScrollView();
            UiKit.EndPanel();
            if (tab != HelpTab)
            {
                HelpTab = tab;
                _helpScroll = Vector2.zero;
                GUIUtility.ExitGUI(); // 컨트롤 수가 바뀌니 이번 이벤트는 여기서 끝
            }
            if (close)
            {
                _helpOpen = false;
            }
        }

        public int HelpTab;
        private static readonly string[] HelpTabs = { "움직이기", "단축키", "맵 번호", "게임패드" };

        private void DrawMapKeys()
        {
            GUILayout.Label("혼자일 때나 방장일 때 누르면 그 맵으로 바로 가요.", UiKit.Sub);
            GUILayout.Space(4f);
            int rows = (MapKeys.GetLength(0) + 1) / 2;
            GUILayout.BeginHorizontal();
            for (int col = 0; col < 2; col++)
            {
                GUILayout.BeginVertical(GUILayout.Width(330f));
                for (int r = 0; r < rows; r++)
                {
                    int i = col * rows + r;
                    if (i < MapKeys.GetLength(0))
                    {
                        GUILayout.BeginHorizontal(GUILayout.Height(42f));
                        UiKit.KeyCaps(MapKeys[i, 0], 64f);
                        GUILayout.Label(MapKeys[i, 1], UiKit.RowLabel);
                        GUILayout.EndHorizontal();
                    }
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
        }

        private static void HelpRow(string key, string what)
        {
            GUILayout.BeginHorizontal(UiKit.Row);
            UiKit.KeyCaps(key, 210f);
            GUILayout.Label(what, UiKit.RowLabel);
            GUILayout.EndHorizontal();
        }

        private void DrawTuning(float w, float h)
        {
            float pw = Mathf.Min(420f, w - 24f);
            GUILayout.BeginArea(new Rect(w - pw - 12f, 12f, pw, h - 24f), UiKit.Panel);
            _scroll = GUILayout.BeginScrollView(_scroll, false, false);

            JellyTuning j = Jelly;
            MoveTuning m = Move;
            GUILayout.Label("튜닝 (개발용)", UiKit.Title);
            GUILayout.Label("플레이어에 바로 반영 · 봇은 시작할 때 값 · Tab/Esc 닫기", UiKit.Sub);
            if (_player != null)
            {
                Vector3 rv = _player.RelativeVelocity;
                float speed = new Vector2(rv.x, rv.z).magnitude;
                GUILayout.Label(string.Format("FPS {0:0} · {1} · {2} · {3:0.0} m/s",
                    _fps, ModeName(_player.Mode), _player.IsGrounded ? "땅" : "공중", speed), UiKit.Sub);
            }
            GUILayout.Label(Profile != null ? "프로필: " + Profile.name : "프로필 없음 (값이 저장되지 않아요)", UiKit.Sub);

            GUILayout.Label("쫀득 (JellyTuning)", UiKit.Section);
            j.SquashFrequency = Slider("SquashFrequency", j.SquashFrequency, 1f, 8f);
            j.SquashDamping = Slider("SquashDamping (낮을수록 출렁)", j.SquashDamping, 0.05f, 1f);
            j.LandKickPerSpeed = Slider("LandKickPerSpeed (착지 눌림)", j.LandKickPerSpeed, 0f, 2f);
            j.LeanPerAccel = Slider("LeanPerAccel (기울기)", j.LeanPerAccel, 0f, 4f);
            j.ToppingDamping = Slider("ToppingDamping (토핑 출렁)", j.ToppingDamping, 0.05f, 1f);

            GUILayout.Label("이동 (MoveTuning)", UiKit.Section);
            m.RunSpeed = Slider("RunSpeed", m.RunSpeed, 3f, 12f);
            m.JumpSpeed = Slider("JumpSpeed", m.JumpSpeed, 4f, 12f);
            m.DiveForwardSpeed = Slider("DiveForwardSpeed", m.DiveForwardSpeed, 4f, 16f);
            Gravity = Slider("GravityScale (중력 배율)", Gravity, 1f, 4f);

            GUILayout.Space(8f);
            if (GUILayout.Button("기본값으로", UiKit.Button))
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new JellyTuning()), j);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new MoveTuning()), m);
                Gravity = 2.2f;
            }
            if (GUILayout.Button("지금 값을 콘솔에 출력", UiKit.Button))
            {
                Debug.Log("[SushiRun] JellyTuning\n" + JsonUtility.ToJson(j, true));
                Debug.Log("[SushiRun] MoveTuning\n" + JsonUtility.ToJson(m, true) + "\nGravityScale " + Gravity);
            }
#if UNITY_EDITOR
            if (Profile != null)
            {
                if (GUILayout.Button("프로필 저장 (에셋 파일에 쓰기)", UiKit.Button))
                {
                    UnityEditor.EditorUtility.SetDirty(Profile);
                    UnityEditor.AssetDatabase.SaveAssetIfDirty(Profile);
                    Debug.Log("[SushiRun] 튜닝 프로필 저장: " + Profile.name);
                }
            }
            else
            {
                GUILayout.Label("메뉴 SushiRun → Create Tuning Profile로 에셋을 만들면 이 씬의 FeelPrototype에 연결돼요. 다시 Play하면 저장 버튼이 생겨요.", UiKit.Sub);
            }
#endif
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static float Slider(string label, float value, float min, float max)
        {
            GUILayout.Label(label, UiKit.Sub);
            GUILayout.BeginHorizontal(GUILayout.Height(42f));
            float v = UiKit.SliderBar(value, min, max, GUILayout.ExpandWidth(true));
            GUILayout.Label(v.ToString("0.00"), UiKit.Body, GUILayout.Width(56f));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
