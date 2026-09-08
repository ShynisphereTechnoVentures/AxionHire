namespace AxiHire.Domain.Entities;

public sealed class AiRecommendationSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CandidatePassportSnapshotId { get; set; }
    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;
    public Guid AxiCoreUserId { get; set; }
    public string Provider { get; set; } = "RulesFallback";
    public string Model { get; set; } = string.Empty;
    public string InputHash { get; set; } = string.Empty;
    public string RecommendationJson { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}
