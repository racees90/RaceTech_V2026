using System;
using System.Collections.Generic;
using System.Linq;
using RaceTech.Models;

namespace RaceTech.Services
{
    public sealed class GumUncertaintyResult
    {
        public double TypeA { get; set; }
        public double CombinedStandardUncertainty { get; set; }
        public double ExpandedUncertainty { get; set; }
        public double CoverageFactor { get; set; }
        public string MethodName { get; set; }
    }

    public static class GumUncertaintyMath
    {
        public const string BuiltInMethodName = "Built-in Standard ISO Calculation";

        public static double Divisor(string distribution)
        {
            if (string.Equals(distribution, UncertaintyDistributions.NormalDiv2, StringComparison.OrdinalIgnoreCase))
            {
                return 2.0;
            }

            if (string.Equals(distribution, UncertaintyDistributions.NormalDiv1, StringComparison.OrdinalIgnoreCase))
            {
                return 1.0;
            }

            if (string.Equals(distribution, UncertaintyDistributions.Triangular, StringComparison.OrdinalIgnoreCase))
            {
                return Math.Sqrt(6.0);
            }

            if (string.Equals(distribution, UncertaintyDistributions.UShaped, StringComparison.OrdinalIgnoreCase))
            {
                return Math.Sqrt(2.0);
            }

            return Math.Sqrt(3.0);
        }

        public static double TypeA(IReadOnlyList<double> readings)
        {
            if (readings == null || readings.Count < 2)
            {
                return 0.0;
            }

            return SampleStdDev(readings) / Math.Sqrt(readings.Count);
        }

        public static double TypeBResolution(double resolution)
        {
            if (resolution <= 0)
            {
                return 0.0;
            }

            return resolution / (2.0 * Math.Sqrt(3.0));
        }

        public static GumUncertaintyResult EvaluateBuiltIn(IReadOnlyList<double> readings, double resolution)
        {
            var uA = TypeA(readings);
            var uB = TypeBResolution(resolution);
            var uc = Math.Sqrt(uA * uA + uB * uB);
            return new GumUncertaintyResult
            {
                TypeA = uA,
                CombinedStandardUncertainty = uc,
                ExpandedUncertainty = 2.0 * uc,
                CoverageFactor = 2.0,
                MethodName = BuiltInMethodName
            };
        }

        public static GumUncertaintyResult EvaluateModel(
            IReadOnlyList<double> readings,
            UncertaintyModel model,
            IEnumerable<UncertaintyContributor> contributors)
        {
            var uA = model != null && model.IncludeTypeA ? TypeA(readings) : 0.0;
            double sumSquares = uA * uA;
            foreach (var contributor in contributors ?? Enumerable.Empty<UncertaintyContributor>())
            {
                if (contributor == null)
                {
                    continue;
                }

                var divisor = Divisor(contributor.Distribution);
                var ui = contributor.Sensitivity * contributor.Value / divisor;
                sumSquares += ui * ui;
            }

            var k = model?.CoverageFactor > 0 ? model.CoverageFactor : 2.0;
            var uc = Math.Sqrt(sumSquares);
            return new GumUncertaintyResult
            {
                TypeA = uA,
                CombinedStandardUncertainty = uc,
                ExpandedUncertainty = k * uc,
                CoverageFactor = k,
                MethodName = model?.Name ?? BuiltInMethodName
            };
        }

        public static double SampleStdDev(IReadOnlyList<double> values)
        {
            if (values == null || values.Count < 2)
            {
                return 0.0;
            }

            var average = values.Average();
            var sumOfSquares = values.Sum(value => Math.Pow(value - average, 2.0));
            return Math.Sqrt(sumOfSquares / (values.Count - 1));
        }
    }
}
