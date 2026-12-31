using LeagueTracker.Application.DTOs.Auth;
using LeagueTracker.Application.Enums;
using LeagueTracker.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace LeagueTracker.Tests.Auth;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_CreatesPendingAccount_WithoutPlayerRoleOrTokens()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();

        var success = await db.AuthService.RegisterAsync(new RegisterDto
        {
            Email = "novi@example.com",
            Password = "Pass123!",
            DisplayName = "Novi Igrač"
        });

        Assert.True(success);
        var user = await db.UserManager.FindByEmailAsync("novi@example.com");
        Assert.NotNull(user);
        Assert.Equal(AccountStatus.Pending, user.AccountStatus);
        Assert.Null(user.PlayerId);
        Assert.Empty(await db.UserManager.GetRolesAsync(user));
        Assert.Empty(await db.Context.RefreshTokens.ToListAsync());
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ReturnsFalse()
    {
        using var db = new TestDatabase();
        await db.AddUserAsync("postojeci@example.com", AccountStatus.Approved);

        var success = await db.AuthService.RegisterAsync(new RegisterDto
        {
            Email = "postojeci@example.com",
            Password = "Pass123!",
            DisplayName = "Duplikat"
        });

        Assert.False(success);
        Assert.Single(await db.Context.Users.ToListAsync());
    }

    [Fact]
    public async Task LoginAsync_WhenPendingAndPasswordCorrect_ThrowsForbiddenWithPendingMessage()
    {
        using var db = new TestDatabase();
        await db.AddUserAsync("cekajuci@example.com", AccountStatus.Pending);

        var ex = await Assert.ThrowsAsync<ForbiddenOperationException>(() =>
            db.AuthService.LoginAsync(new LoginDto { Email = "cekajuci@example.com", Password = "Pass123!" }));

        Assert.Contains("čeka odobravanje", ex.Message);
        Assert.Empty(await db.Context.RefreshTokens.ToListAsync());
    }

    [Fact]
    public async Task LoginAsync_WhenRejectedAndPasswordCorrect_ThrowsForbiddenWithRejectedMessage()
    {
        using var db = new TestDatabase();
        await db.AddUserAsync("odbijeni@example.com", AccountStatus.Rejected);

        var ex = await Assert.ThrowsAsync<ForbiddenOperationException>(() =>
            db.AuthService.LoginAsync(new LoginDto { Email = "odbijeni@example.com", Password = "Pass123!" }));

        Assert.Contains("odbijen", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordWrong_ReturnsNullWithoutRevealingStatus()
    {
        using var db = new TestDatabase();
        await db.AddUserAsync("cekajuci@example.com", AccountStatus.Pending);

        var result = await db.AuthService.LoginAsync(new LoginDto
        {
            Email = "cekajuci@example.com",
            Password = "PogresnaLozinka!"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_WhenApproved_ReturnsAuthResult()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var user = await db.AddUserAsync("odobreni@example.com", AccountStatus.Approved);
        await db.UserManager.AddToRoleAsync(user, "Competitor");

        var result = await db.AuthService.LoginAsync(new LoginDto
        {
            Email = "odobreni@example.com",
            Password = "Pass123!"
        });

        Assert.NotNull(result);
        Assert.Equal("Competitor", result.Role);
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
    }

    [Fact]
    public async Task RefreshAsync_WhenPending_RevokesTokensAndReturnsNull()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var user = await db.AddUserAsync("odobreni@example.com", AccountStatus.Approved);
        await db.UserManager.AddToRoleAsync(user, "Competitor");

        var login = await db.AuthService.LoginAsync(new LoginDto
        {
            Email = "odobreni@example.com",
            Password = "Pass123!"
        });
        Assert.NotNull(login);

        user.AccountStatus = AccountStatus.Pending;
        await db.Context.SaveChangesAsync();

        var refreshed = await db.AuthService.RefreshAsync(login.RefreshToken!);

        Assert.Null(refreshed);
        Assert.All(await db.Context.RefreshTokens.AsNoTracking().ToListAsync(), t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task RefreshAsync_WhenRejected_RevokesTokensAndReturnsNull()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        var user = await db.AddUserAsync("odobreni@example.com", AccountStatus.Approved);
        await db.UserManager.AddToRoleAsync(user, "Competitor");

        var login = await db.AuthService.LoginAsync(new LoginDto
        {
            Email = "odobreni@example.com",
            Password = "Pass123!"
        });
        Assert.NotNull(login);

        user.AccountStatus = AccountStatus.Rejected;
        await db.Context.SaveChangesAsync();

        var refreshed = await db.AuthService.RefreshAsync(login.RefreshToken!);

        Assert.Null(refreshed);
        Assert.All(await db.Context.RefreshTokens.AsNoTracking().ToListAsync(), t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task RefreshAsync_WhenApproved_RotatesToken()
    {
        using var db = new TestDatabase();
        await db.SeedRolesAsync();
        await db.AddUserAsync("odobreni@example.com", AccountStatus.Approved);

        var login = await db.AuthService.LoginAsync(new LoginDto
        {
            Email = "odobreni@example.com",
            Password = "Pass123!"
        });
        Assert.NotNull(login);

        var refreshed = await db.AuthService.RefreshAsync(login.RefreshToken!);

        Assert.NotNull(refreshed);
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        Assert.Null((await db.Context.RefreshTokens.SingleAsync(t => t.TokenHash == ComputeHash(refreshed.RefreshToken!))).RevokedAt);
    }

    private static string ComputeHash(string token) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
