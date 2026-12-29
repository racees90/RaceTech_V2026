using System;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using RaceTech.Data;

namespace RaceTech
{
    public class Program
    {
        public static int Main(string[] args)
        {
            var host = CreateHostBuilder(args).Build();
            if (args.Any(arg => string.Equals(arg, "reset-admin-password", StringComparison.OrdinalIgnoreCase)))
            {
                DatabaseStartup.Initialize(host.Services);
                return AdminPasswordResetCommand.RunAsync(host.Services, args).GetAwaiter().GetResult();
            }

            host.Run();
            return 0;
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();

                    var port = Environment.GetEnvironmentVariable("PORT");
                    if (!string.IsNullOrWhiteSpace(port))
                    {
                        webBuilder.UseUrls($"http://0.0.0.0:{port}");
                    }
                });
    }
}
