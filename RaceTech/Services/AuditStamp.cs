using System;
using System.Security.Claims;
using RaceTech.Models;

namespace RaceTech.Services
{
    public static class AuditStamp
    {
        public static string ResolveUserName(ClaimsPrincipal user)
        {
            if (user?.Identity?.IsAuthenticated == true &&
                !string.IsNullOrWhiteSpace(user.Identity.Name))
            {
                return user.Identity.Name;
            }

            return "system";
        }

        public static void MarkCreated(IAuditableRecord record, string userName)
        {
            var now = DateTime.UtcNow;
            var actor = string.IsNullOrWhiteSpace(userName) ? "system" : userName;

            record.CreatedBy = actor;
            record.CreatedAtUtc = now;
            record.UpdatedBy = actor;
            record.UpdatedAtUtc = now;
            record.ConcurrencyStamp = Guid.NewGuid().ToString("N");

            if (string.IsNullOrWhiteSpace(record.ClientSyncId))
            {
                record.ClientSyncId = null;
            }
        }

        public static void MarkUpdated(IAuditableRecord record, string userName)
        {
            record.UpdatedBy = string.IsNullOrWhiteSpace(userName) ? "system" : userName;
            record.UpdatedAtUtc = DateTime.UtcNow;
            record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }
    }
}
