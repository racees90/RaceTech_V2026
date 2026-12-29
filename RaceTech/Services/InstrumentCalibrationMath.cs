using System;
using System.Collections.Generic;
using System.Linq;
using RaceTech.Models;

namespace RaceTech.Services
{
    public sealed class InstrumentPointResult
    {
        public int PointNumber { get; set; }
        public double Nominal { get; set; }
        public double Mean { get; set; }
        public double Error { get; set; }
        public double Uncertainty { get; set; }
        public string PassFail { get; set; }
    }

    public static class InstrumentCalibrationMath
    {
        public static InstrumentPointResult EvaluatePoint(
            CalibrationPointInput input,
            double tolerance,
            double resolution = 0,
            UncertaintyModel model = null,
            IEnumerable<UncertaintyContributor> contributors = null)
        {
            var readings = CollectReadings(input);
            var mean = readings.Average();
            var gum = model == null
                ? GumUncertaintyMath.EvaluateBuiltIn(readings, resolution)
                : GumUncertaintyMath.EvaluateModel(readings, model, contributors);
            var uncertainty = gum.ExpandedUncertainty;
            var error = mean - input.Nominal;
            var pass = Math.Abs(error) <= Math.Abs(tolerance) + 1e-12;

            return new InstrumentPointResult
            {
                PointNumber = input.PointNumber,
                Nominal = input.Nominal,
                Mean = Math.Round(mean, 6),
                Error = Math.Round(error, 6),
                Uncertainty = Math.Round(uncertainty, 6),
                PassFail = pass ? "Pass" : "Fail"
            };
        }

        public static List<CalibrationPoint> BuildPoints(
            IEnumerable<CalibrationPointInput> inputs,
            double tolerance,
            string standard = CalibrationStandards.Iso,
            double resolution = 0,
            UncertaintyModel model = null,
            IEnumerable<UncertaintyContributor> contributors = null)
        {
            return CalibrationStandards.IsUsa(standard)
                ? BuildUsaPoints(inputs, tolerance)
                : BuildIsoPoints(inputs, tolerance, resolution, model, contributors);
        }

        public static string OverallPassFail(IEnumerable<CalibrationPoint> points, string standard = CalibrationStandards.Iso)
        {
            var list = (points ?? Enumerable.Empty<CalibrationPoint>()).ToList();
            if (list.Count == 0)
            {
                return "Fail";
            }

            if (CalibrationStandards.IsUsa(standard))
            {
                return list.All(p => string.Equals(p.AsLeftPassFail, "Pass", StringComparison.OrdinalIgnoreCase))
                    ? "Pass"
                    : "Fail";
            }

            return list.All(p => string.Equals(p.PassFail, "Pass", StringComparison.OrdinalIgnoreCase))
                ? "Pass"
                : "Fail";
        }

        public static string OverallAsFound(IEnumerable<CalibrationPoint> points)
        {
            var list = (points ?? Enumerable.Empty<CalibrationPoint>()).ToList();
            if (list.Count == 0)
            {
                return "Fail";
            }

            return list.All(p => string.Equals(p.AsFoundPassFail, "Pass", StringComparison.OrdinalIgnoreCase))
                ? "Pass"
                : "Fail";
        }

        public static string OverallAsLeft(IEnumerable<CalibrationPoint> points)
        {
            return OverallPassFail(points, CalibrationStandards.Usa);
        }

        private static List<CalibrationPoint> BuildIsoPoints(
            IEnumerable<CalibrationPointInput> inputs,
            double tolerance,
            double resolution,
            UncertaintyModel model,
            IEnumerable<UncertaintyContributor> contributors)
        {
            var points = new List<CalibrationPoint>();
            var number = 1;
            foreach (var input in inputs ?? Enumerable.Empty<CalibrationPointInput>())
            {
                if (input == null)
                {
                    continue;
                }

                input.PointNumber = input.PointNumber > 0 ? input.PointNumber : number;
                var result = EvaluatePoint(input, tolerance, resolution, model, contributors);
                points.Add(new CalibrationPoint
                {
                    PointNumber = result.PointNumber,
                    Nominal = input.Nominal,
                    Reading1 = input.Reading1,
                    Reading2 = input.Reading2,
                    Reading3 = input.Reading3,
                    Mean = result.Mean,
                    Error = result.Error,
                    Uncertainty = result.Uncertainty,
                    PassFail = result.PassFail
                });
                number++;
            }

            return points;
        }

        private static List<CalibrationPoint> BuildUsaPoints(IEnumerable<CalibrationPointInput> inputs, double tolerance)
        {
            var points = new List<CalibrationPoint>();
            var number = 1;
            foreach (var input in inputs ?? Enumerable.Empty<CalibrationPointInput>())
            {
                if (input == null)
                {
                    continue;
                }

                input.PointNumber = input.PointNumber > 0 ? input.PointNumber : number;
                var asFound = input.AsFoundReading ?? input.Reading1;
                var asLeft = input.AsLeftReading ?? asFound;
                var asFoundError = asFound - input.Nominal;
                var asLeftError = asLeft - input.Nominal;
                var asFoundPass = Math.Abs(asFoundError) <= Math.Abs(tolerance) + 1e-12;
                var asLeftPass = Math.Abs(asLeftError) <= Math.Abs(tolerance) + 1e-12;

                points.Add(new CalibrationPoint
                {
                    PointNumber = input.PointNumber,
                    Nominal = input.Nominal,
                    Reading1 = asFound,
                    AsFoundReading = asFound,
                    AsLeftReading = asLeft,
                    Mean = Math.Round(asLeft, 6),
                    Error = Math.Round(asLeftError, 6),
                    Uncertainty = 0,
                    AsFoundError = Math.Round(asFoundError, 6),
                    AsLeftError = Math.Round(asLeftError, 6),
                    AsFoundPassFail = asFoundPass ? "Pass" : "Fail",
                    AsLeftPassFail = asLeftPass ? "Pass" : "Fail",
                    PassFail = asLeftPass ? "Pass" : "Fail"
                });
                number++;
            }

            return points;
        }

        public static DateTime ComputeNextDue(DateTime calDate, int intervalMonths)
        {
            var months = intervalMonths < 1 ? 12 : intervalMonths;
            return calDate.Date.AddMonths(months);
        }

        public static string DueStatus(DateTime? nextDue, DateTime today)
        {
            if (!nextDue.HasValue)
            {
                return "Unknown";
            }

            var due = nextDue.Value.Date;
            if (due < today.Date)
            {
                return "Overdue";
            }

            if (due <= today.Date.AddDays(30))
            {
                return "Due Soon";
            }

            return "Current";
        }

        private static List<double> CollectReadings(CalibrationPointInput input)
        {
            var readings = new List<double> { input.Reading1 };
            if (input.Reading2.HasValue)
            {
                readings.Add(input.Reading2.Value);
            }

            if (input.Reading3.HasValue)
            {
                readings.Add(input.Reading3.Value);
            }

            return readings;
        }
    }
}
