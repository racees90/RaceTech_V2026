using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class InstrumentCalibration : IAuditableRecord
    {
        [Key]
        public int ID { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Instrument")]
        public string InstrumentID { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a valid customer.")]
        [Display(Name = "Customer")]
        public int CustomerID { get; set; }

        [Display(Name = "Dimension")]
        public int DimensionID { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Calibration Date")]
        public DateTime CalDate { get; set; }

        [StringLength(32)]
        public string Unit { get; set; }

        [Display(Name = "Tolerance (±)")]
        public double Tolerance { get; set; }

        [StringLength(16)]
        [Display(Name = "Pass / Fail")]
        public string PassFail { get; set; }

        [StringLength(256)]
        public string Technician { get; set; }

        [StringLength(1000)]
        public string Notes { get; set; }

        [StringLength(200)]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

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

        public virtual Instrument Instrument { get; set; }
        public virtual Customer Customer { get; set; }
        public virtual Dimension Dimension { get; set; }
        public virtual ICollection<CalibrationPoint> Points { get; set; }
    }
}
