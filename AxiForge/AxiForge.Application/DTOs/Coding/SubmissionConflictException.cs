namespace AxiForge.Application.DTOs.Coding;

public sealed class SubmissionConflictException(string message) : InvalidOperationException(message);
