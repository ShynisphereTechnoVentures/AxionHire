namespace AxiHire.Domain.Entities;

public sealed class AxiPassportVerificationItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public string InformationName { get; set; } = string.Empty;

    public string VerificationStatus { get; set; } = "Self-Declared";

    public string VerificationSource { get; set; } = string.Empty;

    public string VerifiedBy { get; set; } = string.Empty;

    public DateTime? VerifiedAt { get; set; }

    public string VerificationMethod { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
}
