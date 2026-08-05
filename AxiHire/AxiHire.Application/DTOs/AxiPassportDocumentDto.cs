namespace AxiHire.Application.DTOs;

public sealed class AxiPassportDocumentDto
{
    public Guid Id { get; set; }

    public string DocumentType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string FileUrl { get; set; } = string.Empty;

    public string VerificationStatus { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }
}
