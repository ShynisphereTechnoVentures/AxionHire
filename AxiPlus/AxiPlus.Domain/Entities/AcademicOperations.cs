using AxiPlus.Domain.Common;

namespace AxiPlus.Domain.Entities;

public sealed class StudentAcademicStateHistory : BaseEntity
{
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public string FromState { get; set; } = string.Empty;
    public string ToState { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public Guid? ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

public sealed class StudentPerformanceReview : BaseEntity
{
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public Guid ReviewerUserId { get; set; }
    public string RiskLevel { get; set; } = "Low";
    public string Strengths { get; set; } = string.Empty;
    public string ImprovementAreas { get; set; } = string.Empty;
    public string ReviewNote { get; set; } = string.Empty;
    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;
}

public sealed class StudentRecoveryPlan : BaseEntity
{
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? ModuleId { get; set; }
    public Module? Module { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string ActionsJson { get; set; } = "[]";
    public string Status { get; set; } = "Active";
    public DateTime DueAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public sealed class StudentReallocationHistory : BaseEntity
{
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public Guid? FromBatchId { get; set; }
    public Guid? ToBatchId { get; set; }
    public int FromTrackId { get; set; }
    public int ToTrackId { get; set; }
    public int? RepeatModuleId { get; set; }
    public string ReallocationType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public Guid ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
