namespace AxiPlus.Application.DTOs.Tracks;

public class CreateTrackDto
{
    public string Name { get; set; } = string.Empty;

    public string Level { get; set; } = string.Empty;

    public int Priority { get; set; }

    public string TargetJobRoles { get; set; } = string.Empty;

    public string CourseDuration { get; set; } = string.Empty;

    public string BatchPrefix { get; set; } = string.Empty;
}
