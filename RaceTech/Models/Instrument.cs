using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class Instrument : IAuditableRecord
    {
        [Key]
        [Required]
        [StringLength(100)]
        [Display(Name = "Instrument ID")]
        public string InstrumentID { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a dimension.")]
        [Display(Name = "Dimension")]
        public int DimensionID { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a tool type.")]
        [Display(Name = "Tool Type")]
        public int InstrumentTypeID { get; set; }

        [Display(Name = "Customer")]
        public int? CustomerID { get; set; }

        [Required]
        [StringLength(100)]
        public string Serial { get; set; }

        [StringLength(100)]
        public string Manufacturer { get; set; }

        [StringLength(100)]
        public string Model { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Measurement Range")]
        public string Range { get; set; }

        [Range(0.0000001, double.MaxValue, ErrorMessage = "Resolution must be greater than zero.")]
        public double Resolution { get; set; }

        [Required]
        [StringLength(32)]
        public string Unit { get; set; }

        [Range(1, 120, ErrorMessage = "Calibration interval must be between 1 and 120 months.")]
        [Display(Name = "Calibration Interval (months)")]
        public int CalibrationIntervalMonths { get; set; } = 12;

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Last Calibration")]
        public DateTime? LastCalibrationDate { get; set; }

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Next Due")]
        public DateTime? NextDueDate { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Deleted")]
        public bool IsDeleted { get; set; }

        [Display(Name = "Deleted At (UTC)")]
        public DateTime? DeletedAtUtc { get; set; }

        [StringLength(256)]
        [Display(Name = "Deleted By")]
        public string DeletedBy { get; set; }

        [StringLength(100)]
        [Display(Name = "Linked Micrometer ID")]
        public string LinkedMicrometerID { get; set; }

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

        public virtual Dimension Dimension { get; set; }
        public virtual InstrumentType InstrumentType { get; set; }
        public virtual Customer Customer { get; set; }
        public virtual ICollection<InstrumentCalibration> Calibrations { get; set; }
    }
}
