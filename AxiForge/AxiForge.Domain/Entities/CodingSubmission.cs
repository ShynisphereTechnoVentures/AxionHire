namespace AxiForge.Domain.Entities;

public sealed class CodingSubmission
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AccountId { get; set; }

    public Guid ProblemId { get; set; }

    public CodingProblem Problem { get; set; } = null!;

    public string Language { get; set; } = "csharp";

    public int LanguageId { get; set; }

    public string SourceCode { get; set; } = string.Empty;

    public string Status { get; set; } = "Queued";

    public string Output { get; set; } = string.Empty;

    public string Error { get; set; } = string.Empty;

    public double RuntimeMilliseconds { get; set; }

    public int MemoryKb { get; set; }

    public string Judge0Tokens { get; set; } = string.Empty;

    public string Judge0RawResult { get; set; } = string.Empty;

    public int PassedTests { get; set; }

    public int TotalTests { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public Guid? RequestId { get; set; }
    public bool UseSampleOnly { get; set; }
    public string? CustomInput { get; set; }
    public string CaseResultsJson { get; set; } = "[]";
    public string TestSnapshotJson { get; set; } = "[]";
    public string TestSnapshotHash { get; set; } = string.Empty;
    public int TimeLimitMilliseconds { get; set; } = 1000;
    public int MemoryLimitKb { get; set; } = 262144;
    public int Attempts { get; set; }
    public Guid? LeaseId { get; set; }
    public DateTime? LeaseExpiresAt { get; set; }
    public DateTime? AvailableAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
