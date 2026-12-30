// 네트워크 연결 — Fish-Net NetworkManager를 코드로 만들고(씬·프리팹 없음), 방 만들기·참가·나가기와 서버 중계를 맡아요.
// 전송: Steam(FishySteamworks, P2P + Valve 중계, 친구 초대) 또는 Local(Tugboat, 같은 PC·같은 공유기 테스트).
// 서버는 판정 없이 중계만: 각자 자기 캐릭터 상태를 보내면 나머지에게 돌려 줘요.
using System;
using System.Collections;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Managing.Transporting;
using FishNet.Transporting;
using FishNet.Transporting.Tugboat;
using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
using Steamworks;
#endif

namespace SushiRun.Runtime
{
    public sealed class NetSession : MonoBehaviour
    {
        public enum TransportKind
        {
            None,
            Steam,
            Local,
        }

        public const int MaxPlayers = 8;
        public const ushort DefaultPort = 7770;
        private const string LobbyMarkerKey = "sushirun";
        private const string LobbyMarkerValue = "1";

        /// <summary>친구 목록에서 보이는 "참가할 수 있는 방".</summary>
        public struct FriendRoom
        {
            public ulong FriendId;
            public ulong LobbyId;
            public string Name;
        }

        // ── 상태 ──
        public TransportKind Kind { get; private set; }
        public string Status { get; private set; } = "혼자 플레이";
        public bool IsServer => _nm != null && _nm.IsServerStarted;
        public bool IsConnected => _nm != null && _nm.IsClientStarted;

        /// <summary>방을 만들었거나 참가 중(연결 시도 포함).</summary>
        public bool Active { get; private set; }

        public int LocalId => IsConnected ? _nm.ClientManager.Connection.ClientId : -1;

        // ── 클라이언트 쪽 이벤트 (호스트도 자기 클라이언트로 받아요) ──
        public event Action Connected;
        public event Action Disconnected;
        public event Action<NetRosterMsg> RosterReceived;
        public event Action<NetMapMsg> MapReceived;
        public event Action<NetStateMsg> StateReceived;
        public event Action<NetEventMsg> EventReceived;
        public event Action<NetHitMsg> HitReceived;
        public event Action<NetLevelMsg> LevelReceived;
        public event Action<NetHazardMsg> HazardReceived;
        public event Action<NetMatchMsg> MatchReceived;

        // ── 서버 쪽 이벤트 (방장만) ──
        public event Action<int, NetResultMsg> ResultReceived;
        public event Action<int> PlayerLeft;

        /// <summary>왕복 지연 (초, Fish-Net이 잼). 아직 모르면 0.</summary>
        public float RttSeconds => IsConnected && _nm.TimeManager != null ? _nm.TimeManager.RoundTripTime / 1000f : 0f;

        /// <summary>방장: 지금 맵 번호.</summary>
        public int MapSeq => _mapSeq;

        private NetworkManager _nm;
        private TransportKind _nmKind = TransportKind.None;
        private bool _busy;

        // 서버 쪽 (호스트만)
        private readonly List<int> _order = new List<int>();
        private readonly Dictionary<int, string> _names = new Dictionary<int, string>();
        private byte _mapKind;
        private int _mapSeq;
        private float _mapStart;
        private NetMapMsg _mapRound; // 한 판 라운드 정보 (자유 플레이면 빈 값)
        private NetMatchMsg _match;

#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
        private CSteamID _lobby = CSteamID.Nil;
        private bool _lobbyOwner;
        private CallResult<LobbyCreated_t> _lobbyCreated;
        private Callback<LobbyEnter_t> _lobbyEnter;
        private Callback<GameLobbyJoinRequested_t> _joinRequested;
#endif

        public string LocalName => SteamSession.Online ? SteamSession.PersonaName : "Player";

        private void Awake()
        {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
            if (SteamSession.Online)
            {
                _lobbyCreated = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
                _lobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
                _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
            }
#endif
        }

        private void OnDestroy()
        {
            Leave();
            if (_nm != null)
            {
                Destroy(_nm.gameObject);
                _nm = null;
            }
        }

        // ───────────── 방 만들기 · 참가 · 나가기 ─────────────

