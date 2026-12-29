using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.InstrumentType_Data
{
    [Authorize(Roles = "Admin")]
    public class CreateModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public CreateModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InstrumentType InstrumentType { get; set; }

        public SelectList DimensionList { get; set; }

        public async Task OnGetAsync(int? dimensionId)
        {
            InstrumentType = new InstrumentType { IsActive = true, DimensionID = dimensionId ?? 0 };
            await LoadDimensionsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadDimensionsAsync();
                return Page();
            }

            var exists = await _context.InstrumentType.AnyAsync(t =>
                t.DimensionID == InstrumentType.DimensionID && t.Name == InstrumentType.Name);
            if (exists)
            {
                ModelState.AddModelError("InstrumentType.Name", "This tool type already exists under the selected dimension.");
                await LoadDimensionsAsync();
                return Page();
            }

            InstrumentType.IsActive = true;
            AuditStamp.MarkCreated(InstrumentType, AuditStamp.ResolveUserName(User));
            _context.InstrumentType.Add(InstrumentType);
            await _context.SaveChangesAsync();
            return RedirectToPage("/Shared/Dimension_Data/Details", new { id = InstrumentType.DimensionID });
        }

        private async Task LoadDimensionsAsync()
        {
            var dimensions = await _context.Dimension.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.Name).ToListAsync();
            DimensionList = new SelectList(dimensions, "DimensionID", "Name", InstrumentType?.DimensionID);
        }
    }
}
