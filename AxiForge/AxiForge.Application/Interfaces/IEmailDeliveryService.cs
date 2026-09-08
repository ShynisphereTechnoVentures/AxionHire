namespace AxiForge.Application.Interfaces;

public interface IEmailDeliveryService
{
    /// <summary>
    /// Sends email confirmation for IEmailDeliveryService.
    /// </summary>
    Task SendEmailConfirmationAsync(
        string email,
        string fullName,
        string confirmationLink,
        CancellationToken cancellationToken);

    /// <summary>
    /// Sends password reset for IEmailDeliveryService.
    /// </summary>
    Task SendPasswordResetAsync(
        string email,
        string fullName,
        string resetLink,
        CancellationToken cancellationToken);
}
