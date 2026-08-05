namespace AxiHire.Domain.Entities;

public sealed class JobApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid JobPostingId { get; set; }

    public JobPosting JobPosting { get; set; } = null!;

    public Guid CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot CandidatePassportSnapshot { get; set; } = null!;

    public string Status { get; set; } = "Applied";

    public int MatchScore { get; set; }

    public string CoverNote { get; set; } = string.Empty;

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
