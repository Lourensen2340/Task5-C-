using System.Net;
using System.Net.Mail;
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
            if (string.IsNullOrWhiteSpace(_options.Host))
            {
                _logger.LogWarning(
                    "SMTP не настроен. Письмо для {Email}. Тема: {Subject}. Содержимое:{NewLine}{Body}",
                    toEmail,
                    subject,
                    Environment.NewLine,
                    htmlBody);
                return;
            }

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

            var from = string.IsNullOrWhiteSpace(_options.From)
                ? "noreply@localhost"
                : _options.From;

            using var message = new MailMessage(
                from,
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
