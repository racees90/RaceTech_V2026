using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Calibration_Data
{
    [Authorize(Roles = "Admin,Technician")]
    public class DeleteModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public DeleteModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        [BindProperty]
        public InstrumentCalibration Calibration { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            Calibration = await _context.InstrumentCalibration.AsNoTracking().FirstOrDefaultAsync(c => c.ID == id);
            if (Calibration == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            return _access.CanViewInstrumentCalibration(Calibration, access) ? Page() : Forbid();
        }

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            var existing = await _context.InstrumentCalibration.Include(c => c.Points).FirstOrDefaultAsync(c => c.ID == id);
            if (existing != null)
            {
                var access = await _access.GetAsync(User);
                if (!_access.CanViewInstrumentCalibration(existing, access))
                {
                    return Forbid();
                }

                _context.CalibrationPoint.RemoveRange(existing.Points);
                _context.InstrumentCalibration.Remove(existing);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
