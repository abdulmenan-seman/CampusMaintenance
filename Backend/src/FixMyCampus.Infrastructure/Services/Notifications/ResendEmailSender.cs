using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FixMyCampus.Application.Interfaces.Notifications;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FixMyCampus.Infrastructure.Services.Notifications;

public class ResendEmailSender(
    HttpClient httpClient,
    IOptions<EmailSettings> options,
    ILogger<ResendEmailSender> logger) : IEmailSender
{
    private readonly EmailSettings _settings = options.Value;

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);

        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            throw new InvalidOperationException("Resend API key is not configured in EmailSettings:ApiKey.");
        }

        var senderEmail = !string.IsNullOrWhiteSpace(_settings.SenderEmail)
            ? _settings.SenderEmail.Trim()
            : "onboarding@resend.dev";

        var senderName = !string.IsNullOrWhiteSpace(_settings.SenderName)
            ? _settings.SenderName.Trim()
            : "FixMyCampus Maintenance";

        var requestUri = new Uri("https://api.resend.com/emails");

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey.Trim());

        var payload = new ResendEmailRequest
        {
            From = $"{senderName} <{senderEmail}>",
            To = [toEmail.Trim()],
            Subject = subject.Trim(),
            Html = htmlBody
        };

        request.Content = JsonContent.Create(payload);

        try
        {
            var response = await httpClient.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(ct);
                logger.LogError(
                    "Resend API error ({StatusCode}) when sending to {ToEmail}: {ErrorDetails}",
                    response.StatusCode,
                    toEmail,
                    errorContent);

                throw new HttpRequestException(
                    $"Resend email dispatch failed with status {response.StatusCode}: {errorContent}");
            }

            logger.LogInformation("Email sent successfully via Resend to {ToEmail} with subject '{Subject}'", toEmail, subject);
        }
        catch (Exception ex) when (ex is not HttpRequestException)
        {
            logger.LogError(ex, "Unexpected error dispatching email via Resend to {ToEmail}: {Message}", toEmail, ex.Message);
            throw;
        }
    }

    private sealed class ResendEmailRequest
    {
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;

        [JsonPropertyName("to")]
        public string[] To { get; set; } = [];

        [JsonPropertyName("subject")]
        public string Subject { get; set; } = string.Empty;

        [JsonPropertyName("html")]
        public string Html { get; set; } = string.Empty;
    }
}
