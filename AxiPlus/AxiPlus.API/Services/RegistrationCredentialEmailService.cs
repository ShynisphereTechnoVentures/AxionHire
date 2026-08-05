using System.Net;
using System.Net.Mail;

namespace AxiPlus.API.Services;

public sealed class RegistrationCredentialEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RegistrationCredentialEmailService> _logger;

    public RegistrationCredentialEmailService(
        IConfiguration configuration,
        ILogger<RegistrationCredentialEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendTemporaryCredentialsAsync(
        string email,
        string fullName,
        string temporaryPassword,
        StudentRegistrationPlan plan,
        CancellationToken cancellationToken)
    {
        var subject = "Your Axionora student access";
        var body =
            $"Hi {fullName},\n\n" +
            $"Your Axionora account has been created on the {plan.Name} plan.\n" +
            $"Login email: {email}\n" +
            $"Temporary password: {temporaryPassword}\n\n" +
            "You must reset this password on your first login.\n";

        if (!IsSmtpEnabled())
        {
            _logger.LogWarning(
                "EMAIL -> AxiPlus Registration -> {Subject} -> To:{Email} -> Body:{Body}",
                subject,
                email,
                body);
            return;
        }

        using var message = new MailMessage(
            _configuration["EmailDelivery:FromEmail"] ?? "no-reply@axionora.local",
            email,
            subject,
            body);

        using var client = new SmtpClient(
            _configuration["EmailDelivery:Smtp:Host"],
            int.TryParse(_configuration["EmailDelivery:Smtp:Port"], out var port) ? port : 587)
        {
            EnableSsl = bool.TryParse(_configuration["EmailDelivery:Smtp:EnableSsl"], out var enableSsl)
                ? enableSsl
                : true
        };

        var username = _configuration["EmailDelivery:Smtp:Username"];
        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(
                username,
                _configuration["EmailDelivery:Smtp:Password"]);
        }

        await client.SendMailAsync(message, cancellationToken);
    }

    private bool IsSmtpEnabled()
    {
        return string.Equals(
                _configuration["EmailDelivery:Mode"],
                "Smtp",
                StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(_configuration["EmailDelivery:Smtp:Host"]);
    }
}
