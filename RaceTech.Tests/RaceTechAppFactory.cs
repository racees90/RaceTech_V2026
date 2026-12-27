using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace RaceTech.Tests
{
    public sealed class RaceTechAppFactory : WebApplicationFactory<Program>
    {
        private readonly string _root;

        public RaceTechAppFactory()
        {
            _root = Path.Combine(Path.GetTempPath(), "racetech-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            var dbPath = Path.Combine(_root, "RaceTech.db");
            var keysPath = Path.Combine(_root, "keys");
            Directory.CreateDirectory(keysPath);

            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["DatabaseProvider"] = "Sqlite",
                    ["ConnectionStrings:DefaultConnection"] = "Data Source=" + dbPath,
                    ["DataProtection:KeysPath"] = keysPath
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            try
            {
                if (Directory.Exists(_root))
                {
                    Directory.Delete(_root, true);
                }
            }
            catch (IOException)
            {
            }
        }
    }
}
