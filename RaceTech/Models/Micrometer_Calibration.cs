using System;
using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class Micrometer_Calibration : IAuditableRecord
    {
        [Key]
        public int ID { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a valid customer.")]
        [Display(Name = "Customer ID")]
        public int CustomerID { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Micrometer ID")]
        public string MicrometerID { get; set; }

        [StringLength(200)]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Display(Name = "Ref. Standard One")]
        public float DimP1 { get; set; }

        [Display(Name = "Ref. Standard Two")]
        public float DimP2 { get; set; }

        [Display(Name = "Ref. Standard Three")]
        public float DimP3 { get; set; }

        [Display(Name = "Ref. Standard Four")]
        public float DimP4 { get; set; }

        [Display(Name = "Ref. Standard Five")]
        public float DimP5 { get; set; }

        [Display(Name = "Reading 1")]
        public float Read1 { get; set; }

        [Display(Name = "Reading 2")]
        public float Read2 { get; set; }

        [Display(Name = "Reading 3")]
        public float Read3 { get; set; }

        [Display(Name = "Reading 4")]
        public float Read4 { get; set; }

        [Display(Name = "Reading 5")]
        public float Read5 { get; set; }

        [Display(Name = "Reading 6")]
        public float Read6 { get; set; }

        [Display(Name = "Reading 7")]
        public float Read7 { get; set; }

        [Display(Name = "Reading 8")]
        public float Read8 { get; set; }

        [Display(Name = "Reading 9")]
        public float Read9 { get; set; }

        [Display(Name = "Reading 10")]
        public float Read10 { get; set; }

        [Display(Name = "Reading 11")]
        public float Read11 { get; set; }

        [Display(Name = "Reading 12")]
        public float Read12 { get; set; }

        [Display(Name = "Reading 13")]
        public float Read13 { get; set; }

        [Display(Name = "Reading 14")]
        public float Read14 { get; set; }

        [Display(Name = "Reading 15")]
        public float Read15 { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Calibration Date ")]
        public DateTime CalDate { get; set; }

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

        public virtual Customer Customer { get; set; }
        public virtual Micrometer Micrometer { get; set; }
    }
}
