using AxiPlus.Domain.Common;
namespace AxiPlus.Domain.Entities;

public sealed class GuardianStudentLink : BaseEntity
{
    public Guid GuardianUserId { get; set; }
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public Guid GrantedByUserId { get; set; }
    public string ConsentReference { get; set; } = string.Empty;
    public DateTime ConsentedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? RevokedByUserId { get; set; }
}
