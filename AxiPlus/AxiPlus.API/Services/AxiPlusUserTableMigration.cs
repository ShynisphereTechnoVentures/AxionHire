using System.Data;
using System.Data.Common;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Services;

public static class AxiPlusUserTableMigration
{
    /// <summary>
    /// Ensures data for AxiPlusUserTableMigration.
    /// </summary>
    public static async Task EnsureAsync(
        AppDbContext axiPlusContext,
        AxiCoreDbContext axiCoreContext,
        CancellationToken cancellationToken = default)
    {
        if (!axiPlusContext.Database.IsNpgsql())
        {
            return;
        }

        var hasLocalUsers = await TableExistsAsync(
            axiPlusContext,
            "Users",
            cancellationToken);
        var hasLocalRoles = await TableExistsAsync(
            axiPlusContext,
            "Roles",
            cancellationToken);

        if (hasLocalRoles)
        {
            var roles = await ReadAxiPlusRolesAsync(
                axiPlusContext,
                cancellationToken);

            foreach (var role in roles)
            {
                if (string.IsNullOrWhiteSpace(role.Name))
                {
                    continue;
                }

                await EnsureRoleAsync(
                    axiCoreContext,
                    role.Name,
                    role.Id,
                    cancellationToken);
            }

            await axiCoreContext.SaveChangesAsync(cancellationToken);
        }

        if (!hasLocalUsers)
        {
            await DropLocalRoleTableAsync(axiPlusContext, cancellationToken);
            return;
        }

        await axiPlusContext.Database.ExecuteSqlRawAsync(
            """
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "MustResetPassword" boolean NOT NULL DEFAULT false;
            """,
            cancellationToken);

        var rows = await ReadAxiPlusUsersAsync(
            axiPlusContext,
            hasLocalRoles,
            cancellationToken);
        var idMappings = new Dictionary<Guid, Guid>();

        foreach (var row in rows)
        {
            var targetUser = await axiCoreContext.Users
                .FirstOrDefaultAsync(x => x.Id == row.Id, cancellationToken);

            targetUser ??= await axiCoreContext.Users
                .FirstOrDefaultAsync(
                    x => x.Email.ToLower() == row.Email,
                    cancellationToken);

            if (targetUser == null)
            {
                targetUser = new AxiCoreUser
                {
                    Id = row.Id,
                    FullName = row.FullName,
                    Email = row.Email,
                    PasswordHash = row.PasswordHash,
                    IsActive = row.IsActive,
                    EmailConfirmed = false,
                    MustResetPassword = row.MustResetPassword,
                    CreatedAt = row.CreatedAt
                };

                axiCoreContext.Users.Add(targetUser);
            }
            else
            {
                targetUser.FullName = row.FullName;
                targetUser.Email = row.Email;
                targetUser.PasswordHash = row.PasswordHash;
                targetUser.IsActive = row.IsActive;
                targetUser.MustResetPassword = row.MustResetPassword;
                targetUser.CreatedAt = targetUser.CreatedAt == default
                    ? row.CreatedAt
                    : targetUser.CreatedAt;
            }

            idMappings[row.Id] = targetUser.Id;

            if (!string.IsNullOrWhiteSpace(row.RoleName))
            {
                await EnsureUserRoleAsync(
                    axiCoreContext,
                    targetUser.Id,
                    row.RoleName,
                    row.RoleId,
                    cancellationToken);

                if (row.RoleName == "Student")
                {
                    await EnsureProductAccessAsync(
                        axiCoreContext,
                        targetUser.Id,
                        AxiCoreProductCodes.AxiPlus,
                        cancellationToken);
                }
            }
        }

        await axiCoreContext.SaveChangesAsync(cancellationToken);
        await RemapAxiPlusUserReferencesAsync(
            axiPlusContext,
            idMappings,
            cancellationToken);
        await DropLocalUserTablesAsync(axiPlusContext, cancellationToken);
    }

