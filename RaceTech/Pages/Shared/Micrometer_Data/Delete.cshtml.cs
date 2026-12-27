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

        public async Task<IActionResult> OnPostAsync(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer = await _context.Micrometer.FindAsync(id);

            if (Micrometer != null)
            {
                var access = await _access.GetAsync(User);
                if (!_access.CanViewOwned(Micrometer.CreatedBy, access))
                {
                    return Forbid();
                }

                _context.Micrometer.Remove(Micrometer);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
