using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using AxiForge.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AxiForge.Infrastructure.Services;

public sealed class SubmissionProcessor(AxiForgeDbContext db, IJudge0Client judge, IOptions<SubmissionQueueOptions> options)
{
    private readonly SubmissionQueueOptions settings = options.Value;

    public async Task<bool> ProcessNextAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var eligible = db.CodingSubmissions.Where(x =>
            (x.Status == "Queued" && (x.AvailableAt == null || x.AvailableAt <= now)) ||
            (x.Status == "Running" && x.LeaseExpiresAt <= now));
        var id = await eligible.OrderBy(x => x.SubmittedAt).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        if (id == null) return false;
        var leaseId = Guid.NewGuid();
        var timeout = Math.Clamp(settings.JobTimeoutSeconds, 10, 600);
        var expires = now.AddSeconds(Math.Max(settings.LeaseSeconds, timeout + 60));
        // Compare-and-swap: only one worker can claim the row, even when several read the same candidate.
        var claimed = await eligible.Where(x => x.Id == id).ExecuteUpdateAsync(update => update
            .SetProperty(x => x.Status, "Running").SetProperty(x => x.LeaseId, leaseId)
            .SetProperty(x => x.LeaseExpiresAt, expires).SetProperty(x => x.Attempts, x => x.Attempts + 1), ct);
        if (claimed != 1) return true;
        var submission = await db.CodingSubmissions.AsNoTracking().SingleAsync(x => x.Id == id, ct);
        var maxAttempts = Math.Clamp(settings.MaxAttempts, 1, 5);
        if (submission.Attempts > maxAttempts)
        {
            await FinishAsync(submission, Unavailable(submission), false, ct);
            return true;
        }

