using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace RaceTech.Data
{
    public static class SchemaUpgrade
    {
        private static readonly string[] LabTables = { "Customer", "Micrometer", "Micrometer_Calibration" };

        private static readonly (string Name, string SqliteType, string PostgresType, string SqlServerType)[] AuditColumns =
        {
            ("CreatedBy", "TEXT", "character varying(256)", "nvarchar(256)"),
            ("CreatedAtUtc", "TEXT", "timestamp with time zone", "datetime2"),
            ("UpdatedBy", "TEXT", "character varying(256)", "nvarchar(256)"),
            ("UpdatedAtUtc", "TEXT", "timestamp with time zone", "datetime2"),
            ("ClientSyncId", "TEXT", "character varying(64)", "nvarchar(64)"),
            ("ConcurrencyStamp", "TEXT", "character varying(64)", "nvarchar(64)")
        };

        public static void Apply(ApplicationDbContext db)
        {
            var connection = db.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;
            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                if (db.Database.IsSqlite())
                {
                    UpgradeSqlite(connection);
                }
                else if (db.Database.IsNpgsql())
                {
                    UpgradePostgreSql(connection);
                }
                else if (db.Database.IsSqlServer())
                {
                    UpgradeSqlServer(connection);
                }
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        private static void UpgradeSqlite(DbConnection connection)
        {
            foreach (var table in LabTables)
            {
                var existing = GetSqliteColumns(connection, table);
                foreach (var column in AuditColumns)
                {
                    if (!existing.Contains(column.Name))
                    {
                        Execute(connection, $"ALTER TABLE {table} ADD COLUMN {column.Name} {column.SqliteType} NULL;");
                    }
                }

                Execute(
                    connection,
                    $"CREATE UNIQUE INDEX IF NOT EXISTS IX_{table}_ClientSyncId ON {table}(ClientSyncId) WHERE ClientSyncId IS NOT NULL;");
            }
        }

        private static void UpgradePostgreSql(DbConnection connection)
        {
            foreach (var table in LabTables)
            {
                foreach (var column in AuditColumns)
                {
                    Execute(
                        connection,
                        $"ALTER TABLE \"{table}\" ADD COLUMN IF NOT EXISTS \"{column.Name}\" {column.PostgresType} NULL;");
                }

                Execute(
                    connection,
                    $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_{table}_ClientSyncId\" ON \"{table}\" (\"ClientSyncId\") WHERE \"ClientSyncId\" IS NOT NULL;");
            }

            ConvertPostgresDateColumn(connection, "Customer", "EnrollmentCustomer");
            ConvertPostgresDateColumn(connection, "Micrometer", "EnrollmentMicrometer");
            ConvertPostgresDateColumn(connection, "Micrometer_Calibration", "CalDate");
        }

        private static void UpgradeSqlServer(DbConnection connection)
        {
            foreach (var table in LabTables)
            {
                foreach (var column in AuditColumns)
                {
                    Execute(
                        connection,
                        $"IF COL_LENGTH('{table}', '{column.Name}') IS NULL ALTER TABLE [{table}] ADD [{column.Name}] {column.SqlServerType} NULL;");
                }

                Execute(
                    connection,
                    $"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_{table}_ClientSyncId' AND object_id = OBJECT_ID('{table}')) " +
                    $"CREATE UNIQUE INDEX [IX_{table}_ClientSyncId] ON [{table}]([ClientSyncId]) WHERE [ClientSyncId] IS NOT NULL;");
            }
        }

        private static HashSet<string> GetSqliteColumns(DbConnection connection, string table)
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info({table});";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }

            return columns;
        }

        private static void ConvertPostgresDateColumn(DbConnection connection, string table, string column)
        {
            Execute(
                connection,
                "DO $$ BEGIN " +
                "IF EXISTS (SELECT 1 FROM information_schema.columns " +
                "WHERE table_schema = 'public' AND table_name = '" + table + "' AND column_name = '" + column + "' " +
                "AND data_type = 'timestamp with time zone') THEN " +
                "ALTER TABLE \"" + table + "\" ALTER COLUMN \"" + column + "\" TYPE timestamp without time zone " +
                "USING \"" + column + "\" AT TIME ZONE 'UTC'; " +
                "END IF; END $$;");
        }

        private static void Execute(DbConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
    }
}
