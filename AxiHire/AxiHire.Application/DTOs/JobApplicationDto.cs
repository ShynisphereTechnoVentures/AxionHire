namespace AxiHire.Application.DTOs;

public sealed class JobApplicationDto
{
    public Guid Id { get; set; }

    public Guid JobId { get; set; }

    public string JobTitle { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public Guid CandidateId { get; set; }

    public string CandidateName { get; set; } = string.Empty;

    public string CandidateEmail { get; set; } = string.Empty;

    public string CandidatePrimarySkill { get; set; } = string.Empty;

    public int CandidateReadinessScore { get; set; }

    public string Status { get; set; } = string.Empty;

    public int MatchScore { get; set; }

    public string CoverNote { get; set; } = string.Empty;

    public DateTime AppliedAt { get; set; }
}
