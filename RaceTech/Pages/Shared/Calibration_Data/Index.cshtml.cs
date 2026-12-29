using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Calibration_Data
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public IndexModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public IList<InstrumentCalibration> Calibrations { get; set; }
        public IList<Dimension> Dimensions { get; set; }
        public IList<Customer> Customers { get; set; }
        public bool CanWrite { get; set; }

        public async Task OnGetAsync()
        {
            var access = await _access.GetAsync(User);
            CanWrite = access.CanWrite;
            Calibrations = await _access.ScopeInstrumentCalibrations(
                    _context.InstrumentCalibration.AsNoTracking().Include(c => c.Instrument).Include(c => c.Dimension).Include(c => c.Customer),
                    access)
                .OrderByDescending(c => c.CalDate)
                .ThenByDescending(c => c.ID)
                .ToListAsync();
            Dimensions = await _context.Dimension.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            Customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access).OrderBy(c => c.CustomerName).ToListAsync();
        }
    }
}
