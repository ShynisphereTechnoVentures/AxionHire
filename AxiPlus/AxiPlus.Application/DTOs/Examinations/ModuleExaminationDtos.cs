namespace AxiPlus.Application.DTOs.Examinations;

public sealed class ModuleExaminationDto
{
    public Guid Id { get; set; }
    public int ModuleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int PassingScore { get; set; }
    public int DurationMinutes { get; set; }
    public int MaximumAttempts { get; set; }
    public int AttemptsUsed { get; set; }
    public bool Eligible { get; set; }
    public string EligibilityMessage { get; set; } = string.Empty;
    public List<ModuleExaminationQuestionDto> Questions { get; set; } = new();
}

public sealed class ModuleExaminationQuestionDto
{
    public Guid Id { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int Marks { get; set; }
    public int Order { get; set; }
}

public sealed class SaveModuleExaminationDto
{
    public int ModuleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int PassingScore { get; set; } = 70;
    public int DurationMinutes { get; set; } = 30;
    public int MaximumAttempts { get; set; } = 3;
    public bool IsPublished { get; set; }
    public List<SaveModuleExaminationQuestionDto> Questions { get; set; } = new();
}

public sealed class SaveModuleExaminationQuestionDto
{
    public string QuestionText { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public string CorrectAnswer { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public int Marks { get; set; } = 1;
}

public sealed class SubmitModuleExaminationDto
{
    public Dictionary<Guid, string> Answers { get; set; } = new();
}

public sealed class ModuleExaminationResultDto
{
    public Guid AttemptId { get; set; }
    public int Score { get; set; }
    public int PassingScore { get; set; }
    public bool Passed { get; set; }
    public int AttemptNumber { get; set; }
    public bool NextModuleUnlocked { get; set; }
    public string Message { get; set; } = string.Empty;
}
