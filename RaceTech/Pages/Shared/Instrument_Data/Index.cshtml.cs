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
        private readonly LabAccessService _access;

        public IndexModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public IList<Instrument> Instruments { get; set; }
        public IList<Dimension> Dimensions { get; set; }
        public IList<Customer> Customers { get; set; }
        public bool CanWrite { get; set; }

        public string DueStatus(Instrument instrument) =>
            InstrumentCalibrationMath.DueStatus(instrument.NextDueDate, DateTime.Today);

        public async Task OnGetAsync()
        {
            var access = await _access.GetAsync(User);
            CanWrite = access.CanWrite;
            Instruments = await _access.ScopeInstruments(
                    _context.Instrument.AsNoTracking().Include(i => i.Dimension).Include(i => i.InstrumentType).Include(i => i.Customer),
                    access)
                .Where(i => !i.IsDeleted)
                .OrderBy(i => i.InstrumentID)
                .ToListAsync();
            Dimensions = await _context.Dimension.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            Customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access).OrderBy(c => c.CustomerName).ToListAsync();
        }
    }
}
