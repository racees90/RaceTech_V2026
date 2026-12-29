using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace RaceTech.Services
{
    public class PasswordResetRateLimiter
    {
        private readonly ConcurrentDictionary<string, List<DateTime>> _hits = new ConcurrentDictionary<string, List<DateTime>>(StringComparer.OrdinalIgnoreCase);
        private readonly PasswordResetOptions _options;

        public PasswordResetRateLimiter(IOptions<PasswordResetOptions> options)
        {
            _options = options.Value ?? new PasswordResetOptions();
        }

        public bool TryAcquire(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                key = "unknown";
            }

            var now = DateTime.UtcNow;
            var window = TimeSpan.FromMinutes(_options.WindowMinutes > 0 ? _options.WindowMinutes : 15);
            var max = _options.MaxRequestsPerWindow > 0 ? _options.MaxRequestsPerWindow : 5;
            var list = _hits.GetOrAdd(key, _ => new List<DateTime>());
            lock (list)
            {
                list.RemoveAll(stamp => now - stamp > window);
                if (list.Count >= max)
                {
                    return false;
                }

                list.Add(now);
                return true;
            }
        }
    }
}
