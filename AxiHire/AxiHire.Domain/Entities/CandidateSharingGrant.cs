namespace AxiHire.Domain.Entities;

public sealed class CandidateSharingGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CandidatePassportSnapshotId { get; set; }
    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;
    public Guid RecruiterOrganizationId { get; set; }
    public RecruiterOrganization RecruiterOrganization { get; set; } = null!;
    public string Scope { get; set; } = "RecruiterProfile";
    public bool IsActive { get; set; } = true;
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid ChangedByCredentialId { get; set; }
}
