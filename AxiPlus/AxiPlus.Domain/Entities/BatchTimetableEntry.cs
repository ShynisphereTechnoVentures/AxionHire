using AxiPlus.Domain.Common;
using AxiPlus.Domain.Enums;

namespace AxiPlus.Domain.Entities;

public class BatchTimetableEntry : BaseEntity
{
    public Guid BatchId { get; set; }

    public Batch Batch { get; set; } = null!;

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

