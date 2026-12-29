using LeagueTracker.Domain.Entities;
using System.Text.Json.Serialization;

namespace LeagueTracker.Application.DTOs.Results;

public class RoundSummaryDto
{
    public int Round { get; set; }
    public int Matches { get; set; }
    public int WithResult { get; set; }
}

public class PlayerRefDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class SetResultDto
{
    public int SetNumber { get; set; }
    public int HomeScore { get; set; }
    public int AwayScore { get; set; }
}

public class GameResultDto
{
    public int Id { get; set; }
    public GameType Type { get; set; }

    // Pojedinačna polja služe samo za učitavanje iz baze, klijent dobija liste (HomePlayers, AwayPlayers)
    [JsonIgnore] public PlayerRefDto HomePlayer1 { get; set; } = null!;
    [JsonIgnore] public PlayerRefDto? HomePlayer2 { get; set; }
    [JsonIgnore] public PlayerRefDto AwayPlayer1 { get; set; } = null!;
    [JsonIgnore] public PlayerRefDto? AwayPlayer2 { get; set; }

    public List<SetResultDto> Sets { get; set; } = new();

    public IReadOnlyList<PlayerRefDto> HomePlayers =>
        HomePlayer2 is null ? new[] { HomePlayer1 } : new[] { HomePlayer1, HomePlayer2 };

    public IReadOnlyList<PlayerRefDto> AwayPlayers =>
        AwayPlayer2 is null ? new[] { AwayPlayer1 } : new[] { AwayPlayer1, AwayPlayer2 };

    // Isto pravilo kao u GameService: pobednik je onaj ko je osvojio više setova
    public int HomeSetsWon => Sets.Count(s => s.HomeScore > s.AwayScore);
    public int AwaySetsWon => Sets.Count(s => s.AwayScore > s.HomeScore);
    public bool HomeWon => HomeSetsWon > AwaySetsWon;
    public bool AwayWon => AwaySetsWon > HomeSetsWon;
}

public class MatchResultDto
{
    public int Id { get; set; }
    public int Round { get; set; }
    public DateTime ScheduledAt { get; set; }
    public string Status { get; set; } = string.Empty;

    public int HomeTeamId { get; set; }
    public string HomeTeamName { get; set; } = string.Empty;
    public string? HomeTeamLogoUrl { get; set; }

    public int AwayTeamId { get; set; }
    public string AwayTeamName { get; set; } = string.Empty;
    public string? AwayTeamLogoUrl { get; set; }

    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }

    public List<GameResultDto> Games { get; set; } = new();
}
