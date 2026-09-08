namespace AxiPlus.Application.DTOs.Students;

public class TrackAdvancementOptionDto
{
    public int TrackId { get; set; }

    public string TrackName { get; set; } = string.Empty;

    public string Level { get; set; } = string.Empty;

    public int Priority { get; set; }

    public string TargetJobRoles { get; set; } = string.Empty;

    public string CourseDuration { get; set; } = string.Empty;

    public bool IsCurrentTrack { get; set; }

    public int ModuleCount { get; set; }

    public int LessonCount { get; set; }
}

public class TrackAdvancementTestDto
{
    public int TargetTrackId { get; set; }

    public string TargetTrackName { get; set; } = string.Empty;

    public int RequiredScore { get; set; }

    public List<TrackAdvancementQuestionDto> Questions { get; set; } = new();
}

public class TrackAdvancementQuestionDto
{
    public int QuestionId { get; set; }

    public string QuestionText { get; set; } = string.Empty;

    public List<string> Options { get; set; } = new();
}

public class SubmitTrackAdvancementTestDto
{
    public int TargetTrackId { get; set; }

    public List<TrackAdvancementAnswerDto> Answers { get; set; } = new();
}

public class TrackAdvancementAnswerDto
{
    public int QuestionId { get; set; }

    public string SelectedAnswer { get; set; } = string.Empty;
}

public class TrackAdvancementResultDto
{
    public bool Passed { get; set; }

    public int Score { get; set; }

    public int RequiredScore { get; set; }

    public string Message { get; set; } = string.Empty;

    public string CurrentTrackName { get; set; } = string.Empty;

    public string TargetTrackName { get; set; } = string.Empty;
}
