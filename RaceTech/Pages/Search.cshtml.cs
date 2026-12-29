using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages
{
    [Authorize]
    public class SearchModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public SearchModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        [BindProperty(SupportsGet = true)]
        public string Q { get; set; }

        public IList<Customer> Customers { get; set; } = new List<Customer>();
        public IList<Instrument> Instruments { get; set; } = new List<Instrument>();
        public IList<Dimension> Dimensions { get; set; } = new List<Dimension>();

        public async Task OnGetAsync()
        {
            if (string.IsNullOrWhiteSpace(Q))
            {
                return;
            }

            var access = await _access.GetAsync(User);
            var term = Q.Trim();
            Customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access)
                .Where(c => c.CustomerName.Contains(term) || c.Email.Contains(term))
                .Take(20)
                .ToListAsync();
            Instruments = await _access.ScopeInstruments(_context.Instrument.AsNoTracking().Include(i => i.Dimension), access)
                .Where(i => !i.IsDeleted)
                .Where(i => i.InstrumentID.Contains(term) || i.Serial.Contains(term) || (i.Model != null && i.Model.Contains(term)))
                .Take(20)
                .ToListAsync();
            Dimensions = await _context.Dimension.AsNoTracking()
                .Where(d => d.Name.Contains(term))
                .Take(20)
                .ToListAsync();
        }
    }
}
