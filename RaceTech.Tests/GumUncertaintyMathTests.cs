using System;
using RaceTech.Models;
using RaceTech.Services;
using Xunit;

namespace RaceTech.Tests
{
    public class GumUncertaintyMathTests
    {
        [Theory]
        [InlineData(UncertaintyDistributions.NormalDiv2, 2.0)]
        [InlineData(UncertaintyDistributions.NormalDiv1, 1.0)]
        public void NamedDivisorsMatchDistribution(string distribution, double expected)
        {
            Assert.Equal(expected, GumUncertaintyMath.Divisor(distribution), 10);
        }

        [Fact]
        public void RootDivisorsMatchDistribution()
        {
            Assert.Equal(Math.Sqrt(3.0), GumUncertaintyMath.Divisor(UncertaintyDistributions.Rectangular), 10);
            Assert.Equal(Math.Sqrt(6.0), GumUncertaintyMath.Divisor(UncertaintyDistributions.Triangular), 10);
            Assert.Equal(Math.Sqrt(2.0), GumUncertaintyMath.Divisor(UncertaintyDistributions.UShaped), 10);
        }

        [Fact]
        public void CombinedAndExpandedUncertaintyFollowGumBudget()
        {
            var readings = new[] { 10.00, 10.01, 10.02 };
            var model = new UncertaintyModel
            {
                Name = "Budget",
                CoverageFactor = 2.0,
                IncludeTypeA = true
            };
            var contributors = new[]
            {
                new UncertaintyContributor { Name = "Gauge", Value = 0.00010, Distribution = UncertaintyDistributions.NormalDiv2, Sensitivity = 1.0 },
                new UncertaintyContributor { Name = "Resolution", Value = 0.001, Distribution = UncertaintyDistributions.Rectangular, Sensitivity = 1.0 },
                new UncertaintyContributor { Name = "Thermal", Value = 0.00020, Distribution = UncertaintyDistributions.Triangular, Sensitivity = 1.0 },
                new UncertaintyContributor { Name = "Drift", Value = 0.00015, Distribution = UncertaintyDistributions.UShaped, Sensitivity = 1.2 }
            };

            var result = GumUncertaintyMath.EvaluateModel(readings, model, contributors);
            var uA = GumUncertaintyMath.TypeA(readings);
            var sum = uA * uA;
            foreach (var contributor in contributors)
            {
                var ui = contributor.Sensitivity * contributor.Value / GumUncertaintyMath.Divisor(contributor.Distribution);
                sum += ui * ui;
            }

            var uc = Math.Sqrt(sum);
            Assert.Equal(uc, result.CombinedStandardUncertainty, 10);
            Assert.Equal(2.0 * uc, result.ExpandedUncertainty, 10);
            Assert.Equal("Budget", result.MethodName);
        }

        [Fact]
        public void BuiltInUsesTypeAAndResolution()
        {
            var readings = new[] { 5.000, 5.002, 5.001 };
            var result = GumUncertaintyMath.EvaluateBuiltIn(readings, 0.001);
            var uA = GumUncertaintyMath.TypeA(readings);
            var uB = 0.001 / (2.0 * Math.Sqrt(3.0));
            var uc = Math.Sqrt(uA * uA + uB * uB);
            Assert.Equal(uc, result.CombinedStandardUncertainty, 10);
            Assert.Equal(2.0 * uc, result.ExpandedUncertainty, 10);
        }
    }
}
