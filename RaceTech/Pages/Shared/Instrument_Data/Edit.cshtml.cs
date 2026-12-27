using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Instrument_Data
{
    [Authorize(Roles = "Admin,Technician")]
    public class EditModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public EditModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        [BindProperty]
        public Instrument Instrument { get; set; }

        public SelectList DimensionList { get; set; }
        public SelectList TypeList { get; set; }
        public SelectList CustomerList { get; set; }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            Instrument = await _context.Instrument.AsNoTracking().FirstOrDefaultAsync(i => i.InstrumentID == id);
            if (Instrument == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewInstrument(Instrument, access))
            {
                return Forbid();
            }

            await LoadListsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return Page();
            }

            var existing = await _context.Instrument.FirstOrDefaultAsync(i => i.InstrumentID == Instrument.InstrumentID);
            if (existing == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewInstrument(existing, access))
            {
                return Forbid();
            }

            existing.DimensionID = Instrument.DimensionID;
            existing.InstrumentTypeID = Instrument.InstrumentTypeID;
            existing.CustomerID = Instrument.CustomerID > 0 ? Instrument.CustomerID : null;
            existing.Serial = Instrument.Serial;
            existing.Manufacturer = Instrument.Manufacturer;
            existing.Model = Instrument.Model;
            existing.Range = Instrument.Range;
            existing.Resolution = Instrument.Resolution;
            existing.Unit = Instrument.Unit;
            existing.CalibrationIntervalMonths = Instrument.CalibrationIntervalMonths;
            existing.LastCalibrationDate = Instrument.LastCalibrationDate;
            existing.NextDueDate = Instrument.NextDueDate;
            existing.IsActive = Instrument.IsActive;
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));
            await _context.SaveChangesAsync();
            return RedirectToPage("./Index");
        }

        private async Task LoadListsAsync()
        {
            var dimensions = await _context.Dimension.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            var types = await _context.InstrumentType.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
            var access = await _access.GetAsync(User);
            var customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access).OrderBy(c => c.CustomerName).ToListAsync();
            DimensionList = new SelectList(dimensions, "DimensionID", "Name", Instrument?.DimensionID);
            TypeList = new SelectList(types, "InstrumentTypeID", "Name", Instrument?.InstrumentTypeID);
            CustomerList = new SelectList(customers, "CustomerID", "CustomerName", Instrument?.CustomerID);
        }
    }
}
