using AxiPlus.Application.DTOs.LessonEditor;

namespace AxiPlus.Application.LessonEditor;

public sealed record LessonBlockDefinition
{
    public required string Type { get; init; }

    public required string Category { get; init; }

    public required string DefaultTitle { get; init; }

    public string DefaultContent { get; init; } = string.Empty;

    public string TitleLabel { get; init; } = "Block title";

    public string ContentLabel { get; init; } = "Content";

    public bool TitleRequired { get; init; } = true;

    public bool ContentRequired { get; init; } = true;

    public bool IsLearningContent { get; init; } = true;

    public bool IndependentCompletionRequired { get; init; } = true;

    public int DefaultDurationMinutes { get; init; } = 5;

    public string DefaultCompletionRule { get; init; } = string.Empty;

    public string[] CompletionRules { get; init; } = [];

    public string[] FieldGroups { get; init; } = [];

    /// <summary>
    /// Determines whether has field group for LessonBlockDefinition.
    /// </summary>
    public bool HasFieldGroup(string group) =>
        FieldGroups.Any(x => string.Equals(x, group, StringComparison.OrdinalIgnoreCase));
}

public static class LessonBlockRegistry
{
    public const string ContentCategory = "Content";
    public const string ActivitiesCategory = "Activities";
    public const string AssessmentCategory = "Assessment";

    public static readonly string[] ExcludedBlockTypes =
    [
        "Coding Question",
        "Discussion",
        "Fill in the Blank",
        "Knowledge Check",
        "Live Session",
        "Matching",
        "Multiple Choice",
        "Quiz",
        "Short Answer",
        "True/False"
    ];

    public static readonly IReadOnlyList<string> AvailabilityRules =
    [
        "Immediately",
        "After previous required block",
        "After selected block",
        "Scheduled",
        "Manually released"
    ];

    public static readonly IReadOnlyList<string> Languages =
    [
        "English",
        "Hindi",
        "Malayalam",
        "Tamil"
    ];

