using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace RaceTech.Models
{
    public class Customer
    {

        [Key]
        public int CustomerID { get; set; }

        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Display(Name = "Customer Address")]
        public string CustomerAddress { get; set; }

        [Display(Name = "Customer Email")]
        public string Email { get; set; }

        [DisplayFormat(DataFormatString = "{0:###-###-####}")]
        public long Mobile { get; set; }

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Enrollment Date ")]
        public DateTime EnrollmentCustomer { get; set; }

        public virtual ICollection<Micrometer_Calibration> Micrometer_Calibrations { get; set; }


    }
}
