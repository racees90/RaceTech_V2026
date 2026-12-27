using System;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace RaceTech.Data
{
    public static class DatabaseConfiguration
    {
        public const string SqliteProvider = "Sqlite";
        public const string SqlServerProvider = "SqlServer";

        public static string GetProvider(IConfiguration configuration)
        {
            var provider = configuration["DatabaseProvider"];
            if (string.IsNullOrWhiteSpace(provider))
            {
                return SqliteProvider;
            }

            return provider.Trim();
        }

        public static bool IsSqlServer(string provider) =>
            string.Equals(provider, SqlServerProvider, StringComparison.OrdinalIgnoreCase);

        public static string ResolveConnectionString(
            IConfiguration configuration,
            IWebHostEnvironment environment,
            string provider)
        {
            if (IsSqlServer(provider))
            {
                var defaultConnection = configuration.GetConnectionString("DefaultConnection");
                if (LooksLikeSqlServer(defaultConnection))
                {
                    return defaultConnection;
                }

                var sqlServerConnection = configuration.GetConnectionString("SqlServerConnection");
                if (!string.IsNullOrWhiteSpace(sqlServerConnection))
                {
                    return sqlServerConnection;
                }

                throw new InvalidOperationException(
                    "SQL Server is selected, but no SQL Server connection string is configured. " +
                    "Set ConnectionStrings:DefaultConnection or ConnectionStrings:SqlServerConnection.");
            }

            var sqliteConnection = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(sqliteConnection) || LooksLikeSqlServer(sqliteConnection))
            {
                sqliteConnection = "Data Source=RaceTech.db";
            }

            return ResolveSqlitePath(sqliteConnection, environment.ContentRootPath);
        }

        public static bool ShouldUseHttpsRedirection(IConfiguration configuration)
        {
            if (bool.TryParse(configuration["UseHttpsRedirection"], out var enabled))
            {
                return enabled;
            }

            var urls = configuration["ASPNETCORE_URLS"] ?? string.Empty;
            var httpsPort = configuration["ASPNETCORE_HTTPS_PORT"] ?? configuration["HTTPS_PORT"];
            return urls.Contains("https://", StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrWhiteSpace(httpsPort);
        }

        private static bool LooksLikeSqlServer(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            return connectionString.Contains("localdb", StringComparison.OrdinalIgnoreCase)
                || connectionString.Contains("Initial Catalog", StringComparison.OrdinalIgnoreCase)
                || connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase)
                || connectionString.Contains("Trusted_Connection", StringComparison.OrdinalIgnoreCase);
        }

        private static string ResolveSqlitePath(string connectionString, string contentRootPath)
        {
            var builder = new SqliteConnectionStringBuilder(connectionString);
            var dataSource = builder.DataSource;

            if (string.IsNullOrWhiteSpace(dataSource) ||
                string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
            {
                return builder.ToString();
            }

            if (!Path.IsPathRooted(dataSource))
            {
                dataSource = Path.GetFullPath(Path.Combine(contentRootPath, dataSource));
                builder.DataSource = dataSource;
            }

            var directory = Path.GetDirectoryName(dataSource);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            return builder.ToString();
        }
    }
}
