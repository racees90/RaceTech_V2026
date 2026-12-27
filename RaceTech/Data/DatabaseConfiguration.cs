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
        public const string PostgreSqlProvider = "PostgreSQL";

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

        public static bool IsPostgreSql(string provider) =>
            string.Equals(provider, PostgreSqlProvider, StringComparison.OrdinalIgnoreCase)
            || string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase)
            || string.Equals(provider, "Npgsql", StringComparison.OrdinalIgnoreCase);

        public static bool IsSqlite(string provider) =>
            !IsSqlServer(provider) && !IsPostgreSql(provider);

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

            if (IsPostgreSql(provider))
            {
                var postgresConnection = configuration.GetConnectionString("DefaultConnection");
                if (LooksLikePostgreSql(postgresConnection))
                {
                    return postgresConnection;
                }

                var namedPostgres = configuration.GetConnectionString("PostgreSqlConnection");
                if (!string.IsNullOrWhiteSpace(namedPostgres))
                {
                    return namedPostgres;
                }

                throw new InvalidOperationException(
                    "PostgreSQL is selected, but no PostgreSQL connection string is configured. " +
                    "Set ConnectionStrings:DefaultConnection or ConnectionStrings:PostgreSqlConnection.");
            }

            var sqliteConnection = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(sqliteConnection)
                || LooksLikeSqlServer(sqliteConnection)
                || LooksLikePostgreSql(sqliteConnection))
            {
                sqliteConnection = "Data Source=RaceTech.db";
            }

            return ResolveSqlitePath(sqliteConnection, environment.ContentRootPath);
        }

        public static string ResolveDataProtectionKeysPath(
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            var configured = configuration["DataProtection:KeysPath"];
            if (string.IsNullOrWhiteSpace(configured))
            {
                configured = Path.Combine(environment.ContentRootPath, "keys");
            }
            else if (!Path.IsPathRooted(configured))
            {
                configured = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured));
            }

            Directory.CreateDirectory(configured);
            return configured;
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

        private static bool LooksLikePostgreSql(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            return connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase)
                || connectionString.Contains("Username=", StringComparison.OrdinalIgnoreCase)
                || connectionString.Contains("User ID=", StringComparison.OrdinalIgnoreCase)
                    && connectionString.Contains("Database=", StringComparison.OrdinalIgnoreCase)
                    && !LooksLikeSqlServer(connectionString);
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
