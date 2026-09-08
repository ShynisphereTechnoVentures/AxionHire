namespace AxiHire.Domain.Entities;

public sealed class TalentEvidenceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CandidatePassportSnapshotId { get; set; }
    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;
    public string Category { get; set; } = string.Empty;
    public string CompetencyKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string EvidenceType { get; set; } = string.Empty;
    public string ConfidenceLevel { get; set; } = "SelfDeclared";
    public string SourceProduct { get; set; } = string.Empty;
    public string Evaluator { get; set; } = string.Empty;
    public int? Score { get; set; }
    public int ObservationCount { get; set; } = 1;
    public int? DurationMinutes { get; set; }
    public int? AttemptCount { get; set; }
    public int? HintsUsed { get; set; }
    public string IntegrityStatus { get; set; } = "NotChecked";
    public string ArtifactUrl { get; set; } = string.Empty;
    public string MetadataJson { get; set; } = "{}";
    public bool CandidateConsent { get; set; } = true;
    public DateTime ObservedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ValidUntil { get; set; }
}
