namespace AxiHire.Domain.Entities;

public sealed class CandidateVerificationInvite
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public Guid RecruiterOrganizationId { get; set; }

    public RecruiterOrganization RecruiterOrganization { get; set; } = null!;

    public string Status { get; set; } = "Invited";

    public string VerificationCode { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;

    public string VerificationUrl { get; set; } = string.Empty;

    public DateTime InvitedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(14);

    public DateTime? AccessedAt { get; set; }

    public string AccessedByEmail { get; set; } = string.Empty;
}