        CodingSubmissionDto result;
        var retry = false;
        using var execution = CancellationTokenSource.CreateLinkedTokenSource(ct);
        execution.CancelAfter(TimeSpan.FromSeconds(timeout));
        try
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(submission.TestSnapshotJson)));
            var cases = JsonSerializer.Deserialize<List<CodingTestCaseDto>>(submission.TestSnapshotJson) ?? [];
            if (hash != submission.TestSnapshotHash || cases.Count == 0 || cases.Count != submission.TotalTests)
                result = new CodingSubmissionDto { Status = "Judge Error", Error = "The stored test suite is invalid. No progress was awarded." };
            else
            {
                result = await judge.ExecuteAsync(new CreateSubmissionRequestDto
                {
                    ProblemId = submission.ProblemId, SourceCode = submission.SourceCode, Language = submission.Language,
                    UseSampleOnly = submission.UseSampleOnly, TimeLimitMilliseconds = submission.TimeLimitMilliseconds,
                    MemoryLimitKb = submission.MemoryLimitKb, CustomInput = submission.CustomInput
                }, cases, execution.Token);
                retry = result.Status is "Polling Timeout" or "Internal Error";
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            result = Unavailable(submission);
            retry = true;
        }
        await FinishAsync(submission, result, retry && submission.Attempts < maxAttempts, ct);
        return true;
    }

    private static CodingSubmissionDto Unavailable(CodingSubmission submission) => new()
    {
        Status = "Judge Unavailable", TotalTests = submission.TotalTests,
        Error = "Code execution could not complete. No progress was awarded. Please submit again later."
    };

    private async Task FinishAsync(CodingSubmission claimed, CodingSubmissionDto result, bool retry, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await SubmissionPersistence.BeginForAccountAsync(db, claimed.AccountId, ct);
        var row = await db.CodingSubmissions.SingleAsync(x => x.Id == claimed.Id, ct);
        // A timed-out worker must never overwrite the result from its replacement.
        if (row.Status != "Running" || row.LeaseId != claimed.LeaseId || row.LeaseExpiresAt <= DateTime.UtcNow) return;
        if (retry)
        {
            row.Status = "Queued";
            row.AvailableAt = DateTime.UtcNow.AddSeconds(Math.Min(60, 5 * row.Attempts));
            row.Error = "The execution service is temporarily unavailable. A retry is scheduled.";
        }
        else
        {
            var accepted = result.Status == "Accepted" && result.TotalTests == row.TotalTests &&
                row.TotalTests > 0 && result.PassedTests == row.TotalTests;
            row.Status = result.Status == "Accepted" && !accepted ? "Judge Error" :
                accepted && row.CustomInput != null ? "Run Completed" : accepted && row.UseSampleOnly ? "Sample Passed" : result.Status;
            if (row.Status is "Running" or "Queued" or "Polling Timeout" or "Internal Error" || string.IsNullOrWhiteSpace(row.Status))
                row.Status = "Judge Unavailable";
            row.LanguageId = result.LanguageId;
            row.Output = Limit(result.Output, 16_000);
            row.Error = result.Status == "Accepted" && !accepted ? "The judge returned an incomplete result. No progress was awarded." : Limit(result.Error, 8_000);
            row.RuntimeMilliseconds = Math.Max(0, result.RuntimeMilliseconds);
            row.MemoryKb = Math.Max(0, result.MemoryKb);
            row.PassedTests = Math.Clamp(result.PassedTests, 0, row.TotalTests);
            row.Judge0Tokens = result.Judge0Tokens;
            row.Judge0RawResult = Limit(result.Judge0RawResult, 128_000);
            // Never persist detailed output for full submissions, even from a misbehaving adapter.
            row.CaseResultsJson = JsonSerializer.Serialize(row.UseSampleOnly ? result.CaseResults.Take(row.TotalTests).Select(x => new SubmissionCaseResultDto
            {
                Number = x.Number, Status = Limit(x.Status, 80), Input = Limit(x.Input, 10_000),
                ExpectedOutput = row.CustomInput != null ? null : Limit(x.ExpectedOutput, 10_000),
                ActualOutput = Limit(x.ActualOutput, 16_000), Error = Limit(x.Error, 8_000),
                RuntimeMilliseconds = Math.Max(0, x.RuntimeMilliseconds), MemoryKb = Math.Max(0, x.MemoryKb)
            }).ToList() : new List<SubmissionCaseResultDto>());
            row.CompletedAt = DateTime.UtcNow;
            if (accepted && !row.UseSampleOnly) await CreditRoadmapsAsync(row, ct);
        }
        row.LeaseId = null;
        row.LeaseExpiresAt = null;
        await db.SaveChangesAsync(ct);
        if (transaction != null) await transaction.CommitAsync(ct);
    }

    private async Task CreditRoadmapsAsync(CodingSubmission row, CancellationToken ct)
    {
        var enrollments = await db.StudentRoadmaps.Where(x => x.AccountId == row.AccountId).ToListAsync(ct);
        var ids = enrollments.Select(x => x.RoadmapTemplateId).ToList();
        var steps = await db.RoadmapSteps.Where(x => ids.Contains(x.RoadmapTemplateId) && x.ProblemId == row.ProblemId).ToListAsync(ct);
        foreach (var step in steps)
        {
            var enrollment = enrollments.Single(x => x.RoadmapTemplateId == step.RoadmapTemplateId);
            if (!await db.StudentRoadmapStepProgress.AnyAsync(x => x.StudentRoadmapId == enrollment.Id && x.RoadmapStepId == step.Id, ct))
                db.StudentRoadmapStepProgress.Add(new StudentRoadmapStepProgress
                { StudentRoadmapId = enrollment.Id, RoadmapStepId = step.Id, CodingSubmissionId = row.Id });
        }
        // Both saves are in the same transaction as the verdict; partial credit cannot be committed.
        await db.SaveChangesAsync(ct);
        foreach (var enrollment in enrollments.Where(x => steps.Any(s => s.RoadmapTemplateId == x.RoadmapTemplateId)))
        {
            var total = await db.RoadmapSteps.CountAsync(x => x.RoadmapTemplateId == enrollment.RoadmapTemplateId, ct);
            var completed = await db.StudentRoadmapStepProgress.CountAsync(x => x.StudentRoadmapId == enrollment.Id, ct);
            enrollment.ProgressPercentage = total == 0 ? 0 : (int)Math.Round(completed * 100d / total, MidpointRounding.AwayFromZero);
        }
    }

    private static string Limit(string? value, int max) => string.IsNullOrEmpty(value) ? "" : value[..Math.Min(value.Length, max)];
}
