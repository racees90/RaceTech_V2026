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
    public class EditModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public EditModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public UncertaintyModel UncertaintyModel { get; set; }

        [BindProperty]
        public List<UncertaintyContributorInput> Contributors { get; set; }

        public SelectList DimensionList { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            UncertaintyModel = await _context.UncertaintyModel
                .AsNoTracking()
                .Include(m => m.Contributors)
                .FirstOrDefaultAsync(m => m.UncertaintyModelID == id);
            if (UncertaintyModel == null)
            {
                return NotFound();
            }

            Contributors = (UncertaintyModel.Contributors ?? new List<UncertaintyContributor>())
                .Select(c => new UncertaintyContributorInput
                {
                    Name = c.Name,
                    Value = c.Value,
                    Distribution = c.Distribution,
                    Sensitivity = c.Sensitivity
                })
                .ToList();
            if (Contributors.Count == 0)
            {
                Contributors = CreateModel.DefaultContributors();
            }

            await LoadDimensionsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var existing = await _context.UncertaintyModel
                .Include(m => m.Contributors)
                .FirstOrDefaultAsync(m => m.UncertaintyModelID == UncertaintyModel.UncertaintyModelID);
            if (existing == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await LoadDimensionsAsync();
                return Page();
            }

            var duplicate = await _context.UncertaintyModel.AnyAsync(m =>
                m.UncertaintyModelID != existing.UncertaintyModelID && m.Name == UncertaintyModel.Name);
            if (duplicate)
            {
                ModelState.AddModelError("UncertaintyModel.Name", "An uncertainty model with this name already exists.");
                await LoadDimensionsAsync();
                return Page();
            }

            existing.Name = UncertaintyModel.Name;
            existing.DimensionID = UncertaintyModel.DimensionID;
            existing.Unit = UncertaintyModel.Unit;
            existing.CoverageFactor = UncertaintyModel.CoverageFactor > 0 ? UncertaintyModel.CoverageFactor : 2.0;
            existing.IncludeTypeA = UncertaintyModel.IncludeTypeA;
            existing.Notes = UncertaintyModel.Notes;
            existing.IsActive = UncertaintyModel.IsActive;
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));

            _context.UncertaintyContributor.RemoveRange(existing.Contributors);
            foreach (var contributor in CreateModel.BuildContributors(Contributors))
            {
                contributor.UncertaintyModelID = existing.UncertaintyModelID;
                _context.UncertaintyContributor.Add(contributor);
            }

            await _context.SaveChangesAsync();
            return RedirectToPage("./Details", new { id = existing.UncertaintyModelID });
        }

        private async Task LoadDimensionsAsync()
        {
            var dimensions = await _context.Dimension.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            DimensionList = new SelectList(dimensions, "DimensionID", "Name", UncertaintyModel?.DimensionID);
        }
    }
}
