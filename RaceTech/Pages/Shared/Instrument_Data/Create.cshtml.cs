using System;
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
    public class CreateModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public CreateModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        [BindProperty]
        public Instrument Instrument { get; set; }

        public SelectList DimensionList { get; set; }
        public SelectList TypeList { get; set; }
        public SelectList CustomerList { get; set; }

        public async Task OnGetAsync(int? dimensionId)
        {
            Instrument = new Instrument
            {
                DimensionID = dimensionId ?? 0,
                CalibrationIntervalMonths = 12,
                IsActive = true,
                Resolution = 0.01
            };
            if (dimensionId.HasValue)
            {
                Instrument.DimensionID = dimensionId.Value;
                var dimension = await _context.Dimension.AsNoTracking().FirstOrDefaultAsync(d => d.DimensionID == dimensionId);
                if (dimension != null)
                {
                    Instrument.Unit = dimension.DefaultUnit;
                }
            }

            await LoadListsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return Page();
            }

            if (await _context.Instrument.AnyAsync(i => i.InstrumentID == Instrument.InstrumentID))
            {
                ModelState.AddModelError("Instrument.InstrumentID", "An instrument with this ID already exists.");
                await LoadListsAsync();
                return Page();
            }

            var type = await _context.InstrumentType.AsNoTracking()
                .FirstOrDefaultAsync(t => t.InstrumentTypeID == Instrument.InstrumentTypeID);
            if (type == null || type.DimensionID != Instrument.DimensionID)
            {
                ModelState.AddModelError("Instrument.InstrumentTypeID", "Select a tool type that belongs to the chosen dimension.");
                await LoadListsAsync();
                return Page();
            }

            if (Instrument.CustomerID.HasValue && Instrument.CustomerID.Value > 0)
            {
                var customerExists = await _context.Customer.AnyAsync(c => c.CustomerID == Instrument.CustomerID);
                if (!customerExists)
                {
                    ModelState.AddModelError("Instrument.CustomerID", "Select a valid customer.");
                    await LoadListsAsync();
                    return Page();
                }
            }
            else
            {
                Instrument.CustomerID = null;
            }

            Instrument.IsActive = true;
            if (!Instrument.NextDueDate.HasValue)
            {
                var start = Instrument.LastCalibrationDate ?? DateTime.Today;
                Instrument.NextDueDate = InstrumentCalibrationMath.ComputeNextDue(start, Instrument.CalibrationIntervalMonths);
            }

            AuditStamp.MarkCreated(Instrument, AuditStamp.ResolveUserName(User));
            _context.Instrument.Add(Instrument);
            await _context.SaveChangesAsync();
            return RedirectToPage("./Index");
        }

        private async Task LoadListsAsync()
        {
            var dimensions = await _context.Dimension.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.Name).ToListAsync();
            var typesQuery = _context.InstrumentType.AsNoTracking().Where(t => t.IsActive);
            if (Instrument?.DimensionID > 0)
            {
                typesQuery = typesQuery.Where(t => t.DimensionID == Instrument.DimensionID);
            }

            var types = await typesQuery.OrderBy(t => t.Name).ToListAsync();
            var access = await _access.GetAsync(User);
            var customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access).OrderBy(c => c.CustomerName).ToListAsync();
            DimensionList = new SelectList(dimensions, "DimensionID", "Name", Instrument?.DimensionID);
            TypeList = new SelectList(types, "InstrumentTypeID", "Name", Instrument?.InstrumentTypeID);
            CustomerList = new SelectList(customers, "CustomerID", "CustomerName", Instrument?.CustomerID);
        }
    }
}
