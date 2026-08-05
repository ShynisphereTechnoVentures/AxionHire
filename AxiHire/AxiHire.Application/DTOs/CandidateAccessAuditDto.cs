namespace AxiHire.Application.DTOs;

public sealed class CandidateAccessAuditDto
{
    public Guid Id { get; set; }

    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
