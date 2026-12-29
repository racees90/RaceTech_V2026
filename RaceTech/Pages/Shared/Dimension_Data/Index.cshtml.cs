using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Dimension_Data
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public IndexModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Dimension> Dimensions { get; set; }

        public async Task OnGetAsync()
        {
            Dimensions = await _context.Dimension
                .AsNoTracking()
                .Include(d => d.InstrumentTypes)
                .Include(d => d.Instruments)
                .OrderBy(d => d.Name)
                .ToListAsync();
        }
    }
}