        /// <summary>스팀 친구 방 만들기: 서버+내 클라이언트를 켜고, 친구만 들어오는 로비를 만들어요.</summary>
        public void HostSteam(byte mapKind)
        {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
            if (!SteamSession.Online)
            {
                Status = "스팀이 꺼져 있어요 (스팀을 켜고 게임을 다시 실행)";
                return;
            }
            if (!CanStart())
            {
                return;
            }
            StartCoroutine(WithManager(TransportKind.Steam, () =>
            {
                StartHost(mapKind);
                Status = "스팀 방 만드는 중...";
                _lobbyOwner = true;
                _lobbyCreated.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, MaxPlayers));
            }));
#else
            Status = "이 플랫폼은 스팀을 못 써요";
#endif
        }

        /// <summary>친구의 스팀 방(로비)에 들어가요. 들어가면 방장에게 접속해요.</summary>
        public void JoinSteamLobby(ulong lobbyId)
        {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
            if (!SteamSession.Online || !CanStart())
            {
                return;
            }
            Active = true;
            _lobbyOwner = false;
            Status = "친구 방에 들어가는 중...";
            SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
#endif
        }

        /// <summary>테스트용: 같은 PC·같은 공유기에서 (스팀 없이).</summary>
        public void HostLocal(byte mapKind, ushort port)
        {
            if (!CanStart())
            {
                return;
            }
            StartCoroutine(WithManager(TransportKind.Local, () =>
            {
                _nm.TransportManager.Transport.SetPort(port);
                StartHost(mapKind);
                Status = "로컬 방 (포트 " + port + ")";
            }));
        }

        public void JoinLocal(string address, ushort port)
        {
            if (!CanStart())
            {
                return;
            }
            Active = true;
            StartCoroutine(WithManager(TransportKind.Local, () =>
            {
                Transport t = _nm.TransportManager.Transport;
                t.SetClientAddress(string.IsNullOrEmpty(address) ? "127.0.0.1" : address.Trim());
                t.SetPort(port);
                Status = "접속 중... " + address + ":" + port;
                if (!_nm.ClientManager.StartConnection())
                {
                    Fail("접속을 시작하지 못했어요");
                }
            }));
        }

        /// <summary>스팀 친구 초대 창 (스팀 오버레이). 에디터에서는 오버레이가 안 떠요 — 빌드에서 써요.</summary>
        public void InviteFriends()
        {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
            if (SteamSession.Online && _lobby.IsValid())
            {
                SteamFriends.ActivateGameOverlayInviteDialog(_lobby);
            }
#endif
        }

        public bool HasSteamLobby
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
                return _lobby.IsValid();
#else
                return false;
