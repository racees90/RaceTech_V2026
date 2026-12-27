using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Dimension_Data
{
    [Authorize]
    public class DetailsModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DetailsModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public Dimension Dimension { get; set; }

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

            return Dimension == null ? NotFound() : Page();
        }
    }
}
