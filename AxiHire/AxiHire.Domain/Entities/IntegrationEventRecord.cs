namespace AxiHire.Domain.Entities;

public sealed class IntegrationEventRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventType { get; set; } = string.Empty;
    public Guid SubjectId { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public string DeduplicationKey { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public string LastError { get; set; } = string.Empty;
}
