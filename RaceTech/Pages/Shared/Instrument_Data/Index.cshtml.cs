using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Instrument_Data
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public IndexModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Instrument> Instruments { get; set; }
        public IList<Dimension> Dimensions { get; set; }
        public IList<Customer> Customers { get; set; }

        public string DueStatus(Instrument instrument) =>
            InstrumentCalibrationMath.DueStatus(instrument.NextDueDate, DateTime.Today);

        public async Task OnGetAsync()
        {
            Instruments = await _context.Instrument
                .AsNoTracking()
                .Include(i => i.Dimension)
                .Include(i => i.InstrumentType)
                .Include(i => i.Customer)
                .OrderBy(i => i.InstrumentID)
                .ToListAsync();
            Dimensions = await _context.Dimension.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            Customers = await _context.Customer.AsNoTracking().OrderBy(c => c.CustomerName).ToListAsync();
        }
    }
}
