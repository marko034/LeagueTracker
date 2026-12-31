using LeagueTracker.Application.DTOs.Auth;
using LeagueTracker.Application.Enums;
using LeagueTracker.Application.Exceptions;
using LeagueTracker.Application.Interfaces;
using LeagueTracker.Infrastructure.Data;
using LeagueTracker.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LeagueTracker.Infrastructure.Services;

public class AccountApprovalService : IAccountApprovalService
{
    private readonly LeagueTrackerDbContext _context;

    public AccountApprovalService(LeagueTrackerDbContext context)
    {
        _context = context;
    }

    public async Task<List<PendingAccountDto>> GetPendingAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.AccountStatus == AccountStatus.Pending)
            .OrderBy(u => u.DisplayName)
            .ThenBy(u => u.Email)
            .Select(u => new PendingAccountDto
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                DisplayName = u.DisplayName
            })
            .ToListAsync();
    }

    public async Task<bool> ApproveAsync(string userId, ApproveAccountDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return false;
        }

        if (user.AccountStatus != AccountStatus.Pending)
        {
            throw new BusinessRuleException("Nalog nije na čekanju.");
        }

        if (dto.PlayerId <= 0)
        {
            throw new BusinessRuleException("Morate izabrati igrača.");
        }

        if (!await _context.Players.AnyAsync(p => p.Id == dto.PlayerId))
        {
            throw new BusinessRuleException("Izabrani igrač ne postoji.");
        }

        if (await _context.Users.AnyAsync(u => u.PlayerId == dto.PlayerId && u.Id != userId))
        {
            throw new BusinessRuleException("Igrač je već vezan za drugi nalog.");
        }

        var competitorRole = await _context.Roles.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Name == "Competitor")
            ?? throw new BusinessRuleException("Uloga Competitor nije konfigurisana.");

        user.PlayerId = dto.PlayerId;
        user.AccountStatus = AccountStatus.Approved;

        if (!await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == competitorRole.Id))
        {
            _context.UserRoles.Add(new IdentityUserRole<string>
            {
                UserId = userId,
                RoleId = competitorRole.Id
            });
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RejectAsync(string userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return false;
        }

        if (user.AccountStatus != AccountStatus.Pending)
        {
            throw new BusinessRuleException("Nalog nije na čekanju.");
        }

        user.AccountStatus = AccountStatus.Rejected;
        user.PlayerId = null;

        var roles = await _context.UserRoles.Where(ur => ur.UserId == userId).ToListAsync();
        _context.UserRoles.RemoveRange(roles);

        await _context.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));

        await _context.SaveChangesAsync();
        return true;
    }
}
