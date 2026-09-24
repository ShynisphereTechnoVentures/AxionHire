using AxiPlus.Application.DTOs.Users;
using AxiPlus.API.Filters;
using BCrypt.Net;
using AxiCore.Identity;
using AxiCore.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Endpoints;

public static class UserEndpoints
{
    /// <summary>
    /// Maps user endpoints for UserEndpoints.
    /// </summary>
    public static void MapUserEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/users").RequireAuthorization(policy => policy.RequireRole("SuperAdmin"));
        group.AddEndpointFilter<FunctionTraceEndpointFilter>();

        // CREATE USER
        group.MapPost("/", async (
            CreateUserDto dto,
            AxiCoreDbContext context,
            CancellationToken cancellationToken) =>
       {
           var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
           var exists = await context.Users
               .AnyAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken);

           if (exists)
           {
               return Results.BadRequest(
                   "Email already exists");
           }

           var roleName = RoleNameFromLegacyId(dto.Role);
           var role = await EnsureRoleAsync(
               context,
               roleName,
               LegacyRoleIdFromName(roleName),
               cancellationToken);

           var passwordHash = BCrypt.Net.BCrypt.HashPassword(
               dto.Password);

           var user = new AxiCoreUser
           {
               Id = Guid.NewGuid(),

               FullName = dto.FullName.Trim(),

               Email = normalizedEmail,

               PasswordHash = passwordHash,

               IsActive = true,

               CreatedAt = DateTime.UtcNow
           };

           context.Users.Add(user);
           context.UserRoles.Add(new AxiCoreUserRole
           {
               UserId = user.Id,
               RoleId = role.Id
           });

           if (roleName == "Student")
           {
               context.UserProductAccess.Add(new AxiCoreProductAccess
               {
                   UserId = user.Id,
                   ProductCode = AxiCoreProductCodes.AxiPlus,
                   Status = AxiCoreProductAccessStatuses.Active,
                   GrantedAt = DateTime.UtcNow
               });

               context.UserProductAccess.Add(new AxiCoreProductAccess
               {
                   UserId = user.Id,
                   ProductCode = AxiCoreProductCodes.AxiForge,
                   Status = AxiCoreProductAccessStatuses.Active,
                   GrantedAt = DateTime.UtcNow
               });
           }

           await context.SaveChangesAsync(cancellationToken);

           return Results.Ok();
       });

        // GET USERS
        group.MapGet("/", async (
            AxiCoreDbContext context) =>
       {
           var users = await context.Users
               .OrderBy(x => x.FullName)
               .ToListAsync();

           var userIds = users.Select(x => x.Id).ToList();
           var roles = await context.UserRoles
               .Include(x => x.Role)
               .Where(x => userIds.Contains(x.UserId))
               .ToListAsync();

           var result = users
               .Select(x => new UserDto
               {
                   Id = x.Id,
                   FullName = x.FullName,
                   Email = x.Email,
                   PhoneNumber = string.Empty,
                   Role = GetPrimaryRoleName(roles, x.Id),
                   IsActive = x.IsActive
               })
               .ToList();

           return Results.Ok(result);
       });
    }

    /// <summary>
    /// Ensures role for UserEndpoints.
    /// </summary>
    private static async Task<AxiCoreRole> EnsureRoleAsync(
        AxiCoreDbContext context,
        string roleName,
        int? axiPlusLegacyId,
        CancellationToken cancellationToken)
    {
        var role = await context.Roles
            .FirstOrDefaultAsync(x => x.Name == roleName, cancellationToken);

        if (role != null)
        {
            if (axiPlusLegacyId.HasValue)
            {
                role.AxiPlusLegacyId = axiPlusLegacyId;
            }

            return role;
        }

        role = new AxiCoreRole
        {
            Name = roleName,
            AxiPlusLegacyId = axiPlusLegacyId
        };
        context.Roles.Add(role);
        await context.SaveChangesAsync(cancellationToken);
        return role;
    }

    /// <summary>
    /// Retrieves primary role name for UserEndpoints.
    /// </summary>
    private static string GetPrimaryRoleName(
        List<AxiCoreUserRole> roles,
        Guid userId)
    {
        var roleNames = roles
            .Where(x => x.UserId == userId)
            .Select(x => x.Role.Name)
            .ToList();

        return AxiPlusRolePriority.FirstOrDefault(roleNames.Contains) ??
            roleNames.FirstOrDefault() ??
            string.Empty;
    }

    /// <summary>
    /// Performs the role name from legacy id operation for UserEndpoints.
    /// </summary>
    private static string RoleNameFromLegacyId(int roleId) =>
        roleId switch
        {
            1 => "SuperAdmin",
            2 => "Admin",
            3 => "MainMentor",
            4 => "AssistantMentor",
            5 => "Student",
            6 => "CollegeCoordinator",
            7 => "Guardian",
            _ => "Student"
        };

    /// <summary>
    /// Performs the legacy role id from name operation for UserEndpoints.
    /// </summary>
    private static int LegacyRoleIdFromName(string roleName) =>
        roleName switch
        {
            "SuperAdmin" => 1,
            "Admin" => 2,
            "MainMentor" => 3,
            "AssistantMentor" => 4,
            "Student" => 5,
            "CollegeCoordinator" => 6,
            "Guardian" => 7,
            _ => 0
        };

    private static readonly string[] AxiPlusRolePriority =
    {
        "SuperAdmin",
        "Admin",
        "MainMentor",
        "AssistantMentor",
        "Student",
        "CollegeCoordinator"
    };
}
