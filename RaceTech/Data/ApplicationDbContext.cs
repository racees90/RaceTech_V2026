using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customer { get; set; }
        public DbSet<Micrometer> Micrometer { get; set; }
        public DbSet<Micrometer_Calibration> Micrometer_Calibration { get; set; }
        public DbSet<Dimension> Dimension { get; set; }
        public DbSet<InstrumentType> InstrumentType { get; set; }
        public DbSet<Instrument> Instrument { get; set; }
        public DbSet<InstrumentCalibration> InstrumentCalibration { get; set; }
        public DbSet<CalibrationPoint> CalibrationPoint { get; set; }
        public DbSet<UncertaintyModel> UncertaintyModel { get; set; }
        public DbSet<UncertaintyContributor> UncertaintyContributor { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            ConfigureAuditableCustomer(builder);
            ConfigureAuditableMicrometer(builder);
            ConfigureAuditableCalibration(builder);
            ConfigureCatalog(builder);
            builder.Entity<ApplicationUser>().Property(e => e.LinkedCustomerId);
            ConfigurePostgreSqlDateColumns(builder);
        }

        private void ConfigureCatalog(ModelBuilder builder)
        {
            var dimension = builder.Entity<Dimension>();
            dimension.HasIndex(e => e.Name).IsUnique();
            ConfigureAuditable(dimension);
            dimension.Property(e => e.Name).HasMaxLength(100);
            dimension.Property(e => e.DefaultUnit).HasMaxLength(32);
            dimension.Property(e => e.ColorAccent).HasMaxLength(16);

            var type = builder.Entity<InstrumentType>();
            type.HasIndex(e => new { e.DimensionID, e.Name }).IsUnique();
            ConfigureAuditable(type);
            type.HasOne(e => e.Dimension)
                .WithMany(d => d.InstrumentTypes)
                .HasForeignKey(e => e.DimensionID)
                .OnDelete(DeleteBehavior.Restrict);

            var instrument = builder.Entity<Instrument>();
            ConfigureAuditable(instrument);
            instrument.HasOne(e => e.Dimension)
                .WithMany(d => d.Instruments)
                .HasForeignKey(e => e.DimensionID)
                .OnDelete(DeleteBehavior.Restrict);
            instrument.HasOne(e => e.InstrumentType)
                .WithMany(t => t.Instruments)
                .HasForeignKey(e => e.InstrumentTypeID)
                .OnDelete(DeleteBehavior.Restrict);
            instrument.HasOne(e => e.Customer)
                .WithMany()
                .HasForeignKey(e => e.CustomerID)
                .OnDelete(DeleteBehavior.SetNull);

            var calibration = builder.Entity<InstrumentCalibration>();
            ConfigureAuditable(calibration);
            calibration.HasOne(e => e.Instrument)
                .WithMany(i => i.Calibrations)
                .HasForeignKey(e => e.InstrumentID)
                .OnDelete(DeleteBehavior.Restrict);
            calibration.HasOne(e => e.Customer)
                .WithMany()
                .HasForeignKey(e => e.CustomerID)
                .OnDelete(DeleteBehavior.Restrict);
            calibration.HasOne(e => e.Dimension)
                .WithMany()
                .HasForeignKey(e => e.DimensionID)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CalibrationPoint>()
                .HasOne(e => e.Calibration)
                .WithMany(c => c.Points)
                .HasForeignKey(e => e.InstrumentCalibrationID)
                .OnDelete(DeleteBehavior.Cascade);

            var uncertainty = builder.Entity<UncertaintyModel>();
            ConfigureAuditable(uncertainty);
            uncertainty.HasIndex(e => e.Name).IsUnique();
            uncertainty.HasOne(e => e.Dimension)
                .WithMany()
                .HasForeignKey(e => e.DimensionID)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<UncertaintyContributor>()
                .HasOne(e => e.Model)
                .WithMany(m => m.Contributors)
                .HasForeignKey(e => e.UncertaintyModelID)
                .OnDelete(DeleteBehavior.Cascade);

            calibration.HasOne(e => e.UncertaintyModel)
                .WithMany()
                .HasForeignKey(e => e.UncertaintyModelID)
                .OnDelete(DeleteBehavior.SetNull);
        }

        private void ConfigurePostgreSqlDateColumns(ModelBuilder builder)
        {
            var provider = Database.ProviderName ?? string.Empty;
            if (!provider.Contains("Npgsql", System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            builder.Entity<Customer>()
                .Property(e => e.EnrollmentCustomer)
                .HasColumnType("timestamp without time zone");
            builder.Entity<Micrometer>()
                .Property(e => e.EnrollmentMicrometer)
                .HasColumnType("timestamp without time zone");
            builder.Entity<Micrometer_Calibration>()
                .Property(e => e.CalDate)
                .HasColumnType("timestamp without time zone");
            builder.Entity<Instrument>()
                .Property(e => e.LastCalibrationDate)
                .HasColumnType("timestamp without time zone");
            builder.Entity<Instrument>()
                .Property(e => e.NextDueDate)
                .HasColumnType("timestamp without time zone");
            builder.Entity<InstrumentCalibration>()
                .Property(e => e.CalDate)
                .HasColumnType("timestamp without time zone");
            builder.Entity<InstrumentCalibration>()
                .Property(e => e.DueDate)
                .HasColumnType("timestamp without time zone");
            builder.Entity<Instrument>()
                .Property(e => e.DeletedAtUtc)
                .HasColumnType("timestamp with time zone");

            builder.Entity<Customer>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Customer>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer_Calibration>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Micrometer_Calibration>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Dimension>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Dimension>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<InstrumentType>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<InstrumentType>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Instrument>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<Instrument>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<InstrumentCalibration>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<InstrumentCalibration>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<UncertaintyModel>().Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            builder.Entity<UncertaintyModel>().Property(e => e.UpdatedAtUtc).HasColumnType("timestamp with time zone");
        }

        private void ConfigureAuditableCustomer(ModelBuilder builder)
        {
            ConfigureAuditable(builder.Entity<Customer>());
        }

        private void ConfigureAuditableMicrometer(ModelBuilder builder)
        {
            ConfigureAuditable(builder.Entity<Micrometer>());
        }

        private void ConfigureAuditableCalibration(ModelBuilder builder)
        {
            ConfigureAuditable(builder.Entity<Micrometer_Calibration>());
        }

        private void ConfigureAuditable<TEntity>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> entity)
            where TEntity : class, IAuditableRecord
        {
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
