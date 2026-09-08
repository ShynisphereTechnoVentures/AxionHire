namespace AxiHire.Application.DTOs;

public sealed class CreateJobPostingRequestDto
{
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
    public DateTime? ClosesAt { get; set; }
}

public sealed class CloseJobPostingRequestDto
{
    public string ReasonCode { get; set; } = string.Empty;
    public string OtherReason { get; set; } = string.Empty;
}

public sealed class UpdateApplicationStatusRequestDto
{
    public string Status { get; set; } = string.Empty;
    public string ReasonCode { get; set; } = string.Empty;
    public string OtherReason { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
}

public sealed class ScheduleInterviewRequestDto
{
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public string Mode { get; set; } = "Online";
    public string LocationOrMeetingLink { get; set; } = string.Empty;
}

public sealed class UpdateInterviewStatusRequestDto
{
    public string Status { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
}

public sealed class ReleaseOfferRequestDto
{
    public string SalaryDetails { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public string Terms { get; set; } = string.Empty;
}

public sealed class UpdateOfferStatusRequestDto
{
    public string Status { get; set; } = string.Empty;
}

public sealed class JobInterviewDto
{
    public Guid Id { get; set; }
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string LocationOrMeetingLink { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string EmployerStatus { get; set; } = string.Empty;
    public string CandidateStatus { get; set; } = string.Empty;
    public string EmployerFeedback { get; set; } = string.Empty;
    public string CandidateFeedback { get; set; } = string.Empty;
}

public sealed class OfferLetterDto
{
    public Guid Id { get; set; }
    public string OfferNumber { get; set; } = string.Empty;
    public string SalaryDetails { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public string Terms { get; set; } = string.Empty;
    public string LetterBody { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ReleasedAt { get; set; }
    public DateTime? CandidateRespondedAt { get; set; }
}

public sealed class ApplicationStatusHistoryDto
{
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public string ChangedByRole { get; set; } = string.Empty;
    public string ChangedByName { get; set; } = string.Empty;
    public string ReasonCode { get; set; } = string.Empty;
    public string ReasonText { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Returns an expected workflow outcome without using exceptions for validation failures.
/// </summary>
public sealed class HiringWorkflowResult<T>
{
    public bool Succeeded { get; init; }
    public string ErrorCode { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public T? Value { get; init; }

    public static HiringWorkflowResult<T> Success(T value, string message = "") =>
        new() { Succeeded = true, Value = value, Message = message };

    public static HiringWorkflowResult<T> Failure(string errorCode, string message) =>
        new() { ErrorCode = errorCode, Message = message };
}
