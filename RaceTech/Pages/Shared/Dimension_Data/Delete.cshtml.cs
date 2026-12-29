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
    public class DeleteModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DeleteModel(RaceTech.Data.ApplicationDbContext context)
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

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var existing = await _context.Dimension.FirstOrDefaultAsync(d => d.DimensionID == id);
            if (existing != null)
            {
                existing.IsActive = false;
                AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
