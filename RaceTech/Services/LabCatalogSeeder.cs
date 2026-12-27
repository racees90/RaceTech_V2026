using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;

namespace RaceTech.Services
{
    public static class LabCatalogSeeder
    {
        public static void Seed(ApplicationDbContext db)
        {
            SeedDimensions(db);
            SeedInstrumentTypes(db);
            BackfillMicrometers(db);
        }

        private static void SeedDimensions(ApplicationDbContext db)
        {
            if (db.Dimension.Any())
            {
                return;
            }

            AddDimension(db, "Dimensional", "Length, diameter, and linear displacement.", "mm, in", "mm", 0.01, "⌀", "#38bdf8");
            AddDimension(db, "Force", "Force, load, and related mechanical effort.", "N, lbf, kgf", "N", 0.5, "N", "#f59e0b");
            AddDimension(db, "Temperature", "Thermal measurement and sensor checks.", "°C, °F, K", "°C", 0.5, "°", "#f472b6");
            db.SaveChanges();
        }

        private static void SeedInstrumentTypes(ApplicationDbContext db)
        {
            if (db.InstrumentType.Any())
            {
                return;
            }

            var dimensional = db.Dimension.FirstOrDefault(d => d.Name == "Dimensional");
            var force = db.Dimension.FirstOrDefault(d => d.Name == "Force");
            var temperature = db.Dimension.FirstOrDefault(d => d.Name == "Temperature");

            if (dimensional != null)
            {
                AddType(db, dimensional.DimensionID, "Micrometer", "Outside, inside, and depth micrometers.");
                AddType(db, dimensional.DimensionID, "Caliper", "Vernier and digital calipers.");
                AddType(db, dimensional.DimensionID, "Ruler", "Steel rules and tape measures.");
                AddType(db, dimensional.DimensionID, "Dial Indicator", "Dial and digital indicators.");
                AddType(db, dimensional.DimensionID, "Height Gauge", "Height gauges and scribers.");
            }

            if (force != null)
            {
                AddType(db, force.DimensionID, "Force Gauge", "Push-pull and compression force gauges.");
                AddType(db, force.DimensionID, "Torque Wrench", "Click, dial, and digital torque tools.");
            }

            if (temperature != null)
            {
                AddType(db, temperature.DimensionID, "Digital Thermometer", "Handheld digital thermometers.");
                AddType(db, temperature.DimensionID, "Thermocouple", "Thermocouple probes and readouts.");
            }

            db.SaveChanges();
        }

        public static void BackfillMicrometers(ApplicationDbContext db)
        {
            var dimensional = db.Dimension.FirstOrDefault(d => d.Name == "Dimensional");
            var micrometerType = db.InstrumentType.FirstOrDefault(t => t.Name == "Micrometer");
            if (dimensional == null || micrometerType == null)
            {
                return;
            }

            var existingIds = db.Instrument.Select(i => i.InstrumentID).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var micrometers = db.Micrometer.AsNoTracking().ToList();
            var added = false;
            foreach (var micrometer in micrometers)
            {
                if (existingIds.Contains(micrometer.MicrometerID))
                {
                    continue;
                }

                var instrument = FromMicrometer(micrometer, dimensional, micrometerType);
                db.Instrument.Add(instrument);
                added = true;
            }

            if (added)
            {
                db.SaveChanges();
            }
        }

        public static Instrument FromMicrometer(Micrometer micrometer, Dimension dimensional, InstrumentType micrometerType)
        {
            var interval = micrometer.CalFrecuency > 0 ? micrometer.CalFrecuency : 12;
            var instrument = new Instrument
            {
                InstrumentID = micrometer.MicrometerID,
                DimensionID = dimensional.DimensionID,
                InstrumentTypeID = micrometerType.InstrumentTypeID,
                Serial = micrometer.Serial,
                Manufacturer = "—",
                Model = "Micrometer",
                Range = micrometer.Range,
                Resolution = micrometer.Scale_Div > 0 ? micrometer.Scale_Div : 0.0001,
                Unit = dimensional.DefaultUnit ?? "mm",
                CalibrationIntervalMonths = interval,
                LastCalibrationDate = micrometer.EnrollmentMicrometer,
                NextDueDate = InstrumentCalibrationMath.ComputeNextDue(micrometer.EnrollmentMicrometer, interval),
                IsActive = true,
                LinkedMicrometerID = micrometer.MicrometerID
            };
            AuditStamp.MarkCreated(instrument, string.IsNullOrWhiteSpace(micrometer.CreatedBy) ? "system" : micrometer.CreatedBy);
            return instrument;
        }

        private static void AddDimension(
            ApplicationDbContext db,
            string name,
            string description,
            string units,
            string defaultUnit,
            double tolerance,
            string icon,
            string color)
        {
            var dimension = new Dimension
            {
                Name = name,
                Description = description,
                Units = units,
                DefaultUnit = defaultUnit,
                DefaultTolerance = tolerance,
                Icon = icon,
                ColorAccent = color,
                IsActive = true
            };
            AuditStamp.MarkCreated(dimension, "system");
            db.Dimension.Add(dimension);
        }

        private static void AddType(ApplicationDbContext db, int dimensionId, string name, string description)
        {
            var type = new InstrumentType
            {
                DimensionID = dimensionId,
                Name = name,
                Description = description,
                IsActive = true
            };
            AuditStamp.MarkCreated(type, "system");
            db.InstrumentType.Add(type);
        }
    }
}
