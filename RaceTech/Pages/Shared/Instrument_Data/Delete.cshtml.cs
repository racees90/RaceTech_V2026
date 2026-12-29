using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Instrument_Data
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
        public Instrument Instrument { get; set; }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            Instrument = await _context.Instrument.AsNoTracking().FirstOrDefaultAsync(i => i.InstrumentID == id);
            if (Instrument == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            return _access.CanViewInstrument(Instrument, access) ? Page() : Forbid();
        }

        public async Task<IActionResult> OnPostAsync(string id)
        {
            var existing = await _context.Instrument.FirstOrDefaultAsync(i => i.InstrumentID == id);
            if (existing != null)
            {
                var access = await _access.GetAsync(User);
                if (!_access.CanViewInstrument(existing, access))
                {
                    return Forbid();
                }

                existing.IsActive = false;
                existing.IsDeleted = true;
                existing.DeletedAtUtc = DateTime.UtcNow;
                existing.DeletedBy = AuditStamp.ResolveUserName(User);
                AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));

                var calibrations = await _context.InstrumentCalibration
                    .Where(c => c.InstrumentID == existing.InstrumentID)
                    .ToListAsync();
                foreach (var calibration in calibrations)
                {
                    calibration.InstrumentRetired = true;
                    if (string.IsNullOrWhiteSpace(calibration.SnapshotInstrumentId))
                    {
                        calibration.SnapshotInstrumentId = existing.InstrumentID;
                        calibration.SnapshotSerial = existing.Serial;
                        calibration.SnapshotModel = existing.Model;
                        calibration.SnapshotRange = existing.Range;
                        calibration.SnapshotUnit = existing.Unit;
                    }
                }

                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
