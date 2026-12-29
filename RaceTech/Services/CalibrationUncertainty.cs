using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;

namespace RaceTech.Services
{
    public sealed class CalibrationUncertaintySelection
    {
        public UncertaintyModel Model { get; set; }
        public List<UncertaintyContributor> Contributors { get; set; } = new List<UncertaintyContributor>();
        public double Resolution { get; set; }
        public string MethodName { get; set; }
        public double CoverageFactor { get; set; } = 2.0;
    }

    public static class CalibrationUncertainty
    {
        public static async Task<CalibrationUncertaintySelection> ResolveAsync(
            ApplicationDbContext context,
            Instrument instrument,
            string standard,
            int? uncertaintyModelId)
        {
            var selection = new CalibrationUncertaintySelection
            {
                Resolution = instrument?.Resolution ?? 0,
                MethodName = GumUncertaintyMath.BuiltInMethodName,
                CoverageFactor = 2.0
            };

            if (CalibrationStandards.IsUsa(standard) || !uncertaintyModelId.HasValue || uncertaintyModelId.Value <= 0)
            {
                return selection;
            }

            var model = await context.UncertaintyModel
                .AsNoTracking()
                .Include(m => m.Contributors)
                .FirstOrDefaultAsync(m => m.UncertaintyModelID == uncertaintyModelId.Value && m.IsActive)
                .ConfigureAwait(false);
            if (model == null)
            {
                return selection;
            }

            selection.Model = model;
            selection.Contributors = (model.Contributors ?? new List<UncertaintyContributor>()).ToList();
            selection.MethodName = model.Name;
            selection.CoverageFactor = model.CoverageFactor > 0 ? model.CoverageFactor : 2.0;
            return selection;
        }

        public static List<CalibrationPoint> BuildPoints(
            IEnumerable<CalibrationPointInput> inputs,
            double tolerance,
            string standard,
            CalibrationUncertaintySelection selection)
        {
            selection ??= new CalibrationUncertaintySelection();
            return InstrumentCalibrationMath.BuildPoints(
                inputs,
                tolerance,
                standard,
                selection.Resolution,
                selection.Model,
                selection.Contributors);
        }

        public static void ApplyToCalibration(
            InstrumentCalibration calibration,
            string standard,
            CalibrationUncertaintySelection selection,
            IEnumerable<CalibrationPoint> points)
        {
            if (calibration == null)
            {
                return;
            }

            if (CalibrationStandards.IsUsa(standard))
            {
                CalibrationSnapshot.ClearUncertainty(calibration);
                return;
            }

            selection ??= new CalibrationUncertaintySelection();
            calibration.UncertaintyModelID = selection.Model?.UncertaintyModelID;
            var expanded = (points ?? Enumerable.Empty<CalibrationPoint>())
                .Select(p => p.Uncertainty)
                .DefaultIfEmpty(0)
                .Max();
            CalibrationSnapshot.ApplyUncertainty(calibration, selection.MethodName, selection.CoverageFactor, expanded);
        }
    }
}
