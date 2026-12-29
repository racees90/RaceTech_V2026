using System;
using System.Net;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace RaceTech.Services
{
    public class EmailSender : IEmailSender, ILabEmailSender
    {
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(
            IOptions<AuthMessageSenderOptions> sendGridOptions,
            IOptions<SmtpEmailOptions> smtpOptions,
            ILogger<EmailSender> logger)
        {
            SendGridOptions = sendGridOptions.Value ?? new AuthMessageSenderOptions();
            SmtpOptions = smtpOptions.Value ?? new SmtpEmailOptions();
            _logger = logger;
        }

        public AuthMessageSenderOptions SendGridOptions { get; }
        public SmtpEmailOptions SmtpOptions { get; }

        public bool IsConfigured => SmtpOptions.IsConfigured || HasSendGridKey();

        public Task SendEmailAsync(string email, string subject, string message)
        {
            var text = message ?? string.Empty;
            var html = "<p>" + WebUtility.HtmlEncode(text).Replace("\n", "<br />") + "</p>";
            return SendAsync(email, subject, html, text);
        }

        public async Task SendAsync(string email, string subject, string htmlBody, string textBody)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new InvalidOperationException("A recipient address is required.");
            }

            if (SmtpOptions.IsConfigured)
            {
                await SendSmtpAsync(email, subject, htmlBody, textBody).ConfigureAwait(false);
                return;
            }

            if (HasSendGridKey())
            {
                await SendSendGridAsync(email, subject, htmlBody, textBody).ConfigureAwait(false);
                return;
            }

            _logger.LogWarning("Email is not configured. Skipping delivery for subject {Subject}.", subject);
        }

        private async Task SendSmtpAsync(string email, string subject, string htmlBody, string textBody)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(
                string.IsNullOrWhiteSpace(SmtpOptions.FromName) ? "RaceTech" : SmtpOptions.FromName,
                SmtpOptions.FromAddress));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = subject ?? string.Empty;
            message.Body = new BodyBuilder
            {
                HtmlBody = htmlBody ?? string.Empty,
                TextBody = textBody ?? string.Empty
            }.ToMessageBody();

            using var client = new SmtpClient();
            var port = SmtpOptions.Port > 0 ? SmtpOptions.Port : 587;
            await client.ConnectAsync(SmtpOptions.Host, port, ResolveSecureSocketOptions(SmtpOptions.TlsMode, port))
                .ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(SmtpOptions.Username))
            {
                await client.AuthenticateAsync(SmtpOptions.Username, SmtpOptions.Password ?? string.Empty)
                    .ConfigureAwait(false);
            }

            await client.SendAsync(message).ConfigureAwait(false);
            await client.DisconnectAsync(true).ConfigureAwait(false);
        }

        private async Task SendSendGridAsync(string email, string subject, string htmlBody, string textBody)
        {
            var fromAddress = string.IsNullOrWhiteSpace(SmtpOptions.FromAddress)
                ? SendGridOptions.SendGridUser
                : SmtpOptions.FromAddress;
            if (string.IsNullOrWhiteSpace(fromAddress) || fromAddress.IndexOf('@') < 0)
            {
                throw new InvalidOperationException("SendGrid is configured, but no from address is set.");
            }

            var client = new SendGridClient(SendGridOptions.SendGridKey);
            var msg = new SendGridMessage
            {
                From = new EmailAddress(fromAddress, string.IsNullOrWhiteSpace(SmtpOptions.FromName) ? "RaceTech" : SmtpOptions.FromName),
                Subject = subject,
                PlainTextContent = textBody ?? string.Empty,
                HtmlContent = htmlBody ?? string.Empty
            };
            msg.AddTo(new EmailAddress(email));
            msg.SetClickTracking(false, false);
            var response = await client.SendEmailAsync(msg).ConfigureAwait(false);
            if ((int)response.StatusCode >= 400)
            {
                throw new InvalidOperationException("SendGrid rejected the message.");
            }
        }

        private bool HasSendGridKey()
        {
            var apiKey = SendGridOptions.SendGridKey;
            return !string.IsNullOrWhiteSpace(apiKey)
                && apiKey.IndexOf("your_real_sendgrid", StringComparison.OrdinalIgnoreCase) < 0;
        }

        public static SecureSocketOptions ResolveSecureSocketOptions(string tlsMode, int port)
        {
            var mode = (tlsMode ?? string.Empty).Trim();
            if (mode.Equals("None", StringComparison.OrdinalIgnoreCase)
                || mode.Equals("Off", StringComparison.OrdinalIgnoreCase))
            {
                return SecureSocketOptions.None;
            }

            if (mode.Equals("SslOnConnect", StringComparison.OrdinalIgnoreCase)
                || mode.Equals("Implicit", StringComparison.OrdinalIgnoreCase)
                || mode.Equals("Ssl", StringComparison.OrdinalIgnoreCase)
                || port == 465)
            {
                return SecureSocketOptions.SslOnConnect;
            }

            if (mode.Equals("StartTlsWhenAvailable", StringComparison.OrdinalIgnoreCase))
            {
                return SecureSocketOptions.StartTlsWhenAvailable;
            }

            return SecureSocketOptions.StartTls;
        }
    }
}
