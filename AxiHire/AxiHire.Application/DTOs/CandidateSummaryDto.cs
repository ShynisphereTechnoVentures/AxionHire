namespace AxiHire.Application.DTOs;

public sealed class CandidateSummaryDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Headline { get; set; } = string.Empty;

    public string PrimarySkill { get; set; } = string.Empty;

    public string EmailAddress { get; set; } = string.Empty;

    public string PreferredLocation { get; set; } = string.Empty;

    public string DesiredJobRole { get; set; } = string.Empty;

    public string PreferredTechnologyStack { get; set; } = string.Empty;

    public string WorkPreference { get; set; } = string.Empty;

    public int ReadinessScore { get; set; }

    public string VerificationStatus { get; set; } = string.Empty;

    public string EmploymentStatus { get; set; } = string.Empty;

    public DateTime LastSyncedAt { get; set; }

    public bool IsShortlisted { get; set; }

    public int InviteCount { get; set; }

    public int NoteCount { get; set; }

    public DateTime? LastActivityAt { get; set; }
}
