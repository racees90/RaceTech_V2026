using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using RaceTech.Models;

namespace RaceTech.Services
{
    public class PasswordResetService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILabEmailSender _emailSender;
        private readonly PublicUrlBuilder _urls;
        private readonly PasswordResetRateLimiter _rateLimiter;
        private readonly ILogger<PasswordResetService> _logger;

        public PasswordResetService(
            UserManager<ApplicationUser> userManager,
            ILabEmailSender emailSender,
            PublicUrlBuilder urls,
            PasswordResetRateLimiter rateLimiter,
            ILogger<PasswordResetService> logger)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _urls = urls;
            _rateLimiter = rateLimiter;
            _logger = logger;
        }

        public bool EmailConfigured => _emailSender.IsConfigured;

        public async Task RequestResetAsync(HttpContext httpContext, string email)
        {
            var ip = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "unknown";
            var emailKey = (email ?? string.Empty).Trim();
            var ipAllowed = _rateLimiter.TryAcquire("ip:" + ip);
            var emailAllowed = _rateLimiter.TryAcquire("email:" + emailKey);
            if (!ipAllowed || !emailAllowed)
            {
                _logger.LogWarning("Password reset request was rate limited.");
                return;
            }

            if (!_emailSender.IsConfigured)
            {
                return;
            }

            var user = await _userManager.FindByEmailAsync(emailKey).ConfigureAwait(false);
            if (user == null || await IsDisabledAsync(user).ConfigureAwait(false))
            {
                return;
            }

            try
            {
                var resetUrl = await CreateResetUrlAsync(httpContext?.Request, user).ConfigureAwait(false);
                await _emailSender.SendAsync(
                    user.Email ?? emailKey,
                    "Reset your RaceTech password",
                    PasswordResetEmail.Html(resetUrl, user.Email ?? emailKey),
                    PasswordResetEmail.Text(resetUrl, user.Email ?? emailKey)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Password reset email could not be sent.");
            }
        }

        public async Task<string> CreateResetUrlAsync(HttpRequest request, ApplicationUser user)
        {
            var code = await _userManager.GeneratePasswordResetTokenAsync(user).ConfigureAwait(false);
            var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            return _urls.BuildResetUrl(request, encoded);
        }

        public async Task<bool> IsDisabledAsync(ApplicationUser user)
        {
            if (user == null)
            {
                return true;
            }

            return await _userManager.IsLockedOutAsync(user).ConfigureAwait(false);
        }
    }
}
