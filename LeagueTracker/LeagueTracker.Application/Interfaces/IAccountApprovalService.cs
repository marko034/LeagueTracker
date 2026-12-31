using LeagueTracker.Application.DTOs.Auth;

namespace LeagueTracker.Application.Interfaces;

public interface IAccountApprovalService
{
    Task<List<PendingAccountDto>> GetPendingAsync();
    Task<bool> ApproveAsync(string userId, ApproveAccountDto dto);
    Task<bool> RejectAsync(string userId);
}
