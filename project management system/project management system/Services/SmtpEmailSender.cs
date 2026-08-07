using System.Net;
using System.Net.Mail;

namespace project_management_system.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly IConfiguration _config;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task SendAsync(string to, string subject, string htmlBody)
        {
            var host        = _config["Email:SmtpHost"];
            var port        = int.Parse(_config["Email:SmtpPort"] ?? "587");
            var enableSsl   = bool.Parse(_config["Email:EnableSsl"] ?? "true");
            var fromAddress = _config["Email:FromAddress"];
            var fromName    = _config["Email:FromName"] ?? "Project Management";
            var username    = _config["Email:Username"];
            var password    = _config["Email:Password"];

            if (string.IsNullOrWhiteSpace(host))
                throw new InvalidOperationException(
                    "Email:SmtpHost is not configured — set it in appsettings.json. No SMTP server to send to.");

            if (string.IsNullOrWhiteSpace(fromAddress))
                throw new InvalidOperationException(
                    "Email:FromAddress is not configured — set it in appsettings.json.");

            using var client = new SmtpClient(host, port)
            {
                EnableSsl   = enableSsl,
                Credentials = !string.IsNullOrEmpty(username)
                    ? new NetworkCredential(username, password)
                    : null
            };

            using var message = new MailMessage
            {
                From       = new MailAddress(fromAddress, fromName),
                Subject    = subject,
                Body       = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(to);

            try
            {
                await client.SendMailAsync(message);
            }
            catch (Exception ex)
            {
                // Name the endpoint we actually tried — a dead/unconfigured SMTP server
                // is by far the most common cause and is invisible without this.
                throw new InvalidOperationException(
                    $"SMTP send to {host}:{port} (ssl={enableSsl}) failed: {ex.Message}. " +
                    "Is the SMTP server running and reachable?", ex);
            }

            _logger.LogInformation("Email sent via {Host}:{Port} → {To} | {Subject}", host, port, to, subject);
        }
    }
}
