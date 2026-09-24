using System.ComponentModel.DataAnnotations;
namespace AxiHire.Application.DTOs;

public sealed class RecruiterRegistrationDto
{
    [Required, StringLength(160, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(240)]
    public string Email { get; set; } = string.Empty;
    [Required, StringLength(160, MinimumLength = 2)]
    public string OrganizationName { get; set; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; set; } = string.Empty;
}
