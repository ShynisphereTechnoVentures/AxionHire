namespace AxiPlus.Domain.Entities;

public class Lesson
{
    public Guid Id { get; set; }

    public int ModuleId { get; set; }

    public Module Module { get; set; }
        = null!;

    public string Title { get; set; }
        = string.Empty;

    public string Content { get; set; }
        = string.Empty;

    public string LessonCode { get; set; }
        = string.Empty;

    public string LessonType { get; set; }
        = "Theory";

    public string Difficulty { get; set; }
        = "Beginner";

    public int EstimatedDurationMinutes { get; set; } = 60;

    public string ThumbnailUrl { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = "Draft";

    public string LearningOutcomesJson { get; set; }
        = "[]";

    public string ContentBlocksJson { get; set; }
        = "[]";

    public string CompletionRulesJson { get; set; }
        = "[]";

    public int VersionNumber { get; set; } = 1;

    public DateTime UpdatedAt { get; set; }
        = DateTime.UtcNow;

    public DateTime? PublishedAt { get; set; }

    public DateTime? ArchivedAt { get; set; }

    public string UpdateReason { get; set; }
        = string.Empty;

    public int Order { get; set; }

    public bool IsPublished { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    public ICollection<LessonLiveClass> LiveClasses { get; set; }
= new List<LessonLiveClass>();

    public string PracticeLink { get; set; }
        = string.Empty;

    public ICollection<StudentLessonProgress>
    Progresses
    { get; set; }
    = new List<StudentLessonProgress>();

    public ICollection<LessonVersion> Versions { get; set; }
        = new List<LessonVersion>();

    public string Description { get; set; }
        = string.Empty;
}
