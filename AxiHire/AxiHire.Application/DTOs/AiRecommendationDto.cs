namespace AxiHire.Application.DTOs;

public sealed class AiRecommendationDto
{
    public Guid CandidateId { get; set; }
    public Guid AxiCoreUserId { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public bool IsGrounded { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<string> NextBestActions { get; set; } = new();
    public List<string> SkillGaps { get; set; } = new();
    public List<string> SuitableRoles { get; set; } = new();
    public List<string> RiskFlags { get; set; } = new();
}

public sealed class QueueIntegrationEventRequestDto
{
    public string EventType { get; set; } = string.Empty;
    public Guid AxiCoreUserId { get; set; }
    public string SourceProduct { get; set; } = string.Empty;
    public string DeduplicationKey { get; set; } = string.Empty;
    public Dictionary<string, string> Data { get; set; } = new();
}

public sealed class IntegrationEventStatusDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid SubjectId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int Attempts { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string LastError { get; set; } = string.Empty;
}
