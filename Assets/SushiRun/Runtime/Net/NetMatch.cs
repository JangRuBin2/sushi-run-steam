// 친구와 플레이 한 판 (레이스 → 생존 → 결승). 판단은 방장 PC의 OnlineMatchLogic, 모두는 받은 상태를 화면에 보여 줘요.
// 내가 완주·탈락했는지는 내 PC가 정해 방장에게 알려요 (위치·판정의 주인이 각자 자기 PC라서).
// 먼저 끝난 사람·도중에 들어온 사람은 남은 친구를 구경해요 (점프 키 = 다음 친구).
// 명령줄 (자동 확인용, 로컬 방에서만): -net-match-auto <인원> · -net-match-bot
using System.Collections.Generic;
using SushiRun.Core.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SushiRun.Runtime
{
    public sealed class NetMatch : MonoBehaviour
    {
        public const float BetweenSeconds = 5f;
        public const float RaceTimeLimit = 150f;

        // 생존 시간이 끝난 뒤 이만큼 기다려요 — 끝나기 직전에 떨어진 친구의 소식이 오는 중일 수 있어서
        private const float SurvivalGrace = 0.6f;

        private const float SpectateDelay = 1.5f;

        public NetPlay Play;

        // ── 방장만 ──
        private readonly OnlineMatchLogic _logic = new OnlineMatchLogic();
        private float _roundStart;
        private float _timeUpAt = -1f;
        private float _nextAt;

        // ── 모두 (받은 상태) ──
        private NetMapMsg _map;
        private NetMatchMsg _view;
        private bool _inMatch;
        private bool _wasRunning; // 이번 라운드를 내가 뛰었나요
        private bool _done; // 이번 라운드에서 완주·탈락함
        private float _spectateAt = -1f;
        private int _spectateId = -1;
        private PrototypeLevel _level;
        private string _banner = "";
        private float _bannerUntil;

        // ── 자동 확인 ──
        private int _autoPlayers;
        private bool _autoStarted;
        private bool _autoBot;

        private FeelPrototype Game => Play.Game;
        private NetSession Session => Play.Session;

        /// <summary>라운드 중이거나 라운드 사이.</summary>
        public bool Running => _inMatch && (_view.Phase == (byte)MatchPhase.Playing || _view.Phase == (byte)MatchPhase.Between);

        public void Init(NetPlay play)
        {
            Play = play;
            Session.ResultReceived += OnServerResult;
            Session.PlayerLeft += OnServerLeft;
            Session.MatchReceived += OnMatch;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-net-match-auto" && i + 1 < args.Length)
                {
                    int.TryParse(args[i + 1], out _autoPlayers);
                }
                else if (args[i] == "-net-match-bot")
                {
                    _autoBot = true;
                }
            }
        }

        /// <summary>방을 나감·연결이 끊김.</summary>
        public void ResetAll()
        {
            _logic.Stop();
            _inMatch = false;
            _view = default(NetMatchMsg);
            _map = default(NetMapMsg);
            _level = null;
            _banner = "";
            _spectateAt = -1f;
            _autoStarted = false;
        }

        // ───────────── 방장 ─────────────

        /// <summary>한 판 시작 (방장만, 두 명부터).</summary>
        public bool HostStart()
        {
            if (!Session.IsServer)
            {
                Play.Notice("한 판은 방장이 시작해요");
                return false;
            }
            if (_logic.Phase == MatchPhase.Playing || _logic.Phase == MatchPhase.Between)
            {
                Play.Notice("한 판 도중이에요 (방 화면에서 그만둘 수 있어요)");
                return false;
            }
            if (!_logic.Start(Session.ServerPlayers()))
            {
                Play.Notice("친구가 한 명 이상 들어와야 한 판을 시작할 수 있어요");
                return false;
            }
            HostStartRound();
            return true;
        }

        /// <summary>한 판 그만두고 지금 맵에서 자유롭게 (방장만).</summary>
        public void HostStop()
        {
            _logic.Stop();
            Session.ServerSetMap((byte)Game.CurrentKind);
        }

        private void HostStartRound()
        {
            FeelPrototype.LevelKind[] pool = _logic.Kind == RoundKind.Final ? MatchDirector.Finals
                : _logic.Kind == RoundKind.Race ? MatchDirector.Races : MatchDirector.Survivals;
            FeelPrototype.LevelKind kind = pool[Random.Range(0, pool.Length)];
            _roundStart = Time.time;
            _timeUpAt = -1f;
            Session.ServerSetMap((byte)kind, new NetMapMsg
            {
                Round = (byte)_logic.Round,
                RoundCount = (byte)_logic.RoundCount,
                RoundKind = (byte)_logic.Kind,
                Qualify = (byte)_logic.Qualify,
                Alive = ToArray(_logic.Alive),
            });
            HostBroadcast();
        }

        private void HostBroadcast()
        {
            int[] ids = Session.ServerPlayers();
            var places = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                places[i] = _logic.PlaceOf(ids[i]);
            }
            Session.ServerSendMatch(new NetMatchMsg
            {
                Phase = (byte)_logic.Phase,
                StillIn = (byte)Mathf.Max(0, _logic.StillIn),
                Total = (byte)_logic.Total,
                Winner = _logic.Winner,
                Alive = ToArray(_logic.Alive),
                Ids = ids,
                Places = places,
            });
        }

        private static int[] ToArray(IReadOnlyList<int> list)
        {
            var a = new int[list.Count];
            for (int i = 0; i < a.Length; i++)
            {
                a[i] = list[i];
            }
            return a;
        }

        private void OnServerResult(int id, NetResultMsg m)
        {
            if (_logic.Phase != MatchPhase.Playing || m.Seq != Session.MapSeq)
            {
                return; // 지난 라운드 소식
            }
            if (m.Finished)
            {
                _logic.Finished(id);
            }
            else
            {
                _logic.Eliminated(id);
            }
            HostAfterChange();
        }

        private void OnServerLeft(int id)
        {
            if (_logic.Phase == MatchPhase.Playing || _logic.Phase == MatchPhase.Between)
            {
                _logic.Left(id);
                HostAfterChange();
            }
        }

        private void HostAfterChange()
        {
            if (_logic.Phase == MatchPhase.Between && _nextAt < Time.time)
            {
                _nextAt = Time.time + BetweenSeconds;
            }
            HostBroadcast();
        }

        private void HostUpdate()
        {
            if (_logic.Phase == MatchPhase.Between)
            {
                if (Time.time >= _nextAt)
                {
                    _logic.NextRound();
                    HostStartRound();
                }
                return;
            }
            if (_logic.Phase != MatchPhase.Playing || _map.Seq != Session.MapSeq || _level == null)
            {
                return; // 내 화면에 이 라운드 맵이 아직 안 만들어짐
            }
            bool up = false;
            if (_logic.Kind == RoundKind.Race)
            {
                up = Time.time - _roundStart >= RaceTimeLimit;
            }
            else if (_logic.Kind == RoundKind.Survival && _level.RoundTimeLeft >= 0f && _level.RoundTimeLeft <= 0.001f)
            {
                if (_timeUpAt < 0f)
                {
                    _timeUpAt = Time.time + SurvivalGrace;
                }
                up = Time.time >= _timeUpAt;
            }
            if (up)
            {
                _logic.TimeUp();
                HostAfterChange();
            }
        }

        // ───────────── 모두 ─────────────

        /// <summary>새 맵을 만든 직후 (NetPlay.OnMap). Round가 0이면 자유 플레이.</summary>
        public void OnMapBuilt(NetMapMsg m)
        {
            _map = m;
            _level = Game.CurrentLevel;
            _done = false;
            _spectateAt = -1f;
            _spectateId = -1;
            _inMatch = m.Round > 0;
            _banner = "";
            if (!_inMatch)
            {
                _view = default(NetMatchMsg);
                return;
            }
            _view = new NetMatchMsg { Phase = (byte)MatchPhase.Playing, Seq = m.Seq, Alive = m.Alive, StillIn = (byte)Count(m.Alive), Winner = -1 };
            _wasRunning = Contains(m.Alive, Session.LocalId);
            _level.MatchFinished += OnMyFinished;
            _level.MatchEliminated += OnMyEliminated;
            if (!_wasRunning)
            {
                _done = true;
                _level.Retire(Game.PlayerCharacter); // 앞 라운드에서 탈락·도중에 들어옴 → 구경만
                _spectateAt = Time.time;
            }

            var kind = (RoundKind)m.RoundKind;
            string what = kind == RoundKind.Final ? "마지막 1명이 우승"
                : kind == RoundKind.Race ? string.Format("레이스 — 먼저 완주한 {0}명 통과", m.Qualify)
                : string.Format("생존 — {0}명이 남거나 시간이 끝나면 통과", m.Qualify);
            Banner(RoundName() + "\n" + what + (_wasRunning ? "" : "\n구경 중"), 3.5f);
            Debug.Log("[NetMatch] " + RoundName() + " " + kind + " 통과 " + m.Qualify + " 참가 " + Count(m.Alive) + (_wasRunning ? "" : " (구경)"));
        }

        private string RoundName()
        {
            return _map.RoundKind == (byte)RoundKind.Final ? "결승" : string.Format("라운드 {0}/{1}", _map.Round, _map.RoundCount);
        }

        private void OnMyFinished(SushiCharacter ch)
        {
            Report(ch, true);
        }

        private void OnMyEliminated(SushiCharacter ch)
        {
            Report(ch, false);
        }

        private void Report(SushiCharacter ch, bool finished)
        {
            if (ch != Game.PlayerCharacter || _done)
            {
                return;
            }
            _done = true;
            _spectateAt = Time.time + SpectateDelay;
            if (_view.Phase == (byte)MatchPhase.Playing)
            {
                Banner(finished ? "완주!" : "탈락!", 2.5f);
                Session.SendResult(new NetResultMsg { Seq = _map.Seq, Finished = finished });
            }
        }

        private void OnMatch(NetMatchMsg m)
        {
            if (!_inMatch || m.Seq != _map.Seq)
            {
                return;
            }
            byte before = _view.Phase;
            _view = m;
            if (m.Phase == before)
            {
                return;
            }
            int me = Session.LocalId;
            int place = PlaceOf(me);
            if (m.Phase == (byte)MatchPhase.Between)
            {
                string next = string.Format("{0}명이 다음 라운드로", Count(m.Alive));
                Banner(Contains(m.Alive, me) ? "통과!\n" + next
                    : _wasRunning && place > 0 ? string.Format("탈락 — {0}명 중 {1}등\n{2}", m.Total, place, next)
                    : RoundName() + " 끝\n" + next, BetweenSeconds);
            }
            else if (m.Phase == (byte)MatchPhase.Over)
            {
                Banner(m.Winner < 0 ? "한 판 끝" : m.Winner == me ? "우승!" : Play.NameOf(m.Winner) + " 우승!", 99999f);
            }
            Debug.Log("[NetMatch] 상태 " + (MatchPhase)m.Phase + " 남은 사람 " + Count(m.Alive) + " 우승 #" + m.Winner + " 내 등수 " + place);
        }

        private int PlaceOf(int id)
        {
            int i = _view.Ids != null ? System.Array.IndexOf(_view.Ids, id) : -1;
            return i >= 0 && _view.Places != null && i < _view.Places.Length ? _view.Places[i] : 0;
        }

        private static bool Contains(int[] ids, int id)
        {
            return ids != null && System.Array.IndexOf(ids, id) >= 0;
        }

        private static int Count(int[] ids)
        {
            return ids != null ? ids.Length : 0;
        }

        private void Banner(string text, float seconds)
        {
            _banner = text;
            _bannerUntil = Time.time + seconds;
        }

        private void Update()
        {
            if (Play == null || !Play.Online)
            {
                return;
            }
            if (Session.IsServer)
            {
                HostUpdate();
            }
            if (Session.Kind == NetSession.TransportKind.Local)
            {
                AutoUpdate();
            }
            if (_inMatch && _done && _spectateAt >= 0f && Time.time >= _spectateAt)
            {
                Spectate();
            }
        }

        // ───────────── 구경 ─────────────

        private void Spectate()
        {
            bool open = Game.OpenMenu != FeelPrototype.Menu.None;
            bool next = !open && ((Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame));
            SushiCharacter now = Play.PuppetCharacter(_spectateId);
            if (!next && now != null && !now.IsDespawned)
            {
                return;
            }
            int[] ids = _view.Alive ?? new int[0];
            int from = System.Array.IndexOf(ids, _spectateId);
            for (int k = 1; k <= ids.Length; k++)
            {
                int id = ids[(from + k + ids.Length) % ids.Length];
                SushiCharacter ch = Play.PuppetCharacter(id);
                if (ch != null && !ch.IsDespawned)
                {
                    _spectateId = id;
                    Game.Spectate(ch);
                    return;
                }
            }
        }

        // ───────────── 자동 확인 (명령줄) ─────────────

        private void AutoUpdate()
        {
            if (_autoPlayers > 1 && !_autoStarted && Session.IsServer && Session.ServerPlayers().Length >= _autoPlayers)
            {
                _autoStarted = HostStart();
            }
            // 라운드마다 자리 번호 순서로 완주하거나 떨어져요
            if (!_autoBot || !_inMatch || _done || _level == null || _view.Phase != (byte)MatchPhase.Playing)
            {
                return;
            }
            int order = System.Array.IndexOf(_map.Alive, Session.LocalId);
            if (NetClock.Now - _map.StartTime < 4f + order * 1.5f)
            {
                return;
            }
            SushiCharacter me = Game.PlayerCharacter;
            if (_map.RoundKind == (byte)RoundKind.Race)
            {
                _level.ReachFinish(me);
            }
            else if (me.transform.position.y > _level.KillY)
            {
                me.Respawn(new Vector3(0f, _level.KillY - 5f, 0f), 0f);
            }
        }

        // ───────────── 화면 ─────────────

        private void OnGUI()
        {
            if (!_inMatch || Play == null || Game == null)
            {
                return;
            }
            FeelPrototype.Menu open = Game.OpenMenu;
            if (open != FeelPrototype.Menu.None && open != FeelPrototype.Menu.Tuning)
            {
                return;
            }
            UiKit.Ensure();
            GUI.depth = -1; // 캐릭터 이름표보다 앞
            Vector2 size = UiKit.BeginScaled();
            float w = size.x;
            float h = size.y;
            bool over = _view.Phase == (byte)MatchPhase.Over;
            string info = over ? "한 판 끝"
                : _view.Phase == (byte)MatchPhase.Between ? "곧 다음 라운드"
                : _map.RoundKind == (byte)RoundKind.Final ? string.Format("결승  ·  남은 {0}명", _view.StillIn)
                : string.Format("{0}  ·  통과 {1}명  ·  남은 {2}명", RoundName(), _map.Qualify, _view.StillIn);
            UiKit.PillLabel(new Rect(w * 0.5f - 160f, 12f, 320f, 40f), info);

            if (Time.time < _bannerUntil && !string.IsNullOrEmpty(_banner))
            {
                UiKit.ShadowLabel(new Rect(0f, h * 0.16f, w, 160f), _banner, UiKit.Big);
            }
            if (over)
            {
                DrawPlaces(w, h * 0.16f + 150f);
            }
            else if (_done && _spectateId >= 0 && Play.PuppetCharacter(_spectateId) != null)
            {
                UiKit.PillLabel(new Rect(w * 0.5f - 230f, h - 200f, 460f, 40f), "구경 중: " + Play.NameOf(_spectateId) + "  ·  Space: 다음 친구");
            }
        }

        private void DrawPlaces(float w, float y)
        {
            int[] ids = _view.Ids ?? new int[0];
            float pw = Mathf.Min(420f, w - 24f);
            GUI.Box(new Rect((w - pw) * 0.5f, y, pw, _view.Total * 32f + 84f), GUIContent.none, UiKit.Panel);
            y += 20f;
            for (int place = 1; place <= _view.Total; place++)
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    if (PlaceOf(ids[i]) == place)
                    {
                        string me = ids[i] == Session.LocalId ? "  <color=" + UiKit.TagOrange + ">← 나</color>" : "";
                        GUI.Label(new Rect(0f, y, w, 32f), place + "등  " + Play.NameOf(ids[i]) + me, UiKit.Center);
                        y += 32f;
                    }
                }
            }
            GUI.Label(new Rect(0f, y + 10f, w, 32f), Session.IsServer ? "<color=" + UiKit.TagOrange + ">M</color>  새 판" : "<color=" + UiKit.TagSoft + ">방장이 새 판을 시작하길 기다려요</color>", UiKit.Center);
        }
    }
}
