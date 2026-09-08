using AxiPlus.Domain.Common;

namespace AxiPlus.Domain.Entities;

public sealed class ModuleExamination : BaseEntity
{
    public int ModuleId { get; set; }
    public Module Module { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public int PassingScore { get; set; } = 70;
    public int DurationMinutes { get; set; } = 30;
    public int MaximumAttempts { get; set; } = 3;
    public bool IsPublished { get; set; }
    public ICollection<ModuleExaminationQuestion> Questions { get; set; } = new List<ModuleExaminationQuestion>();
    public ICollection<ModuleExaminationAttempt> Attempts { get; set; } = new List<ModuleExaminationAttempt>();
}

public sealed class ModuleExaminationQuestion : BaseEntity
{
    public Guid ModuleExaminationId { get; set; }
    public ModuleExamination ModuleExamination { get; set; } = null!;
    public string QuestionText { get; set; } = string.Empty;
    public string OptionsJson { get; set; } = "[]";
    public string CorrectAnswer { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public int Marks { get; set; } = 1;
    public int Order { get; set; }
}

public sealed class ModuleExaminationAttempt : BaseEntity
{
    public Guid ModuleExaminationId { get; set; }
    public ModuleExamination ModuleExamination { get; set; } = null!;
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int AttemptNumber { get; set; }
    public int Score { get; set; }
    public int CorrectAnswers { get; set; }
    public int TotalQuestions { get; set; }
    public bool Passed { get; set; }
    public string AnswersJson { get; set; } = "{}";
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime SubmittedAt { get; set; }
}
