using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Calibration_Data
{
    [Authorize]
    public class DeleteModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DeleteModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InstrumentCalibration Calibration { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            Calibration = await _context.InstrumentCalibration.AsNoTracking().FirstOrDefaultAsync(c => c.ID == id);
            return Calibration == null ? NotFound() : Page();
        }

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            var existing = await _context.InstrumentCalibration.Include(c => c.Points).FirstOrDefaultAsync(c => c.ID == id);
            if (existing != null)
            {
                _context.CalibrationPoint.RemoveRange(existing.Points);
                _context.InstrumentCalibration.Remove(existing);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
