using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiHire.Application.DTOs;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using AxiHire.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AxiCore.Priority0.Tests;

public sealed class AxiHireAccountAccessTests
{
    private const string Password = "Shared-student-password-123!";

    [Theory]
    [InlineData("AxiPlus")]
    [InlineData("AxiForge")]
    public async Task Students_use_shared_credentials_and_keep_their_existing_passport(string product)
    {
        using var factories = new SecurityApiFactories();
        var (client, services) = factories.Get("Hire");
        var userId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        using (var scope = services.CreateScope())
        {
            var core = scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>();
            SeedStudent(core, userId, product);
            await core.SaveChangesAsync();
            var hire = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();
            hire.CandidatePassportSnapshots.Add(new CandidatePassportSnapshot
            { Id = candidateId, AxiCoreUserId = userId, DisplayName = "Existing profile", EmployerProfileSharingConsent = false });
            var legacy = new AxiHireUserCredential { Role = "Student", Email = "student@test.invalid",
                NormalizedEmail = "STUDENT@TEST.INVALID", UserName = "legacy", NormalizedUserName = "LEGACY", CandidatePassportSnapshotId = candidateId };
            AxiHireCredentialHasher.SetPassword(legacy, "Old-local-password-123!");
            hire.Add(legacy);
            await hire.SaveChangesAsync();
        }
        var response = await client.PostAsJsonAsync("/api/auth/login", new { role = "Student", loginId = " STUDENT@test.invalid ", password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = (await response.Content.ReadFromJsonAsync<AxiHireLoginDto>())!;
        Assert.Equal(candidateId, login.CandidateId);
        Assert.Equal("Student", login.Role);
        Assert.Null(login.OrganizationId);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(login.Token);
        Assert.Contains(jwt.Claims, x => x.Type == ClaimTypes.NameIdentifier && x.Value == userId.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
            new { role = "Student", loginId = "student@test.invalid", password = "Old-local-password-123!" })).StatusCode);
        using (var scope = services.CreateScope())
        {
            var hire = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();
            Assert.Single(await hire.CandidatePassportSnapshots.ToListAsync());
            Assert.Single(await hire.AxiHireUserCredentials.ToListAsync()); // Only the pre-existing legacy credential.
            Assert.False((await hire.CandidatePassportSnapshots.SingleAsync()).EmployerProfileSharingConsent);
        }
        var change = await client.PostAsJsonAsync("/api/auth/reset-password", new
        { role = "Student", loginId = "student@test.invalid", currentPassword = Password, newPassword = "Changed-shared-password-456!" });
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        using (var scope = services.CreateScope())
        {
            var core = scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>();
            Assert.True(BCrypt.Net.BCrypt.Verify("Changed-shared-password-456!", (await core.Users.SingleAsync()).PasswordHash));
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
            new { role = "Student", loginId = "student@test.invalid", password = Password })).StatusCode);
    }

    [Fact]
    public async Task First_student_login_creates_one_private_passport_without_a_password_copy()
    {
        using var factories = new SecurityApiFactories();
        var (client, services) = factories.Get("Hire");
        var userId = Guid.NewGuid();
        using (var scope = services.CreateScope())
        {
            var core = scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>();
            SeedStudent(core, userId, "AxiForge");
            await core.SaveChangesAsync();
        }
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login",
                new { role = "Student", loginId = "student@test.invalid", password = Password })).StatusCode);
        using (var scope = services.CreateScope())
        {
            var hire = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();
            var passport = Assert.Single(await hire.CandidatePassportSnapshots.ToListAsync());
            Assert.Equal(userId, passport.AxiCoreUserId);
            Assert.False(passport.EmployerProfileSharingConsent);
            Assert.Empty(hire.AxiHireUserCredentials);
        }
    }

    [Theory]
    [InlineData(false, false, "Student", "AxiPlus")]
    [InlineData(true, true, "Student", "AxiPlus")]
    [InlineData(true, false, "Admin", "AxiPlus")]
    [InlineData(true, false, "Student", "OtherProduct")]
    public async Task Ineligible_shared_accounts_cannot_enter_as_students(bool active, bool resetRequired, string role, string product)
    {
        using var factories = new SecurityApiFactories();
        var (client, services) = factories.Get("Hire");
        using (var scope = services.CreateScope())
        {
            var core = scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>();
            SeedStudent(core, Guid.NewGuid(), product, active, resetRequired, role);
            await core.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
            new { role = "Student", loginId = "student@test.invalid", password = Password })).StatusCode);
        using var verify = services.CreateScope();
        Assert.Empty(verify.ServiceProvider.GetRequiredService<AxiHireDbContext>().CandidatePassportSnapshots);
    }

    [Fact]
    public async Task Recruiter_registration_fixes_role_and_organization_and_supports_email_login()
    {
        using var factories = new SecurityApiFactories();
        var (client, services) = factories.Get("Hire");
        var otherOrganization = Guid.NewGuid();
        var request = new { fullName = "Recruiter Test", email = "recruiter@test.invalid", organizationName = "Test Company",
            password = Password, role = "Admin", organizationId = otherOrganization, isVerified = true };
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/register-recruiter", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/auth/register-recruiter", request)).StatusCode);
        var response = await client.PostAsJsonAsync("/api/auth/login", new { role = "Employer", loginId = request.email, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = (await response.Content.ReadFromJsonAsync<AxiHireLoginDto>())!;
        Assert.Equal("Employer", login.Role);
        Assert.Null(login.CandidateId);
        Assert.NotEqual(otherOrganization, login.OrganizationId);
        Assert.NotNull(login.OrganizationId);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
            new { role = "Admin", loginId = request.email, password = Password })).StatusCode);
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();
        Assert.False((await db.RecruiterOrganizations.SingleAsync()).IsVerified);
        Assert.NotEqual(Password, (await db.AxiHireUserCredentials.SingleAsync()).PasswordHash);
    }

    [Fact]
    public async Task Recruiter_registration_rejects_invalid_input_without_creating_records()
    {
        using var factories = new SecurityApiFactories();
        var (client, services) = factories.Get("Hire");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/register-recruiter",
            new { fullName = " ", email = "not-email", organizationName = " ", password = "weak" })).StatusCode);
        using var scope = services.CreateScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<AxiHireDbContext>().RecruiterOrganizations);
    }

    private static void SeedStudent(AxiCoreDbContext core, Guid id, string product, bool active = true, bool reset = false, string roleName = "Student")
    {
        var role = new AxiCoreRole { Name = roleName };
        core.Users.Add(new AxiCoreUser { Id = id, Email = "student@test.invalid", FullName = "Shared Student",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password), IsActive = active, MustResetPassword = reset });
        core.UserRoles.Add(new AxiCoreUserRole { UserId = id, Role = role });
        core.UserProductAccess.Add(new AxiCoreProductAccess { UserId = id, ProductCode = product, Status = "Inactive", ExpiresAt = DateTime.UtcNow.AddDays(-1) });
    }
}
