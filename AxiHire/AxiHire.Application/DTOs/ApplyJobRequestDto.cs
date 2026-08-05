namespace AxiHire.Application.DTOs;

public sealed class ApplyJobRequestDto
{
    public Guid CandidateId { get; set; }

    public string CoverNote { get; set; } = string.Empty;
}
