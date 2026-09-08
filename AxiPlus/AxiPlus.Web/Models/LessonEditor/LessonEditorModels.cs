namespace AxiPlus.Web.Models.LessonEditor;

public class LessonEditorListModel
{
    public Guid Id { get; set; }

    public string Program { get; set; } = string.Empty;

    public int? TrackId { get; set; }

    public string TrackName { get; set; } = string.Empty;

    public int ModuleId { get; set; }

    public string ModuleTitle { get; set; } = string.Empty;

    public string LessonTitle { get; set; } = string.Empty;

    public string LessonCode { get; set; } = string.Empty;

    public string LessonType { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime LastUpdatedAt { get; set; }

    public int VersionNumber { get; set; }
}

public class LessonEditorLookupModel
{
    public List<LessonEditorTrackOptionModel> Tracks { get; set; } = new();

    public List<LessonEditorModuleOptionModel> Modules { get; set; } = new();

}

public class LessonEditorTrackOptionModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Program { get; set; } = string.Empty;

    public string BatchPrefix { get; set; } = string.Empty;
}

public class LessonEditorModuleOptionModel
{
    public int Id { get; set; }

    public int? TrackId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string TrackName { get; set; } = string.Empty;

    public string Program { get; set; } = string.Empty;
}

public class LessonEditorDetailModel
{
    public Guid Id { get; set; }

    public int ModuleId { get; set; }

    public int? TrackId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string LessonCode { get; set; } = string.Empty;

    public int Order { get; set; } = 1;

    public string LessonType { get; set; } = "Theory";

    public string Difficulty { get; set; } = "Beginner";

    public int EstimatedDurationMinutes { get; set; } = 60;

    public string ThumbnailUrl { get; set; } = string.Empty;

    public string Status { get; set; } = "Draft";

    public string PracticeLink { get; set; } = string.Empty;

    public List<string> LearningOutcomes { get; set; } = new();

    public List<LessonContentBlockModel> Blocks { get; set; } = new();

    public List<string> CompletionRules { get; set; } = new();

    public int VersionNumber { get; set; } = 1;

    public string UpdateReason { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public List<LessonVersionModel> Versions { get; set; } = new();
}

public class SaveLessonEditorModel
{
    public int ModuleId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int Order { get; set; } = 1;

    public string LessonType { get; set; } = "Theory";

    public string Difficulty { get; set; } = "Beginner";

    public int EstimatedDurationMinutes { get; set; } = 60;

    public string ThumbnailUrl { get; set; } = string.Empty;

    public string Status { get; set; } = "Draft";

    public string PracticeLink { get; set; } = string.Empty;

    public List<string> LearningOutcomes { get; set; } = new();

    public List<LessonContentBlockModel> Blocks { get; set; } = new();

    public List<string> CompletionRules { get; set; } = new();

    public string UpdateReason { get; set; } = string.Empty;
}

public class LessonContentBlockModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Type { get; set; } = "Explanation";

    public int Order { get; set; }

    public string Title { get; set; } = string.Empty;

    public string InternalLabel { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Language { get; set; } = "English";

    public string AvailabilityRule { get; set; } = "Immediately";

    public string CompletionRule { get; set; } = string.Empty;

    public string AssistantMentorNotes { get; set; } = string.Empty;

    public string Status { get; set; } = "Draft";

    public int Version { get; set; } = 1;

    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public string HeadingLevel { get; set; } = "H2";

    public string Subtitle { get; set; } = string.Empty;

    public string SectionNumbering { get; set; } = "None";

    public bool ShowDivider { get; set; } = true;

    public string AnchorId { get; set; } = string.Empty;

    public string SourceType { get; set; } = "URL";

    public string MediaUrl { get; set; } = string.Empty;

    public string Caption { get; set; } = string.Empty;

    public string AltText { get; set; } = string.Empty;

    public string Alignment { get; set; } = "Full";

    public string DisplaySize { get; set; } = "Medium";

    public string ExpectedOutput { get; set; } = string.Empty;

    public string AxiForgePracticeLink { get; set; } = string.Empty;

    public string Objective { get; set; } = string.Empty;

    public string Prerequisites { get; set; } = string.Empty;

    public string RequiredTools { get; set; } = string.Empty;

    public string CalloutType { get; set; } = "Information";

    public string ProgrammingLanguage { get; set; } = "Plain text";

    public string AssessmentPurpose { get; set; } = "Knowledge Check";

    public string QuestionType { get; set; } = "Multiple Choice";

    public string SubmissionType { get; set; } = "Text";

    public string GroupMode { get; set; } = "Individual";

    public string AiUsagePolicy { get; set; } = string.Empty;

    public string ResultReleaseRule { get; set; } = "Immediate";

    public DateTime? OpeningDate { get; set; }

    public DateTime? DueDate { get; set; }

    public int MaximumMarks { get; set; }

    public int PassingMarks { get; set; }

    public int PassingPercentage { get; set; } = 70;

    public int MaxAttempts { get; set; } = 1;

    public int MinimumCompletionPercentage { get; set; } = 80;

    public string Rubric { get; set; } = string.Empty;

    public string SettingsJson { get; set; } = string.Empty;

    public int TableRowCount { get; set; }

    public int TableColumnCount { get; set; }

    public List<string> TableColumns { get; set; } = new();

    public List<LessonTableRowModel> TableRows { get; set; } = new();

    public List<LessonStepItemModel> Steps { get; set; } = new();

    public List<LessonRubricRowModel> RubricRows { get; set; } = new();

    public bool EnableCopy { get; set; } = true;

    public bool AllowDownload { get; set; }

    public bool AllowFullScreen { get; set; } = true;

    public bool RandomizeQuestions { get; set; }

    public bool SequentialCompletion { get; set; }

    public bool SubmissionRequired { get; set; }

    public bool TrainerApprovalRequired { get; set; }

    public int DurationMinutes { get; set; }

    public bool IsRequired { get; set; } = true;

    public bool IsHidden { get; set; }
}

public class LessonTableRowModel
{
    public List<string> Cells { get; set; } = new();
}

public class LessonStepItemModel
{
    public string Title { get; set; } = string.Empty;

    public string Instructions { get; set; } = string.Empty;

    public string ExpectedResult { get; set; } = string.Empty;
}

public class LessonRubricRowModel
{
    public string Criterion { get; set; } = string.Empty;

    public int Marks { get; set; }
}

public class LessonVersionModel
{
    public Guid Id { get; set; }

    public int VersionNumber { get; set; }

    public string Status { get; set; } = string.Empty;

    public Guid? UpdatedByUserId { get; set; }

    public string UpdatedByName { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; }

    public Guid? ReviewerUserId { get; set; }

    public string ReviewerName { get; set; } = string.Empty;

    public string ReasonForUpdate { get; set; } = string.Empty;

    public string ChangedSections { get; set; } = string.Empty;

    public DateTime? PublishedAt { get; set; }
}

public class CreateLessonVersionModel
{
    public string ReasonForUpdate { get; set; } = string.Empty;

    public string ChangedSections { get; set; } = string.Empty;
}
