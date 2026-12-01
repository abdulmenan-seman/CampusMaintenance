namespace FixMyCampus.Application.Interfaces.Notifications;

/// <summary>
/// Email sending abstraction (Spec §6.3 & §19.3).
/// </summary>
public interface IEmailSender
{
    Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken ct = default);
}
