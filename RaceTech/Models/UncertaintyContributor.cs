using System.ComponentModel.DataAnnotations;

namespace RaceTech.Models
{
    public class UncertaintyContributor
    {
        [Key]
        public int UncertaintyContributorID { get; set; }

        public int UncertaintyModelID { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Contributor")]
        public string Name { get; set; }

        public double Value { get; set; }

        [Required]
        [StringLength(32)]
        public string Distribution { get; set; } = UncertaintyDistributions.Rectangular;

        [Display(Name = "Sensitivity c_i")]
        public double Sensitivity { get; set; } = 1.0;

        public virtual UncertaintyModel Model { get; set; }
    }

    public class UncertaintyContributorInput
    {
        public string Name { get; set; }
        public double Value { get; set; }
        public string Distribution { get; set; } = UncertaintyDistributions.Rectangular;
        public double Sensitivity { get; set; } = 1.0;
    }

    public static class UncertaintyDistributions
    {
        public const string NormalDiv2 = "NormalDiv2";
        public const string NormalDiv1 = "NormalDiv1";
        public const string Rectangular = "Rectangular";
        public const string Triangular = "Triangular";
        public const string UShaped = "UShaped";

        public static readonly (string Id, string Label)[] All =
        {
            (NormalDiv2, "Normal (÷2)"),
            (NormalDiv1, "Normal (÷1)"),
            (Rectangular, "Rectangular (÷√3)"),
            (Triangular, "Triangular (÷√6)"),
            (UShaped, "U-Shaped (÷√2)")
        };
    }
}
