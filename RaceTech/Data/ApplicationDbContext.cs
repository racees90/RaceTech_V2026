using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customer { get; set; }
        public DbSet<Micrometer> Micrometer { get; set; }
        public DbSet<Micrometer_Calibration> Micrometer_Calibration { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            ConfigureAuditableCustomer(builder);
            ConfigureAuditableMicrometer(builder);
            ConfigureAuditableCalibration(builder);
            ConfigurePostgreSqlDateColumns(builder);
        }

        private void ConfigurePostgreSqlDateColumns(ModelBuilder builder)
        {
            var provider = Database.ProviderName ?? string.Empty;
            if (!provider.Contains("Npgsql", System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Lab dates are calendar values posted from HTML date inputs (Kind=Unspecified).
            // Store them as timestamp without time zone so Npgsql accepts those values.
            builder.Entity<Customer>()
                .Property(e => e.EnrollmentCustomer)
                .HasColumnType("timestamp without time zone");
            builder.Entity<Micrometer>()
                .Property(e => e.EnrollmentMicrometer)
                .HasColumnType("timestamp without time zone");
            builder.Entity<Micrometer_Calibration>()
                .Property(e => e.CalDate)
                .HasColumnType("timestamp without time zone");

            builder.Entity<Customer>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Customer>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer_Calibration>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer_Calibration>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
        }

        private void ConfigureAuditableCustomer(ModelBuilder builder)
        {
            var entity = builder.Entity<Customer>();
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.UpdatedBy).HasMaxLength(256);
            entity.Property(e => e.ClientSyncId).HasMaxLength(64);
            entity.Property(e => e.ConcurrencyStamp).HasMaxLength(64).IsConcurrencyToken();
            ConfigureClientSyncIdIndex(entity.HasIndex(e => e.ClientSyncId).IsUnique());
        }

        private void ConfigureAuditableMicrometer(ModelBuilder builder)
        {
            var entity = builder.Entity<Micrometer>();
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.UpdatedBy).HasMaxLength(256);
            entity.Property(e => e.ClientSyncId).HasMaxLength(64);
            entity.Property(e => e.ConcurrencyStamp).HasMaxLength(64).IsConcurrencyToken();
            ConfigureClientSyncIdIndex(entity.HasIndex(e => e.ClientSyncId).IsUnique());
        }

        private void ConfigureAuditableCalibration(ModelBuilder builder)
        {
            var entity = builder.Entity<Micrometer_Calibration>();
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.UpdatedBy).HasMaxLength(256);
            entity.Property(e => e.ClientSyncId).HasMaxLength(64);
            entity.Property(e => e.ConcurrencyStamp).HasMaxLength(64).IsConcurrencyToken();
            ConfigureClientSyncIdIndex(entity.HasIndex(e => e.ClientSyncId).IsUnique());
        }

        private void ConfigureClientSyncIdIndex(Microsoft.EntityFrameworkCore.Metadata.Builders.IndexBuilder index)
        {
            var provider = Database.ProviderName ?? string.Empty;
            if (provider.Contains("SqlServer", System.StringComparison.OrdinalIgnoreCase))
            {
                index.HasFilter("[ClientSyncId] IS NOT NULL");
            }
            else if (provider.Contains("Npgsql", System.StringComparison.OrdinalIgnoreCase))
            {
                index.HasFilter("\"ClientSyncId\" IS NOT NULL");
            }
            else
            {
                index.HasFilter("ClientSyncId IS NOT NULL");
            }
        }
    }
}