    /// <summary>
    /// Performs the read axi plus roles operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task<List<AxiPlusRoleRow>> ReadAxiPlusRolesAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State == ConnectionState.Closed;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT "Id", "Name"
                FROM "Roles";
                """;

            var rows = new List<AxiPlusRoleRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(new AxiPlusRoleRow(
                    reader.GetInt32(0),
                    reader.GetString(1).Trim()));
            }

            return rows;
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    /// <summary>
    /// Performs the read axi plus users operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task<List<AxiPlusUserRow>> ReadAxiPlusUsersAsync(
        AppDbContext context,
        bool hasLocalRoles,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State == ConnectionState.Closed;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = hasLocalRoles
                ? """
                  SELECT
                      u."Id",
                      u."FullName",
                      lower(u."Email") AS "Email",
                      u."PasswordHash",
                      u."IsActive",
                      u."MustResetPassword",
                      u."CreatedAt",
                      r."Id" AS "RoleId",
                      COALESCE(r."Name", '') AS "RoleName"
                  FROM "Users" u
                  LEFT JOIN "Roles" r ON r."Id" = u."RoleId";
                  """
                : """
                  SELECT
                      u."Id",
                      u."FullName",
                      lower(u."Email") AS "Email",
                      u."PasswordHash",
                      u."IsActive",
                      u."MustResetPassword",
                      u."CreatedAt",
                      NULL::integer AS "RoleId",
                      '' AS "RoleName"
                  FROM "Users" u;
                  """;

            var rows = new List<AxiPlusUserRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(new AxiPlusUserRow(
                    reader.GetGuid(0),
                    reader.GetString(1).Trim(),
                    reader.GetString(2).Trim(),
                    reader.GetString(3),
                    reader.GetBoolean(4),
                    reader.GetBoolean(5),
                    reader.GetDateTime(6),
                    reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    reader.GetString(8).Trim()));
            }

            return rows;
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    /// <summary>
    /// Ensures user role for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task EnsureUserRoleAsync(
        AxiCoreDbContext context,
        Guid userId,
        string roleName,
        int? axiPlusLegacyId,
        CancellationToken cancellationToken)
    {
        var role = await EnsureRoleAsync(
            context,
            roleName,
            axiPlusLegacyId,
            cancellationToken);

        var exists = await context.UserRoles
            .AnyAsync(
                x => x.UserId == userId && x.RoleId == role.Id,
                cancellationToken);

        if (!exists)
        {
            context.UserRoles.Add(new AxiCoreUserRole
            {
                UserId = userId,
                RoleId = role.Id
            });
        }
    }

    /// <summary>
    /// Ensures role for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task<AxiCoreRole> EnsureRoleAsync(
        AxiCoreDbContext context,
        string roleName,
        int? axiPlusLegacyId,
        CancellationToken cancellationToken)
    {
        var trimmedRoleName = roleName.Trim();
        var role = await context.Roles
            .FirstOrDefaultAsync(x => x.Name == trimmedRoleName, cancellationToken);

        if (role == null && axiPlusLegacyId.HasValue)
        {
            role = await context.Roles
                .FirstOrDefaultAsync(
                    x => x.AxiPlusLegacyId == axiPlusLegacyId.Value,
                    cancellationToken);
        }

        if (role == null)
        {
            role = new AxiCoreRole
            {
                Name = trimmedRoleName,
                AxiPlusLegacyId = axiPlusLegacyId
            };
            context.Roles.Add(role);
            return role;
        }

        role.Name = trimmedRoleName;
        if (axiPlusLegacyId.HasValue)
        {
            role.AxiPlusLegacyId = axiPlusLegacyId;
        }

        return role;
    }

    /// <summary>
    /// Ensures product access for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task EnsureProductAccessAsync(
        AxiCoreDbContext context,
        Guid userId,
        string productCode,
        CancellationToken cancellationToken)
    {
        var access = await context.UserProductAccess
            .FirstOrDefaultAsync(
                x => x.UserId == userId && x.ProductCode == productCode,
                cancellationToken);

        if (access == null)
        {
            context.UserProductAccess.Add(new AxiCoreProductAccess
            {
                UserId = userId,
                ProductCode = productCode,
                Status = AxiCoreProductAccessStatuses.Active,
                GrantedAt = DateTime.UtcNow
            });
            return;
        }

        access.Status = AxiCoreProductAccessStatuses.Active;
        access.ExpiresAt = null;
    }

    /// <summary>
    /// Performs the remap axi plus user references operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task RemapAxiPlusUserReferencesAsync(
        AppDbContext context,
        IReadOnlyDictionary<Guid, Guid> idMappings,
        CancellationToken cancellationToken)
    {
        foreach (var mapping in idMappings.Where(x => x.Key != x.Value))
        {
            await RemapColumnAsync(context, "Students", "UserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "Batches", "MentorId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "Batches", "AssistantMentorId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "Assignments", "CreatedByUserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "Assignments", "AssignedMentorUserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "AttendanceDiscrepancies", "ReviewedByUserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "MeetingRequests", "MentorUserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "MentorProfiles", "UserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "SalarySlips", "UserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "SalarySlips", "UploadedByUserId", mapping.Key, mapping.Value, cancellationToken);
            await RemapColumnAsync(context, "StudentLessonProgresses", "ReviewedById", mapping.Key, mapping.Value, cancellationToken);
        }
    }

    /// <summary>
    /// Performs the remap column operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task RemapColumnAsync(
        AppDbContext context,
        string tableName,
        string columnName,
        Guid oldUserId,
        Guid newUserId,
        CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(context, tableName, cancellationToken) ||
            !await ColumnExistsAsync(context, tableName, columnName, cancellationToken))
        {
            return;
        }

        var sql = "UPDATE \"" + tableName + "\" SET \"" + columnName +
            "\" = @newUserId WHERE \"" + columnName + "\" = @oldUserId;";

        await context.Database.ExecuteSqlRawAsync(
            sql,
            new[]
            {
                new Npgsql.NpgsqlParameter("newUserId", newUserId),
                new Npgsql.NpgsqlParameter("oldUserId", oldUserId)
            },
            cancellationToken);
    }

    /// <summary>
    /// Performs the drop local user tables operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task DropLocalUserTablesAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlRawAsync(
            """
            DO $$
            DECLARE constraint_row record;
            BEGIN
                FOR constraint_row IN
                    SELECT conrelid::regclass::text AS table_name, conname
                    FROM pg_constraint
                    WHERE contype = 'f'
                      AND confrelid IN (
                          SELECT oid
                          FROM pg_class
                          WHERE oid IN (to_regclass('"Users"'), to_regclass('"Roles"'))
                      )
                LOOP
                    EXECUTE format(
                        'ALTER TABLE %s DROP CONSTRAINT IF EXISTS %I',
                        constraint_row.table_name,
                        constraint_row.conname);
                END LOOP;
            END $$;