    public static readonly IReadOnlyList<LessonBlockDefinition> Blocks =
    [
        new()
        {
            Type = "Heading",
            Category = ContentCategory,
            DefaultTitle = "Lesson introduction",
            TitleLabel = "Heading text",
            ContentLabel = "Heading description",
            ContentRequired = false,
            IndependentCompletionRequired = false,
            DefaultDurationMinutes = 0,
            FieldGroups = ["Heading"]
        },
        new()
        {
            Type = "Explanation",
            Category = ContentCategory,
            DefaultTitle = "Concept explanation",
            ContentLabel = "Rich-text content",
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed", "Scrolled to end", "Manual acknowledgement"],
            FieldGroups = ["RichText", "References", "Copy"]
        },
        new()
        {
            Type = "Image",
            Category = ContentCategory,
            DefaultTitle = "Diagram or screenshot",
            TitleRequired = false,
            ContentRequired = false,
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed"],
            FieldGroups = ["Media", "ImageSettings", "Download"]
        },
        new()
        {
            Type = "Image Hotspot",
            Category = ContentCategory,
            DefaultTitle = "Interactive diagram",
            ContentLabel = "Instructions",
            DefaultCompletionRule = "Viewed all hotspots",
            CompletionRules = ["Viewed all hotspots"],
            FieldGroups = ["Media", "ImageSettings", "Hotspots", "StructuredDetails"]
        },
        new()
        {
            Type = "Video",
            Category = ContentCategory,
            DefaultTitle = "Demonstration video",
            ContentLabel = "Description",
            DefaultCompletionRule = "Watched percentage",
            CompletionRules = ["Watched percentage"],
            FieldGroups = ["Media", "Playback", "Transcript", "Percentage", "Download"]
        },
        new()
        {
            Type = "Audio",
            Category = ContentCategory,
            DefaultTitle = "Audio explanation",
            ContentLabel = "Description",
            DefaultCompletionRule = "Listened percentage",
            CompletionRules = ["Listened percentage"],
            FieldGroups = ["Media", "Playback", "Transcript", "Percentage", "Download"]
        },
        new()
        {
            Type = "Callout",
            Category = ContentCategory,
            DefaultTitle = "Important note",
            TitleRequired = false,
            ContentLabel = "Highlighted message",
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed", "Manual acknowledgement"],
            FieldGroups = ["Callout", "Acknowledgement"]
        },
        new()
        {
            Type = "Table",
            Category = ContentCategory,
            DefaultTitle = "Comparison table",
            ContentLabel = "Table description",
            ContentRequired = false,
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed"],
            FieldGroups = ["Table", "EditableTable", "Download"]
        },
        new()
        {
            Type = "Example",
            Category = ContentCategory,
            DefaultTitle = "Worked example",
            ContentLabel = "Scenario and explanation",
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed"],
            FieldGroups = ["Example", "MediaOptional", "Code", "ExpectedOutput", "StructuredDetails"]
        },
        new()
        {
            Type = "Code Example",
            Category = ContentCategory,
            DefaultTitle = "Code example",
            DefaultContent = "student_name = \"Anu\"\nstudent_age = 21\n\nprint(student_name)\nprint(student_age)",
            ContentLabel = "Code",
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed"],
            FieldGroups = ["Code", "ProgrammingLanguage", "ExpectedOutput", "Copy", "Download"]
        },
        new()
        {
            Type = "Resource",
            Category = ContentCategory,
            DefaultTitle = "Additional resource",
            ContentLabel = "Resource description",
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed", "Manual acknowledgement"],
            FieldGroups = ["Media", "Resource", "Download"]
        },
        new()
        {
            Type = "Step-by-Step",
            Category = ContentCategory,
            DefaultTitle = "Guided steps",
            ContentLabel = "Introduction",
            DefaultCompletionRule = "Complete all steps",
            CompletionRules = ["Complete all steps"],
            FieldGroups = ["Steps"]
        },
        new()
        {
            Type = "Summary",
            Category = ContentCategory,
            DefaultTitle = "Lesson summary",
            DefaultContent = "What was learned, important terms, common mistakes, interview questions, additional practice, and next lesson.",
            ContentLabel = "Summary sections",
            DefaultCompletionRule = "Viewed",
            CompletionRules = ["Viewed", "Scrolled to end", "Manual acknowledgement"],
            FieldGroups = ["Summary", "Acknowledgement", "StructuredDetails"]
        },
        new()
        {
            Type = "Practical Activity",
            Category = ActivitiesCategory,
            DefaultTitle = "Guided practical activity",
            ContentLabel = "Instructions",
            DefaultCompletionRule = "Submitted",
            CompletionRules = ["Submitted", "Assistant mentor approved"],
            FieldGroups = ["Activity", "Submission", "Scoring", "ActivityFindingTable", "RubricTable"]
        },
        new()
        {
            Type = "Assignment",
            Category = ActivitiesCategory,
            DefaultTitle = "Assignment",
            ContentLabel = "Problem statement and instructions",
            DefaultCompletionRule = "Submitted",
            CompletionRules = ["Submitted", "Assistant mentor approved"],
            FieldGroups = ["Submission", "Schedule", "Scoring", "Rubric", "AiPolicy", "StructuredDetails"]
        },
        new()
        {
            Type = "Project",
            Category = ActivitiesCategory,
            DefaultTitle = "Project",
            ContentLabel = "Project brief",
            DefaultCompletionRule = "Submitted",
            CompletionRules = ["Submitted", "Assistant mentor approved"],
            FieldGroups = ["Project", "Submission", "Schedule", "Scoring", "Rubric", "Group", "StructuredDetails"]
        },
        new()
        {
            Type = "Reflection",
            Category = ActivitiesCategory,
            DefaultTitle = "Reflection",
            ContentLabel = "Reflection prompt",
            DefaultCompletionRule = "Submitted",
            CompletionRules = ["Submitted"],
            FieldGroups = ["Reflection", "Submission", "Scoring"]
        },
        new()
        {
            Type = "Assessment",
            Category = AssessmentCategory,
            DefaultTitle = "Knowledge check",
            ContentLabel = "Question list",
            DefaultCompletionRule = "Achieved passing score",
            CompletionRules = ["Achieved passing score", "Submitted"],
            FieldGroups = ["Assessment", "Scoring", "Timer", "StructuredDetails"]
        }
    ];

    public static readonly IReadOnlyList<string> Categories =
    [
        ContentCategory,
        ActivitiesCategory,
        AssessmentCategory
    ];

