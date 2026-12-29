using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Calibration_Data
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
        public InstrumentCalibration Calibration { get; set; }

        [BindProperty]
        public List<CalibrationPointInput> Points { get; set; }

        public SelectList CustomerList { get; set; }
        public SelectList InstrumentList { get; set; }
        public SelectList UncertaintyModelList { get; set; }

        public async Task OnGetAsync(string instrumentId)
        {
            Calibration = new InstrumentCalibration
            {
                CalDate = DateTime.Today,
                InstrumentID = instrumentId,
                Technician = AuditStamp.ResolveUserName(User),
                CalibrationStandard = CalibrationStandards.Iso
            };
            Points = DefaultPoints();
            await LoadListsAsync();
            await ApplyInstrumentDefaultsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            Points ??= DefaultPoints();
            if (Calibration == null || Calibration.CustomerID <= 0)
            {
                ModelState.AddModelError("Calibration.CustomerID", "Select a valid customer.");
            }

            if (string.IsNullOrWhiteSpace(Calibration?.InstrumentID))
            {
                ModelState.AddModelError("Calibration.InstrumentID", "Select a valid instrument.");
            }

            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return Page();
            }

            var customer = await _context.Customer.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerID == Calibration.CustomerID);
            var instrument = await _context.Instrument
                .Include(i => i.InstrumentType)
                .Include(i => i.Dimension)
                .FirstOrDefaultAsync(i => i.InstrumentID == Calibration.InstrumentID);
            if (customer == null || instrument == null || instrument.IsDeleted)
            {
                ModelState.AddModelError(string.Empty, "Select a valid customer and instrument.");
                await LoadListsAsync();
                return Page();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewCustomer(customer, access) || !_access.CanViewInstrument(instrument, access))
            {
                return Forbid();
            }

            var usablePoints = Points.Where(p => p != null).Take(8).ToList();
            if (usablePoints.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Enter at least one calibration point.");
                await LoadListsAsync();
                return Page();
            }

            var tolerance = Calibration.Tolerance > 0
                ? Calibration.Tolerance
                : (await _context.Dimension.AsNoTracking().FirstOrDefaultAsync(d => d.DimensionID == instrument.DimensionID))?.DefaultTolerance ?? 0.01;

            Calibration.CalibrationStandard = CalibrationStandards.Normalize(Calibration.CalibrationStandard);
            var uncertainty = await CalibrationUncertainty.ResolveAsync(_context, instrument, Calibration.CalibrationStandard, Calibration.UncertaintyModelID);
            var computed = CalibrationUncertainty.BuildPoints(usablePoints, tolerance, Calibration.CalibrationStandard, uncertainty);
            Calibration.CustomerName = customer.CustomerName;
            Calibration.DimensionID = instrument.DimensionID;
            Calibration.Unit = string.IsNullOrWhiteSpace(Calibration.Unit) ? instrument.Unit : Calibration.Unit;
            Calibration.Tolerance = tolerance;
            Calibration.PassFail = InstrumentCalibrationMath.OverallPassFail(computed, Calibration.CalibrationStandard);
            Calibration.AsFoundPassFail = CalibrationStandards.IsUsa(Calibration.CalibrationStandard)
                ? InstrumentCalibrationMath.OverallAsFound(computed)
                : null;
            Calibration.AsLeftPassFail = CalibrationStandards.IsUsa(Calibration.CalibrationStandard)
                ? InstrumentCalibrationMath.OverallAsLeft(computed)
                : null;
            Calibration.Technician = string.IsNullOrWhiteSpace(Calibration.Technician)
                ? AuditStamp.ResolveUserName(User)
                : Calibration.Technician;
            Calibration.Points = computed;
            CalibrationSnapshot.Apply(Calibration, instrument, customer, instrument.Dimension);
            CalibrationUncertainty.ApplyToCalibration(Calibration, Calibration.CalibrationStandard, uncertainty, computed);
            AuditStamp.MarkCreated(Calibration, AuditStamp.ResolveUserName(User));

            instrument.LastCalibrationDate = Calibration.CalDate;
            instrument.NextDueDate = InstrumentCalibrationMath.ComputeNextDue(Calibration.CalDate, instrument.CalibrationIntervalMonths);
            AuditStamp.MarkUpdated(instrument, AuditStamp.ResolveUserName(User));

            _context.InstrumentCalibration.Add(Calibration);
            await _context.SaveChangesAsync();
            return RedirectToPage("./Details", new { id = Calibration.ID });
        }

        private async Task LoadListsAsync()
        {
            var access = await _access.GetAsync(User);
            var customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access).OrderBy(c => c.CustomerName).ToListAsync();
            var instruments = await _access.ScopeInstruments(_context.Instrument.AsNoTracking().Where(i => i.IsActive && !i.IsDeleted), access).OrderBy(i => i.InstrumentID).ToListAsync();
            CustomerList = new SelectList(customers, "CustomerID", "CustomerName", Calibration?.CustomerID);
            InstrumentList = new SelectList(instruments, "InstrumentID", "InstrumentID", Calibration?.InstrumentID);
            var models = await _context.UncertaintyModel.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).ToListAsync();
            UncertaintyModelList = new SelectList(models, "UncertaintyModelID", "Name", Calibration?.UncertaintyModelID);
        }

        private async Task ApplyInstrumentDefaultsAsync()
        {
            if (string.IsNullOrWhiteSpace(Calibration?.InstrumentID))
            {
                return;
            }

            var instrument = await _context.Instrument.AsNoTracking()
                .Include(i => i.Dimension)
                .FirstOrDefaultAsync(i => i.InstrumentID == Calibration.InstrumentID);
            if (instrument == null)
            {
                return;
            }

            Calibration.CustomerID = instrument.CustomerID ?? Calibration.CustomerID;
            Calibration.Unit = instrument.Unit;
            Calibration.Tolerance = instrument.Dimension?.DefaultTolerance ?? 0.01;
            Calibration.DimensionID = instrument.DimensionID;
        }

        private static List<CalibrationPointInput> DefaultPoints()
        {
            return new List<CalibrationPointInput>
            {
                new CalibrationPointInput { PointNumber = 1 },
                new CalibrationPointInput { PointNumber = 2 },
                new CalibrationPointInput { PointNumber = 3 }
            };
        }
    }
}
