using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace RaceTech.Data
{
    public static class DatabaseStartup
    {
        public static void Initialize(IApplicationBuilder app)
        {
            using var scope = app.ApplicationServices.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
                .CreateLogger("RaceTech.Data.DatabaseStartup");

            if (db.Database.IsSqlite())
            {
                // The checked-in EF migrations were generated for SQL Server
                // (nvarchar/bit/datetime2, SqlServer identity annotations, and
                // filtered indexes). EnsureCreated builds the current model on SQLite.
                db.Database.EnsureCreated();
                logger.LogInformation("SQLite database is ready.");
                return;
            }

            db.Database.Migrate();
            logger.LogInformation("SQL Server migrations applied.");
        }
    }
}
