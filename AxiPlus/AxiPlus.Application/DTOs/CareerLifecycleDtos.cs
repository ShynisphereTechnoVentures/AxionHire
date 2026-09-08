namespace AxiPlus.Application.DTOs.CareerLifecycle;
public sealed record OpportunityDto(Guid Id, string Organization, string Role, string Description, string Location, decimal? Salary, DateTime ApplyBy, bool IsPublished);
public sealed record CareerApplicationDto(Guid Id, string Kind, Guid OpportunityId, string Organization, string Role, string Status, DateTime AppliedAt, DateTime? CompletedAt, string EvidenceOrNotes);
public sealed record CertificateDto(Guid Id, Guid StudentId, string Type, string Title, string Issuer, string VerificationCode, DateTime IssuedAt, DateTime? ExpiresAt, string EvidenceUrl, bool IsRevoked);
public sealed record SaveOpportunityDto(string Organization, string Role, string Description, string Location, decimal? Salary, DateTime ApplyBy, bool IsPublished);
public sealed record UpdateCareerApplicationDto(string Status, string Notes, string SupervisorName, string EvidenceUrl);
public sealed record IssueCertificateDto(Guid StudentId, string Type, string Title, string Issuer, DateTime? ExpiresAt, string EvidenceUrl);