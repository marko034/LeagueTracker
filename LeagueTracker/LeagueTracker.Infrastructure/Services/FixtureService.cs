using LeagueTracker.Application.DTOs.Fixtures;
using LeagueTracker.Application.Exceptions;
using LeagueTracker.Application.Interfaces;
using LeagueTracker.Application.Scheduling;
using LeagueTracker.Domain.Entities;
using LeagueTracker.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LeagueTracker.Infrastructure.Services;

public class FixtureService : IFixtureService
{
    private readonly LeagueTrackerDbContext _context;
    private readonly IMatchNotifier _matchNotifier;

    public FixtureService(LeagueTrackerDbContext context, IMatchNotifier matchNotifier)
    {
        _context = context;
        _matchNotifier = matchNotifier;
    }

    // Pregled ništa ne menja u bazi
    public Task<FixturePreviewDto> PreviewAsync(FixtureOptionsDto options) => BuildPreviewAsync(options);

    public async Task<GenerateFixturesResultDto> GenerateAsync(FixtureOptionsDto options)
    {
        // Sve ili ništa: brisanje starih i pravljenje novih mečeva je jedna transakcija
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var preview = await BuildPreviewAsync(options);

        if (preview.HasPlayedMatches)
        {
            throw new BusinessRuleException(
                "Sezona već ima započete ili odigrane mečeve, pa se raspored ne može ponovo napraviti.");
        }

        if (preview.ExistingScheduledMatches > 0 && !options.ReplaceExisting)
        {
            throw new BusinessRuleException(
                $"Sezona već ima {preview.ExistingScheduledMatches} zakazanih mečeva. Potvrdite zamenu da bi se obrisali i napravili ponovo.");
        }

        var replaced = 0;
        if (preview.ExistingScheduledMatches > 0)
        {
            replaced = await _context.Matches
                .Where(m => m.SeasonId == options.SeasonId && m.Status == MatchStatus.Scheduled)
                .ExecuteDeleteAsync();
        }

        foreach (var round in preview.Rounds)
        {
            foreach (var match in round.Matches)
            {
                _context.Matches.Add(new Match
                {
                    SeasonId = options.SeasonId,
                    Round = round.Round,
                    ScheduledAt = round.Date,
                    HomeTeamId = match.HomeTeamId,
                    AwayTeamId = match.AwayTeamId,
                    Status = MatchStatus.Scheduled
                });
            }
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        // 0 = "više mečeva odjednom"; klijenti ionako samo ponovo učitavaju podatke sezone
        await _matchNotifier.NotifyMatchUpdatedAsync(0, options.SeasonId);

        return new GenerateFixturesResultDto
        {
            MatchesCreated = preview.MatchCount,
            MatchesReplaced = replaced
        };
    }

    private async Task<FixturePreviewDto> BuildPreviewAsync(FixtureOptionsDto options)
    {
        if (options.StartDate == default)
        {
            throw new BusinessRuleException("Početak prvog kola je obavezan.");
        }

        if (options.DaysBetweenRounds is < 1 or > 60)
        {
            throw new BusinessRuleException("Razmak između kola mora biti između 1 i 60 dana.");
        }

        if (!await _context.Seasons.AnyAsync(s => s.Id == options.SeasonId))
        {
            throw new BusinessRuleException("Sezona ne postoji.");
        }

        // Redosled po ID-ju je namerno: isti ulaz uvek daje isti raspored, pa se pregled i snimanje poklapaju
        var teams = await _context.TeamSeasons
            .AsNoTracking()
            .Where(ts => ts.SeasonId == options.SeasonId)
            .OrderBy(ts => ts.TeamId)
            .Select(ts => new { ts.TeamId, ts.Team.Name })
            .ToListAsync();

        if (teams.Count < 2)
        {
            throw new BusinessRuleException("Za pravljenje rasporeda potrebna su bar dva tima prijavljena u sezonu.");
        }

        var existingScheduled = await _context.Matches
            .CountAsync(m => m.SeasonId == options.SeasonId && m.Status == MatchStatus.Scheduled);

        var hasPlayed = await _context.Matches
            .AnyAsync(m => m.SeasonId == options.SeasonId && m.Status != MatchStatus.Scheduled);

        var rounds = RoundRobinScheduler.Generate(teams.Select(t => t.TeamId).ToList(), options.DoubleRoundRobin);
        var names = teams.ToDictionary(t => t.TeamId, t => t.Name);

        return new FixturePreviewDto
        {
            TeamCount = teams.Count,
            RoundCount = rounds.Count,
            MatchCount = rounds.Sum(r => r.Pairings.Count),
            ExistingScheduledMatches = existingScheduled,
            HasPlayedMatches = hasPlayed,
            Rounds = rounds.Select(r => new FixtureRoundDto
            {
                Round = r.Round,
                Date = options.StartDate.AddDays((r.Round - 1) * options.DaysBetweenRounds),
                ByeTeamName = r.ByeTeamId is { } bye ? names[bye] : null,
                Matches = r.Pairings.Select(p => new FixtureMatchDto
                {
                    HomeTeamId = p.HomeTeamId,
                    HomeTeamName = names[p.HomeTeamId],
                    AwayTeamId = p.AwayTeamId,
                    AwayTeamName = names[p.AwayTeamId]
                }).ToList()
            }).ToList()
        };
    }
}