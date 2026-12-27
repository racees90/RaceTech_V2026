using RaceTech.Models;
using RaceTech.Services;
using Xunit;

namespace RaceTech.Tests
{
    public class CalibrationMathTests
    {
        [Fact]
        public void PointFiveUsesItsOwnReadings()
        {
            var calibration = new Micrometer_Calibration
            {
                Read10 = 1.0f,
                Read11 = 1.0f,
                Read12 = 1.0f,
                Read13 = 0.100f,
                Read14 = 0.200f,
                Read15 = 0.300f
            };

            var points = CalibrationMath.ComputeAll(calibration);

            Assert.Equal(5, points.Length);
            Assert.Equal(4, points[3].PointNumber);
            Assert.Equal(5, points[4].PointNumber);
            Assert.Equal(0.0, points[3].StandardDeviation);
            Assert.Equal(0.1, points[4].StandardDeviation);
            Assert.Equal(0.2, points[4].Mean);
        }
    }
}
