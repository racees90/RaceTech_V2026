using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RaceTech.Models;

namespace RaceTech.Services
{
    public static class IdentityBootstrap
    {
        public static void Seed(IApplicationBuilder app)
        {
            using var scope = app.ApplicationServices.CreateScope();
            SeedAsync(scope.ServiceProvider).GetAwaiter().GetResult();
        }

        public static async Task SeedAsync(IServiceProvider services)
        {
            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var config = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("RaceTech.Services.IdentityBootstrap");

            foreach (var role in LabRoles.All)
            {
                if (!await roles.RoleExistsAsync(role).ConfigureAwait(false))
                {
                    await roles.CreateAsync(new IdentityRole(role)).ConfigureAwait(false);
                }
            }

            var adminEmail = FirstNonEmpty(config["ADMIN_EMAIL"], Environment.GetEnvironmentVariable("ADMIN_EMAIL"));
            var adminPassword = FirstNonEmpty(config["ADMIN_PASSWORD"], Environment.GetEnvironmentVariable("ADMIN_PASSWORD"));
            var admins = await users.GetUsersInRoleAsync(LabRoles.Admin).ConfigureAwait(false);

            if (admins.Count == 0 && !string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            {
                var existing = await users.FindByEmailAsync(adminEmail).ConfigureAwait(false)
                    ?? await users.FindByNameAsync(adminEmail).ConfigureAwait(false);
                if (existing == null)
                {
                    existing = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        EmailConfirmed = true
                    };
                    var created = await users.CreateAsync(existing, adminPassword).ConfigureAwait(false);
                    if (!created.Succeeded)
                    {
                        logger.LogWarning("Could not seed ADMIN_EMAIL account: {Errors}", string.Join("; ", created.Errors.Select(e => e.Description)));
                        existing = null;
                    }
                }

                if (existing != null)
                {
                    existing.EmailConfirmed = true;
                    await users.UpdateAsync(existing).ConfigureAwait(false);
                    await users.AddToRoleAsync(existing, LabRoles.Admin).ConfigureAwait(false);
                    logger.LogInformation("Seeded lab administrator from ADMIN_EMAIL.");
                }
            }

            admins = await users.GetUsersInRoleAsync(LabRoles.Admin).ConfigureAwait(false);
            if (admins.Count == 0)
            {
                var candidate = await FindBootstrapAdminCandidateAsync(users).ConfigureAwait(false);
                if (candidate != null)
                {
                    candidate.EmailConfirmed = true;
                    await users.UpdateAsync(candidate).ConfigureAwait(false);
                    await users.AddToRoleAsync(candidate, LabRoles.Admin).ConfigureAwait(false);
                    logger.LogInformation("Promoted an existing non-customer account to Admin because no administrator existed.");
                }
            }

            foreach (var user in users.Users.ToList())
            {
                var assigned = await users.GetRolesAsync(user).ConfigureAwait(false);
                if (assigned.Count == 0)
                {
                    await users.AddToRoleAsync(user, LabRoles.Technician).ConfigureAwait(false);
                }
            }
        }

        private static async Task<ApplicationUser> FindBootstrapAdminCandidateAsync(UserManager<ApplicationUser> users)
        {
            foreach (var user in users.Users.OrderBy(u => u.Id).ToList())
            {
                if (await users.IsInRoleAsync(user, LabRoles.Customer).ConfigureAwait(false))
                {
                    continue;
                }

                return user;
            }

            return null;
        }

        private static string FirstNonEmpty(params string[] values)
        {
            return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
        }
    }
}
