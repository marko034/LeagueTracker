using LeagueTracker.Application.DTOs.Auth;
using LeagueTracker.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeagueTracker.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Admin")]
public class AccountApprovalsController : ControllerBase
{
    private readonly IAccountApprovalService _accountApprovalService;

    public AccountApprovalsController(IAccountApprovalService accountApprovalService)
    {
        _accountApprovalService = accountApprovalService;
    }

    [HttpGet]
    public async Task<ActionResult<List<PendingAccountDto>>> GetPending()
        => Ok(await _accountApprovalService.GetPendingAsync());

    [HttpPost("{userId}/approve")]
    public async Task<IActionResult> Approve(string userId, ApproveAccountDto dto)
        => await _accountApprovalService.ApproveAsync(userId, dto) ? Ok() : NotFound();

    [HttpPost("{userId}/reject")]
    public async Task<IActionResult> Reject(string userId)
        => await _accountApprovalService.RejectAsync(userId) ? Ok() : NotFound();
}
