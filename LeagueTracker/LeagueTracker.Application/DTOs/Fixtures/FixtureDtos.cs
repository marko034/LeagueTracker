namespace LeagueTracker.Application.DTOs.Fixtures;

public class FixtureOptionsDto
{
    public int SeasonId { get; set; }
    public DateTime StartDate { get; set; }
    public int DaysBetweenRounds { get; set; } = 7;
    public bool DoubleRoundRobin { get; set; }
    public bool ReplaceExisting { get; set; }
}

public class FixtureMatchDto
{
    public int HomeTeamId { get; set; }
    public string HomeTeamName { get; set; } = string.Empty;
    public int AwayTeamId { get; set; }
    public string AwayTeamName { get; set; } = string.Empty;
}

public class FixtureRoundDto
{
    public int Round { get; set; }
    public DateTime Date { get; set; }
    public string? ByeTeamName { get; set; }
    public List<FixtureMatchDto> Matches { get; set; } = new();
}

public class FixturePreviewDto
{
    public int TeamCount { get; set; }
    public int RoundCount { get; set; }
    public int MatchCount { get; set; }
    public int ExistingScheduledMatches { get; set; }
    public bool HasPlayedMatches { get; set; }
    public List<FixtureRoundDto> Rounds { get; set; } = new();
}

public class GenerateFixturesResultDto
{
    public int MatchesCreated { get; set; }
    public int MatchesReplaced { get; set; }
}