using System;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RaceTech.Services;

namespace RaceTech.Data
{
    public static class DatabaseStartup
    {
        public static void Initialize(IApplicationBuilder app)
        {
            Initialize(app.ApplicationServices);
        }

        public static void Initialize(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
                .CreateLogger("RaceTech.Data.DatabaseStartup");

            const int maxAttempts = 12;
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    InitializeCore(db, logger);
                    return;
                }
                catch (Exception ex) when (attempt < maxAttempts && !db.Database.IsSqlite())
                {
                    logger.LogWarning(
                        ex,
                        "Database initialization attempt {Attempt} of {MaxAttempts} failed. Retrying.",
                        attempt,
                        maxAttempts);
                    Thread.Sleep(TimeSpan.FromSeconds(2));
                }
            }
        }

        private static void InitializeCore(ApplicationDbContext db, ILogger logger)
        {
            if (db.Database.IsSqlite() || db.Database.IsNpgsql())
            {
                // Checked-in EF migrations are SQL Server-specific. SQLite and
                // PostgreSQL create the current model, then apply additive upgrades
                // so existing local databases pick up new audit/sync columns.
                db.Database.EnsureCreated();
                SchemaUpgrade.Apply(db);
                LabCatalogSeeder.Seed(db);
                logger.LogInformation(
                    "{Provider} database is ready.",
                    db.Database.IsSqlite() ? "SQLite" : "PostgreSQL");
                return;
            }

            db.Database.Migrate();
            SchemaUpgrade.Apply(db);
            LabCatalogSeeder.Seed(db);
            logger.LogInformation("SQL Server migrations applied.");
        }
    }
}
