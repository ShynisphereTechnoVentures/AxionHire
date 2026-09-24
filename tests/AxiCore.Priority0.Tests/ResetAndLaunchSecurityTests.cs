using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiForge.Application.DTOs.Auth;
using AxiForge.Application.DTOs.Launch;
using AxiForge.Application.Interfaces;
using AxiForge.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace AxiCore.Priority0.Tests;

public sealed class ResetAndLaunchSecurityTests
{
    [Fact]
    public async Task Password_reset_is_single_use_and_rejects_tampering()
    {
        await using var db = NewContext();
        var account = new AxiCoreUser
        {
            Email = "student@example.test", FullName = "Student",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("original-password")
        };
        db.Users.Add(account);
        await db.SaveChangesAsync();
        var mail = new CapturingEmail();
        var service = CreateService(db, mail, new LaunchStub());
        Assert.True(await service.RequestPasswordResetAsync(new PasswordResetRequestDto { Email = account.Email }, default));
        Assert.StartsWith("https://forge.example.test/reset-password?token=", mail.Link);
        var token = Uri.UnescapeDataString(mail.Link.Split("token=")[1]);
        Assert.False(await service.CompletePasswordResetAsync(new CompletePasswordResetRequestDto
        {
            Token = token + "x", NewPassword = "replacement-password"
        }, default));
        Assert.True(await service.CompletePasswordResetAsync(new CompletePasswordResetRequestDto
        {
            Token = token, NewPassword = "replacement-password"
        }, default));
        Assert.True(BCrypt.Net.BCrypt.Verify("replacement-password", account.PasswordHash));
        Assert.False(await service.CompletePasswordResetAsync(new CompletePasswordResetRequestDto
        {
            Token = token, NewPassword = "another-password"
        }, default));
    }

    [Fact]
    public async Task Unknown_reset_email_does_not_disclose_account_existence()
    {
        await using var db = NewContext();
        var mail = new CapturingEmail();
        Assert.True(await CreateService(db, mail, new LaunchStub()).RequestPasswordResetAsync(
            new PasswordResetRequestDto { Email = "unknown@example.test" }, default));
        Assert.Equal("", mail.Link);
    }

    [Fact]
    public async Task Launch_uses_existing_core_identity_and_never_provisions_unknown_or_revoked_accounts()
    {
        await using var db = NewContext();
        var account = new AxiCoreUser { Email = "real@example.test", FullName = "Real Student" };
        var access = new AxiCoreProductAccess
        {
            UserId = account.Id, ProductCode = AxiCoreProductCodes.AxiForge, Status = AxiCoreProductAccessStatuses.Active
        };
        db.Users.Add(account);
        db.UserProductAccess.Add(access);
        await db.SaveChangesAsync();
        var launch = new LaunchStub { UserId = account.Id };
        var service = CreateService(db, new CapturingEmail(), launch);
        var response = await service.LoginFromLaunchAsync("signed-token", default);
        Assert.NotNull(response);
        Assert.Equal(account.Email, response.Email);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.Token);
        Assert.Contains(jwt.Claims, x => x.Type == ClaimTypes.NameIdentifier && x.Value == account.Id.ToString());

        access.Status = AxiCoreProductAccessStatuses.Inactive;
        await db.SaveChangesAsync();
        Assert.Null(await service.LoginFromLaunchAsync("signed-token", default));
        launch.UserId = Guid.NewGuid();
        Assert.Null(await service.LoginFromLaunchAsync("signed-token", default));
        Assert.Single(await db.Users.ToListAsync());
        Assert.Single(await db.UserProductAccess.ToListAsync());
    }

    [Fact]
    public async Task Concurrent_password_updates_use_optimistic_concurrency()
    {
        var options = new DbContextOptionsBuilder<AxiCoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var first = new AxiCoreDbContext(options);
        await using var second = new AxiCoreDbContext(options);
        var account = new AxiCoreUser { PasswordHash = "old" };
        first.Users.Add(account);
        await first.SaveChangesAsync();
        var stale = await second.Users.SingleAsync();
        account.PasswordHash = "first";
        await first.SaveChangesAsync();
        stale.PasswordHash = "second";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    private static AxiCoreDbContext NewContext() => new(new DbContextOptionsBuilder<AxiCoreDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static AxiForgeAuthService CreateService(AxiCoreDbContext db, CapturingEmail email, LaunchStub launch)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = SecurityApiFactories.Key, ["Jwt:Issuer"] = "security-tests", ["Jwt:Audience"] = "security-tests",
            ["EmailDelivery:AppBaseUrl"] = "https://forge.example.test"
        }).Build();
        return new(db, configuration, launch, email, NullLogger<AxiForgeAuthService>.Instance);
    }

    private sealed class LaunchStub : ILaunchTokenService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public LaunchValidationResponseDto Validate(string token) => new() { IsValid = true, StudentId = UserId.ToString() };
    }

    private sealed class CapturingEmail : IEmailDeliveryService
    {
        public string Link { get; private set; } = "";
        public Task SendPasswordResetAsync(string email, string name, string link, CancellationToken token)
        {
            Link = link; return Task.CompletedTask;
        }
        public Task SendEmailConfirmationAsync(string email, string name, string link, CancellationToken token) =>
            Task.CompletedTask;
    }
}