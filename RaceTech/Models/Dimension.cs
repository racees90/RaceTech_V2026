using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class Dimension : IAuditableRecord
    {
        [Key]
        public int DimensionID { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Dimension")]
        public string Name { get; set; }

        [StringLength(400)]
        public string Description { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Units")]
        public string Units { get; set; }

        [Required]
        [StringLength(32)]
        [Display(Name = "Default Unit")]
        public string DefaultUnit { get; set; }

        [Display(Name = "Default Tolerance")]
        public double DefaultTolerance { get; set; }

        [StringLength(16)]
        public string Icon { get; set; }

        [StringLength(16)]
        [Display(Name = "Color Accent")]
        public string ColorAccent { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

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

        public virtual ICollection<InstrumentType> InstrumentTypes { get; set; }
        public virtual ICollection<Instrument> Instruments { get; set; }
    }
}