    /// <summary>
    /// Normalizes type for LessonBlockRegistry.
    /// </summary>
    public static string NormalizeType(string type) =>
        type.Trim() switch
        {
            "Downloadable Resource" => "Resource",
            "Important Note" => "Callout",
            "Knowledge Check" => "Assessment",
            "Multiple Choice" => "Assessment",
            "True/False" => "Assessment",
            "Fill in the Blank" => "Assessment",
            "Matching" => "Assessment",
            "Short Answer" => "Assessment",
            "Quiz" => "Assessment",
            var value => value
        };

    /// <summary>
    /// Determines whether is allowed for LessonBlockRegistry.
    /// </summary>
    public static bool IsAllowed(string type) =>
        Blocks.Any(x => x.Type == NormalizeType(type));

    /// <summary>
    /// Retrieves definition for LessonBlockRegistry.
    /// </summary>
    public static LessonBlockDefinition GetDefinition(string type)
    {
        var normalizedType = NormalizeType(type);
        return Blocks.FirstOrDefault(x => x.Type == normalizedType) ??
            Blocks.First(x => x.Type == "Explanation");
    }

    /// <summary>
    /// Validates block for LessonBlockRegistry.
    /// </summary>
    public static IReadOnlyList<string> ValidateBlock(LessonContentBlockDto block)
    {
        var errors = new List<string>();
        var definition = GetDefinition(block.Type);

        if (!IsAllowed(block.Type))
        {
            errors.Add($"{block.Type} is not an approved lesson block type.");
            return errors;
        }

        if (definition.TitleRequired &&
            string.IsNullOrWhiteSpace(block.Title))
        {
            errors.Add($"{definition.TitleLabel} is required.");
        }

        if (definition.ContentRequired &&
            string.IsNullOrWhiteSpace(block.Content))
        {
            errors.Add($"{definition.ContentLabel} is required.");
        }

        if (definition.HasFieldGroup("Media") &&
            (definition.Type is "Image" or "Image Hotspot" or "Video" or "Audio" or "Resource") &&
            string.IsNullOrWhiteSpace(block.MediaUrl))
        {
            errors.Add($"{definition.Type} requires a file or URL.");
        }

        if (definition.Type is "Image" or "Image Hotspot" &&
            string.IsNullOrWhiteSpace(block.AltText))
        {
            errors.Add("Alternative text is required for image content.");
        }

        if (string.IsNullOrWhiteSpace(block.Language))
        {
            errors.Add("Content language is required.");
        }

        if (string.IsNullOrWhiteSpace(block.AvailabilityRule))
        {
            errors.Add("Availability rule is required.");
        }

        if (block.IsRequired &&
            definition.IndependentCompletionRequired &&
            string.IsNullOrWhiteSpace(block.CompletionRule))
        {
            errors.Add("Completion rule is required for required blocks.");
        }

        if (definition.Type == "Assessment" &&
            string.IsNullOrWhiteSpace(block.AssessmentPurpose))
        {
            errors.Add("Assessment purpose is required.");
        }

        if (definition.HasFieldGroup("Scoring") &&
            block.PassingMarks > block.MaximumMarks &&
            block.MaximumMarks > 0)
        {
            errors.Add("Passing marks cannot exceed maximum marks.");
        }

        if (block.OpeningDate.HasValue &&
            block.DueDate.HasValue &&
            block.DueDate.Value < block.OpeningDate.Value)
        {
            errors.Add("Due date cannot be earlier than opening date.");
        }

        return errors;
    }

    /// <summary>
    /// Validates lesson for publishing for LessonBlockRegistry.
    /// </summary>
    public static IReadOnlyList<string> ValidateLessonForPublishing(IReadOnlyList<LessonContentBlockDto> blocks)
    {
        var errors = new List<string>();
        var orderedBlocks = blocks.OrderBy(x => x.Order).ToList();

        if (orderedBlocks.Count == 0)
        {
            errors.Add("At least one lesson block is required before publishing.");
            return errors;
        }

        var duplicateOrders = orderedBlocks
            .GroupBy(x => x.Order)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToList();

        if (duplicateOrders.Count > 0)
        {
            errors.Add("Duplicate block display-order values must be fixed.");
        }

        var hasLearningContent = orderedBlocks
            .Where(x => !x.IsHidden)
            .Any(x => GetDefinition(x.Type).IsLearningContent);

        if (!hasLearningContent)
        {
            errors.Add("At least one visible learning-content block is required.");
        }

        foreach (var block in orderedBlocks)
        {
            errors.AddRange(ValidateBlock(block)
                .Select(error => $"Block {block.Order}: {error}"));
        }

        return errors;
    }
}
