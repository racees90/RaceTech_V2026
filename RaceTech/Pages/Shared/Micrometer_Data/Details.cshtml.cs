using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Micrometer_Data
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

        public Micrometer Micrometer { get; set; }
        public bool CanWrite { get; set; }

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
            var visible = await _access.ScopeMicrometers(_context.Micrometer.AsNoTracking(), access)
                .AnyAsync(m => m.MicrometerID == Micrometer.MicrometerID);
            if (!visible)
            {
                return Forbid();
            }

            CanWrite = access.CanWrite;
            return Page();
        }
    }
}
