using System.Text.Json;
using AxiForge.Infrastructure.Data;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace AxiHire.Infrastructure.Services;
public sealed class AutomatedEvidencePublisher(AxiHireDbContext hire, AppDbContext plus, AxiForgeDbContext forge)
{
    /// <summary>
    /// Publishes data for AutomatedEvidencePublisher.
    /// </summary>
    public async Task PublishAsync(Guid userId, CancellationToken ct)
    {
        var candidate = await hire.CandidatePassportSnapshots.SingleOrDefaultAsync(x => x.AxiCoreUserId == userId, ct); if (candidate is null) return;
        var old = await hire.TalentEvidenceRecords.Where(x => x.CandidatePassportSnapshotId == candidate.Id && x.Evaluator == "AutomatedPublisher").ToListAsync(ct); hire.RemoveRange(old);
        var student = await plus.Students.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (student is not null)
        {
            var exams = await plus.ModuleExaminationAttempts.AsNoTracking().Include(x => x.ModuleExamination).Where(x => x.StudentId == student.Id).OrderByDescending(x => x.SubmittedAt).ToListAsync(ct);
            foreach (var x in exams.GroupBy(x => x.ModuleExaminationId).Select(g => g.First())) Add(candidate, "Technical", "module-examination", x.ModuleExamination.Title, $"{x.CorrectAnswers}/{x.TotalQuestions} correct", "ProctoredAssessment", x.Score, x.AttemptNumber, x.SubmittedAt, "AxiPlus", JsonSerializer.Serialize(new { x.ModuleExaminationId, x.Passed }));
            var internships = await plus.InternshipApplications.AsNoTracking().Include(x => x.Opportunity).Where(x => x.StudentId == student.Id && x.Status == "Completed").ToListAsync(ct);
            foreach (var x in internships) Add(candidate, "Internship", "practical-work", $"{x.Opportunity.Organization} — {x.Opportunity.Role}", x.SupervisorFeedback, "VerifiedInternship", null, 1, x.CompletedAt ?? x.AppliedAt, "AxiPlus", JsonSerializer.Serialize(new { x.Id, x.DeliverablesUrl }));
            var certificates = await plus.StudentCertificates.AsNoTracking().Where(x => x.StudentId == student.Id && !x.IsRevoked).ToListAsync(ct);
            foreach (var x in certificates) Add(candidate, "Certification", "credential", x.Title, $"Issued by {x.Issuer}; verification {x.VerificationCode}", "VerifiedCertificate", null, 1, x.IssuedAt, "AxiPlus", JsonSerializer.Serialize(new { x.Id, x.VerificationCode, x.EvidenceUrl }));
        }
        var accepted = await forge.CodingSubmissions.AsNoTracking().Include(x => x.Problem).Where(x => x.AccountId == userId && x.Status == "Accepted").OrderByDescending(x => x.SubmittedAt).ToListAsync(ct);
        foreach (var x in accepted.GroupBy(x => x.ProblemId).Select(g => g.First())) Add(candidate, "Technical", "coding-" + x.Problem.Topic.ToLower().Replace(' ', '-'), x.Problem.Title, $"Passed {x.PassedTests}/{x.TotalTests} tests in {x.Language}", "PlatformObservedCode", 100, accepted.Count(y => y.ProblemId == x.ProblemId), x.SubmittedAt, "AxiForge", JsonSerializer.Serialize(new { x.Id, x.RuntimeMilliseconds, x.MemoryKb }));
        var assessments = await forge.AssessmentAttempts.AsNoTracking().Include(x => x.AssessmentTemplate).Where(x => x.AccountId == userId && x.SubmittedAt != null).OrderByDescending(x => x.SubmittedAt).ToListAsync(ct);
        foreach (var x in assessments.GroupBy(x => x.AssessmentTemplateId).Select(g => g.First())) Add(candidate, "ProblemSolving", "assessment", x.AssessmentTemplate.Title, x.Status, "PlatformAssessment", x.Score, assessments.Count(y => y.AssessmentTemplateId == x.AssessmentTemplateId), x.SubmittedAt ?? x.StartedAt, "AxiForge", JsonSerializer.Serialize(new { x.Id, x.ExpiresAt }));
        await hire.SaveChangesAsync(ct);
    }
    /// <summary>
    /// Performs the gcount operation for AutomatedEvidencePublisher.
    /// </summary>
    private static int gcount<T>(IEnumerable<T> rows, Guid key) where T : class => rows.Count(x => (Guid)(x.GetType().GetProperty(x is AxiForge.Domain.Entities.CodingSubmission ? "ProblemId" : "AssessmentTemplateId")!.GetValue(x)!) == key);
    /// <summary>
    /// Adds data for AutomatedEvidencePublisher.
    /// </summary>
    private void Add(CandidatePassportSnapshot c, string category, string competency, string title, string detail, string type, int? score, int attempts, DateTime observed, string source, string metadata) => hire.TalentEvidenceRecords.Add(new TalentEvidenceRecord { CandidatePassportSnapshotId = c.Id, Category = category, CompetencyKey = competency, Title = title, Detail = detail, EvidenceType = type, ConfidenceLevel = "PlatformObserved", SourceProduct = source, Evaluator = "AutomatedPublisher", Score = score, ObservationCount = Math.Max(1, attempts), AttemptCount = Math.Max(1, attempts), IntegrityStatus = "PlatformRecorded", MetadataJson = metadata, CandidateConsent = c.EmployerProfileSharingConsent, ObservedAt = observed });
}