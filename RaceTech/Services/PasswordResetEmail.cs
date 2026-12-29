using System.Net;

namespace RaceTech.Services
{
    public static class PasswordResetEmail
    {
        public static string Html(string resetUrl, string recipientEmail)
        {
            var safeUrl = WebUtility.HtmlEncode(resetUrl ?? string.Empty);
            var safeEmail = WebUtility.HtmlEncode(recipientEmail ?? string.Empty);
            return
                "<div style=\"font-family:Segoe UI,Arial,sans-serif;background:#0b1220;color:#e8eef7;padding:24px;\">" +
                "<div style=\"max-width:560px;margin:0 auto;background:#121a2b;border:1px solid #243049;border-radius:16px;padding:28px;\">" +
                "<p style=\"letter-spacing:.14em;text-transform:uppercase;color:#3ee0c5;font-size:12px;margin:0 0 8px;\">RaceTech Metrology</p>" +
                "<h1 style=\"margin:0 0 12px;font-size:24px;\">Reset your password</h1>" +
                "<p>A password reset was requested for <strong>" + safeEmail + "</strong>.</p>" +
                "<p><a href=\"" + safeUrl + "\" style=\"display:inline-block;background:#3ee0c5;color:#042018;text-decoration:none;font-weight:700;padding:10px 16px;border-radius:10px;\">Choose a new password</a></p>" +
                "<p style=\"color:#9fb0c7;font-size:13px;\">This link expires in 1 hour and can be used once. If you did not request a reset, you can ignore this email.</p>" +
                "<p style=\"color:#9fb0c7;font-size:12px;word-break:break-all;\">" + safeUrl + "</p>" +
                "</div></div>";
        }

        public static string Text(string resetUrl, string recipientEmail)
        {
            return
                "RaceTech Metrology\n\n" +
                "A password reset was requested for " + (recipientEmail ?? string.Empty) + ".\n" +
                "Open this link to choose a new password. It expires in 1 hour and can be used once:\n\n" +
                (resetUrl ?? string.Empty) + "\n\n" +
                "If you did not request a reset, you can ignore this email.\n";
        }
    }
}
