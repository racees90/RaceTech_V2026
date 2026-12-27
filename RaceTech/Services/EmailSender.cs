using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
using System;
using System.Threading.Tasks;

namespace RaceTech.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(
            IOptions<AuthMessageSenderOptions> optionsAccessor,
            ILogger<EmailSender> logger)
        {
            Options = optionsAccessor.Value;
            _logger = logger;
        }

        public AuthMessageSenderOptions Options { get; }

        public Task SendEmailAsync(string email, string subject, string message)
        {
            var apiKey = Options.SendGridKey;
            if (string.IsNullOrWhiteSpace(apiKey) ||
                apiKey.Contains("your_real_sendgrid", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "SendGrid is not configured. Skipping email to {Email} with subject {Subject}.",
                    email,
                    subject);
                return Task.CompletedTask;
            }

            return Execute(apiKey, subject, message, email);
        }

        public Task Execute(string apiKey, string subject, string message, string email)
        {
            var client = new SendGridClient(apiKey);
            var fromAddress = string.IsNullOrWhiteSpace(Options.SendGridUser)
                ? "mms.racetech@outlook.com"
                : Options.SendGridUser;
            var msg = new SendGridMessage()
            {
                From = new EmailAddress("mms.racetech@outlook.com", fromAddress),
                Subject = subject,
                PlainTextContent = message,
                HtmlContent = message
            };
            msg.AddTo(new EmailAddress(email));

            // Disable click tracking.
            // See https://sendgrid.com/docs/User_Guide/Settings/tracking.html
            msg.SetClickTracking(false, false);

            return client.SendEmailAsync(msg);
        }
    }
}
