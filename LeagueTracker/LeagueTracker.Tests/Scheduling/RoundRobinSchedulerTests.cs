

using LeagueTracker.Application.Scheduling;

namespace LeagueTracker.Tests.Scheduling;

public class RoundRobinSchedulerTests
{
    private static List<int> Teams(int count) => Enumerable.Range(1, count).ToList();

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    public void EvenTeams_EveryTeamPlayEachRound_AndEveryPairMeetsOnce(int teamCount)
    {
        var rounds = RoundRobinScheduler.Generate(Teams(teamCount), doubleRoundRobin: false);

        Assert.Equal(teamCount - 1, rounds.Count);

        foreach (var round in rounds)
        {
            Assert.Null(round.ByeTeamId);

            var playing = round.Pairings.SelectMany(p => new[] { p.HomeTeamId, p.AwayTeamId }).ToList();
            Assert.Equal(teamCount, playing.Count);
            Assert.Equal(teamCount, playing.Distinct().Count());
        }

        var pairs = rounds.SelectMany(r => r.Pairings)
            .Select(p => (Math.Min(p.HomeTeamId, p.AwayTeamId), Math.Max(p.HomeTeamId, p.AwayTeamId)))
            .ToList();

        Assert.Equal(teamCount * (teamCount - 1) / 2, pairs.Count);
        Assert.Equal(pairs.Count, pairs.Distinct().Count());
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    public void OddTeams_EachTeamHasExactlyOneBye(int teamCount)
    {
        var rounds = RoundRobinScheduler.Generate(Teams(teamCount), doubleRoundRobin: false);

        Assert.Equal(teamCount, rounds.Count);
        Assert.All(rounds, r => Assert.NotNull(r.ByeTeamId));
        Assert.All(rounds, r => Assert.Equal((teamCount - 1) / 2, r.Pairings.Count));
        Assert.Equal(teamCount, rounds.Select(r => r.ByeTeamId!.Value).Distinct().Count());
    }

    [Fact]
    public void DoubleRoundRobin_EveryTeamHostsEveryOtherTeamExactlyOnce()
    {
        var rounds = RoundRobinScheduler.Generate(Teams(4), doubleRoundRobin: true);

        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, rounds.Select(r => r.Round));

        var fixtures = rounds.SelectMany(r => r.Pairings).Select(p => (p.HomeTeamId, p.AwayTeamId)).ToList();

        Assert.Equal(12, fixtures.Count);          // 4 * 3
        Assert.Equal(12, fixtures.Distinct().Count());

        foreach (var team in Teams(4))
        {
            Assert.Equal(3, fixtures.Count(f => f.HomeTeamId == team));
            Assert.Equal(3, fixtures.Count(f => f.AwayTeamId == team));
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    public void SingleRoundRobin_HomeAndAwayGamesAreBalanced(int teamCount)
    {
        var fixtures = RoundRobinScheduler.Generate(Teams(teamCount), doubleRoundRobin: false)
            .SelectMany(r => r.Pairings)
            .ToList();

        foreach (var team in Teams(teamCount))
        {
            var home = fixtures.Count(f => f.HomeTeamId == team);
            var away = fixtures.Count(f => f.AwayTeamId == team);

            Assert.InRange(Math.Abs(home - away), 0, 1);
        }
    }

    [Fact]
    public void FewerThanTwoTeams_Throws()
    {
        Assert.Throws<ArgumentException>(() => RoundRobinScheduler.Generate(Teams(1), false));
    }
}
