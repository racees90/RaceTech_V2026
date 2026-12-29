using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;

namespace RaceTech.Services
{
    public class DashboardService
    {
        private readonly ApplicationDbContext _context;

        public DashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        public Task<DashboardSnapshot> LoadAsync()
        {
            return LoadAsync(null, null);
        }

        public async Task<DashboardSnapshot> LoadAsync(LabAccess access, LabAccessService accessService)
        {
            var today = DateTime.Today;
            var instrumentQuery = _context.Instrument
                .AsNoTracking()
                .Include(i => i.Dimension)
                .Where(i => i.IsActive && !i.IsDeleted);
            if (access != null && accessService != null)
            {
                instrumentQuery = accessService.ScopeInstruments(instrumentQuery, access);
            }

            var instruments = await instrumentQuery
                .ToListAsync()
                .ConfigureAwait(false);

            var dimensions = await _context.Dimension
                .AsNoTracking()
                .Where(d => d.IsActive)
                .OrderBy(d => d.Name)
                .ToListAsync()
                .ConfigureAwait(false);

            var instrumentCalQuery = _context.InstrumentCalibration
                .AsNoTracking()
                .Include(c => c.Instrument)
                .Include(c => c.Dimension)
                .Include(c => c.Customer)
                .AsQueryable();
            var micrometerCalQuery = _context.Micrometer_Calibration
                .AsNoTracking()
                .Include(c => c.Customer)
                .AsQueryable();
            var customerQuery = _context.Customer.AsNoTracking().AsQueryable();
            if (access != null && accessService != null)
            {
                instrumentCalQuery = accessService.ScopeInstrumentCalibrations(instrumentCalQuery, access);
                micrometerCalQuery = accessService.ScopeMicrometerCalibrations(micrometerCalQuery, access);
                customerQuery = accessService.ScopeCustomers(customerQuery, access);
            }

            var instrumentCals = await instrumentCalQuery
                .OrderByDescending(c => c.CalDate)
                .ThenByDescending(c => c.ID)
                .ToListAsync()
                .ConfigureAwait(false);

            var micrometerCals = await micrometerCalQuery
                .OrderByDescending(c => c.CalDate)
                .ThenByDescending(c => c.ID)
                .ToListAsync()
                .ConfigureAwait(false);

            var snapshot = new DashboardSnapshot
            {
                TotalInstruments = instruments.Count,
                ActiveDimensions = dimensions.Count,
                TotalCustomers = await customerQuery.CountAsync().ConfigureAwait(false),
                CalibrationsCompleted = instrumentCals.Count + micrometerCals.Count
            };

            foreach (var instrument in instruments)
            {
                var status = InstrumentCalibrationMath.DueStatus(instrument.NextDueDate, today);
                if (status == "Overdue")
                {
                    snapshot.OverdueInstruments++;
                }
                else if (status == "Due Soon")
                {
                    snapshot.DueSoonInstruments++;
                }
            }

            var decided = instrumentCals.Where(c => !string.IsNullOrWhiteSpace(c.PassFail)).ToList();
            if (decided.Count > 0)
            {
                var passed = decided.Count(c => string.Equals(c.PassFail, "Pass", StringComparison.OrdinalIgnoreCase));
                snapshot.OverallPassRate = Math.Round(100.0 * passed / decided.Count, 1);
            }

            snapshot.InstrumentsByDimension = dimensions
                .Select(d => new NamedCount
                {
                    Name = d.Name,
                    Count = instruments.Count(i => i.DimensionID == d.DimensionID),
                    Color = string.IsNullOrWhiteSpace(d.ColorAccent) ? "#5eead4" : d.ColorAccent
                })
                .ToList();

            snapshot.CalibrationsByDimension = dimensions
                .Select(d => new NamedCount
                {
                    Name = d.Name,
                    Count = instrumentCals.Count(c => c.DimensionID == d.DimensionID)
                        + (string.Equals(d.Name, "Dimensional", StringComparison.OrdinalIgnoreCase) ? micrometerCals.Count : 0),
                    Color = string.IsNullOrWhiteSpace(d.ColorAccent) ? "#5eead4" : d.ColorAccent
                })
                .ToList();

            snapshot.PassFailDistribution = new List<NamedCount>
            {
                new NamedCount { Name = "Pass", Count = decided.Count(c => string.Equals(c.PassFail, "Pass", StringComparison.OrdinalIgnoreCase)), Color = "#34d399" },
                new NamedCount { Name = "Fail", Count = decided.Count(c => string.Equals(c.PassFail, "Fail", StringComparison.OrdinalIgnoreCase)), Color = "#f87171" }
            };

            snapshot.DueStatusDistribution = new List<NamedCount>
            {
                new NamedCount { Name = "Current", Count = instruments.Count(i => InstrumentCalibrationMath.DueStatus(i.NextDueDate, today) == "Current"), Color = "#34d399" },
                new NamedCount { Name = "Due Soon", Count = snapshot.DueSoonInstruments, Color = "#fbbf24" },
                new NamedCount { Name = "Overdue", Count = snapshot.OverdueInstruments, Color = "#f87171" },
                new NamedCount { Name = "Unknown", Count = instruments.Count(i => InstrumentCalibrationMath.DueStatus(i.NextDueDate, today) == "Unknown"), Color = "#94a3b8" }
            };

            var recent = new List<DashboardActivityItem>();
            recent.AddRange(instrumentCals.Take(8).Select(c => new DashboardActivityItem
            {
                Kind = "Instrument",
                Title = (c.Instrument?.InstrumentID ?? c.InstrumentID) + " · " + (c.Dimension?.Name ?? "Calibration"),
                Subtitle = c.Customer?.CustomerName ?? c.CustomerName ?? "Customer",
                Date = c.CalDate,
                PassFail = c.PassFail,
                Url = "/Shared/Calibration_Data/Details?id=" + c.ID,
                CreatedBy = c.CreatedBy
            }));
            recent.AddRange(micrometerCals.Take(8).Select(c => new DashboardActivityItem
            {
                Kind = "Micrometer",
                Title = (c.MicrometerID ?? "Micrometer") + " · Dimensional",
                Subtitle = c.Customer?.CustomerName ?? c.CustomerName ?? "Customer",
                Date = c.CalDate,
                PassFail = "Recorded",
                Url = "/Shared/Micrometer_Calibration_Data/Details?id=" + c.ID,
                CreatedBy = c.CreatedBy
            }));

            snapshot.RecentCalibrations = recent
                .OrderByDescending(item => item.Date)
                .Take(8)
                .ToList();

            return snapshot;
        }
    }
}
