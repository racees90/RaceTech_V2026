using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Calibration_Data
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public IndexModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<InstrumentCalibration> Calibrations { get; set; }
        public IList<Dimension> Dimensions { get; set; }
        public IList<Customer> Customers { get; set; }

        public async Task OnGetAsync()
        {
            Calibrations = await _context.InstrumentCalibration
                .AsNoTracking()
                .Include(c => c.Instrument)
                .Include(c => c.Dimension)
                .Include(c => c.Customer)
                .OrderByDescending(c => c.CalDate)
                .ThenByDescending(c => c.ID)
                .ToListAsync();
            Dimensions = await _context.Dimension.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            Customers = await _context.Customer.AsNoTracking().OrderBy(c => c.CustomerName).ToListAsync();
        }
    }
}
