using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FixMyCampus.Application.Interfaces.Notifications;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FixMyCampus.Infrastructure.Services.Notifications;

public class BrevoEmailSender(
    HttpClient httpClient,
    IOptions<EmailSettings> options,
    ILogger<BrevoEmailSender> logger) : IEmailSender
{
    private readonly EmailSettings _settings = options.Value;

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);

        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            throw new InvalidOperationException("Brevo API key is not configured in EmailSettings:ApiKey.");
        }

        var senderEmail = !string.IsNullOrWhiteSpace(_settings.SenderEmail)
            ? _settings.SenderEmail.Trim()
            : "nurabreham@gmail.com";

        var senderName = !string.IsNullOrWhiteSpace(_settings.SenderName)
            ? _settings.SenderName.Trim()
            : "FixMyCampus Facilities";

        var requestUri = new Uri("https://api.brevo.com/v3/smtp/email");

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.Add("api-key", _settings.ApiKey.Trim());
        request.Headers.Add("accept", "application/json");

        var payload = new BrevoEmailRequest
        {
            Sender = new BrevoContact { Name = senderName, Email = senderEmail },
            To = [new BrevoContact { Email = toEmail.Trim() }],
            Subject = subject.Trim(),
            HtmlContent = htmlBody
        };

        request.Content = JsonContent.Create(payload);

        try
        {
            var response = await httpClient.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(ct);
                logger.LogError(
                    "Brevo API error ({StatusCode}) when sending to {ToEmail}: {ErrorDetails}",
                    response.StatusCode,
                    toEmail,
                    errorContent);

                throw new HttpRequestException(
                    $"Brevo email dispatch failed with status {response.StatusCode}: {errorContent}");
            }

            logger.LogInformation("Email sent successfully via Brevo to {ToEmail} with subject '{Subject}'", toEmail, subject);
        }
        catch (Exception ex) when (ex is not HttpRequestException)
        {
            logger.LogError(ex, "Unexpected error dispatching email via Brevo to {ToEmail}: {Message}", toEmail, ex.Message);
            throw;
        }
    }

    private sealed class BrevoEmailRequest
    {
        [JsonPropertyName("sender")]
        public BrevoContact Sender { get; set; } = new();

        [JsonPropertyName("to")]
        public BrevoContact[] To { get; set; } = [];

        [JsonPropertyName("subject")]
        public string Subject { get; set; } = string.Empty;

        [JsonPropertyName("htmlContent")]
        public string HtmlContent { get; set; } = string.Empty;
    }

    private sealed class BrevoContact
    {
        [JsonPropertyName("name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Name { get; set; }

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;
    }
}
