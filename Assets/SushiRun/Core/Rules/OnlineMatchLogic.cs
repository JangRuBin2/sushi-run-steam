// 친구와 플레이 한 판의 진행 판단 (방장 PC만 돌려요). 누가 완주·탈락했는지 받아서 통과·우승을 정해요.
// 통과 인원·라운드 수는 RoundRules 그대로 (혼자 하는 한 판·로블록스판과 같은 답).
// 여기엔 시간·맵·네트워크가 없어요: 시간이 다 됐는지는 부르는 쪽이 TimeUp으로 알려 줘요.
using System;
using System.Collections.Generic;

namespace SushiRun.Core.Rules
{
    public enum MatchPhase : byte
    {
        Off = 0,
        Playing = 1,
        Between = 2, // 라운드 사이 (통과자가 정해짐)
        Over = 3, // 우승자가 정해짐
    }

    public enum RoundKind : byte
    {
        Race = 0,
        Survival = 1,
        Final = 2,
    }

    public sealed class OnlineMatchLogic
    {
        private readonly List<int> _alive = new List<int>(); // 이번 라운드를 뛰는 사람 (라운드가 끝나면 통과한 사람)
        private readonly List<int> _passed = new List<int>(); // 레이스 완주 순서
        private readonly List<int> _out = new List<int>(); // 이번 라운드 탈락 순서 (먼저 떨어진 사람이 앞)
        private readonly Dictionary<int, int> _places = new Dictionary<int, int>();

        public MatchPhase Phase { get; private set; } = MatchPhase.Off;
        public RoundKind Kind { get; private set; }
        public int Round { get; private set; }
        public int RoundCount { get; private set; }
        public int Total { get; private set; }
        public int Qualify { get; private set; }

        /// <summary>우승자 번호. 아직 없으면 -1.</summary>
        public int Winner { get; private set; } = -1;

        public IReadOnlyList<int> Alive => _alive;
        public IReadOnlyList<int> Passed => _passed;

        /// <summary>이번 라운드에서 아직 뛰고 있는 사람 수 (완주·탈락 빼고).</summary>
        public int StillIn => _alive.Count - _passed.Count - _out.Count;

        /// <summary>확정된 등수. 아직이면 0.</summary>
        public int PlaceOf(int id)
        {
            int p;
            return _places.TryGetValue(id, out p) ? p : 0;
        }

        /// <summary>새 판. 두 명부터 (혼자면 false).</summary>
        public bool Start(IEnumerable<int> players)
        {
            Stop();
            foreach (int id in players)
            {
                if (!_alive.Contains(id))
                {
                    _alive.Add(id);
                }
            }
            if (_alive.Count < 2)
            {
                _alive.Clear();
                return false;
            }
            Total = _alive.Count;
            RoundCount = RoundRules.RoundCount(Total);
            BeginRound(1);
            return true;
        }

        public void Stop()
        {
            _alive.Clear();
            _passed.Clear();
            _out.Clear();
            _places.Clear();
            Phase = MatchPhase.Off;
            Round = 0;
            RoundCount = 0;
            Total = 0;
            Qualify = 0;
            Winner = -1;
        }

        /// <summary>라운드 사이 쉬는 시간이 끝나면.</summary>
        public void NextRound()
        {
            if (Phase == MatchPhase.Between)
            {
                BeginRound(Round + 1);
            }
        }

        private void BeginRound(int planned)
        {
            Round = RoundRules.RoundToPlay(planned, RoundCount, _alive.Count);
            Qualify = RoundRules.QualifyCount(_alive.Count, RoundCount, Round, Total);
            Kind = Round >= RoundCount ? RoundKind.Final : Round % 2 == 1 ? RoundKind.Race : RoundKind.Survival;
            _passed.Clear();
            _out.Clear();
            Phase = MatchPhase.Playing;
        }

        private bool Running(int id)
        {
            return Phase == MatchPhase.Playing && _alive.Contains(id) && !_passed.Contains(id) && !_out.Contains(id);
        }

        /// <summary>완주했어요 (레이스만). 늦게 온 것·두 번 온 것은 무시.</summary>
        public void Finished(int id)
        {
            if (Kind == RoundKind.Race && Running(id))
            {
                _passed.Add(id);
                Check();
            }
        }

        /// <summary>떨어졌어요 (생존·결승만 — 레이스는 체크포인트에서 다시).</summary>
        public void Eliminated(int id)
        {
            if (Kind != RoundKind.Race && Running(id))
            {
                _out.Add(id);
                Check();
            }
        }

        /// <summary>방을 나갔어요. 등수 없이 판에서 빠져요.</summary>
        public void Left(int id)
        {
            if (Phase != MatchPhase.Playing && Phase != MatchPhase.Between)
            {
                return;
            }
            if (!_alive.Remove(id))
            {
                return;
            }
            _passed.Remove(id);
            _out.Remove(id);
            if (Phase == MatchPhase.Playing)
            {
                Check();
            }
            else if (_alive.Count <= 1)
            {
                Win(_alive.Count == 1 ? _alive[0] : -1);
            }
        }

        /// <summary>라운드 시간이 다 됐어요 (레이스·생존).</summary>
        public void TimeUp()
        {
            if (Phase == MatchPhase.Playing && Kind != RoundKind.Final)
            {
                EndRound();
            }
        }

        private void Check()
        {
            if (_alive.Count == 0)
            {
                Win(-1); // 모두 나감
                return;
            }
            if (_alive.Count == 1)
            {
                Win(_alive[0]); // 상대가 모두 나감
                return;
            }
            switch (Kind)
            {
                case RoundKind.Race:
                    if (_passed.Count >= Math.Min(Qualify, _alive.Count))
                    {
                        EndRound();
                    }
                    break;
                case RoundKind.Survival:
                    if (StillIn <= Qualify)
                    {
                        EndRound();
                    }
                    break;
                default:
                    if (StillIn <= 1)
                    {
                        EndFinal();
                    }
                    break;
            }
        }

        private void EndFinal()
        {
            int winner = -1;
            foreach (int id in _alive)
            {
                if (!_out.Contains(id))
                {
                    winner = id;
                }
            }
            if (winner < 0)
            {
                winner = _out[_out.Count - 1]; // 모두 떨어짐 → 가장 늦게 떨어진 사람
            }
            _out.Remove(winner);
            int place = _alive.Count;
            foreach (int id in _out)
            {
                _places[id] = place--;
            }
            Win(winner);
        }

        private void EndRound()
        {
            List<int> through;
            if (Kind == RoundKind.Race)
            {
                // 시간 안에 아무도 완주 못 하면 탈락 없이 다음 라운드로
                through = _passed.Count > 0 ? new List<int>(_passed) : new List<int>(_alive);
            }
            else
            {
                through = _alive.FindAll(id => !_out.Contains(id));
            }

            int place = _alive.Count;
            foreach (int id in _out)
            {
                _places[id] = place--;
            }
            foreach (int id in _alive)
            {
                if (!through.Contains(id) && !_out.Contains(id))
                {
                    _places[id] = through.Count + 1; // 완주 못 한 사람은 공동 등수
                }
            }

            _alive.Clear();
            _alive.AddRange(through);
            _passed.Clear();
            _out.Clear();
            if (_alive.Count == 1)
            {
                Win(_alive[0]);
                return;
            }
            Phase = MatchPhase.Between;
        }

        private void Win(int id)
        {
            Winner = id;
            if (id >= 0)
            {
                _places[id] = 1;
            }
            Phase = MatchPhase.Over;
        }
    }
}
