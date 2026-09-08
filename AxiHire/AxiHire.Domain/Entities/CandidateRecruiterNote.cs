namespace AxiHire.Domain.Entities;

public sealed class CandidateRecruiterNote
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public Guid RecruiterOrganizationId { get; set; }

    public RecruiterOrganization RecruiterOrganization { get; set; } = null!;

    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public string NoteText { get; set; } = string.Empty;

    public string Visibility { get; set; } = "RecruiterPrivate";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
