namespace AxiForge.Domain.Entities;

public sealed class CodingProblemBookmark
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public Guid ProblemId { get; set; }
    public CodingProblem Problem { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
