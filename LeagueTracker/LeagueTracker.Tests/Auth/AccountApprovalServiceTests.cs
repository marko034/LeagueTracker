using LeagueTracker.Application.DTOs.Auth;
using LeagueTracker.Application.Enums;
using LeagueTracker.Application.Exceptions;
using LeagueTracker.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace LeagueTracker.Tests.Auth;

public class AccountApprovalServiceTests
{
    [Fact]
    public async Task GetPendingAsync_ReturnsOnlyPendingAccounts()
    {
        using var db = new TestDatabase();
        await db.AddUserAsync("pending@example.com", AccountStatus.Pending);
        await db.AddUserAsync("approved@example.com", AccountStatus.Approved);
        await db.AddUserAsync("rejected@example.com", AccountStatus.Rejected);

        var pending = await db.AccountApprovalService.GetPendingAsync();

        Assert.Single(pending);
        Assert.Equal("pending@example.com", pending[0].Email);
        Assert.Equal("pending@example.com", pending[0].DisplayName);
    }

    [Fact]
    public async Task ApproveAsync_AssignsPlayerStatusAndCompetitorRole()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var player = await db.AddPlayerAsync();
        var user = await db.AddUserAsync("pending@example.com", AccountStatus.Pending);

        var result = await db.AccountApprovalService.ApproveAsync(user.Id, new ApproveAccountDto { PlayerId = player.Id });

        Assert.True(result);
        await db.Context.Entry(user).ReloadAsync();
        Assert.Equal(AccountStatus.Approved, user.AccountStatus);
        Assert.Equal(player.Id, user.PlayerId);
        Assert.Equal(new[] { "Competitor" }, await db.UserManager.GetRolesAsync(user));
    }

    [Fact]
    public async Task ApproveAsync_WhenPlayerAlreadyLinked_ThrowsBusinessRuleException()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var player = await db.AddPlayerAsync();
        await db.AddUserAsync("prvi@example.com", AccountStatus.Approved, player.Id);
        var pending = await db.AddUserAsync("drugi@example.com", AccountStatus.Pending);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            db.AccountApprovalService.ApproveAsync(pending.Id, new ApproveAccountDto { PlayerId = player.Id }));

        Assert.Contains("već vezan", ex.Message);
        await db.Context.Entry(pending).ReloadAsync();
        Assert.Equal(AccountStatus.Pending, pending.AccountStatus);
        Assert.Null(pending.PlayerId);
    }

    [Fact]
    public async Task ApproveAsync_WhenPlayerDoesNotExist_ThrowsBusinessRuleException()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var user = await db.AddUserAsync("pending@example.com", AccountStatus.Pending);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            db.AccountApprovalService.ApproveAsync(user.Id, new ApproveAccountDto { PlayerId = 999 }));
    }

    [Fact]
    public async Task ApproveAsync_WhenPlayerNotSelected_ThrowsBusinessRuleException()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var user = await db.AddUserAsync("pending@example.com", AccountStatus.Pending);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            db.AccountApprovalService.ApproveAsync(user.Id, new ApproveAccountDto { PlayerId = 0 }));
    }

    [Fact]
    public async Task ApproveAsync_WhenAccountNotPending_ThrowsBusinessRuleException()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var player = await db.AddPlayerAsync();
        var user = await db.AddUserAsync("approved@example.com", AccountStatus.Approved);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            db.AccountApprovalService.ApproveAsync(user.Id, new ApproveAccountDto { PlayerId = player.Id }));
    }

    [Fact]
    public async Task ApproveAsync_WhenUserDoesNotExist_ReturnsFalse()
    {
        using var db = new TestDatabase();
        var player = await db.AddPlayerAsync();

        Assert.False(await db.AccountApprovalService.ApproveAsync("nepostojeci", new ApproveAccountDto { PlayerId = player.Id }));
    }

    [Fact]
    public async Task RejectAsync_SetsRejectedClearsRolesAndRevokesTokens()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var user = await db.AddUserAsync("pending@example.com", AccountStatus.Pending);
        await db.UserManager.AddToRoleAsync(user, "Competitor");
        db.Context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = "HASH",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            FamilyId = Guid.NewGuid(),
            SessionStartedAt = DateTime.UtcNow
        });
        await db.Context.SaveChangesAsync();

        var result = await db.AccountApprovalService.RejectAsync(user.Id);

        Assert.True(result);
        await db.Context.Entry(user).ReloadAsync();
        Assert.Equal(AccountStatus.Rejected, user.AccountStatus);
        Assert.Null(user.PlayerId);
        Assert.Empty(await db.UserManager.GetRolesAsync(user));
        Assert.All(await db.Context.RefreshTokens.AsNoTracking().ToListAsync(), t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task RejectAsync_WhenAccountNotPending_ThrowsBusinessRuleException()
    {
        using var db = new TestDatabase();
        var user = await db.AddUserAsync("approved@example.com", AccountStatus.Approved);

        await Assert.ThrowsAsync<BusinessRuleException>(() => db.AccountApprovalService.RejectAsync(user.Id));
    }

    [Fact]
    public async Task RejectAsync_WhenUserDoesNotExist_ReturnsFalse()
    {
        using var db = new TestDatabase();

        Assert.False(await db.AccountApprovalService.RejectAsync("nepostojeci"));
    }

    [Fact]
    public async Task PlayerIdIndex_IsUnique_AndNewUsersDefaultToPending()
    {
        using var db = new TestDatabase();
        var player = await db.AddPlayerAsync();

        var index = db.Context.Model.FindEntityType(typeof(ApplicationUser))!
            .GetIndexes()
            .Single(i => i.Properties.Any(p => p.Name == nameof(ApplicationUser.PlayerId)));
        Assert.True(index.IsUnique);
        Assert.Equal(AccountStatus.Pending, new ApplicationUser().AccountStatus);

        await db.AddUserAsync("prvi@example.com", AccountStatus.Approved, player.Id);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.AddUserAsync("drugi@example.com", AccountStatus.Approved, player.Id));
        db.Context.ChangeTracker.Clear();

        // Više naloga bez vezanog igrača je dozvoljeno.
        await db.AddUserAsync("bez-igraca-1@example.com", AccountStatus.Pending);
        await db.AddUserAsync("bez-igraca-2@example.com", AccountStatus.Pending);
    }
}
