using System.Text.Json;
using AxiPlus.Application.DTOs.AcademicOperations;
using AxiPlus.Application.Interfaces;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public sealed class AcademicOperationsService(AppDbContext context) : IAcademicOperationsService
{
    private static readonly HashSet<string> States = new(StringComparer.OrdinalIgnoreCase) { "Applied", "Enrolled", "Learning", "Assessment Pending", "Internship Eligible", "Internship Ongoing", "Placement Ready", "Placed", "Completed", "Dropped", "Suspended" };

    /// <summary>
    /// Retrieves data for AcademicOperationsService.
    /// </summary>
    public async Task<AcademicOperationsDto?> GetAsync(Guid actorId, bool isAdmin, Guid studentId, CancellationToken ct = default)
    {
        if (!await CanManageAsync(actorId, isAdmin, studentId, ct)) return null;
        var states = await context.StudentAcademicStateHistories.AsNoTracking().Where(x => x.StudentId == studentId).OrderByDescending(x => x.ChangedAt).ToListAsync(ct);
        var reviews = await context.StudentPerformanceReviews.AsNoTracking().Where(x => x.StudentId == studentId).OrderByDescending(x => x.ReviewedAt).ToListAsync(ct);
        var plans = await context.StudentRecoveryPlans.AsNoTracking().Where(x => x.StudentId == studentId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
        var moves = await context.StudentReallocationHistories.AsNoTracking().Where(x => x.StudentId == studentId).OrderByDescending(x => x.ChangedAt).ToListAsync(ct);
        return new AcademicOperationsDto { StudentId = studentId, CurrentState = states.FirstOrDefault()?.ToState ?? "Enrolled", StateHistory = states.Select(Map).ToList(), Reviews = reviews.Select(Map).ToList(), RecoveryPlans = plans.Select(Map).ToList(), Reallocations = moves.Select(Map).ToList() };
    }

    /// <summary>
    /// Performs the transition operation for AcademicOperationsService.
    /// </summary>
    public async Task<AcademicStateHistoryDto> TransitionAsync(Guid actorId, bool isAdmin, Guid studentId, TransitionAcademicStateDto request, CancellationToken ct = default)
    {
        await RequireAccessAsync(actorId, isAdmin, studentId, ct);
        var target = request.ToState.Trim(); if (!States.Contains(target)) throw new ArgumentException("Unsupported academic state.");
        var current = await context.StudentAcademicStateHistories.Where(x => x.StudentId == studentId).OrderByDescending(x => x.ChangedAt).Select(x => x.ToState).FirstOrDefaultAsync(ct) ?? "Enrolled";
        var row = new StudentAcademicStateHistory { StudentId = studentId, FromState = current, ToState = States.Single(x => x.Equals(target, StringComparison.OrdinalIgnoreCase)), Reason = request.Reason.Trim(), ChangedByUserId = actorId };
        context.StudentAcademicStateHistories.Add(row); await context.SaveChangesAsync(ct); return Map(row);
    }

    /// <summary>
    /// Adds review for AcademicOperationsService.
    /// </summary>
    public async Task<PerformanceReviewDto> AddReviewAsync(Guid actorId, bool isAdmin, Guid studentId, SavePerformanceReviewDto request, CancellationToken ct = default)
    {
        await RequireAccessAsync(actorId, isAdmin, studentId, ct);
        var risk = request.RiskLevel.Trim(); if (risk is not ("Low" or "Moderate" or "High" or "Critical")) throw new ArgumentException("Risk level must be Low, Moderate, High, or Critical.");
        var row = new StudentPerformanceReview { StudentId = studentId, ReviewerUserId = actorId, RiskLevel = risk, Strengths = request.Strengths.Trim(), ImprovementAreas = request.ImprovementAreas.Trim(), ReviewNote = request.ReviewNote.Trim() };
        context.StudentPerformanceReviews.Add(row); await context.SaveChangesAsync(ct); return Map(row);
    }

    /// <summary>
    /// Creates recovery plan for AcademicOperationsService.
    /// </summary>
    public async Task<RecoveryPlanDto> CreateRecoveryPlanAsync(Guid actorId, bool isAdmin, Guid studentId, SaveRecoveryPlanDto request, CancellationToken ct = default)
    {
        await RequireAccessAsync(actorId, isAdmin, studentId, ct); if (request.DueAt <= DateTime.UtcNow) throw new ArgumentException("Recovery due date must be in the future.");
        if (request.ModuleId.HasValue && !await context.StudentModules.AnyAsync(x => x.StudentId == studentId && x.ModuleId == request.ModuleId, ct)) throw new ArgumentException("Module is not assigned to this student.");
        var row = new StudentRecoveryPlan { StudentId = studentId, ModuleId = request.ModuleId, CreatedByUserId = actorId, Reason = request.Reason.Trim(), ActionsJson = JsonSerializer.Serialize(request.Actions.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct()), DueAt = request.DueAt };
        context.StudentRecoveryPlans.Add(row); await context.SaveChangesAsync(ct); return Map(row);
    }

    /// <summary>
    /// Updates recovery status for AcademicOperationsService.
    /// </summary>
    public async Task<RecoveryPlanDto?> UpdateRecoveryStatusAsync(Guid actorId, bool isAdmin, Guid planId, UpdateRecoveryPlanStatusDto request, CancellationToken ct = default)
    {
        var row = await context.StudentRecoveryPlans.SingleOrDefaultAsync(x => x.Id == planId, ct); if (row is null || !await CanManageAsync(actorId, isAdmin, row.StudentId, ct)) return null;
        var status = request.Status.Trim(); if (status is not ("Active" or "Completed" or "Cancelled")) throw new ArgumentException("Unsupported recovery status.");
        row.Status = status; row.CompletedAt = status == "Completed" ? DateTime.UtcNow : null; await context.SaveChangesAsync(ct); return Map(row);
    }

    /// <summary>
    /// Performs the reallocate operation for AcademicOperationsService.
    /// </summary>
    public async Task<ReallocationHistoryDto> ReallocateAsync(Guid actorId, Guid studentId, ReallocateStudentDto request, CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var student = await context.Students.SingleOrDefaultAsync(x => x.Id == studentId, ct) ?? throw new ArgumentException("Student not found.");
        var fromBatch = student.BatchId; var fromTrack = student.TrackId; var toTrack = request.ToTrackId ?? student.TrackId; var toBatch = request.ToBatchId ?? student.BatchId;
        if (request.ToBatchId.HasValue)
        {
            var target = await context.Batches.SingleOrDefaultAsync(x => x.Id == request.ToBatchId, ct) ?? throw new ArgumentException("Target batch not found.");
            if (target.CurrentStrength >= target.Capacity) throw new InvalidOperationException("Target batch is full.");
            if (fromBatch.HasValue && fromBatch != target.Id) { var old = await context.Batches.SingleAsync(x => x.Id == fromBatch, ct); old.CurrentStrength = Math.Max(0, old.CurrentStrength - 1); target.CurrentStrength++; }
            student.BatchId = target.Id;
        }
        if (request.ToTrackId.HasValue) { if (!await context.Tracks.AnyAsync(x => x.Id == toTrack && x.IsActive, ct)) throw new ArgumentException("Target track not found."); student.TrackId = toTrack; }
        if (request.RepeatModuleId.HasValue)
        {
            var module = await context.StudentModules.SingleOrDefaultAsync(x => x.StudentId == studentId && x.ModuleId == request.RepeatModuleId, ct) ?? throw new ArgumentException("Repeat module is not assigned.");
            module.IsCompleted = false; module.ExamPassed = false; module.ProgressPercentage = 0; module.Status = ModuleStatus.Active; module.CompletedAt = null; module.IsUnlocked = true;
        }
        var row = new StudentReallocationHistory { StudentId = studentId, FromBatchId = fromBatch, ToBatchId = toBatch, FromTrackId = fromTrack, ToTrackId = toTrack, RepeatModuleId = request.RepeatModuleId, ReallocationType = request.ReallocationType.Trim(), Reason = request.Reason.Trim(), ChangedByUserId = actorId };
        context.StudentReallocationHistories.Add(row); await context.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return Map(row);
    }

    /// <summary>
    /// Determines whether can manage for AcademicOperationsService.
    /// </summary>
    private async Task<bool> CanManageAsync(Guid actorId, bool admin, Guid studentId, CancellationToken ct) => admin || await context.Students.AnyAsync(s => s.Id == studentId && s.BatchId.HasValue && context.Batches.Any(b => b.Id == s.BatchId && (b.MentorId == actorId || b.AssistantMentorId == actorId)), ct);
    /// <summary>
    /// Performs the require access operation for AcademicOperationsService.
    /// </summary>
    private async Task RequireAccessAsync(Guid actorId, bool admin, Guid studentId, CancellationToken ct) { if (!await CanManageAsync(actorId, admin, studentId, ct)) throw new UnauthorizedAccessException(); }
    /// <summary>
    /// Maps data for AcademicOperationsService.
    /// </summary>
    private static AcademicStateHistoryDto Map(StudentAcademicStateHistory x) => new() { Id = x.Id, FromState = x.FromState, ToState = x.ToState, Reason = x.Reason, ChangedAt = x.ChangedAt };
    /// <summary>
    /// Maps data for AcademicOperationsService.
    /// </summary>
    private static PerformanceReviewDto Map(StudentPerformanceReview x) => new() { Id = x.Id, RiskLevel = x.RiskLevel, Strengths = x.Strengths, ImprovementAreas = x.ImprovementAreas, ReviewNote = x.ReviewNote, ReviewedAt = x.ReviewedAt };
    /// <summary>
    /// Maps data for AcademicOperationsService.
    /// </summary>
    private static RecoveryPlanDto Map(StudentRecoveryPlan x) => new() { Id = x.Id, ModuleId = x.ModuleId, Reason = x.Reason, Actions = JsonSerializer.Deserialize<List<string>>(x.ActionsJson) ?? new(), Status = x.Status, DueAt = x.DueAt, CompletedAt = x.CompletedAt };
    /// <summary>
    /// Maps data for AcademicOperationsService.
    /// </summary>
    private static ReallocationHistoryDto Map(StudentReallocationHistory x) => new() { Id = x.Id, ReallocationType = x.ReallocationType, FromBatchId = x.FromBatchId, ToBatchId = x.ToBatchId, FromTrackId = x.FromTrackId, ToTrackId = x.ToTrackId, RepeatModuleId = x.RepeatModuleId, Reason = x.Reason, ChangedAt = x.ChangedAt };
}
