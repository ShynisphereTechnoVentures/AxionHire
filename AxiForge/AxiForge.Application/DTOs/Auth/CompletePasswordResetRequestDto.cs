namespace AxiForge.Application.DTOs.Auth;

public sealed class CompletePasswordResetRequestDto
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}