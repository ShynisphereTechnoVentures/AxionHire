namespace AxiHire.Domain.Entities;

/// <summary>
/// Preserves the auditable application lifecycle, including rejection reasons and human feedback.
/// </summary>
public sealed class JobApplicationStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobApplicationId { get; set; }
    public JobApplication JobApplication { get; set; } = null!;
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public string ChangedByRole { get; set; } = string.Empty;
    public string ChangedByName { get; set; } = string.Empty;
    public string ReasonCode { get; set; } = string.Empty;
    public string ReasonText { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
