namespace AxiHire.Domain.Entities;

public sealed class JobPosting
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RecruiterOrganizationId { get; set; }

    public RecruiterOrganization RecruiterOrganization { get; set; } = null!;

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

    public int VacancyCount { get; set; } = 1;

    public string Status { get; set; } = "Open";

    public DateTime PostedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ClosesAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public string CloseReasonCode { get; set; } = string.Empty;

    public string CloseReasonText { get; set; } = string.Empty;
}
