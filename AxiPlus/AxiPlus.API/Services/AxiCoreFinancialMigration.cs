using AxiCore.Identity;
using AxiCore.Persistence;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Services;

public static class AxiCoreFinancialMigration
{
    /// <summary>
    /// Ensures and backfill for AxiCoreFinancialMigration.
    /// </summary>
    public static async Task EnsureAndBackfillAsync(AppDbContext source, AxiCoreDbContext target, CancellationToken ct = default)
    {
        if (target.Database.IsNpgsql())
        {
            await target.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS "StudentBillingAccounts" (
                    "Id" uuid NOT NULL PRIMARY KEY, "UserId" uuid NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
                    "MonthlyFee" numeric NOT NULL, "Currency" character varying(10) NOT NULL, "NextDueDate" timestamp with time zone NOT NULL,
                    "GraceEndsAt" timestamp with time zone NOT NULL, "Status" character varying(40) NOT NULL, "AutoPayEnabled" boolean NOT NULL,
                    "UpiId" character varying(160) NOT NULL, "UpdatedAt" timestamp with time zone NOT NULL);
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_StudentBillingAccounts_UserId" ON "StudentBillingAccounts"("UserId");
                CREATE TABLE IF NOT EXISTS "StudentPayments" (
                    "Id" uuid NOT NULL PRIMARY KEY, "UserId" uuid NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
                    "Amount" numeric NOT NULL, "Currency" character varying(10) NOT NULL, "PaymentMethod" character varying(80) NOT NULL,
                    "Reference" character varying(160) NOT NULL, "Status" character varying(40) NOT NULL, "DueDate" timestamp with time zone NOT NULL,
                    "GraceEndsAt" timestamp with time zone NOT NULL, "PaidAt" timestamp with time zone NULL);
                CREATE INDEX IF NOT EXISTS "IX_StudentPayments_UserId_PaidAt" ON "StudentPayments"("UserId", "PaidAt");
                CREATE TABLE IF NOT EXISTS "SalarySlips" (
                    "Id" uuid NOT NULL PRIMARY KEY, "UserId" uuid NOT NULL, "UploadedByUserId" uuid NOT NULL, "Month" integer NOT NULL,
                    "Year" integer NOT NULL, "GrossAmount" numeric NOT NULL, "NetAmount" numeric NOT NULL,
                    "FileUrl" character varying(1000) NOT NULL, "UploadedAt" timestamp with time zone NOT NULL);
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_SalarySlips_UserId_Year_Month" ON "SalarySlips"("UserId", "Year", "Month");
                """, ct);
        }

        var students = await source.Students.AsNoTracking().Select(x => new { x.Id, x.UserId }).ToDictionaryAsync(x => x.Id, x => x.UserId, ct);
        var billing = await source.StudentBillingAccounts.AsNoTracking().ToListAsync(ct);
        foreach (var row in billing.Where(x => students.ContainsKey(x.StudentId)))
        {
            var userId = students[row.StudentId]; var shared = await target.StudentBillingAccounts.SingleOrDefaultAsync(x => x.UserId == userId, ct);
            shared ??= new AxiCoreStudentBillingAccount { Id = row.Id, UserId = userId };
            shared.MonthlyFee = row.MonthlyFee; shared.Currency = row.Currency; shared.NextDueDate = row.NextDueDate; shared.GraceEndsAt = row.GraceEndsAt; shared.Status = row.Status.ToString(); shared.AutoPayEnabled = row.AutoPayEnabled; shared.UpiId = row.UpiId; shared.UpdatedAt = DateTime.UtcNow;
            if (target.Entry(shared).State == EntityState.Detached) target.StudentBillingAccounts.Add(shared);
        }
        var payments = await source.StudentPayments.AsNoTracking().ToListAsync(ct);
        var existingPaymentIds = await target.StudentPayments.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var row in payments.Where(x => students.ContainsKey(x.StudentId) && !existingPaymentIds.Contains(x.Id))) target.StudentPayments.Add(new AxiCoreStudentPayment { Id = row.Id, UserId = students[row.StudentId], Amount = row.Amount, Currency = row.Currency, PaymentMethod = row.Method, Reference = row.ProviderReference, Status = row.Status.ToString(), DueDate = row.DueDate, GraceEndsAt = row.GraceEndsAt, PaidAt = row.PaidAt });
        var slips = await source.SalarySlips.AsNoTracking().ToListAsync(ct); var existingSlipIds = await target.SalarySlips.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var row in slips.Where(x => !existingSlipIds.Contains(x.Id))) target.SalarySlips.Add(new AxiCoreSalarySlip { Id = row.Id, UserId = row.UserId, UploadedByUserId = row.UploadedByUserId, Month = row.Month, Year = row.Year, GrossAmount = row.GrossAmount, NetAmount = row.NetAmount, FileUrl = row.FileUrl, UploadedAt = row.CreatedAt });
        await target.SaveChangesAsync(ct);
    }
}
