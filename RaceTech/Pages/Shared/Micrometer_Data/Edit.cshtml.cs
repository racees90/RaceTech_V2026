using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Micrometer_Data
{
    [Authorize(Roles = "Admin,Technician")]
    public class EditModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public EditModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        [BindProperty]
        public Micrometer Micrometer { get; set; }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer = await _context.Micrometer.AsNoTracking().FirstOrDefaultAsync(m => m.MicrometerID == id);

            if (Micrometer == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewOwned(Micrometer.CreatedBy, access))
            {
                return Forbid();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var existing = await _context.Micrometer.FirstOrDefaultAsync(m => m.MicrometerID == Micrometer.MicrometerID);
            if (existing == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewOwned(existing.CreatedBy, access))
            {
                return Forbid();
            }

            if (!string.Equals(existing.ConcurrencyStamp, Micrometer.ConcurrencyStamp, System.StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "This micrometer was updated by another user. Reload the page and try again.");
                Micrometer.ConcurrencyStamp = existing.ConcurrencyStamp;
                return Page();
            }

            existing.Serial = Micrometer.Serial;
            existing.Range = Micrometer.Range;
            existing.Scale_Div = Micrometer.Scale_Div;
            existing.CalFrecuency = Micrometer.CalFrecuency;
            existing.EnrollmentMicrometer = Micrometer.EnrollmentMicrometer;
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MicrometerExists(Micrometer.MicrometerID))
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, "This micrometer was updated by another user. Reload the page and try again.");
                return Page();
            }

            return RedirectToPage("./Index");
        }

        private bool MicrometerExists(string id)
        {
            return _context.Micrometer.Any(e => e.MicrometerID == id);
        }
    }
}
