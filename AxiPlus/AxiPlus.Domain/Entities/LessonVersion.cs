namespace AxiPlus.Domain.Entities;

public class LessonVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid LessonId { get; set; }

    public Lesson Lesson { get; set; } = null!;

    public int VersionNumber { get; set; }

    public string Status { get; set; } = "Draft";

    public string SnapshotJson { get; set; } = "{}";

    public Guid? UpdatedByUserId { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Guid? ReviewerUserId { get; set; }

    public string ReasonForUpdate { get; set; } = string.Empty;

    public string ChangedSections { get; set; } = string.Empty;

    public DateTime? PublishedAt { get; set; }
}
