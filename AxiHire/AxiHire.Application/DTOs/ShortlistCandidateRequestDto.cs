namespace AxiHire.Application.DTOs;

public sealed class ShortlistCandidateRequestDto
{
    public bool IsShortlisted { get; set; }

    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;
}
