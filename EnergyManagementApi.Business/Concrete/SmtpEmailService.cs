using System.Net;
using System.Net.Mail;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnergyManagementApi.Business.Concrete
{
    /// <summary>
    /// Sends email over SMTP. When no SMTP host is configured (local development) the message is only logged.
    /// </summary>
    public class SmtpEmailService : IEmailService
    {
        private readonly SmtpOptions _smtpOptions;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IOptions<SmtpOptions> smtpOptions, ILogger<SmtpEmailService> logger)
        {
            _smtpOptions = smtpOptions.Value;
            _logger = logger;
        }

        public async Task SendAsync(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_smtpOptions.Host))
            {
                _logger.LogInformation("SMTP not configured. Email to {To} with subject '{Subject}':\n{Body}", toAddress, subject, htmlBody);
                return;
            }

            using var message = new MailMessage
            {
                From = new MailAddress(_smtpOptions.FromAddress, _smtpOptions.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toAddress);

            using var client = new SmtpClient(_smtpOptions.Host, _smtpOptions.Port)
            {
                EnableSsl = _smtpOptions.EnableSsl,
                Credentials = new NetworkCredential(_smtpOptions.UserName, _smtpOptions.Password)
            };
            await client.SendMailAsync(message, cancellationToken);
        }
    }
}