#endif
            }
        }

        public void Leave()
        {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
            if (SteamSession.Online && _lobby.IsValid())
            {
                SteamMatchmaking.LeaveLobby(_lobby);
            }
            _lobby = CSteamID.Nil;
            _lobbyOwner = false;
#endif
            bool was = Active;
            Active = false;
            if (_nm != null)
            {
                if (_nm.ClientManager.Started)
                {
                    _nm.ClientManager.StopConnection();
                }
                if (_nm.ServerManager.Started)
                {
                    _nm.ServerManager.StopConnection(true);
                }
            }
            _order.Clear();
            _names.Clear();
            if (was)
            {
                Status = "혼자 플레이";
            }
        }

        private bool CanStart()
        {
            if (Active || _busy)
            {
                Status = "이미 방에 있어요 (먼저 나가기)";
                return false;
            }
            return true;
        }

        private void Fail(string why)
        {
            Debug.LogWarning("[Net] " + why);
            Leave();
            Status = why;
        }

        private void StartHost(byte mapKind)
        {
            Active = true;
            _mapKind = mapKind;
            _mapSeq = 1;
            _mapStart = Time.time;
            _mapRound = default(NetMapMsg);
            _order.Clear();
            _names.Clear();
            if (!_nm.ServerManager.StartConnection())
            {
                Fail("서버를 시작하지 못했어요");
                return;
            }
            if (!_nm.ClientManager.StartConnection())
            {
                Fail("내 클라이언트를 시작하지 못했어요");
            }
        }

        // ───────────── NetworkManager (코드로 생성) ─────────────

        /// <summary>전송 종류에 맞는 NetworkManager를 준비한 뒤 then 실행. 종류가 바뀌면 옛 것을 지우고 한 프레임 기다려요.</summary>
        private IEnumerator WithManager(TransportKind kind, Action then)
        {
            _busy = true;
            if (_nm != null && _nmKind != kind)
            {
                Destroy(_nm.gameObject);
                _nm = null;
                _nmKind = TransportKind.None;
                yield return null; // Fish-Net은 NetworkManager가 동시에 둘이면 새 것을 지워요
            }
            if (_nm == null)
            {
                try
                {
                    _nm = CreateManager(kind);
                }
                catch (Exception e)
                {
                    Debug.LogException(e); // 예외가 나도 _busy가 남아 "이미 방에 있어요"로 굳지 않게
                    _nm = null;
                }
                _nmKind = _nm != null ? kind : TransportKind.None;
            }
            _busy = false;
            Kind = kind;
            if (_nm == null)
            {
                Status = "NetworkManager를 만들지 못했어요 (콘솔 확인)";
                yield break;
            }
            then();
        }

        private NetworkManager CreateManager(TransportKind kind)
        {
            var go = new GameObject("NetworkManager (" + kind + ")");
            go.SetActive(false); // 설정을 다 넣은 뒤 켜야 Awake가 이 값으로 초기화해요
            DontDestroyOnLoad(go);

            Transport transport;
            if (kind == TransportKind.Steam)
            {
                var steam = go.AddComponent<global::FishySteamworks.FishySteamworks>();
                steam.PeerToPeer = true; // 스팀 P2P + Valve 중계 (포트포워딩·IP 노출 없음)
                // SetMaximumClients는 Initialize 전에 부르면 내부 서버 소켓이 없어 예외가 나요 → 시작할 때 쓰는 필드에 직접
                System.Reflection.FieldInfo max = typeof(global::FishySteamworks.FishySteamworks).GetField("_maximumClients",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (max != null)
                {
                    max.SetValue(steam, (ushort)MaxPlayers);
                }
                transport = steam;
            }
            else
            {
                var tug = go.AddComponent<Tugboat>();
                tug.SetMaximumClients(MaxPlayers);
                transport = tug;
            }
            var tm = go.AddComponent<TransportManager>();
            tm.Transport = transport;

            var nm = go.AddComponent<NetworkManager>();
            nm.SpawnablePrefabs = ScriptableObject.CreateInstance<SinglePrefabObjects>(); // 네트워크 프리팹은 안 써요 (메시지만)
            go.SetActive(true);

            if (nm.ServerManager == null || nm.ClientManager == null)
            {
                Destroy(go);
                return null;
            }

            nm.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            nm.ServerManager.RegisterBroadcast<NetHelloMsg>(OnServerHello);
            nm.ServerManager.RegisterBroadcast<NetStateMsg>(OnServerState);
            nm.ServerManager.RegisterBroadcast<NetEventMsg>(OnServerEvent);
            nm.ServerManager.RegisterBroadcast<NetHitMsg>(OnServerHit);
            nm.ServerManager.RegisterBroadcast<NetResultMsg>((c, m, ch) => ResultReceived?.Invoke(c.ClientId, m));

            nm.ClientManager.OnClientConnectionState += OnClientConnectionState;
            nm.ClientManager.OnAuthenticated += OnClientAuthenticated;
            nm.ClientManager.RegisterBroadcast<NetRosterMsg>((m, c) => RosterReceived?.Invoke(m));
            nm.ClientManager.RegisterBroadcast<NetMapMsg>((m, c) => MapReceived?.Invoke(m));
            nm.ClientManager.RegisterBroadcast<NetStateMsg>((m, c) => StateReceived?.Invoke(m));
            nm.ClientManager.RegisterBroadcast<NetEventMsg>((m, c) => EventReceived?.Invoke(m));
            nm.ClientManager.RegisterBroadcast<NetHitMsg>((m, c) => HitReceived?.Invoke(m));
            nm.ClientManager.RegisterBroadcast<NetLevelMsg>((m, c) => LevelReceived?.Invoke(m));
            nm.ClientManager.RegisterBroadcast<NetHazardMsg>((m, c) => HazardReceived?.Invoke(m));
            nm.ClientManager.RegisterBroadcast<NetMatchMsg>((m, c) => MatchReceived?.Invoke(m));
            Debug.Log("[Net] NetworkManager 준비: " + kind);
            return nm;
        }

        // ───────────── 클라이언트 → 서버 ─────────────

        public void SendState(NetStateMsg m)
        {
            if (IsConnected)
            {
                _nm.ClientManager.Broadcast(m, Channel.Unreliable);
            }
        }

        public void SendEvent(NetEventMsg m)
        {
            if (IsConnected)
            {
                _nm.ClientManager.Broadcast(m, Channel.Reliable);
            }
        }

        public void SendHit(NetHitMsg m)
        {
            if (IsConnected)
            {
                _nm.ClientManager.Broadcast(m, Channel.Reliable);
            }
        }

        public void SendResult(NetResultMsg m)
        {
            if (IsConnected)
            {
                _nm.ClientManager.Broadcast(m, Channel.Reliable);
            }
        }

        private void OnClientAuthenticated()
        {
            _nm.ClientManager.Broadcast(new NetHelloMsg { Name = LocalName }, Channel.Reliable);
            Connected?.Invoke();
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
            {
                Status = IsServer ? Status : "연결됨";
            }
            else if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                bool wasActive = Active;
                if (wasActive && !IsServer)
                {
                    Leave(); // 방장이 나갔거나 접속 실패
                    Status = "연결이 끊겼어요";
                }
                Disconnected?.Invoke();
            }
        }

        // ───────────── 서버 (호스트) ─────────────

        /// <summary>방장: 맵 바꾸기 → 모두(나 포함)에게. round = 한 판 라운드 정보 (자유 플레이면 비워요).</summary>
        public void ServerSetMap(byte kind, NetMapMsg round = default(NetMapMsg))
        {
            if (!IsServer)
            {
                return;
            }
            _mapKind = kind;
            _mapSeq++;
            _mapRound = round;
            _mapStart = Time.time;
            _nm.ServerManager.Broadcast(MapMsg(), true, Channel.Reliable);
        }

        private NetMapMsg MapMsg()
        {
            NetMapMsg m = _mapRound;
            m.Kind = _mapKind;
            m.Seq = _mapSeq;
            m.StartTime = _mapStart;
            m.HostTime = Time.time;
            m.Alive = m.Alive ?? new int[0];
            return m;
        }

        /// <summary>방장: 지금 방에 있는 사람 (들어온 순서).</summary>
        public int[] ServerPlayers()
        {
            return _order.ToArray();
        }

        /// <summary>방장: 한 판 진행 상태.</summary>
        public void ServerSendMatch(NetMatchMsg m)
        {
            if (IsServer)
            {
                m.Seq = _mapSeq;
                _match = m;
                _nm.ServerManager.Broadcast(m, true, Channel.Reliable);
            }
        }

        /// <summary>방장: 회전체 상태 (모두에게, 방장 자신은 받아도 무시).</summary>
        public void ServerSendLevel(float[] rotors)
        {
            if (IsServer)
            {
                _nm.ServerManager.Broadcast(new NetLevelMsg { Seq = _mapSeq, HostTime = Time.time, Rotors = rotors }, true, Channel.Reliable);
            }
        }

        /// <summary>방장: 랜덤 장애물 시작.</summary>
        public void ServerSendHazard(int index, Vector4[] data)
        {
            if (IsServer)
            {
                _nm.ServerManager.Broadcast(new NetHazardMsg { Seq = _mapSeq, Index = index, Data = data }, true, Channel.Reliable);
            }
        }

        private void OnRemoteConnectionState(NetworkConnection conn, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
            {
                _order.Remove(conn.ClientId);
                _names.Remove(conn.ClientId);
                BroadcastRoster();
                PlayerLeft?.Invoke(conn.ClientId);
            }
        }

        private void OnServerHello(NetworkConnection conn, NetHelloMsg m, Channel channel)
        {
            int id = conn.ClientId;
            if (!_order.Contains(id))
            {
                if (_order.Count >= MaxPlayers)
                {
                    conn.Disconnect(true);
                    return;
                }
                _order.Add(id);
            }
            string name = string.IsNullOrEmpty(m.Name) ? "Player" : m.Name;
            _names[id] = name.Length > 24 ? name.Substring(0, 24) : name;
            BroadcastRoster(); // 순서가 같은 채널이라 명단이 맵보다 먼저 가요 (색·출발 자리를 먼저 알아야 해서)
            _nm.ServerManager.Broadcast(conn, MapMsg(), true, Channel.Reliable);
            if (_mapRound.Round > 0 && _match.Seq == _mapSeq)
            {
                _nm.ServerManager.Broadcast(conn, _match, true, Channel.Reliable); // 한 판 도중에 들어옴 → 구경
            }
            Debug.Log("[Net] 들어옴: " + _names[id] + " (#" + id + "), " + _order.Count + "명");
        }

        private void BroadcastRoster()
        {
            if (!IsServer)
            {
                return;
            }
            var ids = _order.ToArray();
            var names = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                string n;
                names[i] = _names.TryGetValue(ids[i], out n) ? n : "?";
            }
            _nm.ServerManager.Broadcast(new NetRosterMsg { Ids = ids, Names = names }, true, Channel.Reliable);
        }

        private void OnServerState(NetworkConnection conn, NetStateMsg m, Channel channel)
        {
            m.Id = conn.ClientId; // 남의 id로 보내지 못하게 서버가 덮어써요
            _nm.ServerManager.BroadcastExcept(conn, m, true, Channel.Unreliable);
        }

        private void OnServerEvent(NetworkConnection conn, NetEventMsg m, Channel channel)
        {
            m.Id = conn.ClientId;
            _nm.ServerManager.BroadcastExcept(conn, m, true, Channel.Reliable);
        }

        private void OnServerHit(NetworkConnection conn, NetHitMsg m, Channel channel)
        {
            NetworkConnection target;
            if (m.Target == conn.ClientId || !_nm.ServerManager.Clients.TryGetValue(m.Target, out target))
            {
                return;
            }
            // 1차 시제품: 공격한 쪽 판정을 믿어요 (친구끼리). 세기만 상한을 둬요
            m.Vel = Vector3.ClampMagnitude(m.Vel, 25f);
            m.Stun = Mathf.Clamp(m.Stun, 0f, 3f);
            _nm.ServerManager.Broadcast(target, m, true, Channel.Reliable);
        }

        // ───────────── 스팀 로비 ─────────────

        /// <summary>지금 우리 게임 방에 있는 스팀 친구 (친구 목록에서 바로 참가용).</summary>
        public List<FriendRoom> FindFriendRooms()
        {
            var list = new List<FriendRoom>();
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
            if (!SteamSession.Online)
            {
                return list;
            }
            uint myApp = SteamUtils.GetAppID().m_AppId;
            int count = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            for (int i = 0; i < count; i++)
            {
                CSteamID friend = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                FriendGameInfo_t info;
                if (!SteamFriends.GetFriendGamePlayed(friend, out info))
                {
                    continue;
                }
                if (info.m_gameID.AppID().m_AppId != myApp || !info.m_steamIDLobby.IsValid())
                {
                    continue;
                }
                list.Add(new FriendRoom
                {
                    FriendId = friend.m_SteamID,
                    LobbyId = info.m_steamIDLobby.m_SteamID,
                    Name = SteamFriends.GetFriendPersonaName(friend),
                });
            }
#endif
            return list;
        }

