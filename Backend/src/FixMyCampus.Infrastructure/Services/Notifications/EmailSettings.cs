namespace FixMyCampus.Infrastructure.Services.Notifications;

public class EmailSettings
{
    public string Provider { get; set; } = "Development"; // "Development", "Smtp", "Resend", or "Brevo"

    public string ApiKey { get; set; } = string.Empty;

    public string SmtpHost { get; set; } = "smtp.gmail.com";

    public int SmtpPort { get; set; } = 587;

    public bool UseSsl { get; set; } = false;

    public string SenderEmail { get; set; } = "no-reply@fixmycampus.dev";

    public string SenderName { get; set; } = "FixMyCampus Facilities";

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
