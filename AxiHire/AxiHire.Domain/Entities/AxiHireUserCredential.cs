namespace AxiHire.Domain.Entities;

public sealed class AxiHireUserCredential
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserName { get; set; } = string.Empty;

    public string NormalizedUserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string NormalizedEmail { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Role { get; set; } = "Student";

    public string PasswordHash { get; set; } = string.Empty;

    public string PasswordSalt { get; set; } = string.Empty;

    public Guid? CandidatePassportSnapshotId { get; set; }

    public CandidatePassportSnapshot? CandidatePassportSnapshot { get; set; }

    public Guid? RecruiterOrganizationId { get; set; }

    public RecruiterOrganization? RecruiterOrganization { get; set; }

    public bool IsActive { get; set; } = true;

    public bool MustChangePassword { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }
}
