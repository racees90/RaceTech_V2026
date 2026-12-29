using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.UncertaintyModel_Data
{
    [Authorize(Roles = "Admin,Technician")]
    public class CreateModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public CreateModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public UncertaintyModel UncertaintyModel { get; set; }

        [BindProperty]
        public List<UncertaintyContributorInput> Contributors { get; set; }

        public SelectList DimensionList { get; set; }

        public async Task OnGetAsync()
        {
            UncertaintyModel = new UncertaintyModel
            {
                CoverageFactor = 2.0,
                IncludeTypeA = true,
                IsActive = true,
                Unit = "mm"
            };
            Contributors = DefaultContributors();
            await LoadDimensionsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            Contributors ??= DefaultContributors();
            if (!ModelState.IsValid)
            {
                await LoadDimensionsAsync();
                return Page();
            }

            var exists = await _context.UncertaintyModel.AnyAsync(m => m.Name == UncertaintyModel.Name);
            if (exists)
            {
                ModelState.AddModelError("UncertaintyModel.Name", "An uncertainty model with this name already exists.");
                await LoadDimensionsAsync();
                return Page();
            }

            var dimension = await _context.Dimension.AsNoTracking().FirstOrDefaultAsync(d => d.DimensionID == UncertaintyModel.DimensionID);
            if (dimension == null)
            {
                ModelState.AddModelError("UncertaintyModel.DimensionID", "Select a valid dimension.");
                await LoadDimensionsAsync();
                return Page();
            }

            UncertaintyModel.Unit = string.IsNullOrWhiteSpace(UncertaintyModel.Unit) ? dimension.DefaultUnit : UncertaintyModel.Unit;
            UncertaintyModel.CoverageFactor = UncertaintyModel.CoverageFactor > 0 ? UncertaintyModel.CoverageFactor : 2.0;
            UncertaintyModel.IsActive = true;
            UncertaintyModel.Contributors = BuildContributors(Contributors);
            AuditStamp.MarkCreated(UncertaintyModel, AuditStamp.ResolveUserName(User));
            _context.UncertaintyModel.Add(UncertaintyModel);
            await _context.SaveChangesAsync();
            return RedirectToPage("./Details", new { id = UncertaintyModel.UncertaintyModelID });
        }

        private async Task LoadDimensionsAsync()
        {
            var dimensions = await _context.Dimension.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.Name).ToListAsync();
            DimensionList = new SelectList(dimensions, "DimensionID", "Name", UncertaintyModel?.DimensionID);
        }

        internal static List<UncertaintyContributorInput> DefaultContributors()
        {
            return new List<UncertaintyContributorInput>
            {
                new UncertaintyContributorInput { Name = "Reference Gauge Block Uncertainty", Distribution = UncertaintyDistributions.NormalDiv2 },
                new UncertaintyContributorInput { Name = "Instrument Resolution", Distribution = UncertaintyDistributions.Rectangular },
                new UncertaintyContributorInput { Name = "Thermal Expansion", Distribution = UncertaintyDistributions.Rectangular },
                new UncertaintyContributorInput { Name = "Reference Drift", Distribution = UncertaintyDistributions.Rectangular }
            };
        }

        internal static List<UncertaintyContributor> BuildContributors(IEnumerable<UncertaintyContributorInput> inputs)
        {
            return (inputs ?? Enumerable.Empty<UncertaintyContributorInput>())
                .Where(c => c != null && !string.IsNullOrWhiteSpace(c.Name))
                .Select(c => new UncertaintyContributor
                {
                    Name = c.Name.Trim(),
                    Value = c.Value,
                    Distribution = string.IsNullOrWhiteSpace(c.Distribution) ? UncertaintyDistributions.Rectangular : c.Distribution,
                    Sensitivity = c.Sensitivity == 0 ? 1.0 : c.Sensitivity
                })
                .ToList();
        }
    }
}
