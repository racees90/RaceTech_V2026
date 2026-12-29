using System;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace RaceTech.Services
{
    public class PublicUrlBuilder
    {
        private readonly PasswordResetOptions _options;

        public PublicUrlBuilder(IOptions<PasswordResetOptions> options)
        {
            _options = options.Value ?? new PasswordResetOptions();
        }

        public string BuildResetUrl(HttpRequest request, string encodedCode)
        {
            var path = "/Identity/Account/ResetPassword?code=" + Uri.EscapeDataString(encodedCode ?? string.Empty);
            var configured = (_options.PublicBaseUrl ?? string.Empty).Trim().TrimEnd('/');
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured + path;
            }

            var scheme = request?.Scheme ?? "http";
            var host = request?.Host.Value ?? "localhost";
            return scheme + "://" + host + path;
        }
    }
}
