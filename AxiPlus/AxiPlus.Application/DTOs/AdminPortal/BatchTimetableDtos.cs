using AxiPlus.Domain.Enums;

namespace AxiPlus.Application.DTOs.AdminPortal;

public class AdminBatchTimetableEntryDto
{
    public Guid Id { get; set; }
    public Guid BatchId { get; set; }
    public string BatchName { get; set; } = string.Empty;
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string Title { get; set; } = string.Empty;
    public TimetableActivityType ActivityType { get; set; }
    public string Format { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string MeetingLink { get; set; } = string.Empty;
}

public class SaveAdminBatchTimetableEntryDto
{
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string Title { get; set; } = string.Empty;
    public TimetableActivityType ActivityType { get; set; }
    public string Format { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string MeetingLink { get; set; } = string.Empty;
}

public class BatchTimetableMutationResultDto
{
    public AdminBatchTimetableEntryDto? Entry { get; set; }
    public string Error { get; set; } = string.Empty;
    public bool Succeeded => Entry != null;
}

