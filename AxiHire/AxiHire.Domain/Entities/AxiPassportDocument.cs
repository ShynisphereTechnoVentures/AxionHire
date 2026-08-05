namespace AxiHire.Domain.Entities;

public sealed class AxiPassportDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public string DocumentType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string FileUrl { get; set; } = string.Empty;

    public string VerificationStatus { get; set; } = "Self-Declared";

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
