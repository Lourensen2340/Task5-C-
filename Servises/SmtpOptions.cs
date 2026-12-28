using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;

namespace Task5.Servises;

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
}

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        var cfg = options.Value;
        using var client = new SmtpClient(cfg.Host, cfg.Port)
        {
            EnableSsl = cfg.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(cfg.User))
        {
            client.Credentials = new NetworkCredential(cfg.User, cfg.Password);
        }

        using var message = new MailMessage(cfg.From, toEmail, subject, htmlBody)
        {
            IsBodyHtml = true
        };

        ct.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, ct);
    }
}