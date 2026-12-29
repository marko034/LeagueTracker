using LeagueTracker.Application.DTOs.Results;
using LeagueTracker.Application.Interfaces;
using LeagueTracker.Domain.Entities;
using LeagueTracker.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LeagueTracker.Infrastructure.Services;

public class ResultsService : IResultsService
{
    private readonly LeagueTrackerDbContext _context;

    public ResultsService(LeagueTrackerDbContext context)
    {
        _context = context;
    }

    public async Task<List<MatchResultDto>> GetRoundAsync(int seasonId, int round)
    {
        return await _context.Matches
            .AsNoTracking()
            .Where(m => m.SeasonId == seasonId && m.Round == round && m.Status != MatchStatus.Scheduled)
            .OrderBy(m => m.ScheduledAt)
            .Select(m => new MatchResultDto
            {
                Id = m.Id,
                Round = m.Round,
                ScheduledAt = m.ScheduledAt,
                Status = m.Status.ToString(),
                HomeTeamId = m.HomeTeamId,
                HomeTeamName = m.HomeTeam.Name,
                HomeTeamLogoUrl = m.HomeTeam.LogoUrl,
                AwayTeamId = m.AwayTeamId,
                AwayTeamName = m.AwayTeam.Name,
                AwayTeamLogoUrl = m.AwayTeam.LogoUrl,
                HomeScore = m.HomeScore,
                AwayScore = m.AwayScore,
                Games = m.Games
                    .OrderBy(g => g.Id)
                    .Select(g => new GameResultDto
                    {
                        Id = g.Id,
                        Type = g.Type,
                        HomePlayer1 = new PlayerRefDto
                        {
                            Id = g.HomePlayer1.Id,
                            Name = g.HomePlayer1.FirstName + " " + g.HomePlayer1.LastName
                        },
                        HomePlayer2 = g.HomePlayer2 == null ? null : new PlayerRefDto
                        {
                            Id = g.HomePlayer2.Id,
                            Name = g.HomePlayer2.FirstName + " " + g.HomePlayer2.LastName
                        },
                        AwayPlayer1 = new PlayerRefDto
                        {
                            Id = g.AwayPlayer1.Id,
                            Name = g.AwayPlayer1.FirstName + " " + g.AwayPlayer1.LastName
                        },
                        AwayPlayer2 = g.AwayPlayer2 == null ? null : new PlayerRefDto
                        {
                            Id = g.AwayPlayer2.Id,
                            Name = g.AwayPlayer2.FirstName + " " + g.AwayPlayer2.LastName
                        },
                        Sets = g.Sets
                            .OrderBy(s => s.SetNumber)
                            .Select(s => new SetResultDto
                            {
                                SetNumber = s.SetNumber,
                                HomeScore = s.HomeScore,
                                AwayScore = s.AwayScore
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<List<RoundSummaryDto>> GetRoundsAsync(int seasonId)
    {
        var rounds = await _context.Matches
            .AsNoTracking()
            .Where(m => m.SeasonId == seasonId)
            .GroupBy(m => m.Round)
            .Select(g => new RoundSummaryDto
            {
                Round = g.Key,
                Matches = g.Count(),
                WithResult = g.Count(m => m.Status != MatchStatus.Scheduled)
            })
            .ToListAsync();

        return rounds.Where(r => r.WithResult > 0).OrderBy(r => r.Round).ToList();
    }
}
