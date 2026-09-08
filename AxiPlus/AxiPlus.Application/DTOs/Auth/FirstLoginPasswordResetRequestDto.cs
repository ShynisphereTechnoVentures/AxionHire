namespace AxiPlus.Application.DTOs.Auth;

public class FirstLoginPasswordResetRequestDto
{
    public string Email { get; set; } = string.Empty;

    public string TemporaryPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}
