using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Instrument_Data
{
    [Authorize]
    public class DetailsModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DetailsModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public Instrument Instrument { get; set; }
        public string DueStatus { get; set; }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            Instrument = await _context.Instrument
                .AsNoTracking()
                .Include(i => i.Dimension)
                .Include(i => i.InstrumentType)
                .Include(i => i.Customer)
                .Include(i => i.Calibrations)
                .FirstOrDefaultAsync(i => i.InstrumentID == id);

            if (Instrument == null)
            {
                return NotFound();
            }

            DueStatus = InstrumentCalibrationMath.DueStatus(Instrument.NextDueDate, DateTime.Today);
            return Page();
        }
    }
}
