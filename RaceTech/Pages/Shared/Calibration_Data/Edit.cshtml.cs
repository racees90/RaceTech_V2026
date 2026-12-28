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
        public InstrumentCalibration Calibration { get; set; }

        [BindProperty]
        public List<CalibrationPointInput> Points { get; set; }

        public SelectList CustomerList { get; set; }
        public SelectList InstrumentList { get; set; }
        public SelectList UncertaintyModelList { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Calibration = await _context.InstrumentCalibration
                .AsNoTracking()
                .Include(c => c.Points)
                .FirstOrDefaultAsync(c => c.ID == id);
            if (Calibration == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewInstrumentCalibration(Calibration, access))
            {
                return Forbid();
            }

            Points = (Calibration.Points ?? new List<CalibrationPoint>())
                .OrderBy(p => p.PointNumber)
                .Select(p => new CalibrationPointInput
                {
                    PointNumber = p.PointNumber,
                    Nominal = p.Nominal,
                    Reading1 = p.Reading1,
                    Reading2 = p.Reading2,
                    Reading3 = p.Reading3,
                    AsFoundReading = p.AsFoundReading ?? p.Reading1,
                    AsLeftReading = p.AsLeftReading ?? p.Mean
                })
                .ToList();
            await LoadListsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var existing = await _context.InstrumentCalibration
                .Include(c => c.Points)
                .FirstOrDefaultAsync(c => c.ID == Calibration.ID);
            if (existing == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewInstrumentCalibration(existing, access))
            {
                return Forbid();
            }

            var customer = await _context.Customer.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerID == Calibration.CustomerID);
            var instrument = await _context.Instrument
                .Include(i => i.InstrumentType)
                .Include(i => i.Dimension)
                .FirstOrDefaultAsync(i => i.InstrumentID == Calibration.InstrumentID);
            if (customer == null || instrument == null)
            {
                ModelState.AddModelError(string.Empty, "Select a valid customer and instrument.");
                await LoadListsAsync();
                return Page();
            }

            existing.CalibrationStandard = CalibrationStandards.Normalize(Calibration.CalibrationStandard);
            existing.UncertaintyModelID = Calibration.UncertaintyModelID;
            var uncertainty = await CalibrationUncertainty.ResolveAsync(_context, instrument, existing.CalibrationStandard, existing.UncertaintyModelID);
            var computed = CalibrationUncertainty.BuildPoints(Points ?? new List<CalibrationPointInput>(), Calibration.Tolerance, existing.CalibrationStandard, uncertainty);
            existing.CustomerID = Calibration.CustomerID;
            existing.InstrumentID = Calibration.InstrumentID;
            existing.CustomerName = customer.CustomerName;
            existing.DimensionID = instrument.DimensionID;
            existing.CalDate = Calibration.CalDate;
            existing.Unit = Calibration.Unit;
            existing.Tolerance = Calibration.Tolerance;
            existing.Technician = Calibration.Technician;
            existing.Notes = Calibration.Notes;
            existing.PassFail = InstrumentCalibrationMath.OverallPassFail(computed, existing.CalibrationStandard);
            existing.AsFoundPassFail = CalibrationStandards.IsUsa(existing.CalibrationStandard)
                ? InstrumentCalibrationMath.OverallAsFound(computed)
                : null;
            existing.AsLeftPassFail = CalibrationStandards.IsUsa(existing.CalibrationStandard)
                ? InstrumentCalibrationMath.OverallAsLeft(computed)
                : null;
            CalibrationSnapshot.Apply(existing, instrument, customer, instrument.Dimension);
            CalibrationUncertainty.ApplyToCalibration(existing, existing.CalibrationStandard, uncertainty, computed);
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));

            _context.CalibrationPoint.RemoveRange(existing.Points);
            foreach (var point in computed)
            {
                point.InstrumentCalibrationID = existing.ID;
                _context.CalibrationPoint.Add(point);
            }

            instrument.LastCalibrationDate = existing.CalDate;
            instrument.NextDueDate = InstrumentCalibrationMath.ComputeNextDue(existing.CalDate, instrument.CalibrationIntervalMonths);
            await _context.SaveChangesAsync();
            return RedirectToPage("./Details", new { id = existing.ID });
        }

        private async Task LoadListsAsync()
        {
            var access = await _access.GetAsync(User);
            var customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access).OrderBy(c => c.CustomerName).ToListAsync();
            var instruments = await _access.ScopeInstruments(_context.Instrument.AsNoTracking(), access).OrderBy(i => i.InstrumentID).ToListAsync();
            CustomerList = new SelectList(customers, "CustomerID", "CustomerName", Calibration?.CustomerID);
            InstrumentList = new SelectList(instruments, "InstrumentID", "InstrumentID", Calibration?.InstrumentID);
            var models = await _context.UncertaintyModel.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).ToListAsync();
            UncertaintyModelList = new SelectList(models, "UncertaintyModelID", "Name", Calibration?.UncertaintyModelID);
        }
    }
}
