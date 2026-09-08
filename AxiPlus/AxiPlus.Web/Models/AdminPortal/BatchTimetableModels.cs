using AxiPlus.Domain.Enums;

namespace AxiPlus.Web.Models.AdminPortal;

public class AdminBatchTimetableEntryModel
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

public class SaveAdminBatchTimetableEntryModel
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

