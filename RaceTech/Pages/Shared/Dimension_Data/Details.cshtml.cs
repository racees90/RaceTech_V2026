using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Dimension_Data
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

        public Dimension Dimension { get; set; }
        public bool CanManageCatalog { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Dimension = await _context.Dimension
                .AsNoTracking()
                .Include(d => d.InstrumentTypes)
                .Include(d => d.Instruments)
                .FirstOrDefaultAsync(d => d.DimensionID == id);

            if (Dimension == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            CanManageCatalog = access.CanManageCatalog;
            if (Dimension.Instruments != null)
            {
                Dimension.Instruments = Dimension.Instruments
                    .Where(i => _access.CanViewInstrument(i, access))
                    .ToList();
            }

            return Page();
        }
    }
}
