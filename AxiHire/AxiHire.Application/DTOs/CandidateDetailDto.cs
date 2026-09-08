namespace AxiHire.Application.DTOs;

public sealed class CandidateDetailDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Headline { get; set; } = string.Empty;

    public string PrimarySkill { get; set; } = string.Empty;

    public string SkillSummary { get; set; } = string.Empty;

    public int ReadinessScore { get; set; }

    public string VerificationStatus { get; set; } = string.Empty;

    public string EmploymentStatus { get; set; } = string.Empty;

    public DateTime? HiredAt { get; set; }

    public DateTime LastSyncedAt { get; set; }

    public bool IsShortlisted { get; set; }

    public DateTime? ShortlistedAt { get; set; }

    public string ShortlistedBy { get; set; } = string.Empty;

    public List<CandidateInviteDto> Invites { get; set; } = new();

    public List<CandidateNoteDto> Notes { get; set; } = new();

    public List<CandidateAccessAuditDto> AccessAudit { get; set; } = new();
}
