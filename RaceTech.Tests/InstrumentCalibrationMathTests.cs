using System;
using RaceTech.Models;
using RaceTech.Services;
using Xunit;

namespace RaceTech.Tests
{
    public class InstrumentCalibrationMathTests
    {
        [Fact]
        public void PassWhenMeanErrorIsWithinTolerance()
        {
            var result = InstrumentCalibrationMath.EvaluatePoint(new CalibrationPointInput
            {
                PointNumber = 1,
                Nominal = 10.0,
                Reading1 = 10.01,
                Reading2 = 10.00,
                Reading3 = 9.99
            }, 0.05);

            Assert.Equal("Pass", result.PassFail);
            Assert.Equal(10.0, result.Mean, 5);
            Assert.Equal(0.0, result.Error, 5);
            Assert.True(result.Uncertainty > 0);
        }

        [Fact]
        public void FailWhenMeanErrorExceedsTolerance()
        {
            var result = InstrumentCalibrationMath.EvaluatePoint(new CalibrationPointInput
            {
                PointNumber = 2,
                Nominal = 5.0,
                Reading1 = 5.4,
                Reading2 = 5.4,
                Reading3 = 5.4
            }, 0.1);

            Assert.Equal("Fail", result.PassFail);
            Assert.Equal(0.4, result.Error, 5);
            Assert.Equal(0.0, result.Uncertainty, 5);
        }

        [Fact]
        public void OverallPassRequiresEveryPointToPass()
        {
            var points = InstrumentCalibrationMath.BuildPoints(new[]
            {
                new CalibrationPointInput { PointNumber = 1, Nominal = 1, Reading1 = 1.0, Reading2 = 1.0, Reading3 = 1.0 },
                new CalibrationPointInput { PointNumber = 2, Nominal = 2, Reading1 = 2.5, Reading2 = 2.5, Reading3 = 2.5 }
            }, 0.05);

            Assert.Equal("Fail", InstrumentCalibrationMath.OverallPassFail(points));
        }

        [Fact]
        public void DueStatusFlagsOverdueAndDueSoon()
        {
            var today = new DateTime(2026, 12, 27);
            Assert.Equal("Overdue", InstrumentCalibrationMath.DueStatus(today.AddDays(-1), today));
            Assert.Equal("Due Soon", InstrumentCalibrationMath.DueStatus(today.AddDays(10), today));
            Assert.Equal("Current", InstrumentCalibrationMath.DueStatus(today.AddDays(45), today));
        }
    }
}
