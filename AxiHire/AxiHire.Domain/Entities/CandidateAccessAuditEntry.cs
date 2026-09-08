namespace AxiHire.Domain.Entities;

public sealed class CandidateAccessAuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public Guid RecruiterOrganizationId { get; set; }

    public RecruiterOrganization RecruiterOrganization { get; set; } = null!;

    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
