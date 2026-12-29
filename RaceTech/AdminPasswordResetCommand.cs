using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech
{
    public static class AdminPasswordResetCommand
    {
        public static async Task<int> RunAsync(IServiceProvider services, string[] args)
        {
            var email = ReadOption(args, "--email");
            if (string.IsNullOrWhiteSpace(email))
            {
                Console.Error.WriteLine("Usage: dotnet RaceTech.dll reset-admin-password --email admin@lab.local");
                Console.Error.WriteLine("The new password is read from standard input, not from the command line.");
                return 2;
            }

            Console.Error.Write("New password: ");
            var password = ReadSecret();
            Console.Error.Write("Confirm password: ");
            var confirm = ReadSecret();
            if (string.IsNullOrWhiteSpace(password) || password != confirm)
            {
                Console.Error.WriteLine("The passwords did not match.");
                return 2;
            }

            using var scope = services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByEmailAsync(email).ConfigureAwait(false)
                ?? await users.FindByNameAsync(email).ConfigureAwait(false);
            if (user == null || !await users.IsInRoleAsync(user, LabRoles.Admin).ConfigureAwait(false))
            {
                Console.Error.WriteLine("No Admin account was found for that email.");
                return 1;
            }

            var token = await users.GeneratePasswordResetTokenAsync(user).ConfigureAwait(false);
            var result = await users.ResetPasswordAsync(user, token, password).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                Console.Error.WriteLine(string.Join(" ", result.Errors.Select(e => e.Description)));
                return 1;
            }

            await users.UpdateSecurityStampAsync(user).ConfigureAwait(false);
            Console.Error.WriteLine("Admin password updated.");
            return 0;
        }

        private static string ReadOption(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return null;
        }

        private static string ReadSecret()
        {
            if (Console.IsInputRedirected)
            {
                return Console.ReadLine() ?? string.Empty;
            }

            var buffer = string.Empty;
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.Error.WriteLine();
                    return buffer;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (buffer.Length > 0)
                    {
                        buffer = buffer.Substring(0, buffer.Length - 1);
                    }

                    continue;
                }

                if (!char.IsControl(key.KeyChar))
                {
                    buffer += key.KeyChar;
                }
            }
        }
    }
}
