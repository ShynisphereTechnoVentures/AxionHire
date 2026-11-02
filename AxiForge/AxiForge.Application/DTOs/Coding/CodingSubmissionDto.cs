namespace AxiForge.Application.DTOs.Coding;

public sealed class CodingSubmissionDto
{
    public Guid Id { get; set; }

    public Guid ProblemId { get; set; }

    public string ProblemTitle { get; set; } = string.Empty;

    public string Language { get; set; } = string.Empty;

    public int LanguageId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Output { get; set; } = string.Empty;

    public string Error { get; set; } = string.Empty;

    public double RuntimeMilliseconds { get; set; }

    public int MemoryKb { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string Judge0Tokens { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonIgnore]
    public string Judge0RawResult { get; set; } = string.Empty;

    public int PassedTests { get; set; }

    public int TotalTests { get; set; }

    public DateTime SubmittedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool UseSampleOnly { get; set; }
    public bool IsCustomRun { get; set; }
    public string? SourceCode { get; set; }
    public List<SubmissionCaseResultDto> CaseResults { get; set; } = new();
}

public sealed class SubmissionCaseResultDto
{
    public int Number { get; set; }
    public string Status { get; set; } = "";
    public string? Input { get; set; }
    public string? ExpectedOutput { get; set; }
    public string? ActualOutput { get; set; }
    public string? Error { get; set; }
    public double RuntimeMilliseconds { get; set; }
    public int MemoryKb { get; set; }
}

public sealed class CodingExecutionStatusDto
{
    public bool Configured { get; set; }
}
