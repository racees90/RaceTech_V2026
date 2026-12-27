using System;

namespace RaceTech.Services
{
    public sealed class CalibrationPointStats
    {
        public int PointNumber { get; set; }
        public double Mean { get; set; }
        public double Variance { get; set; }
        public double StandardDeviation { get; set; }
    }

    public static class CalibrationMath
    {
        public static CalibrationPointStats ComputePoint(int pointNumber, float reading1, float reading2, float reading3)
        {
            var values = new[] { (double)reading1, (double)reading2, (double)reading3 };
            var mean = (values[0] + values[1] + values[2]) / 3.0;
            var variance = SampleVariance(values);
            var standardDeviation = Math.Sqrt(variance);

            return new CalibrationPointStats
            {
                PointNumber = pointNumber,
                Mean = Math.Round(mean, 2),
                Variance = Math.Round(variance, 5),
                StandardDeviation = Math.Round(standardDeviation, 5)
            };
        }

        public static CalibrationPointStats[] ComputeAll(Models.Micrometer_Calibration calibration)
        {
            return new[]
            {
                ComputePoint(1, calibration.Read1, calibration.Read2, calibration.Read3),
                ComputePoint(2, calibration.Read4, calibration.Read5, calibration.Read6),
                ComputePoint(3, calibration.Read7, calibration.Read8, calibration.Read9),
                ComputePoint(4, calibration.Read10, calibration.Read11, calibration.Read12),
                ComputePoint(5, calibration.Read13, calibration.Read14, calibration.Read15)
            };
        }

        private static double SampleVariance(double[] values)
        {
            if (values == null || values.Length < 2)
            {
                return 0.0;
            }

            double sum = 0.0;
            foreach (var value in values)
            {
                sum += value;
            }

            var average = sum / values.Length;
            double sumOfSquares = 0.0;
            foreach (var value in values)
            {
                sumOfSquares += Math.Pow(value - average, 2.0);
            }

            return sumOfSquares / (values.Length - 1);
        }
    }
}
