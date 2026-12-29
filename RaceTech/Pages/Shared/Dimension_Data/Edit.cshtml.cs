using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Dimension_Data
{
    [Authorize(Roles = "Admin")]
    public class EditModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public EditModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Dimension Dimension { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Dimension = await _context.Dimension.AsNoTracking().FirstOrDefaultAsync(d => d.DimensionID == id);
            return Dimension == null ? NotFound() : Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var existing = await _context.Dimension.FirstOrDefaultAsync(d => d.DimensionID == Dimension.DimensionID);
            if (existing == null)
            {
                return NotFound();
            }

            existing.Name = Dimension.Name;
            existing.Description = Dimension.Description;
            existing.Units = Dimension.Units;
            existing.DefaultUnit = Dimension.DefaultUnit;
            existing.DefaultTolerance = Dimension.DefaultTolerance;
            existing.Icon = Dimension.Icon;
            existing.ColorAccent = Dimension.ColorAccent;
            existing.IsActive = Dimension.IsActive;
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));
            await _context.SaveChangesAsync();
            return RedirectToPage("./Index");
        }

        public async Task<IActionResult> OnPostToggleAsync(int id)
        {
            var existing = await _context.Dimension.FirstOrDefaultAsync(d => d.DimensionID == id);
            if (existing == null)
            {
                return NotFound();
            }

            existing.IsActive = !existing.IsActive;
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));
            await _context.SaveChangesAsync();
            return RedirectToPage("./Index");
        }
    }
}
