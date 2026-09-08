namespace AxiHire.Domain.Entities;

/// <summary>
/// Stores a released offer and the candidate response without requiring external document storage.
/// </summary>
public sealed class OfferLetter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobApplicationId { get; set; }
    public JobApplication JobApplication { get; set; } = null!;
    public string OfferNumber { get; set; } = string.Empty;
    public string SalaryDetails { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public string Terms { get; set; } = string.Empty;
    public string LetterBody { get; set; } = string.Empty;
    public string Status { get; set; } = "Released";
    public DateTime ReleasedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CandidateRespondedAt { get; set; }
}
