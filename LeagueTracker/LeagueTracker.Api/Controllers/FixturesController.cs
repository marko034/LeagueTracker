using LeagueTracker.Application.DTOs.Fixtures;
using LeagueTracker.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeagueTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class FixturesController : ControllerBase
{
    private readonly IFixtureService _fixtureService;

    public FixturesController(IFixtureService fixtureService)
    {
        _fixtureService = fixtureService;
    }

    // POST jer se opcije šalju u telu; pregled ništa ne menja
    [HttpPost("preview")]
    public async Task<ActionResult<FixturePreviewDto>> Preview(FixtureOptionsDto options)
        => Ok(await _fixtureService.PreviewAsync(options));

    [HttpPost("generate")]
    public async Task<ActionResult<GenerateFixturesResultDto>> Generate(FixtureOptionsDto options)
        => Ok(await _fixtureService.GenerateAsync(options));
}