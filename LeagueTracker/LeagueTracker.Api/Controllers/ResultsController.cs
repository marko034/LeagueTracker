
using LeagueTracker.Application.DTOs.Results;
using LeagueTracker.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LeagueTracker.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ResultsController : ControllerBase
{
    private readonly IResultsService _resultsService;

    public ResultsController(IResultsService resultsService)
    {
        _resultsService = resultsService;
    }

    [HttpGet("rounds")]
    public async Task<ActionResult<List<RoundSummaryDto>>> GetRounds([FromQuery] int seasonId)
        => Ok(await _resultsService.GetRoundsAsync(seasonId));

    [HttpGet]
    public async Task<ActionResult<List<MatchResultDto>>> GetRound([FromQuery] int seasonId, [FromQuery] int round)
        => Ok(await _resultsService.GetRoundAsync(seasonId, round));
}
