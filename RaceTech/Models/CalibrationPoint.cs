using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class CalibrationPoint
    {
        [Key]
        public int CalibrationPointID { get; set; }

        public int InstrumentCalibrationID { get; set; }

        [Display(Name = "Point")]
        public int PointNumber { get; set; }

        public double Nominal { get; set; }

        public double Reading1 { get; set; }

        public double? Reading2 { get; set; }

        public double? Reading3 { get; set; }

        [Display(Name = "As Found")]
        public double? AsFoundReading { get; set; }

        [Display(Name = "As Left")]
        public double? AsLeftReading { get; set; }

        public double Mean { get; set; }

        [Display(Name = "Error")]
        public double Error { get; set; }

        public double Uncertainty { get; set; }

        [StringLength(16)]
        public string PassFail { get; set; }

        [StringLength(16)]
        public string AsFoundPassFail { get; set; }

        [StringLength(16)]
        public string AsLeftPassFail { get; set; }

        public double AsFoundError { get; set; }

        public double AsLeftError { get; set; }

        public virtual InstrumentCalibration Calibration { get; set; }
    }
}
