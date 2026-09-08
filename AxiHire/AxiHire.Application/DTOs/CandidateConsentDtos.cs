namespace AxiHire.Application.DTOs;

public sealed class UpdateCandidateConsentRequestDto
{
    public bool PrivacyConsent { get; set; }
    public bool DataProcessingConsent { get; set; }
    public bool EmployerProfileSharingConsent { get; set; }
}

public sealed class UpdateCandidateSharingRequestDto
{
    public bool IsActive { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string Scope { get; set; } = "RecruiterProfile";
}

public sealed class CandidateSharingDto
{
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime GrantedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string Scope { get; set; } = string.Empty;
}
