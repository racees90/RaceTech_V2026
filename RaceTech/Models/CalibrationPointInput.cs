using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class CalibrationPointInput
    {
        public int PointNumber { get; set; }

        [Display(Name = "Nominal")]
        public double Nominal { get; set; }

        [Display(Name = "Reading 1")]
        public double Reading1 { get; set; }

        [Display(Name = "Reading 2")]
        public double? Reading2 { get; set; }

        [Display(Name = "Reading 3")]
        public double? Reading3 { get; set; }

        [Display(Name = "As Found")]
        public double? AsFoundReading { get; set; }

        [Display(Name = "As Left")]
        public double? AsLeftReading { get; set; }
    }
}
