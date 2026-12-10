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

        /// <summary>이 캐릭터가 몇 번 봇인지 (플레이어·모르는 캐릭터는 -1).</summary>
        public int BotIndexOf(SushiCharacter ch)
        {
            int k = _bots.IndexOf(ch);
            return k >= 0 ? _botIndex[k] : -1;
        }

        private bool _showTuning;
        private bool _helpOpen;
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
                        CloseTopMenu();
                    }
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
                return _helpOpen ? Menu.Help : Menu.None;
            }
        }

        /// <summary>창 열기/닫기 — 다른 창은 닫아요 (겹치면 글씨가 섞여 읽을 수 없어요).</summary>
        public void ToggleMenu(Menu menu)
        {
            bool wasOpen = OpenMenu == menu;
            CloseAllMenus();
            if (wasOpen)
            {
                return;
            }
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
            }
            UnlockCursor();
            if (_input != null)
            {
                _input.ClearPresses();
            }
        }

        private void CloseAllMenus()
        {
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

        /// <summary>Esc: 열린 창을 닫고, 없으면 마우스를 풀어요.</summary>
        private void CloseTopMenu()
        {
            if (OpenMenu != Menu.None)
            {
                CloseAllMenus();
            }
            else
            {
                UnlockCursor();
            }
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
                if (Net != null && Net.Online)
                {
                    Net.Notice("한 판(M)은 아직 혼자 플레이에서만 돼요");
                }
                else
                {
                    MatchDirector director = GetComponent<MatchDirector>();
                    if (director == null)
                    {
                        director = gameObject.AddComponent<MatchDirector>();
                    }
                    director.Game = this;
                    director.StartMatch();
                }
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
            Vector2 size = UiKit.BeginScaled();
            float w = size.x;
            float h = size.y;
            Menu open = OpenMenu;

            // 가운데 큰 글씨 (떨어짐·탈락·완주) — 창이 열려 있으면 숨겨요
            if (_level != null && open == Menu.None)
            {
                string center = _level.CenterText(_player);
                if (!string.IsNullOrEmpty(center))
                {
                    UiKit.ShadowLabel(new Rect(0f, h * 0.28f, w, 200f), center, UiKit.Big);
                }
            }

            // 큰 창(설정·친구와 플레이·도움말)이 열려 있으면 HUD는 그리지 않아요 — 글씨가 겹치지 않게
            if (open == Menu.Settings || open == Menu.Net || open == Menu.Help)
            {
                if (open == Menu.Help)
                {
                    DrawHelp(w, h);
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
            GUILayout.BeginArea(new Rect(12f, 12f, Mathf.Min(440f, w - 24f), 400f));
            GUILayout.BeginVertical(UiKit.Card);
            string status = _level.StatusText(_player);
            int nl = status.IndexOf('\n');
            string title = nl >= 0 ? status.Substring(0, nl) : status;
            string rest = nl >= 0 ? status.Substring(nl + 1) : "";
            GUILayout.Label("<b>" + title + "</b>", UiKit.Body);
            if (rest.Length > 0)
            {
                GUILayout.Label(rest, UiKit.Sub);
            }
            if (_player != null)
            {
                string line = "";
                if (_playerAttack != null)
                {
                    float cd = _playerAttack.CooldownRemaining;
                    line = cd > 0f ? string.Format("공격 {0:0.0}초", cd) : "<color=#8CEB8C>공격 준비</color> " + UiKit.KeyText("F", "");
                }
                if (_playerSkill != null && _playerSkill.HasSkill)
                {
                    float scd = _playerSkill.CooldownRemaining;
                    string sname = SkillAbility.NameOf(_playerSkill.Kind);
                    line += "   " + (scd > 0f ? string.Format("{0} {1:0.0}초", sname, scd) : "<color=#8CEB8C>" + sname + "</color> " + UiKit.KeyText("Q", ""));
                }
                if (RoomMode == MatchMode.Skill)
                {
                    line += "   <color=#FFBD4D>스킬 모드</color>";
                }
                if (line.Length > 0)
                {
                    GUILayout.Label(line, UiKit.Body);
                }
            }
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        /// <summary>아래 왼쪽: 꼭 필요한 조작만 두 줄 (전체는 H 도움말).</summary>
        private void DrawHintBar(float w, float h)
        {
            string l1 = UiKit.KeyText("WASD", "이동") + "   " + UiKit.KeyText("Space", "점프") + "   " + UiKit.KeyText("Shift", "다이브") + "   " + UiKit.KeyText("F", "공격") + "   " + UiKit.KeyText("R", "체크포인트");
            string l2 = UiKit.KeyText("H", "도움말 · 맵 고르기") + "   " + UiKit.KeyText("M", "한 판") + "   " + UiKit.KeyText("N", "친구와 플레이") + "   " + UiKit.KeyText("O", "설정");
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                l2 += "   <color=#C9BBA6>화면 클릭 = 마우스 시점</color>";
            }
            float bw = Mathf.Min(760f, w - 24f);
            GUILayout.BeginArea(new Rect(12f, h - 92f, bw, 84f));
            GUILayout.FlexibleSpace();
            GUILayout.BeginVertical(UiKit.Card);
            GUILayout.Label(l1, UiKit.Sub);
            GUILayout.Label(l2, UiKit.Sub);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        /// <summary>H: 전체 조작법 · 맵 목록.</summary>
        private void DrawHelp(float w, float h)
        {
            float pw = Mathf.Min(760f, w - 16f);
            GUILayout.BeginArea(new Rect((w - pw) * 0.5f, 8f, pw, h - 16f), UiKit.Panel);
            GUILayout.Label("도움말", UiKit.Title);
            _helpScroll = GUILayout.BeginScrollView(_helpScroll, false, false);

            GUILayout.Label("움직이기", UiKit.Section);
            HelpRow("WASD · 방향키", "이동");
            HelpRow("마우스", "시점 (화면을 클릭하면 잠기고, Esc로 풀어요)");
            HelpRow("Space", "점프");
            HelpRow("Shift · E", "다이브");
            HelpRow("F", "공격 (샤리싸움에서는 밥풀 던지기)");
            HelpRow("Q", "스킬 (스킬 모드일 때)");
            HelpRow("R", "체크포인트로 돌아가기");

            GUILayout.Label("맵 고르기 (혼자 · 방장)", UiKit.Section);
            int rows = (MapKeys.GetLength(0) + 1) / 2;
            GUILayout.BeginHorizontal();
            for (int col = 0; col < 2; col++)
            {
                GUILayout.BeginVertical(GUILayout.Width((pw - 60f) * 0.5f));
                for (int r = 0; r < rows; r++)
                {
                    int i = col * rows + r;
                    if (i < MapKeys.GetLength(0))
                    {
                        GUILayout.Label(UiKit.KeyText(MapKeys[i, 0], MapKeys[i, 1]), UiKit.Body);
                    }
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("메뉴", UiKit.Section);
            HelpRow("M", "한 판 (라운드 3개, 봇과 함께)");
            HelpRow("N", "친구와 플레이");
            HelpRow("O", "설정");
            HelpRow("K", "방 모드 바꾸기 (일반 / 스킬)");
            HelpRow("F12", "스크린샷");
            HelpRow("Tab", "튜닝 패널 (개발용)");
            HelpRow("Esc", "열린 창 닫기 · 마우스 풀기");

            GUILayout.Label("게임패드", UiKit.Section);
            HelpRow("왼스틱 · 오른스틱", "이동 · 시점");
            HelpRow("A · X", "점프 · 다이브");
            HelpRow("LT · Y", "공격");
            HelpRow("RB", "스킬");
            HelpRow("Start · Select", "체크포인트 · 튜닝");

            GUILayout.EndScrollView();
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("닫기  (H · Esc)", UiKit.Primary, GUILayout.MinWidth(200f)))
            {
                _helpOpen = false;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static void HelpRow(string key, string what)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(key, UiKit.Key, GUILayout.Width(190f));
            GUILayout.Label(what, UiKit.Body);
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
            GUILayout.BeginHorizontal();
            float v = GUILayout.HorizontalSlider(value, min, max, UiKit.Slider, UiKit.Thumb);
            GUILayout.Label(v.ToString("0.00"), UiKit.Body, GUILayout.Width(56f));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
