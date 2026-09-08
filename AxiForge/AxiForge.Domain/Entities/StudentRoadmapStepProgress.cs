namespace AxiForge.Domain.Entities;

public sealed class StudentRoadmapStepProgress
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentRoadmapId { get; set; }
    public StudentRoadmap StudentRoadmap { get; set; } = null!;
    public Guid RoadmapStepId { get; set; }
    public RoadmapStep RoadmapStep { get; set; } = null!;
    public Guid? CodingSubmissionId { get; set; }
    public CodingSubmission? CodingSubmission { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}