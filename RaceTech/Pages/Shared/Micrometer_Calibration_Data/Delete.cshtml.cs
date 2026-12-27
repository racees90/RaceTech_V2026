using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Micrometer_Calibration_Data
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
        public Micrometer_Calibration Micrometer_Calibration { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer_Calibration = await _context.Micrometer_Calibration
                .AsNoTracking()
                .Include(m => m.Customer)
                .Include(m => m.Micrometer)
                .FirstOrDefaultAsync(m => m.ID == id);

            if (Micrometer_Calibration == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewMicrometerCalibration(Micrometer_Calibration, access))
            {
                return Forbid();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer_Calibration = await _context.Micrometer_Calibration.FindAsync(id);

            if (Micrometer_Calibration != null)
            {
                var access = await _access.GetAsync(User);
                if (!_access.CanViewMicrometerCalibration(Micrometer_Calibration, access))
                {
                    return Forbid();
                }

                _context.Micrometer_Calibration.Remove(Micrometer_Calibration);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
