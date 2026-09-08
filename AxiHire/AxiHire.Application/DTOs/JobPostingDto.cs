namespace AxiHire.Application.DTOs;

public sealed class JobPostingDto
{
    public Guid Id { get; set; }

    public Guid OrganizationId { get; set; }

    public string OrganizationName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string RoleCategory { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string RequiredSkills { get; set; } = string.Empty;

    public string TechnologyStack { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string WorkMode { get; set; } = string.Empty;

    public string EmploymentType { get; set; } = string.Empty;

    public string ExperienceLevel { get; set; } = string.Empty;

    public string SalaryRange { get; set; } = string.Empty;

    public int MinimumReadinessScore { get; set; }

    public int VacancyCount { get; set; }

    public int FilledVacancies { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime PostedAt { get; set; }

    public DateTime? ClosesAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public string CloseReasonCode { get; set; } = string.Empty;

    public string CloseReasonText { get; set; } = string.Empty;

    public int ApplicationCount { get; set; }

    public bool HasApplied { get; set; }

    public int MatchScore { get; set; }

    public int RemainingVacancies => Math.Max(0, VacancyCount - FilledVacancies);
}
