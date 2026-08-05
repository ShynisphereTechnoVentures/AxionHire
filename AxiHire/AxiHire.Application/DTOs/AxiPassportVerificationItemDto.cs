namespace AxiHire.Application.DTOs;

public sealed class AxiPassportVerificationItemDto
{
    public Guid Id { get; set; }

    public string InformationName { get; set; } = string.Empty;

    public string VerificationStatus { get; set; } = string.Empty;

    public string VerificationSource { get; set; } = string.Empty;

    public string VerifiedBy { get; set; } = string.Empty;

    public DateTime? VerifiedAt { get; set; }

    public string VerificationMethod { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
}
