using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Micrometer_Calibration_Data
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public IndexModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Micrometer_Calibration> Micrometer_Calibration { get; set; }

        public async Task OnGetAsync()
        {
            Micrometer_Calibration = await _context.Micrometer_Calibration
                .AsNoTracking()
                .Include(m => m.Customer)
                .Include(m => m.Micrometer)
                .OrderByDescending(m => m.CalDate)
                .ToListAsync();
        }
    }
}
