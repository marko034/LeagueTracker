using LeagueTracker.Application.Enums;
using LeagueTracker.Application.Interfaces;
using LeagueTracker.Domain.Entities;
using LeagueTracker.Infrastructure.Data;
using LeagueTracker.Infrastructure.Identity;
using LeagueTracker.Infrastructure.Services;
using LeagueTracker.Infrastructure.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LeagueTracker.Tests.Auth;

/// <summary>
/// Izolovana SQLite in-memory baza sa pravim Identity stack-om, bez SQL Servera.
/// </summary>
internal sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public LeagueTrackerDbContext Context { get; }
    public UserManager<ApplicationUser> UserManager { get; }
    public AuthService AuthService { get; }
    public AccountApprovalService AccountApprovalService { get; }

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<LeagueTrackerDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequiredLength = 6;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<LeagueTrackerDbContext>();

        services.AddSingleton<ITokenService, FakeTokenService>();
        services.Configure<JwtSettings>(settings =>
        {
            settings.Key = "test-secret-key-with-at-least-32-characters";
            settings.Issuer = "test";
            settings.Audience = "test";
            settings.ExpiryMinutes = 15;
            settings.RefreshTokenDays = 7;
            settings.AbsoluteSessionDays = 30;
        });
        services.AddScoped<AuthService>();
        services.AddScoped<AccountApprovalService>();

        _provider = services.BuildServiceProvider();
        Context = _provider.GetRequiredService<LeagueTrackerDbContext>();
        Context.Database.EnsureCreated();

        UserManager = _provider.GetRequiredService<UserManager<ApplicationUser>>();
        AuthService = _provider.GetRequiredService<AuthService>();
        AccountApprovalService = _provider.GetRequiredService<AccountApprovalService>();
    }

    public async Task SeedRolesAsync()
    {
        Context.Roles.AddRange(
            new IdentityRole("Admin") { NormalizedName = "ADMIN" },
            new IdentityRole("Competitor") { NormalizedName = "COMPETITOR" });
        await Context.SaveChangesAsync();
    }

    public async Task<Player> AddPlayerAsync(string firstName = "Ana", string lastName = "Anić")
    {
        var player = new Player { FirstName = firstName, LastName = lastName };
        Context.Players.Add(player);
        await Context.SaveChangesAsync();
        return player;
    }

    public async Task<ApplicationUser> AddUserAsync(
        string email,
        AccountStatus status,
        int? playerId = null,
        string password = "Pass123!")
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = email,
            AccountStatus = status,
            PlayerId = playerId
        };

        var result = await UserManager.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
        return user;
    }

    public void Dispose()
    {
        Context.Dispose();
        _provider.Dispose();
        _connection.Dispose();
    }

    private sealed class FakeTokenService : ITokenService
    {
        public string GenerateToken(string userId, string email, string displayName, IList<string> roles)
            => $"access-token:{userId}:{string.Join(',', roles)}";
    }
}
