namespace AxiHire.Application.DTOs;

public sealed class AxiHireResetPasswordRequestDto
{
    public string LoginId { get; set; } = string.Empty;

    public string CurrentPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}
