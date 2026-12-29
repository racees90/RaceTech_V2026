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

        [Required]
        [StringLength(8)]
        [Display(Name = "Calibration Standard")]
        public string CalibrationStandard { get; set; } = "ISO";

        [StringLength(16)]
        [Display(Name = "As Found Pass / Fail")]
        public string AsFoundPassFail { get; set; }

        [StringLength(16)]
        [Display(Name = "As Left Pass / Fail")]
        public string AsLeftPassFail { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Due Date")]
        public DateTime? DueDate { get; set; }

        [StringLength(100)]
        public string SnapshotInstrumentId { get; set; }

        [StringLength(100)]
        public string SnapshotToolType { get; set; }

        [StringLength(100)]
        public string SnapshotSerial { get; set; }

        [StringLength(100)]
        public string SnapshotModel { get; set; }

        [StringLength(100)]
        public string SnapshotRange { get; set; }

        [StringLength(100)]
        public string SnapshotDimension { get; set; }

        [StringLength(32)]
        public string SnapshotUnit { get; set; }

        [StringLength(200)]
        public string SnapshotCustomerName { get; set; }

        public bool InstrumentRetired { get; set; }

        [Display(Name = "Uncertainty Model")]
        public int? UncertaintyModelID { get; set; }

        [StringLength(200)]
        public string SnapshotUncertaintyModelName { get; set; }

        public double? SnapshotCoverageFactor { get; set; }

        public double? SnapshotExpandedUncertainty { get; set; }

        public virtual UncertaintyModel UncertaintyModel { get; set; }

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
