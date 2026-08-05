namespace AxiHire.Application.DTOs;

public sealed class AxiHireLoginRequestDto
{
    public string LoginId { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}