            DROP TABLE IF EXISTS "Users";
            DROP TABLE IF EXISTS "Roles";
            """,
            cancellationToken);
    }

    /// <summary>
    /// Performs the drop local role table operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task DropLocalRoleTableAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(context, "Roles", cancellationToken))
        {
            return;
        }

        await DropLocalUserTablesAsync(context, cancellationToken);
    }

    /// <summary>
    /// Performs the table exists operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task<bool> TableExistsAsync(
        DbContext context,
        string tableName,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State == ConnectionState.Closed;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT to_regclass(@tableName) IS NOT NULL;";
            AddParameter(command, "tableName", $@"""{tableName}""");

            var result = await command.ExecuteScalarAsync(cancellationToken);
            return result is true;
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    /// <summary>
    /// Performs the column exists operation for AxiPlusUserTableMigration.
    /// </summary>
    private static async Task<bool> ColumnExistsAsync(
        DbContext context,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State == ConnectionState.Closed;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT EXISTS (
                    SELECT 1
                    FROM information_schema.columns
                    WHERE table_schema = current_schema()
                      AND table_name = @tableName
                      AND column_name = @columnName
                );
                """;
            AddParameter(command, "tableName", tableName);
            AddParameter(command, "columnName", columnName);

            var result = await command.ExecuteScalarAsync(cancellationToken);
            return result is true;
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    /// <summary>
    /// Adds parameter for AxiPlusUserTableMigration.
    /// </summary>
    private static void AddParameter(
        DbCommand command,
        string name,
        object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private sealed record AxiPlusUserRow(
        Guid Id,
        string FullName,
        string Email,
        string PasswordHash,
        bool IsActive,
        bool MustResetPassword,
        DateTime CreatedAt,
        int? RoleId,
        string RoleName);

    private sealed record AxiPlusRoleRow(
        int Id,
        string Name);
}
