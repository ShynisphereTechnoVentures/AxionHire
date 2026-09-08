using AxiCore.Identity;
using AxiCore.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Services;

public sealed class AxiCoreAccountProvisioningService
{
    private readonly AxiCoreDbContext _axiCoreContext;

    /// <summary>
    /// Initializes a new instance of AxiCoreAccountProvisioningService.
    /// </summary>
    public AxiCoreAccountProvisioningService(AxiCoreDbContext context)
    {
        Console.WriteLine("Entering -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> AxiCoreAccountProvisioningService");
        try
        {
            _axiCoreContext = context;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> AxiCoreAccountProvisioningService -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> AxiCoreAccountProvisioningService");
        }
    }

    /// <summary>
    /// Creates or updates a shared AxiCore student user and grants selected product access.
    /// Returns the shared AxiCore user identifier for cross-product account linking.
    /// </summary>
    public async Task<Guid> ProvisionStudentAsync(
        string fullName,
        string email,
        string passwordHash,
        IEnumerable<string> productCodes,
        CancellationToken cancellationToken)
    {
        var productStatuses = productCodes
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                productCode => productCode,
                _ => AxiCoreProductAccessStatuses.Active,
                StringComparer.OrdinalIgnoreCase);

        return await ProvisionStudentAsync(
            fullName,
            email,
            passwordHash,
            productStatuses,
            false,
            cancellationToken);
    }

    /// <summary>
    /// Creates or updates a shared AxiCore student user and stores product access with explicit statuses.
    /// Returns the shared AxiCore user identifier for cross-product account linking.
    /// </summary>
    public async Task<Guid> ProvisionStudentAsync(
        string fullName,
        string email,
        string passwordHash,
        IReadOnlyDictionary<string, string> productAccessStatuses,
        bool mustResetPassword,
        CancellationToken cancellationToken)
    {
        Console.WriteLine("Entering -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> ProvisionStudentAsync");
        try
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();
            var user = await _axiCoreContext.Users
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken);

            if (user == null)
            {
                user = new AxiCoreUser
                {
                    FullName = fullName.Trim(),
                    Email = normalizedEmail,
                    PasswordHash = passwordHash,
                    IsActive = true,
                    EmailConfirmed = false,
                    MustResetPassword = mustResetPassword,
                    CreatedAt = DateTime.UtcNow
                };

                _axiCoreContext.Users.Add(user);
            }
            else
            {
                user.FullName = string.IsNullOrWhiteSpace(user.FullName) ? fullName.Trim() : user.FullName;
                user.PasswordHash = passwordHash;
                user.IsActive = true;
                user.MustResetPassword = mustResetPassword;
            }

            await EnsureRoleAsync(user, AxiCoreRoleNames.Student, cancellationToken);

            foreach (var productAccess in productAccessStatuses)
            {
                EnsureProductAccess(user.Id, productAccess.Key, productAccess.Value);
            }

            await _axiCoreContext.SaveChangesAsync(cancellationToken);
            Console.WriteLine($"AxiCore email confirmation pending for {normalizedEmail} covering {string.Join(",", productAccessStatuses.Keys)}.");
            return user.Id;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> ProvisionStudentAsync -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> ProvisionStudentAsync");
        }
    }

    /// <summary>
    /// Ensures the shared AxiCore student role exists and is assigned to the user.
    /// Returns no value because role assignment is persisted through the shared context.
    /// </summary>
    private async Task EnsureRoleAsync(
        AxiCoreUser user,
        string roleName,
        CancellationToken cancellationToken)
    {
        Console.WriteLine("Entering -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> EnsureRoleAsync");
        try
        {
            var role = await _axiCoreContext.Roles
                .FirstOrDefaultAsync(x => x.Name == roleName, cancellationToken);

            if (role == null)
            {
                role = new AxiCoreRole
                {
                    Name = roleName,
                    AxiPlusLegacyId = roleName == AxiCoreRoleNames.Student ? 5 : null
                };
                _axiCoreContext.Roles.Add(role);
            }
            else if (roleName == AxiCoreRoleNames.Student)
            {
                role.AxiPlusLegacyId = 5;
            }

            var alreadyAssigned = await _axiCoreContext.UserRoles
                .AnyAsync(x => x.UserId == user.Id && x.RoleId == role.Id, cancellationToken);

            if (!alreadyAssigned)
            {
                _axiCoreContext.UserRoles.Add(new AxiCoreUserRole
                {
                    UserId = user.Id,
                    RoleId = role.Id
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> EnsureRoleAsync -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> EnsureRoleAsync");
        }
    }

    /// <summary>
    /// Grants product access when a matching AxiCore access row does not already exist.
    /// Returns no value because the access row is tracked by the shared context.
    /// </summary>
    private void EnsureProductAccess(Guid userId, string productCode, string status)
    {
        Console.WriteLine("Entering -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> EnsureProductAccess");
        try
        {
            var localAccess = _axiCoreContext.UserProductAccess.Local.FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.ProductCode.Equals(productCode, StringComparison.OrdinalIgnoreCase));

            if (localAccess != null)
            {
                localAccess.Status = status;
                return;
            }

            var existing = _axiCoreContext.UserProductAccess.FirstOrDefault(x =>
                x.UserId == userId &&
                x.ProductCode == productCode);

            if (existing != null)
            {
                existing.Status = status;
                return;
            }

            _axiCoreContext.UserProductAccess.Add(new AxiCoreProductAccess
            {
                UserId = userId,
                ProductCode = productCode,
                Status = status,
                GrantedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> EnsureProductAccess -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AxiPlus.API -> Services -> AxiCoreAccountProvisioningService.cs -> EnsureProductAccess");
        }
    }
}
