using LeagueTracker.Application.DTOs.Fixtures;

namespace LeagueTracker.Application.Interfaces;

public interface IFixtureService
{
    Task<FixturePreviewDto> PreviewAsync(FixtureOptionsDto options);
    Task<GenerateFixturesResultDto> GenerateAsync(FixtureOptionsDto options);
}