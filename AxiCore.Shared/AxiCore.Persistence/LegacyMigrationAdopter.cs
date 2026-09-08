using Microsoft.EntityFrameworkCore;

namespace AxiCore.Persistence;

public static class LegacyMigrationAdopter
{
    /// <summary>
    /// Performs the migrate operation for LegacyMigrationAdopter.
    /// </summary>
    public static async Task MigrateAsync(
        DbContext context,
        string initialMigrationId,
        string legacyAnchorTable,
        CancellationToken cancellationToken = default)
    {
        if (!context.Database.IsRelational())
        {
            await context.Database.EnsureCreatedAsync(cancellationToken);
            return;
        }

        if (context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true)
        {
            await context.Database.ExecuteSqlInterpolatedAsync($$"""
                CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                    "MigrationId" character varying(150) NOT NULL,
                    "ProductVersion" character varying(32) NOT NULL,
                    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
                );
                INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                SELECT {{initialMigrationId}}, '9.0.4'
                WHERE EXISTS (
                    SELECT 1 FROM information_schema.tables
                    WHERE table_schema = 'public' AND table_name = {{legacyAnchorTable}}
                )
                AND NOT EXISTS (SELECT 1 FROM "__EFMigrationsHistory");
                """, cancellationToken);
        }

        await context.Database.MigrateAsync(cancellationToken);
    }
}
