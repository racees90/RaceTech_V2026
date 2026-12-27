using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace RaceTech.Models
{
    public class Micrometer
    {

        [Key]
        [Display(Name = "Micrometer ID")]
        public string MicrometerID { get; set; }

        [Display(Name = "Serial")]
        public string Serial { get; set; }

        [Display(Name = "Range")]
        public string Range { get; set; }

        [Display(Name = "Scale Division")]
        public float Scale_Div { get; set; }

        [Display(Name = "Calibration Frecuency Range")]
        public int CalFrecuency { get; set; }

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Enrollment date ")]
        public DateTime EnrollmentMicrometer { get; set; }

        public virtual ICollection<Micrometer_Calibration> Micrometer_Calibrations { get; set; }



    }
}
