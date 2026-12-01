using FixMyCampus.Application.Interfaces.Notifications;
using Microsoft.Extensions.Logging;

namespace FixMyCampus.Infrastructure.Services.Notifications;

public class DevLoggingEmailSender(ILogger<DevLoggingEmailSender> logger) : IEmailSender
{
    public Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);

        logger.LogInformation("================================================================================");
        logger.LogInformation("[DEV EMAIL DISPATCH] TO: {ToEmail} | SUBJECT: {Subject}", toEmail, subject);
        logger.LogInformation("BODY PREVIEW: {Snippet}", htmlBody.Length > 200 ? htmlBody[..200] + "..." : htmlBody);
        logger.LogInformation("================================================================================");

        return Task.CompletedTask;
    }
}
