using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Micrometer_Calibration_Data
{
    [Authorize]
    public class DetailsModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DetailsModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public Micrometer_Calibration Micrometer_Calibration { get; set; }
        public CalibrationPointStats[] PointStats { get; set; }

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

            PointStats = CalibrationMath.ComputeAll(Micrometer_Calibration);
            return Page();
        }
    }
}
