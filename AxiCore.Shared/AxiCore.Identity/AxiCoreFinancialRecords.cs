namespace AxiCore.Identity;

public sealed class AxiCoreStudentBillingAccount
{
    public Guid Id { get; set; } = Guid.NewGuid(); public Guid UserId { get; set; }
    public AxiCoreUser User { get; set; } = null!; public decimal MonthlyFee { get; set; }
    public string Currency { get; set; } = "INR"; public DateTime NextDueDate { get; set; }
    public DateTime GraceEndsAt { get; set; }
    public string Status { get; set; } = "Trial";
    public bool AutoPayEnabled { get; set; }
    public string UpiId { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public sealed class AxiCoreStudentPayment
{
    public Guid Id { get; set; } = Guid.NewGuid(); public Guid UserId { get; set; }
    public AxiCoreUser User { get; set; } = null!; public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR"; public string PaymentMethod { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string Status { get; set; } = "Initiated"; public DateTime DueDate { get; set; }
    public DateTime GraceEndsAt { get; set; }
    public DateTime? PaidAt { get; set; }
}
public sealed class AxiCoreSalarySlip
{
    public Guid Id { get; set; } = Guid.NewGuid(); public Guid UserId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal NetAmount { get; set; }
    public string FileUrl { get; set; } = string.Empty; public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
