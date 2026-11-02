namespace AxiForge.Application.DTOs.Coding;

public sealed class CreateSubmissionRequestDto
{
    public Guid ProblemId { get; set; }

    public string Language { get; set; } = "csharp";

    public string SourceCode { get; set; } = string.Empty;

    public bool UseSampleOnly { get; set; }
    public string? CustomInput { get; set; }

    public Guid? RequestId { get; set; }

    // Filled from the server-owned problem snapshot, never from client JSON.
    [System.Text.Json.Serialization.JsonIgnore]
    public int TimeLimitMilliseconds { get; set; } = 1000;
    [System.Text.Json.Serialization.JsonIgnore]
    public int MemoryLimitKb { get; set; } = 262144;
}
