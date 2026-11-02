using System.Data;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AxiForge.Infrastructure.Services;

public static class SubmissionPersistence
{
    // Serialize progress changes for a student, including submissions to different roadmap steps.
    // The lock is transaction-scoped and released automatically on failure or process exit.
    public static async Task<IDbContextTransaction?> BeginForAccountAsync(AxiForgeDbContext db, Guid accountId, CancellationToken ct)
    {
        if (!db.Database.IsRelational()) return null;
        var transaction = await db.Database.BeginTransactionAsync(db.Database.IsNpgsql() ? IsolationLevel.ReadCommitted : IsolationLevel.Serializable, ct);
        try
        {
            if (db.Database.IsNpgsql())
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({accountId.ToString()}, 0))", ct);
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }

    public static CodingSubmissionDto ToDto(CodingSubmission x, string title) => new()
    {
        Id = x.Id, ProblemId = x.ProblemId, ProblemTitle = title, Language = x.Language,
        LanguageId = x.LanguageId, Status = x.Status, Output = x.Output, Error = x.Error,
        RuntimeMilliseconds = x.RuntimeMilliseconds, MemoryKb = x.MemoryKb,
        PassedTests = x.PassedTests, TotalTests = x.TotalTests, SubmittedAt = x.SubmittedAt,
        CompletedAt = x.CompletedAt, UseSampleOnly = x.UseSampleOnly, IsCustomRun = x.CustomInput != null,
        CaseResults = x.UseSampleOnly && !string.IsNullOrWhiteSpace(x.CaseResultsJson) ? System.Text.Json.JsonSerializer.Deserialize<List<AxiForge.Application.DTOs.Coding.SubmissionCaseResultDto>>(x.CaseResultsJson) ?? [] : []
    };
}