#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
        private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                Fail("스팀 방을 만들지 못했어요 (" + result.m_eResult + ")");
                return;
            }
            _lobby = new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(_lobby, LobbyMarkerKey, LobbyMarkerValue);
            SteamMatchmaking.SetLobbyData(_lobby, "host", SteamUser.GetSteamID().m_SteamID.ToString());
            Status = "스팀 방 열림 — 친구를 초대하세요";
            Debug.Log("[Net] 스팀 로비 " + _lobby.m_SteamID);
        }

        private void OnJoinRequested(GameLobbyJoinRequested_t req)
        {
            // 게임이 켜진 상태에서 친구 초대를 수락 (스팀 오버레이·친구 목록)
            if (Active)
            {
                Leave();
            }
            JoinSteamLobby(req.m_steamIDLobby.m_SteamID);
        }

        private void OnLobbyEnter(LobbyEnter_t entered)
        {
            var lobby = new CSteamID(entered.m_ulSteamIDLobby);
            if (_lobbyOwner)
            {
                return; // 내가 만든 방 (OnLobbyCreated에서 처리)
            }
            if (entered.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                Fail("친구 방에 못 들어갔어요 (" + (EChatRoomEnterResponse)entered.m_EChatRoomEnterResponse + ")");
                return;
            }
            if (SteamMatchmaking.GetLobbyData(lobby, LobbyMarkerKey) != LobbyMarkerValue)
            {
                SteamMatchmaking.LeaveLobby(lobby);
                Fail("스시런 방이 아니에요 (App 480은 다른 개발 게임과 같이 써요)");
                return;
            }
            _lobby = lobby;
            string hostText = SteamMatchmaking.GetLobbyData(lobby, "host");
            ulong hostId;
            if (!ulong.TryParse(hostText, out hostId))
            {
                hostId = SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID;
            }
            StartCoroutine(WithManager(TransportKind.Steam, () =>
            {
                _nm.TransportManager.Transport.SetClientAddress(hostId.ToString());
                Status = "방장에게 접속 중...";
                if (!_nm.ClientManager.StartConnection())
                {
                    Fail("접속을 시작하지 못했어요");
                }
            }));
        }
#endif
    }
}
