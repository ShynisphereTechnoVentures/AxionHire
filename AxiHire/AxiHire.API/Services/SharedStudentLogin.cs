using AxiCore.Identity;
using AxiCore.Persistence;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AxiHire.API.Services;

public sealed class SharedStudentLogin(AxiCoreDbContext core, IAxiPassportService passports)
{
    public async Task<AxiHireUserCredential?> LoginAsync(string email, string password, CancellationToken ct)
    {
        var account = await ValidateAsync(email, password, ct);
        if (account is null || account.MustResetPassword) return null;
        return await IdentityAsync(account, ct);
    }

    public async Task<AxiHireUserCredential?> ChangePasswordAsync(string email, string currentPassword, string newPassword, CancellationToken ct)
    {
        var account = await ValidateAsync(email, currentPassword, ct);
        if (account is null) return null;
        account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        account.MustResetPassword = false;
        await core.SaveChangesAsync(ct);
        return await IdentityAsync(account, ct);
    }

    private async Task<AxiCoreUser?> ValidateAsync(string email, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password) ||
            email.Length > 240 || System.Text.Encoding.UTF8.GetByteCount(password) > 72) return null;
        var normalized = email.Trim().ToLowerInvariant();
        var account = await core.Users.SingleOrDefaultAsync(x => x.Email.ToLower() == normalized && x.IsActive, ct);
        if (account is null || !await core.UserRoles.AnyAsync(x => x.UserId == account.Id && x.Role.Name == AxiCoreRoleNames.Student, ct))
            return null;
        // A previous enrollment identifies the product student. Job access does not require a current paid learning subscription.
        if (!await core.UserProductAccess.AnyAsync(x => x.UserId == account.Id &&
            (x.ProductCode == AxiCoreProductCodes.AxiPlus || x.ProductCode == AxiCoreProductCodes.AxiForge), ct)) return null;
        try { if (!BCrypt.Net.BCrypt.Verify(password, account.PasswordHash)) return null; }
        catch (BCrypt.Net.SaltParseException) { return null; }
        return account;
    }

    private async Task<AxiHireUserCredential> IdentityAsync(AxiCoreUser account, CancellationToken ct)
    {
        var passport = await passports.GetOrCreateAsync(account.Id, account.FullName, account.Email, ct);
        // This is only a token projection. Never persist another password or match a candidate by email.
        return new AxiHireUserCredential
        {
            Id = account.Id, UserName = account.Email, Email = account.Email, DisplayName = account.FullName,
            Role = "Student", CandidatePassportSnapshotId = passport.Id, IsActive = true
        };
    }
}
