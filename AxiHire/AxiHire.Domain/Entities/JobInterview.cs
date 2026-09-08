namespace AxiHire.Domain.Entities;

/// <summary>
/// Stores the current interview schedule and the independent employer/candidate updates for one application.
/// </summary>
public sealed class JobInterview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobApplicationId { get; set; }
    public JobApplication JobApplication { get; set; } = null!;
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public string Mode { get; set; } = "Online";
    public string LocationOrMeetingLink { get; set; } = string.Empty;
    public string Status { get; set; } = "Scheduled";
    public string EmployerStatus { get; set; } = "Scheduled";
    public string CandidateStatus { get; set; } = "Pending";
    public string EmployerFeedback { get; set; } = string.Empty;
    public string CandidateFeedback { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
