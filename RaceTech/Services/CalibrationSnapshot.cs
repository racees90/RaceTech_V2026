using RaceTech.Models;

namespace RaceTech.Services
{
    public static class CalibrationSnapshot
    {
        public static void Apply(InstrumentCalibration calibration, Instrument instrument, Customer customer, Dimension dimension)
        {
            if (calibration == null)
            {
                return;
            }

            calibration.SnapshotInstrumentId = instrument?.InstrumentID ?? calibration.InstrumentID;
            calibration.SnapshotToolType = instrument?.InstrumentType?.Name ?? calibration.SnapshotToolType;
            calibration.SnapshotSerial = instrument?.Serial ?? calibration.SnapshotSerial;
            calibration.SnapshotModel = instrument?.Model ?? calibration.SnapshotModel;
            calibration.SnapshotRange = instrument?.Range ?? calibration.SnapshotRange;
            calibration.SnapshotDimension = dimension?.Name ?? instrument?.Dimension?.Name ?? calibration.SnapshotDimension;
            calibration.SnapshotUnit = calibration.Unit ?? instrument?.Unit ?? calibration.SnapshotUnit;
            calibration.SnapshotCustomerName = customer?.CustomerName ?? calibration.CustomerName ?? calibration.SnapshotCustomerName;
            calibration.CustomerName = calibration.SnapshotCustomerName ?? calibration.CustomerName;
            calibration.InstrumentRetired = instrument?.IsDeleted == true;
            if (instrument != null)
            {
                calibration.DueDate = InstrumentCalibrationMath.ComputeNextDue(calibration.CalDate, instrument.CalibrationIntervalMonths);
            }
        }

        public static void ApplyUncertainty(
            InstrumentCalibration calibration,
            string methodName,
            double coverageFactor,
            double expandedUncertainty)
        {
            if (calibration == null)
            {
                return;
            }

            calibration.SnapshotUncertaintyModelName = methodName;
            calibration.SnapshotCoverageFactor = coverageFactor;
            calibration.SnapshotExpandedUncertainty = expandedUncertainty;
        }

        public static void ClearUncertainty(InstrumentCalibration calibration)
        {
            if (calibration == null)
            {
                return;
            }

            calibration.UncertaintyModelID = null;
            calibration.SnapshotUncertaintyModelName = null;
            calibration.SnapshotCoverageFactor = null;
            calibration.SnapshotExpandedUncertainty = null;
        }

        public static string InstrumentId(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotInstrumentId, calibration?.InstrumentID, calibration?.Instrument?.InstrumentID);

        public static string ToolType(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotToolType, calibration?.Instrument?.InstrumentType?.Name, "Instrument");

        public static string Serial(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotSerial, calibration?.Instrument?.Serial, "—");

        public static string Model(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotModel, calibration?.Instrument?.Model, "—");

        public static string Range(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotRange, calibration?.Instrument?.Range, "—");

        public static string Dimension(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotDimension, calibration?.Dimension?.Name, "—");

        public static string Unit(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotUnit, calibration?.Unit, calibration?.Instrument?.Unit, "");

        public static string CustomerName(InstrumentCalibration calibration) =>
            First(calibration?.SnapshotCustomerName, calibration?.CustomerName, calibration?.Customer?.CustomerName, "—");

        public static bool IsRetired(InstrumentCalibration calibration) =>
            calibration?.InstrumentRetired == true || calibration?.Instrument?.IsDeleted == true;

        private static string First(params string[] values)
        {
            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return "—";
        }
    }
}
