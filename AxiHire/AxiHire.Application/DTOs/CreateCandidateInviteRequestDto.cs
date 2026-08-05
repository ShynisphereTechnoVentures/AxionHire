namespace AxiHire.Application.DTOs;

public sealed class CreateCandidateInviteRequestDto
{
    public string OrganizationName { get; set; } = string.Empty;

    public string ContactEmail { get; set; } = string.Empty;

    public int ExpiresInDays { get; set; } = 14;
}
