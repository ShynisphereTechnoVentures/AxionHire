namespace AxiHire.Application.DTOs;

public sealed class CandidateNoteDto
{
    public Guid Id { get; set; }

    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public string NoteText { get; set; } = string.Empty;

    public string Visibility { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
