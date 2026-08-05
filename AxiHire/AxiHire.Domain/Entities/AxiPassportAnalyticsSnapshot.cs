namespace AxiHire.Domain.Entities;

public sealed class AxiPassportAnalyticsSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public Guid AxiCoreUserId { get; set; }

    public string CalculationVersion { get; set; } = "2026.07.14";

    public int EmployabilityScore { get; set; }

    public int PlacementReadinessPercent { get; set; }

    public int ProfileCompletionPercent { get; set; }

    public int TrustScore { get; set; }

    public string SnapshotJson { get; set; } = string.Empty;

    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}
