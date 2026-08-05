namespace AxiHire.Application.DTOs;

public sealed class SaveCandidateNoteRequestDto
{
    public string RecruiterName { get; set; } = string.Empty;

    public string RecruiterEmail { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public string NoteText { get; set; } = string.Empty;

    public string Visibility { get; set; } = "RecruiterPrivate";
}
