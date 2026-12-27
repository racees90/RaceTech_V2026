using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class Micrometer : IAuditableRecord
    {
        [Key]
        [Required]
        [StringLength(100)]
        [Display(Name = "Micrometer ID")]
        public string MicrometerID { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Serial")]
        public string Serial { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Range")]
        public string Range { get; set; }

        [Range(0.0000001, float.MaxValue, ErrorMessage = "Scale division must be greater than zero.")]
        [Display(Name = "Scale Division")]
        public float Scale_Div { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Calibration frequency must be at least 1.")]
        [Display(Name = "Calibration Frecuency Range")]
        public int CalFrecuency { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Enrollment date ")]
        public DateTime EnrollmentMicrometer { get; set; }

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
