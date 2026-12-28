using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Task5.Servises
{
    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpOptions _options;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(
            IOptions<SmtpOptions> options,
            ILogger<SmtpEmailSender> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(
            string toEmail,
            string subject,
            string htmlBody,
            CancellationToken ct = default)
        {
            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl
            };

            if (!string.IsNullOrWhiteSpace(_options.User))
            {
                client.Credentials = new NetworkCredential(
                    _options.User,
                    _options.Password);
            }

            using var message = new MailMessage(
                _options.From,
                toEmail,
                subject,
                htmlBody)
            {
                IsBodyHtml = true
            };

            ct.ThrowIfCancellationRequested();
            await client.SendMailAsync(message, ct);

            _logger.LogInformation(
                "Письмо отправлено на {Email}",
                toEmail);
        }
    }
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
}
