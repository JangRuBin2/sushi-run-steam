// 친구와 플레이 (2단계 1차 시제품) — FeelPrototype과 NetSession을 이어요.
// · N 키: 방 패널 (스팀 방 만들기·친구 초대·친구 방 참가·나가기, 테스트용 로컬 방)
// · 방장이 맵을 고르면 모두 같은 맵으로. 봇 없음, 일반 모드만, 한 판(M)은 아직 혼자서만.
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

        [Tooltip("내 상태를 보내는 횟수 (초당)")]
        public float SendRate = 20f;

        [Tooltip("방장: 회전체 상태를 보내는 횟수 (초당)")]
        public float LevelSendRate = 4f;

        public FeelPrototype Game;

        public NetSession Session { get; private set; }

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
        private Rotator[] _rotors = new Rotator[0];
        private INetHazard[] _hazards = new INetHazard[0];
        private readonly List<float> _rotorBuf = new List<float>();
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
        private GUIStyle _style;
        private GUIStyle _nameStyle;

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
            SushiCharacter.RemoteHitRequested += OnRemoteHitRequested;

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
            if (Session.IsServer)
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
            Game.RoomMode = SushiRun.Core.Combat.MatchMode.Normal;
            return true;
        }

        private void OnConnected()
        {
            Debug.Log("[Net] 접속 완료, 내 번호 #" + Session.LocalId);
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
            Game.BuildFree((FeelPrototype.LevelKind)m.Kind);
            Debug.Log("[Net] 맵: " + (FeelPrototype.LevelKind)m.Kind);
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
            _rotors = level != null ? level.GetComponentsInChildren<Rotator>(true) : new Rotator[0];
            _hazards = level != null ? level.GetComponentsInChildren<INetHazard>(true) : new INetHazard[0];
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

        private void OnMyAttacked(int hits)
        {
            SendMyEvent(EventAttack, Vector3.zero, hits);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.nKey.wasPressedThisFrame)
            {
                PanelOpen = !PanelOpen;
                if (PanelOpen)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    _friendRefreshAt = 0f;
                }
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

            if (Session.IsServer && _rotors.Length > 0)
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

        private void SendLevelState()
        {
            _rotorBuf.Clear();
            for (int i = 0; i < _rotors.Length; i++)
            {
                if (_rotors[i] != null)
                {
                    _rotors[i].NetWrite(_rotorBuf);
                }
                else
                {
                    for (int k = 0; k < Rotator.NetFloats; k++)
                    {
                        _rotorBuf.Add(0f);
                    }
                }
            }
            Session.ServerSendLevel(_rotorBuf.ToArray());
        }

        private void OnLevel(NetLevelMsg m)
        {
            if (Session.IsServer || m.Seq != _mapSeq)
            {
                return; // 방장 자신 · 다른 맵 것
            }
            UpdateClock(m.HostTime, false);
            float[] d = m.Rotors;
            if (d == null || d.Length != _rotors.Length * Rotator.NetFloats)
            {
                return; // 맵 구성이 다름 (버전이 다른 빌드?)
            }
            float latency = Mathf.Clamp(NetClock.Now - m.HostTime, 0f, 0.5f);
            for (int i = 0; i < _rotors.Length; i++)
            {
                if (_rotors[i] == null)
                {
                    continue;
                }
                int o = i * Rotator.NetFloats;
                var rot = new Quaternion(d[o], d[o + 1], d[o + 2], d[o + 3]);
                _rotors[i].NetApply(rot, d[o + 4], d[o + 5], latency);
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

        private void EnsureStyles()
        {
            if (_style != null)
            {
                return;
            }
            _style = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, wordWrap = true };
            _style.normal.textColor = Color.white;
            _nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _nameStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            EnsureStyles();
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            DrawNames(scale);

            if (Time.unscaledTime < _noticeUntil && !string.IsNullOrEmpty(_notice))
            {
                GUI.Label(new Rect(w * 0.5f - 250f, h - 90f, 500f, 30f), "<b>" + _notice + "</b>", new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter });
            }

            if (Online && !PanelOpen)
            {
                GUI.Label(new Rect(w - 330f, 12f, 320f, 24f), string.Format("친구와 플레이 {0}명 · {1} · N 패널", _rosterIds.Length, Session.IsServer ? "방장" : "참가"), _style);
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
                GUI.Label(new Rect(x - 80f, y - 12f, 160f, 24f), p.DisplayName, _nameStyle);
            }
        }

        private void DrawPanel(float w, float h)
        {
            float pw = Mathf.Min(420f, w - 24f);
            GUILayout.BeginArea(new Rect(w * 0.5f - pw * 0.5f, 60f, pw, h - 120f), GUI.skin.box);
            GUILayout.Label("<b>친구와 플레이</b> (N 닫기)", _style);
            GUILayout.Label("상태: " + Session.Status + (SteamSession.Online ? " · 스팀: " + SteamSession.PersonaName : " · 스팀 꺼짐"), _style);
            GUILayout.Space(6f);

            if (!Online)
            {
                GUI.enabled = SteamSession.Online;
                if (GUILayout.Button("스팀 방 만들기 (친구 초대)", GUILayout.Height(32f)))
                {
                    if (BeginOnline())
                    {
                        Session.HostSteam((byte)Game.CurrentKind);
                    }
                }
                GUI.enabled = true;

                GUILayout.Space(4f);
                GUILayout.Label("지금 방을 연 스팀 친구:", _style);
                if (_friendRooms.Count == 0)
                {
                    GUILayout.Label(SteamSession.Online ? "  (없음 — 친구가 방을 만들면 여기에 보여요)" : "  (스팀을 켜고 게임을 다시 실행하세요)", _style);
                }
                foreach (NetSession.FriendRoom room in _friendRooms)
                {
                    if (GUILayout.Button(room.Name + " 방에 참가"))
                    {
                        if (BeginOnline())
                        {
                            Session.JoinSteamLobby(room.LobbyId);
                        }
                    }
                }

                GUILayout.Space(10f);
                GUILayout.Label("<b>테스트용 (스팀 없이, 같은 PC·같은 공유기)</b>", _style);
                GUILayout.BeginHorizontal();
                GUILayout.Label("주소", _style, GUILayout.Width(40f));
                _address = GUILayout.TextField(_address, GUILayout.Width(170f));
                GUILayout.Label("포트", _style, GUILayout.Width(40f));
                _portText = GUILayout.TextField(_portText, GUILayout.Width(70f));
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                ushort port;
                if (!ushort.TryParse(_portText, out port))
                {
                    port = NetSession.DefaultPort;
                }
                if (GUILayout.Button("로컬 방 만들기"))
                {
                    if (BeginOnline())
                    {
                        Session.HostLocal((byte)Game.CurrentKind, port);
                    }
                }
                if (GUILayout.Button("로컬 접속"))
                {
                    if (BeginOnline())
                    {
                        Session.JoinLocal(_address, port);
                    }
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label(Session.IsServer ? "방장: 숫자·F 키로 맵을 바꾸면 모두 같이 바뀌어요" : "맵은 방장이 골라요", _style);
                GUILayout.Label("<b>방 사람 (" + _rosterIds.Length + "/" + NetSession.MaxPlayers + ")</b>", _style);
                for (int i = 0; i < _rosterIds.Length; i++)
                {
                    string name = i < _rosterNames.Length ? _rosterNames[i] : "?";
                    string tag = i == 0 ? " (방장)" : "";
                    string me = _rosterIds[i] == Session.LocalId ? " ← 나" : "";
                    NetPuppet p;
                    string lag = "";
                    if (_puppets.TryGetValue(_rosterIds[i], out p) && p != null && p.SinceLast > 1f)
                    {
                        lag = " · 응답 없음";
                    }
                    GUILayout.Label("  " + (i + 1) + ". " + name + tag + me + lag, _style);
                }
                GUILayout.Space(6f);
                if (Session.HasSteamLobby && GUILayout.Button("친구 초대 (스팀 오버레이)", GUILayout.Height(28f)))
                {
                    Session.InviteFriends();
                }
                if (GUILayout.Button("방 나가기", GUILayout.Height(28f)))
                {
                    Session.Leave();
                    OnDisconnected();
                }
            }
            GUILayout.EndArea();
        }
    }
}
