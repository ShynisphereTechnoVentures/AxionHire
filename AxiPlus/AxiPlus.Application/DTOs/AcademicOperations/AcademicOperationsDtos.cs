namespace AxiPlus.Application.DTOs.AcademicOperations;

public sealed class AcademicOperationsDto
{
    public Guid StudentId { get; set; }
    public string CurrentState { get; set; } = "Enrolled";
    public List<AcademicStateHistoryDto> StateHistory { get; set; } = new();
    public List<PerformanceReviewDto> Reviews { get; set; } = new();
    public List<RecoveryPlanDto> RecoveryPlans { get; set; } = new();
    public List<ReallocationHistoryDto> Reallocations { get; set; } = new();
}
public sealed class AcademicStateHistoryDto { public Guid Id { get; set; } public string FromState { get; set; } = string.Empty; public string ToState { get; set; } = string.Empty; public string Reason { get; set; } = string.Empty; public DateTime ChangedAt { get; set; } }
public sealed class TransitionAcademicStateDto { public string ToState { get; set; } = string.Empty; public string Reason { get; set; } = string.Empty; }
public sealed class PerformanceReviewDto { public Guid Id { get; set; } public string RiskLevel { get; set; } = string.Empty; public string Strengths { get; set; } = string.Empty; public string ImprovementAreas { get; set; } = string.Empty; public string ReviewNote { get; set; } = string.Empty; public DateTime ReviewedAt { get; set; } }
public sealed class SavePerformanceReviewDto { public string RiskLevel { get; set; } = "Low"; public string Strengths { get; set; } = string.Empty; public string ImprovementAreas { get; set; } = string.Empty; public string ReviewNote { get; set; } = string.Empty; }
public sealed class RecoveryPlanDto { public Guid Id { get; set; } public int? ModuleId { get; set; } public string Reason { get; set; } = string.Empty; public List<string> Actions { get; set; } = new(); public string Status { get; set; } = string.Empty; public DateTime DueAt { get; set; } public DateTime? CompletedAt { get; set; } }
public sealed class SaveRecoveryPlanDto { public int? ModuleId { get; set; } public string Reason { get; set; } = string.Empty; public List<string> Actions { get; set; } = new(); public DateTime DueAt { get; set; } }
public sealed class UpdateRecoveryPlanStatusDto { public string Status { get; set; } = string.Empty; }
public sealed class ReallocateStudentDto { public string ReallocationType { get; set; } = string.Empty; public Guid? ToBatchId { get; set; } public int? ToTrackId { get; set; } public int? RepeatModuleId { get; set; } public string Reason { get; set; } = string.Empty; }
public sealed class ReallocationHistoryDto { public Guid Id { get; set; } public string ReallocationType { get; set; } = string.Empty; public Guid? FromBatchId { get; set; } public Guid? ToBatchId { get; set; } public int FromTrackId { get; set; } public int ToTrackId { get; set; } public int? RepeatModuleId { get; set; } public string Reason { get; set; } = string.Empty; public DateTime ChangedAt { get; set; } }
