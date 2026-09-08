namespace AxiHire.Domain.Entities;

public sealed class CandidateShortlistEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public Guid RecruiterOrganizationId { get; set; }

    public RecruiterOrganization RecruiterOrganization { get; set; } = null!;

    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime ShortlistedAt { get; set; } = DateTime.UtcNow;

    public DateTime? RemovedAt { get; set; }
}
