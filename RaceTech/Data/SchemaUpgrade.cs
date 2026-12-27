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
                    EnsureCatalogSqlite(connection);
                    EnsureIdentitySqlite(connection);
                    UpgradeSqlite(connection);
                }
                else if (db.Database.IsNpgsql())
                {
                    EnsureCatalogPostgreSql(connection);
                    EnsureIdentityPostgreSql(connection);
                    UpgradePostgreSql(connection);
                }
                else if (db.Database.IsSqlServer())
                {
                    EnsureCatalogSqlServer(connection);
                    EnsureIdentitySqlServer(connection);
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

        private static void EnsureCatalogSqlite(DbConnection connection)
        {
            Execute(connection, @"
CREATE TABLE IF NOT EXISTS Dimension (
    DimensionID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Description TEXT NULL,
    Units TEXT NOT NULL,
    DefaultUnit TEXT NOT NULL,
    DefaultTolerance REAL NOT NULL,
    Icon TEXT NULL,
    ColorAccent TEXT NULL,
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedBy TEXT NULL,
    CreatedAtUtc TEXT NULL,
    UpdatedBy TEXT NULL,
    UpdatedAtUtc TEXT NULL,
    ClientSyncId TEXT NULL,
    ConcurrencyStamp TEXT NULL
);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS IX_Dimension_Name ON Dimension(Name);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS IX_Dimension_ClientSyncId ON Dimension(ClientSyncId) WHERE ClientSyncId IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS InstrumentType (
    InstrumentTypeID INTEGER PRIMARY KEY AUTOINCREMENT,
    DimensionID INTEGER NOT NULL,
    Name TEXT NOT NULL,
    Description TEXT NULL,
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedBy TEXT NULL,
    CreatedAtUtc TEXT NULL,
    UpdatedBy TEXT NULL,
    UpdatedAtUtc TEXT NULL,
    ClientSyncId TEXT NULL,
    ConcurrencyStamp TEXT NULL
);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS IX_InstrumentType_Dimension_Name ON InstrumentType(DimensionID, Name);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS IX_InstrumentType_ClientSyncId ON InstrumentType(ClientSyncId) WHERE ClientSyncId IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS Instrument (
    InstrumentID TEXT NOT NULL PRIMARY KEY,
    DimensionID INTEGER NOT NULL,
    InstrumentTypeID INTEGER NOT NULL,
    CustomerID INTEGER NULL,
    Serial TEXT NOT NULL,
    Manufacturer TEXT NULL,
    Model TEXT NULL,
    Range TEXT NOT NULL,
    Resolution REAL NOT NULL,
    Unit TEXT NOT NULL,
    CalibrationIntervalMonths INTEGER NOT NULL,
    LastCalibrationDate TEXT NULL,
    NextDueDate TEXT NULL,
    IsActive INTEGER NOT NULL DEFAULT 1,
    LinkedMicrometerID TEXT NULL,
    CreatedBy TEXT NULL,
    CreatedAtUtc TEXT NULL,
    UpdatedBy TEXT NULL,
    UpdatedAtUtc TEXT NULL,
    ClientSyncId TEXT NULL,
    ConcurrencyStamp TEXT NULL
);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS IX_Instrument_ClientSyncId ON Instrument(ClientSyncId) WHERE ClientSyncId IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS InstrumentCalibration (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    InstrumentID TEXT NOT NULL,
    CustomerID INTEGER NOT NULL,
    DimensionID INTEGER NOT NULL,
    CalDate TEXT NOT NULL,
    Unit TEXT NULL,
    Tolerance REAL NOT NULL,
    PassFail TEXT NULL,
    Technician TEXT NULL,
    Notes TEXT NULL,
    CustomerName TEXT NULL,
    CreatedBy TEXT NULL,
    CreatedAtUtc TEXT NULL,
    UpdatedBy TEXT NULL,
    UpdatedAtUtc TEXT NULL,
    ClientSyncId TEXT NULL,
    ConcurrencyStamp TEXT NULL
);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS IX_InstrumentCalibration_ClientSyncId ON InstrumentCalibration(ClientSyncId) WHERE ClientSyncId IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS CalibrationPoint (
    CalibrationPointID INTEGER PRIMARY KEY AUTOINCREMENT,
    InstrumentCalibrationID INTEGER NOT NULL,
    PointNumber INTEGER NOT NULL,
    Nominal REAL NOT NULL,
    Reading1 REAL NOT NULL,
    Reading2 REAL NULL,
    Reading3 REAL NULL,
    Mean REAL NOT NULL,
    Error REAL NOT NULL,
    Uncertainty REAL NOT NULL,
    PassFail TEXT NULL
);");
        }

        private static void EnsureCatalogPostgreSql(DbConnection connection)
        {
            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""Dimension"" (
    ""DimensionID"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    ""Name"" character varying(100) NOT NULL,
    ""Description"" character varying(400) NULL,
    ""Units"" character varying(200) NOT NULL,
    ""DefaultUnit"" character varying(32) NOT NULL,
    ""DefaultTolerance"" double precision NOT NULL,
    ""Icon"" character varying(16) NULL,
    ""ColorAccent"" character varying(16) NULL,
    ""IsActive"" boolean NOT NULL DEFAULT TRUE,
    ""CreatedBy"" character varying(256) NULL,
    ""CreatedAtUtc"" timestamp with time zone NULL,
    ""UpdatedBy"" character varying(256) NULL,
    ""UpdatedAtUtc"" timestamp with time zone NULL,
    ""ClientSyncId"" character varying(64) NULL,
    ""ConcurrencyStamp"" character varying(64) NULL
);");
            Execute(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Dimension_Name"" ON ""Dimension"" (""Name"");");
            Execute(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Dimension_ClientSyncId"" ON ""Dimension"" (""ClientSyncId"") WHERE ""ClientSyncId"" IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""InstrumentType"" (
    ""InstrumentTypeID"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    ""DimensionID"" integer NOT NULL,
    ""Name"" character varying(100) NOT NULL,
    ""Description"" character varying(400) NULL,
    ""IsActive"" boolean NOT NULL DEFAULT TRUE,
    ""CreatedBy"" character varying(256) NULL,
    ""CreatedAtUtc"" timestamp with time zone NULL,
    ""UpdatedBy"" character varying(256) NULL,
    ""UpdatedAtUtc"" timestamp with time zone NULL,
    ""ClientSyncId"" character varying(64) NULL,
    ""ConcurrencyStamp"" character varying(64) NULL
);");
            Execute(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InstrumentType_Dimension_Name"" ON ""InstrumentType"" (""DimensionID"", ""Name"");");
            Execute(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InstrumentType_ClientSyncId"" ON ""InstrumentType"" (""ClientSyncId"") WHERE ""ClientSyncId"" IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""Instrument"" (
    ""InstrumentID"" character varying(100) NOT NULL PRIMARY KEY,
    ""DimensionID"" integer NOT NULL,
    ""InstrumentTypeID"" integer NOT NULL,
    ""CustomerID"" integer NULL,
    ""Serial"" character varying(100) NOT NULL,
    ""Manufacturer"" character varying(100) NULL,
    ""Model"" character varying(100) NULL,
    ""Range"" character varying(100) NOT NULL,
    ""Resolution"" double precision NOT NULL,
    ""Unit"" character varying(32) NOT NULL,
    ""CalibrationIntervalMonths"" integer NOT NULL,
    ""LastCalibrationDate"" timestamp without time zone NULL,
    ""NextDueDate"" timestamp without time zone NULL,
    ""IsActive"" boolean NOT NULL DEFAULT TRUE,
    ""LinkedMicrometerID"" character varying(100) NULL,
    ""CreatedBy"" character varying(256) NULL,
    ""CreatedAtUtc"" timestamp with time zone NULL,
    ""UpdatedBy"" character varying(256) NULL,
    ""UpdatedAtUtc"" timestamp with time zone NULL,
    ""ClientSyncId"" character varying(64) NULL,
    ""ConcurrencyStamp"" character varying(64) NULL
);");
            Execute(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Instrument_ClientSyncId"" ON ""Instrument"" (""ClientSyncId"") WHERE ""ClientSyncId"" IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""InstrumentCalibration"" (
    ""ID"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    ""InstrumentID"" character varying(100) NOT NULL,
    ""CustomerID"" integer NOT NULL,
    ""DimensionID"" integer NOT NULL,
    ""CalDate"" timestamp without time zone NOT NULL,
    ""Unit"" character varying(32) NULL,
    ""Tolerance"" double precision NOT NULL,
    ""PassFail"" character varying(16) NULL,
    ""Technician"" character varying(256) NULL,
    ""Notes"" character varying(1000) NULL,
    ""CustomerName"" character varying(200) NULL,
    ""CreatedBy"" character varying(256) NULL,
    ""CreatedAtUtc"" timestamp with time zone NULL,
    ""UpdatedBy"" character varying(256) NULL,
    ""UpdatedAtUtc"" timestamp with time zone NULL,
    ""ClientSyncId"" character varying(64) NULL,
    ""ConcurrencyStamp"" character varying(64) NULL
);");
            Execute(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InstrumentCalibration_ClientSyncId"" ON ""InstrumentCalibration"" (""ClientSyncId"") WHERE ""ClientSyncId"" IS NOT NULL;");

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""CalibrationPoint"" (
    ""CalibrationPointID"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    ""InstrumentCalibrationID"" integer NOT NULL,
    ""PointNumber"" integer NOT NULL,
    ""Nominal"" double precision NOT NULL,
    ""Reading1"" double precision NOT NULL,
    ""Reading2"" double precision NULL,
    ""Reading3"" double precision NULL,
    ""Mean"" double precision NOT NULL,
    ""Error"" double precision NOT NULL,
    ""Uncertainty"" double precision NOT NULL,
    ""PassFail"" character varying(16) NULL
);");
        }

        private static void EnsureCatalogSqlServer(DbConnection connection)
        {
            Execute(connection, @"
IF OBJECT_ID(N'Dimension', N'U') IS NULL
CREATE TABLE [Dimension] (
    [DimensionID] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(400) NULL,
    [Units] nvarchar(200) NOT NULL,
    [DefaultUnit] nvarchar(32) NOT NULL,
    [DefaultTolerance] float NOT NULL,
    [Icon] nvarchar(16) NULL,
    [ColorAccent] nvarchar(16) NULL,
    [IsActive] bit NOT NULL CONSTRAINT DF_Dimension_IsActive DEFAULT 1,
    [CreatedBy] nvarchar(256) NULL,
    [CreatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(256) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [ClientSyncId] nvarchar(64) NULL,
    [ConcurrencyStamp] nvarchar(64) NULL
);");
            Execute(connection, @"
IF OBJECT_ID(N'InstrumentType', N'U') IS NULL
CREATE TABLE [InstrumentType] (
    [InstrumentTypeID] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [DimensionID] int NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(400) NULL,
    [IsActive] bit NOT NULL CONSTRAINT DF_InstrumentType_IsActive DEFAULT 1,
    [CreatedBy] nvarchar(256) NULL,
    [CreatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(256) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [ClientSyncId] nvarchar(64) NULL,
    [ConcurrencyStamp] nvarchar(64) NULL
);");
            Execute(connection, @"
IF OBJECT_ID(N'Instrument', N'U') IS NULL
CREATE TABLE [Instrument] (
    [InstrumentID] nvarchar(100) NOT NULL PRIMARY KEY,
    [DimensionID] int NOT NULL,
    [InstrumentTypeID] int NOT NULL,
    [CustomerID] int NULL,
    [Serial] nvarchar(100) NOT NULL,
    [Manufacturer] nvarchar(100) NULL,
    [Model] nvarchar(100) NULL,
    [Range] nvarchar(100) NOT NULL,
    [Resolution] float NOT NULL,
    [Unit] nvarchar(32) NOT NULL,
    [CalibrationIntervalMonths] int NOT NULL,
    [LastCalibrationDate] datetime2 NULL,
    [NextDueDate] datetime2 NULL,
    [IsActive] bit NOT NULL CONSTRAINT DF_Instrument_IsActive DEFAULT 1,
    [LinkedMicrometerID] nvarchar(100) NULL,
    [CreatedBy] nvarchar(256) NULL,
    [CreatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(256) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [ClientSyncId] nvarchar(64) NULL,
    [ConcurrencyStamp] nvarchar(64) NULL
);");
            Execute(connection, @"
IF OBJECT_ID(N'InstrumentCalibration', N'U') IS NULL
CREATE TABLE [InstrumentCalibration] (
    [ID] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [InstrumentID] nvarchar(100) NOT NULL,
    [CustomerID] int NOT NULL,
    [DimensionID] int NOT NULL,
    [CalDate] datetime2 NOT NULL,
    [Unit] nvarchar(32) NULL,
    [Tolerance] float NOT NULL,
    [PassFail] nvarchar(16) NULL,
    [Technician] nvarchar(256) NULL,
    [Notes] nvarchar(1000) NULL,
    [CustomerName] nvarchar(200) NULL,
    [CreatedBy] nvarchar(256) NULL,
    [CreatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(256) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [ClientSyncId] nvarchar(64) NULL,
    [ConcurrencyStamp] nvarchar(64) NULL
);");
            Execute(connection, @"
IF OBJECT_ID(N'CalibrationPoint', N'U') IS NULL
CREATE TABLE [CalibrationPoint] (
    [CalibrationPointID] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [InstrumentCalibrationID] int NOT NULL,
    [PointNumber] int NOT NULL,
    [Nominal] float NOT NULL,
    [Reading1] float NOT NULL,
    [Reading2] float NULL,
    [Reading3] float NULL,
    [Mean] float NOT NULL,
    [Error] float NOT NULL,
    [Uncertainty] float NOT NULL,
    [PassFail] nvarchar(16) NULL
);");
        }

        private static void EnsureIdentitySqlite(DbConnection connection)
        {
            var userColumns = GetSqliteColumns(connection, "AspNetUsers");
            if (userColumns.Count > 0 && !userColumns.Contains("LinkedCustomerId"))
            {
                Execute(connection, "ALTER TABLE AspNetUsers ADD COLUMN LinkedCustomerId INTEGER NULL;");
            }

            Execute(connection, @"
CREATE TABLE IF NOT EXISTS AspNetRoles (
    Id TEXT NOT NULL PRIMARY KEY,
    Name TEXT NULL,
    NormalizedName TEXT NULL,
    ConcurrencyStamp TEXT NULL
);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS RoleNameIndex ON AspNetRoles(NormalizedName);");
            Execute(connection, @"
CREATE TABLE IF NOT EXISTS AspNetUserRoles (
    UserId TEXT NOT NULL,
    RoleId TEXT NOT NULL,
    PRIMARY KEY (UserId, RoleId)
);");
            Execute(connection, @"
CREATE TABLE IF NOT EXISTS AspNetRoleClaims (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RoleId TEXT NOT NULL,
    ClaimType TEXT NULL,
    ClaimValue TEXT NULL
);");
        }

        private static void EnsureIdentityPostgreSql(DbConnection connection)
        {
            Execute(connection, @"ALTER TABLE ""AspNetUsers"" ADD COLUMN IF NOT EXISTS ""LinkedCustomerId"" integer NULL;");
            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""AspNetRoles"" (
    ""Id"" text NOT NULL PRIMARY KEY,
    ""Name"" character varying(256) NULL,
    ""NormalizedName"" character varying(256) NULL,
    ""ConcurrencyStamp"" text NULL
);");
            Execute(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ""RoleNameIndex"" ON ""AspNetRoles"" (""NormalizedName"");");
            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""AspNetUserRoles"" (
    ""UserId"" text NOT NULL,
    ""RoleId"" text NOT NULL,
    PRIMARY KEY (""UserId"", ""RoleId"")
);");
            Execute(connection, @"
CREATE TABLE IF NOT EXISTS ""AspNetRoleClaims"" (
    ""Id"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    ""RoleId"" text NOT NULL,
    ""ClaimType"" text NULL,
    ""ClaimValue"" text NULL
);");
        }

        private static void EnsureIdentitySqlServer(DbConnection connection)
        {
            Execute(connection, @"
IF COL_LENGTH('AspNetUsers', 'LinkedCustomerId') IS NULL
ALTER TABLE [AspNetUsers] ADD [LinkedCustomerId] int NULL;");
            Execute(connection, @"
IF OBJECT_ID(N'AspNetRoles', N'U') IS NULL
CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL PRIMARY KEY,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL
);");
            Execute(connection, @"
IF OBJECT_ID(N'AspNetUserRoles', N'U') IS NULL
CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    PRIMARY KEY ([UserId], [RoleId])
);");
            Execute(connection, @"
IF OBJECT_ID(N'AspNetRoleClaims', N'U') IS NULL
CREATE TABLE [AspNetRoleClaims] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL
);");
        }
    }
}
