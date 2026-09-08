namespace AxiForge.Application.DTOs.Assessments;

public sealed class AssessmentSessionDto
{
    public Guid AttemptId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public AssessmentDetailDto Assessment { get; set; } = new();
}
