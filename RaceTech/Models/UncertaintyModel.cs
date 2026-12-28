using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class UncertaintyModel : IAuditableRecord
    {
        [Key]
        public int UncertaintyModelID { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a dimension.")]
        public int DimensionID { get; set; }

        [Required]
        [StringLength(32)]
        public string Unit { get; set; }

        [Range(0.1, 10)]
        [Display(Name = "Coverage Factor k")]
        public double CoverageFactor { get; set; } = 2.0;

        [Display(Name = "Include Type A Repeatability")]
        public bool IncludeTypeA { get; set; } = true;

        [StringLength(1000)]
        public string Notes { get; set; }

        public bool IsActive { get; set; } = true;

        [StringLength(256)]
        public string CreatedBy { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        [StringLength(256)]
        public string UpdatedBy { get; set; }

        public DateTime UpdatedAtUtc { get; set; }

        [StringLength(64)]
        public string ClientSyncId { get; set; }

        [StringLength(64)]
        public string ConcurrencyStamp { get; set; }

        public virtual Dimension Dimension { get; set; }
        public virtual ICollection<UncertaintyContributor> Contributors { get; set; }
    }
}
