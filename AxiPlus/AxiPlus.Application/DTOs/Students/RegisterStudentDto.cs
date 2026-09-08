namespace AxiPlus.Application.DTOs.Students;

public class RegisterStudentDto
{
    public string FullName { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    public string PhoneNumber { get; set; }
        = string.Empty;

    public string Password { get; set; }
        = string.Empty;

    public string PlanCode { get; set; }
        = "basic";

    public int? TrackId { get; set; }

    public string CollegeName { get; set; }
        = string.Empty;

    public string Gender { get; set; }
        = string.Empty;

    public string CurrentAddress { get; set; }
        = string.Empty;

    public bool TermsAccepted { get; set; }

    public bool PrivacyPolicyAccepted { get; set; }

    public bool DataProcessingConsent { get; set; }
}
