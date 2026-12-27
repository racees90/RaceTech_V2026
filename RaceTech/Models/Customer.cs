using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class Customer : IAuditableRecord
    {
        [Key]
        public int CustomerID { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required]
        [StringLength(400)]
        [Display(Name = "Customer Address")]
        public string CustomerAddress { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(256)]
        [Display(Name = "Customer Email")]
        public string Email { get; set; }

        [Range(1, long.MaxValue, ErrorMessage = "Enter a valid mobile number.")]
        [DisplayFormat(DataFormatString = "{0:###-###-####}")]
        public long Mobile { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Enrollment Date ")]
        public DateTime EnrollmentCustomer { get; set; }

        [StringLength(256)]
        [Display(Name = "Created By")]
        public string CreatedBy { get; set; }

        [Display(Name = "Created At (UTC)")]
        public DateTime CreatedAtUtc { get; set; }

        [StringLength(256)]
        [Display(Name = "Updated By")]
        public string UpdatedBy { get; set; }

        [Display(Name = "Updated At (UTC)")]
        public DateTime UpdatedAtUtc { get; set; }

        [StringLength(64)]
        public string ClientSyncId { get; set; }

        [StringLength(64)]
        public string ConcurrencyStamp { get; set; }

        public virtual ICollection<Micrometer_Calibration> Micrometer_Calibrations { get; set; }
    }
}
