using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Micrometer_Calibration_Data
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
        public Micrometer_Calibration Micrometer_Calibration { get; set; }

        public SelectList CustomerList { get; set; }
        public SelectList MicrometerList { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer_Calibration = await _context.Micrometer_Calibration
                .AsNoTracking()
                .Include(m => m.Customer)
                .Include(m => m.Micrometer)
                .FirstOrDefaultAsync(m => m.ID == id);

            if (Micrometer_Calibration == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewMicrometerCalibration(Micrometer_Calibration, access))
            {
                return Forbid();
            }

            await LoadSelectListsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (Micrometer_Calibration == null || Micrometer_Calibration.CustomerID <= 0)
            {
                ModelState.AddModelError("Micrometer_Calibration.CustomerID", "Select a valid customer.");
            }

            if (!ModelState.IsValid)
            {
                await LoadSelectListsAsync();
                return Page();
            }

            var existing = await _context.Micrometer_Calibration
                .FirstOrDefaultAsync(c => c.ID == Micrometer_Calibration.ID);
            if (existing == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            if (!_access.CanViewMicrometerCalibration(existing, access))
            {
                return Forbid();
            }

            if (!string.Equals(existing.ConcurrencyStamp, Micrometer_Calibration.ConcurrencyStamp, System.StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "This calibration was updated by another user. Reload the page and try again.");
                Micrometer_Calibration.ConcurrencyStamp = existing.ConcurrencyStamp;
                await LoadSelectListsAsync();
                return Page();
            }

            var customer = await _context.Customer
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerID == Micrometer_Calibration.CustomerID);
            if (customer == null)
            {
                ModelState.AddModelError("Micrometer_Calibration.CustomerID", "Select a valid customer.");
                await LoadSelectListsAsync();
                return Page();
            }

            existing.CustomerID = Micrometer_Calibration.CustomerID;
            existing.MicrometerID = Micrometer_Calibration.MicrometerID;
            existing.CustomerName = customer.CustomerName;
            existing.DimP1 = Micrometer_Calibration.DimP1;
            existing.DimP2 = Micrometer_Calibration.DimP2;
            existing.DimP3 = Micrometer_Calibration.DimP3;
            existing.DimP4 = Micrometer_Calibration.DimP4;
            existing.DimP5 = Micrometer_Calibration.DimP5;
            existing.Read1 = Micrometer_Calibration.Read1;
            existing.Read2 = Micrometer_Calibration.Read2;
            existing.Read3 = Micrometer_Calibration.Read3;
            existing.Read4 = Micrometer_Calibration.Read4;
            existing.Read5 = Micrometer_Calibration.Read5;
            existing.Read6 = Micrometer_Calibration.Read6;
            existing.Read7 = Micrometer_Calibration.Read7;
            existing.Read8 = Micrometer_Calibration.Read8;
            existing.Read9 = Micrometer_Calibration.Read9;
            existing.Read10 = Micrometer_Calibration.Read10;
            existing.Read11 = Micrometer_Calibration.Read11;
            existing.Read12 = Micrometer_Calibration.Read12;
            existing.Read13 = Micrometer_Calibration.Read13;
            existing.Read14 = Micrometer_Calibration.Read14;
            existing.Read15 = Micrometer_Calibration.Read15;
            existing.CalDate = Micrometer_Calibration.CalDate;
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!Micrometer_CalibrationExists(Micrometer_Calibration.ID))
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, "This calibration was updated by another user. Reload the page and try again.");
                await LoadSelectListsAsync();
                return Page();
            }

            return RedirectToPage("./Index");
        }

        private async Task LoadSelectListsAsync()
        {
            var access = await _access.GetAsync(User);
            var customers = await _access.ScopeCustomers(_context.Customer.AsNoTracking(), access)
                .OrderBy(c => c.CustomerName)
                .ToListAsync();
            var micrometers = await _access.ScopeMicrometers(_context.Micrometer.AsNoTracking(), access)
                .OrderBy(m => m.MicrometerID)
                .ToListAsync();

            CustomerList = new SelectList(
                customers,
                "CustomerID",
                "CustomerName",
                Micrometer_Calibration?.CustomerID);
            MicrometerList = new SelectList(
                micrometers,
                "MicrometerID",
                "MicrometerID",
                Micrometer_Calibration?.MicrometerID);
        }

        private bool Micrometer_CalibrationExists(int id)
        {
            return _context.Micrometer_Calibration.Any(e => e.ID == id);
        }
    }
}
