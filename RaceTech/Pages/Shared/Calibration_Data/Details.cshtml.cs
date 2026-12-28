using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Calibration_Data
{
    [Authorize]
    public class DetailsModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public DetailsModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public InstrumentCalibration Calibration { get; set; }
        public bool CanWrite { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Calibration = await _context.InstrumentCalibration
                .AsNoTracking()
                .Include(c => c.Instrument)
                    .ThenInclude(i => i.InstrumentType)
                .Include(c => c.Customer)
                .Include(c => c.Dimension)
                .Include(c => c.Points)
                .FirstOrDefaultAsync(c => c.ID == id);

            if (Calibration == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewInstrumentCalibration(Calibration, access))
            {
                return Forbid();
            }

            CanWrite = access.CanWrite && Calibration.Instrument?.IsDeleted != true;
            Calibration.InstrumentRetired = Calibration.InstrumentRetired || Calibration.Instrument?.IsDeleted == true;
            Calibration.Points = Calibration.Points?.OrderBy(p => p.PointNumber).ToList();
            return Page();
        }
    }
}
