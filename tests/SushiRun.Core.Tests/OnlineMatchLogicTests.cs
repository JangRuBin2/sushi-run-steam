using System.Linq;
using SushiRun.Core.Rules;
using Xunit;

public class OnlineMatchLogicTests
{
    private static OnlineMatchLogic New(int players)
    {
        var m = new OnlineMatchLogic();
        Assert.True(m.Start(Enumerable.Range(0, players)));
        return m;
    }

    [Fact]
    public void OnePlayerCannotStart()
    {
        var m = new OnlineMatchLogic();
        Assert.False(m.Start(new[] { 3 }));
        Assert.Equal(MatchPhase.Off, m.Phase);
    }

    [Fact]
    public void TwoPlayersGoStraightToFinal()
    {
        OnlineMatchLogic m = New(2);
        Assert.Equal(RoundKind.Final, m.Kind);
        m.Eliminated(0);
        Assert.Equal(MatchPhase.Over, m.Phase);
        Assert.Equal(1, m.Winner);
        Assert.Equal(2, m.PlaceOf(0));
        Assert.Equal(1, m.PlaceOf(1));
    }

    [Fact]
    public void EightPlayersPlayRaceSurvivalFinal()
    {
        OnlineMatchLogic m = New(8);
        Assert.Equal(RoundKind.Race, m.Kind);
        Assert.Equal(RoundRules.QualifyCount(8, 3, 1, 8), m.Qualify);
        for (int id = 7; m.Phase == MatchPhase.Playing; id--)
        {
            m.Finished(id);
        }
        Assert.Equal(MatchPhase.Between, m.Phase);
        Assert.Equal(new[] { 7, 6, 5, 4, 3 }, m.Alive);
        Assert.Equal(6, m.PlaceOf(0)); // 못 들어온 3명은 공동 6등

        m.NextRound();
        Assert.Equal(RoundKind.Survival, m.Kind);
        Assert.Equal(3, m.Qualify);
        m.Eliminated(7);
        m.Eliminated(3);
        Assert.Equal(MatchPhase.Between, m.Phase);
        Assert.Equal(5, m.PlaceOf(7));
        Assert.Equal(4, m.PlaceOf(3));

        m.NextRound();
        Assert.Equal(RoundKind.Final, m.Kind);
        m.Eliminated(6);
        m.Eliminated(4);
        Assert.Equal(5, m.Winner);
        Assert.Equal(3, m.PlaceOf(6));
        Assert.Equal(2, m.PlaceOf(4));
    }

    [Fact]
    public void LateDuplicateAndOutsiderReportsAreIgnored()
    {
        OnlineMatchLogic m = New(5); // 통과 3명
        m.Finished(0);
        m.Finished(0);
        m.Finished(99);
        m.Eliminated(1); // 레이스에는 탈락이 없음
        Assert.Equal(new[] { 0 }, m.Passed);
        m.Finished(1);
        m.Finished(2);
        Assert.Equal(MatchPhase.Between, m.Phase);
        m.Finished(3);
        Assert.Equal(new[] { 0, 1, 2 }, m.Alive);
    }

    [Fact]
    public void RaceTimeUp()
    {
        OnlineMatchLogic some = New(6);
        some.Finished(4);
        some.Finished(2);
        some.TimeUp();
        Assert.Equal(new[] { 4, 2 }, some.Alive);

        OnlineMatchLogic one = New(6);
        one.Finished(4);
        one.TimeUp();
        Assert.Equal(4, one.Winner);

        OnlineMatchLogic none = New(6); // 아무도 완주 못 하면 모두 다음 라운드로
        none.TimeUp();
        Assert.Equal(6, none.Alive.Count);
        Assert.Equal(MatchPhase.Between, none.Phase);
    }

    [Fact]
    public void FinalHasNoTimeLimit()
    {
        OnlineMatchLogic m = New(2);
        m.TimeUp();
        Assert.Equal(MatchPhase.Playing, m.Phase);
    }

    [Fact]
    public void LeavingPlayersNeverBlockTheMatch()
    {
        OnlineMatchLogic m = New(3); // 통과 2명
        m.Finished(0);
        m.Left(1);
        Assert.Equal(MatchPhase.Playing, m.Phase);
        m.Finished(2);
        Assert.Equal(MatchPhase.Between, m.Phase);
        m.Left(2);
        Assert.Equal(MatchPhase.Over, m.Phase);
        Assert.Equal(0, m.Winner);

        OnlineMatchLogic final = New(2);
        final.Left(0);
        Assert.Equal(1, final.Winner);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void EveryRoomSizeEndsWithOneWinner(int players)
    {
        OnlineMatchLogic m = New(players);
        for (int guard = 0; guard < 10 && m.Phase != MatchPhase.Over; guard++)
        {
            foreach (int id in m.Alive.ToArray())
            {
                if (m.Kind == RoundKind.Race)
                {
                    m.Finished(id);
                }
                else
                {
                    m.Eliminated(id);
                }
            }
            m.NextRound();
        }
        Assert.Equal(MatchPhase.Over, m.Phase);
        Assert.InRange(m.Winner, 0, players - 1);
        Assert.Equal(1, m.PlaceOf(m.Winner));
        for (int id = 0; id < players; id++)
        {
            Assert.InRange(m.PlaceOf(id), 1, players);
        }
    }
}
