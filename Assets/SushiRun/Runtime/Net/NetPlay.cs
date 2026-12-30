// 친구와 플레이 (2단계 1차 시제품) — FeelPrototype과 NetSession을 이어요.
// · 방 화면 (시작 화면 "친구와 하기" · Esc 메뉴 · 오른쪽 위 버튼 · N 키): 방 만들기·친구 초대·친구 방 참가·게임 시작·나가기
// · 방장이 맵을 고르면 모두 같은 맵으로. 봇 없음, 일반 모드만, 한 판(레이스 → 생존 → 결승)은 NetMatch.
// · 내 캐릭터 상태를 초당 20번 보내고, 남의 캐릭터는 NetPuppet이 따라가요. 내 공격이 남을 맞히면 그 사람 PC가 넘어뜨려요.
// 명령줄 (자동 확인용): -net-host-local [포트] · -net-join-local <주소> [포트] · -net-quit-after <초>
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SushiRun.Runtime
{
    public sealed class NetPlay : MonoBehaviour
    {
        public const byte EventAttack = 100;
        public const byte EventThrow = 101; // 샤리싸움 밥풀

        [Tooltip("내 상태를 보내는 횟수 (초당)")]
        public float SendRate = 20f;

        [Tooltip("방장: 회전체 상태를 보내는 횟수 (초당)")]
        public float LevelSendRate = 4f;

        public FeelPrototype Game;

        public NetSession Session { get; private set; }
        public NetMatch Match { get; private set; }

        public bool Online => Session != null && Session.Active;
        public bool PanelOpen { get; private set; }

        private readonly Dictionary<int, NetPuppet> _puppets = new Dictionary<int, NetPuppet>();
        private int[] _rosterIds = new int[0];
        private string[] _rosterNames = new string[0];
        private int _mySlot = -1;
        private int _mapSeq;
        private Transform _puppetRoot;
        private float _sendTimer;
        private SushiCharacter _boundPlayer;
        private INetContinuous[] _syncs = new INetContinuous[0];
        private INetHazard[] _hazards = new INetHazard[0];
        private readonly List<float> _syncBuf = new List<float>();
        private float _levelTimer;
        private bool _clockSet;
        private AttackAbility _boundAttack;

        private string _notice = "";
        private float _noticeUntil;
        private string _address = "127.0.0.1";
        private string _portText = NetSession.DefaultPort.ToString();
        private List<NetSession.FriendRoom> _friendRooms = new List<NetSession.FriendRoom>();
        private float _friendRefreshAt;
        private float _quitAt = -1f;
        private int _statesReceived;
        private Vector2 _panelScroll;
        private GUIStyle _nameStyle;
        private FeelPrototype.LevelKind _lobbyMap;
        private bool _showLocal;
        private bool _seenFirstMap; // 참가자: 들어와서 받는 첫 맵은 방장의 지금 맵, 그다음부터가 "게임 시작"
        private System.Action _deferred; // 버튼 처리 중 화면 구성이 바뀌는 일은 다음 Update에서

        private static FeelPrototype.LevelKind StepMap(FeelPrototype.LevelKind kind, int step)
        {
            FeelPrototype.LevelKind[] maps = FeelPrototype.MenuMaps;
            int i = System.Array.IndexOf(maps, kind);
            i = ((i < 0 ? 0 : i) + step + maps.Length) % maps.Length;
            return maps[i];
        }

        // 자리별 색: 0 = 방장(계란), 그다음은 봇 색 순서
        private static SushiPalette PaletteForSlot(int slot)
        {
            if (slot <= 0)
            {
                return SushiPalette.Tamago;
            }
            SushiPalette[] p = SushiPalette.BotPalettes;
            return p[(slot - 1) % p.Length];
        }

        private void Awake()
        {
            Session = gameObject.AddComponent<NetSession>();
            Session.Connected += OnConnected;
            Session.Disconnected += OnDisconnected;
            Session.RosterReceived += OnRoster;
            Session.MapReceived += OnMap;
            Session.StateReceived += OnState;
            Session.EventReceived += OnEvent;
            Session.HitReceived += OnHit;
            Session.LevelReceived += OnLevel;
            Session.HazardReceived += OnHazard;
            NetHazards.Started += OnHazardStarted;
            ShariThrower.Thrown += OnMyThrow;
            SushiCharacter.RemoteHitRequested += OnRemoteHitRequested;
            Match = gameObject.AddComponent<NetMatch>();
            Match.Init(this);

            var root = new GameObject("NetPuppets");
            _puppetRoot = root.transform;
        }

        private void Start()
        {
            if (Game != null)
            {
                Game.RunBuilt += OnRunBuilt;
                OnRunBuilt();
            }
            ParseCommandLine();
        }

        private void OnDestroy()
        {
            SushiCharacter.RemoteHitRequested -= OnRemoteHitRequested;
            NetHazards.Started -= OnHazardStarted;
            ShariThrower.Thrown -= OnMyThrow;
            NetClock.Reset();
            if (Game != null)
            {
                Game.RunBuilt -= OnRunBuilt;
            }
            UnbindPlayer();
            if (_puppetRoot != null)
            {
                Destroy(_puppetRoot.gameObject);
            }
        }

        public void Notice(string text)
        {
            _notice = text;
            _noticeUntil = Time.unscaledTime + 3f;
        }

        /// <summary>FeelPrototype의 맵 키: 친구와 플레이 중이면 방장만 바꿔요. true면 FeelPrototype은 아무것도 안 해요.</summary>
        public bool InterceptLevelRequest(FeelPrototype.LevelKind kind)
        {
            if (!Online)
            {
                return false;
            }
            if (Session.IsServer && Match.Running)
            {
                Notice("한 판 도중에는 맵을 못 바꿔요 (방 화면에서 그만둘 수 있어요)");
            }
            else if (Session.IsServer)
            {
                Session.ServerSetMap((byte)kind);
            }
            else
            {
                Notice("맵은 방장이 골라요");
            }
            return true;
        }

        // ───────────── 연결 ─────────────

        /// <summary>방을 열거나 들어가기 전에: 한 판 도중이면 막고, 방 모드는 일반으로.</summary>
        private bool BeginOnline()
        {
            if (Game == null)
            {
                return false;
            }
            MatchDirector director = Game.GetComponent<MatchDirector>();
            if (director != null && director.Active)
            {
                Notice("한 판(M) 도중에는 방을 열거나 들어갈 수 없어요");
                return false;
            }
            if (director != null)
            {
                director.Stop(); // 끝난 한 판의 결과 글씨가 방에서도 남지 않게
            }
            Game.RoomMode = SushiRun.Core.Combat.MatchMode.Normal;
            return true;
        }

        private void OnConnected()
        {
            NetClock.Online = true;
            _seenFirstMap = false;
            Debug.Log("[Net] 접속 완료, 내 번호 #" + Session.LocalId);
            // 참가자: 스팀 초대를 수락해 들어오면 방 화면을 보여 줘요 (누가 있는지 · 방장이 시작하길 기다림)
            if (!Session.IsServer && Game != null && Game.OpenMenu != FeelPrototype.Menu.Net)
            {
                Game.OpenFrom(FeelPrototype.Menu.Net, FeelPrototype.Menu.None);
            }
        }

        /// <summary>방 나가기 (방 화면 버튼 · Esc 메뉴의 "메인 화면으로").</summary>
        public void LeaveRoom()
        {
            Session.Leave();
            OnDisconnected();
        }

        private void OnDisconnected()
        {
            foreach (NetPuppet p in _puppets.Values)
            {
                if (p != null)
                {
                    Destroy(p.gameObject);
                }
            }
            _puppets.Clear();
            _rosterIds = new int[0];
            _rosterNames = new string[0];
            _mySlot = -1;
            _mapSeq = 0;
            _clockSet = false;
            Match.ResetAll();
            NetClock.Reset(); // 혼자 플레이: 내 시계로
            if (Game != null && Game.NoBots)
            {
                Debug.Log("[Net] 연결 끝 → 혼자 플레이로 (" + Session.Status + ")");
                // 혼자 플레이로 돌아가요 (봇·내 색·출발 자리 원래대로)
                Game.NoBots = false;
                Game.PlayerSpawnIndex = 1;
                Game.PlayerPaletteOverride = null;
                Game.BuildFree(Game.CurrentKind);
            }
            if (!string.IsNullOrEmpty(Session.Status))
            {
                Notice(Session.Status);
            }
        }

        private void OnRoster(NetRosterMsg m)
        {
            _rosterIds = m.Ids ?? new int[0];
            _rosterNames = m.Names ?? new string[0];
            int me = Session.LocalId;
            var keep = new HashSet<int>();
            for (int slot = 0; slot < _rosterIds.Length; slot++)
            {
                int id = _rosterIds[slot];
                string name = slot < _rosterNames.Length ? _rosterNames[slot] : "?";
                if (id == me)
                {
                    _mySlot = slot;
                    if (Game != null)
                    {
                        Game.PlayerSpawnIndex = 1 + slot;
                        Game.PlayerPaletteOverride = PaletteForSlot(slot);
                    }
                    continue;
                }
                keep.Add(id);
                NetPuppet puppet;
                if (!_puppets.TryGetValue(id, out puppet) || puppet == null)
                {
                    _puppets[id] = CreatePuppet(id, name, slot);
                    Notice(name + " 님이 들어왔어요");
                }
            }
            var gone = new List<int>();
            foreach (KeyValuePair<int, NetPuppet> kv in _puppets)
            {
                if (!keep.Contains(kv.Key))
                {
                    gone.Add(kv.Key);
                }
            }
            foreach (int id in gone)
            {
                NetPuppet p = _puppets[id];
                if (p != null)
                {
                    Notice(p.DisplayName + " 님이 나갔어요");
                    Destroy(p.gameObject);
                }
                _puppets.Remove(id);
            }
        }

        private NetPuppet CreatePuppet(int id, string name, int slot)
        {
            SushiCharacter ch = Game.CreateRemoteCharacter("Net_" + id + "_" + name, PaletteForSlot(slot), _puppetRoot);
            ch.DisplayName = name;
            ch.Despawn(); // 첫 상태가 오면 보여요
            NetPuppet p = ch.gameObject.AddComponent<NetPuppet>();
            p.NetId = id;
            p.DisplayName = name;
            if (Game.CurrentLevel is SurfRaceLevel)
            {
                SurfBoard.Attach(ch); // 파도타기: 친구도 자기 토핑 보드 위에
            }
            return p;
        }

        private void OnMap(NetMapMsg m)
        {
            if (m.Seq == _mapSeq || Game == null)
            {
                return;
            }
            _mapSeq = m.Seq;
            NetClock.Follower = !Session.IsServer;
            if (!Session.IsServer)
            {
                UpdateClock(m.HostTime, true);
            }
            NetClock.LevelStart = m.StartTime; // 판 타이머·주기 장애물이 방장과 같은 순간부터
            Game.NoBots = true;
            bool newGame = m.Round == 0 || !Match.Running; // 한 판의 다음 라운드면 열어 둔 방 화면은 그대로
            if (m.Round > 0)
            {
                Game.BuildRound((FeelPrototype.LevelKind)m.Kind, new int[0]);
            }
            else
            {
                Game.BuildFree((FeelPrototype.LevelKind)m.Kind);
            }
            Match.OnMapBuilt(m);
            Debug.Log("[Net] 맵: " + (FeelPrototype.LevelKind)m.Kind);
            if (!Session.IsServer)
            {
                // 방장이 게임을 시작(맵 바꿈)하면 방 화면을 닫고 바로 플레이
                if (_seenFirstMap && PanelOpen && newGame)
                {
                    Game.EnterGame();
                }
                _seenFirstMap = true;
            }
        }

        /// <summary>방에 있는 친구의 캐릭터 (나·모르는 번호는 null).</summary>
        public SushiCharacter PuppetCharacter(int id)
        {
            NetPuppet p;
            return _puppets.TryGetValue(id, out p) && p != null ? p.Character : null;
        }

        public string NameOf(int id)
        {
            int i = System.Array.IndexOf(_rosterIds, id);
            return i >= 0 && i < _rosterNames.Length ? _rosterNames[i] : "?";
        }

        private void OnState(NetStateMsg m)
        {
            NetPuppet p;
            if (_puppets.TryGetValue(m.Id, out p) && p != null)
            {
                p.Push(m);
                _statesReceived++;
            }
        }

        private void OnEvent(NetEventMsg m)
        {
            NetPuppet p;
            if (m.Kind == EventThrow)
            {
                // 친구가 던진 밥풀: 내 PC에도 똑같이 날려요. 맞았는지는 내 PC가 내 캐릭터만 판정 (ShariBall은 등록된 캐릭터만 맞힘)
                var shari = Game != null ? Game.CurrentLevel as ShariFightLevel : null;
                if (shari != null && _puppets.TryGetValue(m.Id, out p) && p != null)
                {
                    ShariBall.Throw(shari, p.Character, m.Vec, Vector3.ClampMagnitude(m.Vec2, 40f), shari.Config);
                }
                return;
            }
            if (_puppets.TryGetValue(m.Id, out p) && p != null)
            {
                p.PlayEvent(m);
            }
        }

        private void OnHit(NetHitMsg m)
        {
            // 누가 나를 때렸어요 → 내 캐릭터를 넘어뜨려요 (내 PC가 내 캐릭터의 주인)
            SushiCharacter me = Game != null ? Game.PlayerCharacter : null;
            if (me != null && m.Target == Session.LocalId)
            {
                me.Knock(m.Vel, m.Stun);
            }
        }

        private void OnRemoteHitRequested(SushiCharacter target, Vector3 vel, float stun)
        {
            NetPuppet p = target != null ? target.GetComponent<NetPuppet>() : null;
            if (p != null && Online)
            {
                Session.SendHit(new NetHitMsg { Target = p.NetId, Vel = vel, Stun = stun });
            }
        }

        // ───────────── 내 캐릭터 → 보내기 ─────────────

        private void OnRunBuilt()
        {
            PrototypeLevel level = Game != null ? Game.CurrentLevel : null;
            _syncs = level != null ? level.GetComponentsInChildren<INetContinuous>(true) : new INetContinuous[0];
            _hazards = level != null ? level.GetComponentsInChildren<INetHazard>(true) : new INetHazard[0];
            bool surf = level is SurfRaceLevel;
            foreach (NetPuppet p in _puppets.Values)
            {
                if (p == null || p.Character == null)
                {
                    continue;
                }
                if (surf)
                {
                    SurfBoard.Attach(p.Character);
                }
                else
                {
                    SurfBoard.Detach(p.Character); // 친구 캐릭터는 맵이 바뀌어도 남아서 직접 떼요
                }
            }
            UnbindPlayer();
            _boundPlayer = Game != null ? Game.PlayerCharacter : null;
            if (_boundPlayer == null)
            {
                return;
            }
            _boundPlayer.Jumped += OnMyJumped;
            _boundPlayer.Landed += OnMyLanded;
            _boundPlayer.Dived += OnMyDived;
            _boundPlayer.KnockedDown += OnMyKnocked;
            _boundPlayer.GotUp += OnMyGotUp;
            _boundAttack = _boundPlayer.GetComponent<AttackAbility>();
            if (_boundAttack != null)
            {
                _boundAttack.Attacked += OnMyAttacked;
            }
        }

        private void UnbindPlayer()
        {
            if (_boundPlayer != null)
            {
                _boundPlayer.Jumped -= OnMyJumped;
                _boundPlayer.Landed -= OnMyLanded;
                _boundPlayer.Dived -= OnMyDived;
                _boundPlayer.KnockedDown -= OnMyKnocked;
                _boundPlayer.GotUp -= OnMyGotUp;
            }
            if (_boundAttack != null)
            {
                _boundAttack.Attacked -= OnMyAttacked;
            }
            _boundPlayer = null;
            _boundAttack = null;
        }

        private void SendMyEvent(byte kind, Vector3 vec, float value)
        {
            if (Online)
            {
                Session.SendEvent(new NetEventMsg { Kind = kind, Vec = vec, Value = value });
            }
        }

        private void OnMyJumped()
        {
            SendMyEvent(SushiCharacter.EventJumped, Vector3.zero, 0f);
        }

        private void OnMyLanded(float speed)
        {
            SendMyEvent(SushiCharacter.EventLanded, Vector3.zero, speed);
        }

        private void OnMyDived()
        {
            SendMyEvent(SushiCharacter.EventDived, Vector3.zero, 0f);
        }

        private void OnMyKnocked(Vector3 vel)
        {
            SendMyEvent(SushiCharacter.EventKnocked, vel, 0f);
        }

        private void OnMyGotUp()
        {
            SendMyEvent(SushiCharacter.EventGotUp, Vector3.zero, 0f);
        }

        private void OnMyThrow(SushiCharacter ch, Vector3 spawn, Vector3 vel)
        {
            if (Online && Game != null && ch == Game.PlayerCharacter)
            {
                Session.SendEvent(new NetEventMsg { Kind = EventThrow, Vec = spawn, Vec2 = vel });
            }
        }

        private void OnMyAttacked(int hits)
        {
            SendMyEvent(EventAttack, Vector3.zero, hits);
        }

        /// <summary>패널 열기/닫기 — N 키·Esc는 FeelPrototype이 처리해요 (다른 창과 겹치지 않게).</summary>
        public void SetPanel(bool open)
        {
            PanelOpen = open;
            if (open)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _friendRefreshAt = 0f;
                _panelScroll = Vector2.zero;
                if (Game != null)
                {
                    _lobbyMap = Game.CurrentKind;
                }
            }
        }

        private void Update()
        {
            if (_deferred != null)
            {
                System.Action run = _deferred;
                _deferred = null;
                run();
            }

            if (PanelOpen && !Online && Time.unscaledTime >= _friendRefreshAt)
            {
                _friendRooms = Session.FindFriendRooms();
                _friendRefreshAt = Time.unscaledTime + 2f;
            }

            if (Session.IsConnected && _mySlot >= 0)
            {
                _sendTimer -= Time.deltaTime;
                if (_sendTimer <= 0f)
                {
                    _sendTimer += 1f / Mathf.Max(1f, SendRate);
                    if (_sendTimer < 0f)
                    {
                        _sendTimer = 0f;
                    }
                    SendMyState();
                }
            }

            if (Session.IsServer && _syncs.Length > 0)
            {
                _levelTimer -= Time.deltaTime;
                if (_levelTimer <= 0f)
                {
                    _levelTimer = 1f / Mathf.Max(0.5f, LevelSendRate);
                    SendLevelState();
                }
            }

            if (_quitAt > 0f && Time.unscaledTime >= _quitAt)
            {
                Debug.Log("[Net] 자동 종료: 받은 상태 " + _statesReceived + "개, 원격 캐릭터 " + _puppets.Count + "명, 상태: " + Session.Status);
                _quitAt = -1f;
                Application.Quit();
            }
        }

        // ───────────── 장애물 (방장 → 참가자) ─────────────

        /// <summary>방장 시계 추정: 방장 시각 + 편도 지연 - 내 시각. 처음·크게 어긋나면 바로, 아니면 천천히.</summary>
        private void UpdateClock(float hostTime, bool hard)
        {
            float sample = hostTime + Session.RttSeconds * 0.5f - Time.time;
            if (!_clockSet || (hard && Mathf.Abs(sample - NetClock.Offset) > 0.25f))
            {
                NetClock.Offset = sample;
                _clockSet = true;
                return;
            }
            NetClock.Offset = Mathf.Lerp(NetClock.Offset, sample, 0.1f);
        }

        private int TotalSyncFloats()
        {
            int n = 0;
            for (int i = 0; i < _syncs.Length; i++)
            {
                n += _syncs[i].NetFloats; // 맵을 만들 때 정해지는 개수 (오브젝트가 없어져도 자리는 그대로)
            }
            return n;
        }

        private void SendLevelState()
        {
            _syncBuf.Clear();
            for (int i = 0; i < _syncs.Length; i++)
            {
                INetContinuous c = _syncs[i];
                if ((c as Object) != null)
                {
                    c.NetWrite(_syncBuf);
                }
                else
                {
                    for (int k = 0; k < c.NetFloats; k++)
                    {
                        _syncBuf.Add(0f);
                    }
                }
            }
            Session.ServerSendLevel(_syncBuf.ToArray());
        }

        private void OnLevel(NetLevelMsg m)
        {
            if (Session.IsServer || m.Seq != _mapSeq)
            {
                return; // 방장 자신 · 다른 맵 것
            }
            UpdateClock(m.HostTime, false);
            float[] d = m.Rotors;
            if (d == null || d.Length != TotalSyncFloats())
            {
                return; // 맵 구성이 다름 (버전이 다른 빌드?)
            }
            float latency = Mathf.Clamp(NetClock.Now - m.HostTime, 0f, 0.5f);
            int o = 0;
            for (int i = 0; i < _syncs.Length; i++)
            {
                INetContinuous c = _syncs[i];
                if ((c as Object) != null)
                {
                    c.NetRead(d, o, latency);
                }
                o += c.NetFloats;
            }
        }

        private void OnHazardStarted(INetHazard hazard, Vector4[] data)
        {
            if (!Session.IsServer)
            {
                return;
            }
            int index = System.Array.IndexOf(_hazards, hazard);
            if (index >= 0)
            {
                Session.ServerSendHazard(index, data);
            }
        }

        private void OnHazard(NetHazardMsg m)
        {
            if (Session.IsServer || m.Seq != _mapSeq || m.Index < 0 || m.Index >= _hazards.Length)
            {
                return;
            }
            INetHazard h = _hazards[m.Index];
            var mb = h as MonoBehaviour;
            if (mb != null && mb.isActiveAndEnabled)
            {
                h.NetStart(m.Data);
            }
        }

        private void SendMyState()
        {
            SushiCharacter me = Game != null ? Game.PlayerCharacter : null;
            if (me == null)
            {
                return;
            }
            Rigidbody rb = me.Body;
            byte flags = 0;
            if (me.IsGrounded)
            {
                flags |= 1;
            }
            if (me.IsDespawned)
            {
                flags |= 2;
            }
            Session.SendState(new NetStateMsg
            {
                Time = Time.fixedTime, // rb.position은 마지막 물리 틱 시점이라 그 시계로
                Pos = rb != null ? rb.position : me.transform.position,
                Vel = rb != null && !rb.isKinematic ? rb.linearVelocity : Vector3.zero,
                Yaw = me.FacingDeg,
                Mode = (byte)me.Mode,
                Flags = flags,
            });
        }

        // ───────────── 명령줄 (자동 확인) ─────────────

        private void ParseCommandLine()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "-net-host-local")
                {
                    if (BeginOnline())
                    {
                        Session.HostLocal((byte)Game.CurrentKind, ParsePort(args, i + 1));
                    }
                }
                else if (a == "-net-join-local" && i + 1 < args.Length)
                {
                    if (BeginOnline())
                    {
                        Session.JoinLocal(args[i + 1], ParsePort(args, i + 2));
                    }
                }
                else if (a == "-net-quit-after" && i + 1 < args.Length)
                {
                    float sec;
                    if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sec))
                    {
                        _quitAt = Time.unscaledTime + sec;
                    }
                }
            }
        }

        private static ushort ParsePort(string[] args, int index)
        {
            ushort port;
            if (index < args.Length && ushort.TryParse(args[index], out port))
            {
                return port;
            }
            return NetSession.DefaultPort;
        }

        // ───────────── 화면 (시제품 OnGUI) ─────────────

        private void OnGUI()
        {
            UiKit.Ensure();
            if (_nameStyle == null)
            {
                _nameStyle = new GUIStyle(UiKit.Outline) { fontSize = 16, wordWrap = false };
            }
            Vector2 size = UiKit.BeginScaled();
            float scale = GameSettings.GuiScale();
            float w = size.x;
            float h = size.y;

            if (Game == null || Game.OpenMenu == FeelPrototype.Menu.None || Game.OpenMenu == FeelPrototype.Menu.Tuning)
            {
                DrawNames(scale); // 창 위에 이름표가 겹치지 않게
            }

            if (Time.unscaledTime < _noticeUntil && !string.IsNullOrEmpty(_notice))
            {
                UiKit.PillLabel(new Rect(w * 0.5f - 300f, h - 150f, 600f, 40f), _notice);
            }

            // 게임 중 오른쪽 위: 친구와 플레이 버튼 (마우스가 잠겨 있으면 Esc로 풀고 눌러요)
            if (Game != null && Game.OpenMenu == FeelPrototype.Menu.None)
            {
                string label = Online
                    ? string.Format("친구와 플레이 {0}명 · {1} · 초대", _rosterIds.Length, Session.IsServer ? "방장" : "참가")
                    : "친구와 플레이 · 초대";
                if (GUI.Button(new Rect(w - 292f, 12f, 280f, 40f), label, UiKit.HudButton))
                {
                    Game.ToggleMenu(FeelPrototype.Menu.Net);
                }
            }

            if (PanelOpen)
            {
                DrawPanel(w, h);
            }
        }

        private void DrawNames(float scale)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            foreach (NetPuppet p in _puppets.Values)
            {
                if (p == null || p.Character == null || p.Character.IsDespawned)
                {
                    continue;
                }
                Vector3 sp = cam.WorldToScreenPoint(p.transform.position + Vector3.up * 1.6f);
                if (sp.z <= 0f)
                {
                    continue;
                }
                float x = sp.x / scale;
                float y = (Screen.height - sp.y) / scale;
                UiKit.ShadowLabel(new Rect(x - 100f, y - 14f, 200f, 28f), p.DisplayName, _nameStyle);
            }
        }

        private void DrawPanel(float w, float h)
        {
            if (UiKit.BeginPanel(w, h, Online ? 900f : 820f, Online ? 580f : _showLocal ? 500f : 352f, Online ? (Session.IsServer ? "내 방" : "친구 방") : "친구와 플레이", true))
            {
                _deferred = () => SetPanel(false);
            }
            if (!SteamSession.Online)
            {
                GUILayout.Label("<color=" + UiKit.TagWarn + ">스팀을 켠 뒤 게임을 다시 실행해야 친구와 할 수 있어요.</color>", UiKit.Body);
            }
            if (!string.IsNullOrEmpty(Session.Status) && Session.Status != "혼자 플레이")
            {
                GUILayout.Label(Session.Status, UiKit.Sub);
            }
            _panelScroll = GUILayout.BeginScrollView(_panelScroll, false, false);

            if (!Online)
            {
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(UiKit.Slot, GUILayout.Width(350f), GUILayout.Height(210f));
                GUILayout.Label("방 만들기", UiKit.Section);
                GUILayout.Label("방을 만들고 스팀 친구를 초대해요.\n초대받은 친구만 들어올 수 있어요.", UiKit.Sub);
                GUILayout.FlexibleSpace();
                GUI.enabled = SteamSession.Online;
                if (GUILayout.Button("방 만들기", UiKit.Primary))
                {
                    _deferred = () =>
                    {
                        if (BeginOnline())
                        {
                            _lobbyMap = Game.CurrentKind;
                            Session.HostSteam((byte)Game.CurrentKind);
                        }
                    };
                }
                GUI.enabled = true;
                GUILayout.EndVertical();
                GUILayout.Space(14f);
                GUILayout.BeginVertical(UiKit.Slot, GUILayout.Height(210f));
                GUILayout.Label("친구 방에 들어가기", UiKit.Section);
                if (_friendRooms.Count == 0)
                {
                    GUILayout.Label(SteamSession.Online
                        ? "지금 방을 연 친구가 없어요. 친구가 방을 만들면 여기에 보여요.\n친구가 보낸 스팀 초대를 수락해도 바로 들어가요."
                        : "스팀이 꺼져 있어서 볼 수 없어요", UiKit.Sub);
                }
                foreach (NetSession.FriendRoom room in _friendRooms)
                {
                    GUILayout.BeginHorizontal(UiKit.Row);
                    GUILayout.Label(room.Name + " 님의 방", UiKit.RowLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("참가", UiKit.Primary, GUILayout.Width(120f)))
                    {
                        ulong lobbyId = room.LobbyId;
                        _deferred = () =>
                        {
                            if (BeginOnline())
                            {
                                Session.JoinSteamLobby(lobbyId);
                            }
                        };
                    }
                    GUILayout.EndHorizontal();
                }

                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
                GUILayout.Space(8f);
                if (GUILayout.Button(_showLocal ? "테스트용 접속 닫기" : "테스트용: 스팀 없이 접속 (같은 PC·같은 공유기)", UiKit.Tab))
                {
                    _deferred = () => _showLocal = !_showLocal;
                }
            }
            if (!Online && _showLocal)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("주소", UiKit.Body, GUILayout.Width(50f));
                _address = GUILayout.TextField(_address, UiKit.Field, GUILayout.Width(200f));
                GUILayout.Label("포트", UiKit.Body, GUILayout.Width(50f));
                _portText = GUILayout.TextField(_portText, UiKit.Field, GUILayout.Width(90f));
                GUILayout.EndHorizontal();
                GUILayout.Label("입력칸에 글씨를 치는 동안은 게임 단축키가 꺼져요 (Esc로 입력 끝내기).", UiKit.Sub);
                GUILayout.BeginHorizontal();
                ushort port;
                if (!ushort.TryParse(_portText, out port))
                {
                    port = NetSession.DefaultPort;
                }
                if (GUILayout.Button("로컬 방 만들기", UiKit.Button))
                {
                    _deferred = () =>
                    {
                        if (BeginOnline())
                        {
                            Session.HostLocal((byte)Game.CurrentKind, port);
                        }
                    };
                }
                GUILayout.Space(8f);
                if (GUILayout.Button("로컬 접속", UiKit.Button))
                {
                    string address = _address;
                    _deferred = () =>
                    {
                        if (BeginOnline())
                        {
                            Session.JoinLocal(address, port);
                        }
                    };
                }
                GUILayout.EndHorizontal();
            }
            else if (Online)
            {
                bool host = Session.IsServer;
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.Width(390f));
                UiKit.ColumnTitle("모인 초밥 " + _rosterIds.Length + "/" + NetSession.MaxPlayers);
                for (int i = 0; i < NetSession.MaxPlayers; i++)
                {
                    DrawSeat(i);
                }
                if (Session.HasSteamLobby && GUILayout.Button("친구 초대", UiKit.Primary))
                {
                    Session.InviteFriends();
                }
                GUILayout.EndVertical();
                GUILayout.Space(22f);
                GUILayout.BeginVertical();
                UiKit.ColumnTitle("게임");
                if (Match.Running)
                {
                    GUILayout.Label("한 판 진행 중이에요. 도중에 들어온 친구는 구경하고, 다음 판부터 같이 해요.", UiKit.Sub);
                    if (host && GUILayout.Button("한 판 그만두기", UiKit.Button))
                    {
                        _deferred = Match.HostStop;
                    }
                }
                else if (host)
                {
                    GUI.enabled = _rosterIds.Length >= 2;
                    if (GUILayout.Button("한 판 시작 (레이스 → 생존 → 결승)", UiKit.Primary))
                    {
                        _deferred = () =>
                        {
                            if (Match.HostStart())
                            {
                                Game.EnterGame();
                            }
                        };
                    }
                    GUI.enabled = true;
                    GUILayout.Label(_rosterIds.Length >= 5 ? "맵은 라운드마다 무작위예요."
                        : "맵은 라운드마다 무작위예요. 2명이면 바로 결승, 3~4명이면 레이스 뒤 결승이에요.", UiKit.Sub);
                    GUILayout.Label("맵 하나만 하기", UiKit.Section);
                    Rect pic = GUILayoutUtility.GetRect(100f, 150f, GUILayout.ExpandWidth(true));
                    Texture2D thumb = Game.MapThumb(_lobbyMap);
                    if (thumb != null)
                    {
                        UiKit.RoundImage(pic, thumb, 16f);
                    }
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("‹", UiKit.Arrow))
                    {
                        _lobbyMap = StepMap(_lobbyMap, -1);
                    }
                    GUILayout.Label(FeelPrototype.MapName(_lobbyMap), UiKit.Center, GUILayout.ExpandWidth(true), GUILayout.Height(48f));
                    if (GUILayout.Button("›", UiKit.Arrow))
                    {
                        _lobbyMap = StepMap(_lobbyMap, 1);
                    }
                    GUILayout.EndHorizontal();
                    if (GUILayout.Button("이 맵으로 게임 시작", UiKit.Button))
                    {
                        FeelPrototype.LevelKind kind = _lobbyMap;
                        _deferred = () =>
                        {
                            Session.ServerSetMap((byte)kind);
                            Game.EnterGame();
                        };
                    }
                }
                else
                {
                    GUILayout.Label("방장이 맵을 고르고 시작하면 바로 시작돼요.\n기다리는 동안 창을 닫고 돌아다녀도 돼요.", UiKit.Sub);
                }
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            if (Online)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("방 나가기", UiKit.Button, GUILayout.Width(140f)))
                {
                    _deferred = LeaveRoom; // 그리는 도중에 화면 구성이 바뀌면 IMGUI 레이아웃 예외 → 다음 Update에서
                }
                GUILayout.EndHorizontal();
            }
            UiKit.EndPanel();
        }

        private static readonly Color[] SeatColors =
        {
            new Color(0.96f, 0.72f, 0.10f), new Color(0.95f, 0.47f, 0.22f), new Color(0.85f, 0.24f, 0.24f), new Color(0.27f, 0.50f, 0.80f),
            new Color(0.38f, 0.66f, 0.26f), new Color(0.62f, 0.40f, 0.78f), new Color(0.90f, 0.45f, 0.60f), new Color(0.35f, 0.30f, 0.27f),
        };

        /// <summary>자리 한 칸 (빈 자리는 테두리만).</summary>
        private void DrawSeat(int i)
        {
            bool taken = i < _rosterIds.Length;
            Rect r = GUILayoutUtility.GetRect(100f, 41f, GUILayout.ExpandWidth(true));
            r.height = 37f;
            GUI.Box(r, GUIContent.none, taken ? UiKit.Slot : UiKit.SlotEmpty);
            var text = new Rect(r.x + 46f, r.y - 2.5f, r.width - 54f, 42f);
            if (!taken)
            {
                GUI.Label(text, "<color=" + UiKit.TagSoft + ">빈 자리</color>", UiKit.RowLabel);
                return;
            }
            var dot = new Rect(r.x + 8f, r.y + 5f, 27f, 27f);
            UiKit.RoundFill(dot, SeatColors[i % SeatColors.Length], 13.5f);
            GUI.Label(dot, "<size=15><color=#FFFFFF>" + (i + 1) + "</color></size>", UiKit.Center);
            string name = i < _rosterNames.Length ? _rosterNames[i] : "?";
            string me = _rosterIds[i] == Session.LocalId ? "  <color=" + UiKit.TagOrange + ">나</color>" : "";
            string tag = i == 0 ? "  <color=" + UiKit.TagSoft + ">방장</color>" : "";
            NetPuppet p;
            bool lost = _puppets.TryGetValue(_rosterIds[i], out p) && p != null && p.SinceLast > 1f;
            GUI.Label(text, name + me + tag + (lost ? "  <color=" + UiKit.TagWarn + ">응답 없음</color>" : ""), UiKit.RowLabel);
        }
    }
}
