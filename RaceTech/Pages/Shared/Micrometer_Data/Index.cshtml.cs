using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Micrometer_Data
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public IndexModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Micrometer> Micrometer { get; set; }

        public async Task OnGetAsync()
        {
            Micrometer = await _context.Micrometer
                .AsNoTracking()
                .OrderBy(m => m.MicrometerID)
                .ToListAsync();
        }
    }
}
