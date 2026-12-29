using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class InstrumentType : IAuditableRecord
    {
        [Key]
        public int InstrumentTypeID { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a dimension.")]
        [Display(Name = "Dimension")]
        public int DimensionID { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Tool Type")]
        public string Name { get; set; }

        [StringLength(400)]
        public string Description { get; set; }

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

        public virtual Dimension Dimension { get; set; }
        public virtual ICollection<Instrument> Instruments { get; set; }
    }
}
