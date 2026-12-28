using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.UncertaintyModel_Data
{
    [Authorize(Roles = "Admin,Technician")]
    public class DeleteModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DeleteModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public UncertaintyModel UncertaintyModel { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            UncertaintyModel = await _context.UncertaintyModel
                .AsNoTracking()
                .Include(m => m.Dimension)
                .FirstOrDefaultAsync(m => m.UncertaintyModelID == id);
            if (UncertaintyModel == null)
            {
                return NotFound();
            }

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

            var linked = await _context.InstrumentCalibration
                .Where(c => c.UncertaintyModelID == existing.UncertaintyModelID)
                .ToListAsync();
            foreach (var calibration in linked)
            {
                calibration.UncertaintyModelID = null;
            }

            _context.UncertaintyContributor.RemoveRange(existing.Contributors);
            _context.UncertaintyModel.Remove(existing);
            await _context.SaveChangesAsync();
            return RedirectToPage("./Index");
        }
    }
}
