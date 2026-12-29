using LeagueTracker.Application.DTOs.Results;

namespace LeagueTracker.Application.Interfaces;

public interface IResultsService
{
    Task<List<RoundSummaryDto>> GetRoundsAsync(int seasonId);
    Task<List<MatchResultDto>> GetRoundAsync(int seasonId, int round);
}
