namespace AxiHire.Application.DTOs;

public sealed class AxiHireLoginDto
{
    public string Token { get; set; } = string.Empty;
    public string Role { get; set; } = "Student";

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public Guid? CandidateId { get; set; }

    public Guid? OrganizationId { get; set; }

    public bool MustChangePassword { get; set; }
}
