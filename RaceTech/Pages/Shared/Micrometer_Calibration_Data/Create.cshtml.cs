using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Micrometer_Calibration_Data
{
    [Authorize(Roles = "Admin,Technician")]
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public CreateModel(ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public SelectList CustomerList { get; set; }
        public SelectList MicrometerList { get; set; }

        [BindProperty]
        public Micrometer_Calibration Micrometer_Calibration { get; set; }

        public async Task OnGetAsync()
        {
            await LoadSelectListsAsync();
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

            var customer = await _context.Customer
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerID == Micrometer_Calibration.CustomerID);
            if (customer == null)
            {
                ModelState.AddModelError("Micrometer_Calibration.CustomerID", "Select a valid customer.");
                await LoadSelectListsAsync();
                return Page();
            }

            var micrometerExists = await _context.Micrometer
                .AsNoTracking()
                .AnyAsync(m => m.MicrometerID == Micrometer_Calibration.MicrometerID);
            if (!micrometerExists)
            {
                ModelState.AddModelError("Micrometer_Calibration.MicrometerID", "Select a valid micrometer.");
                await LoadSelectListsAsync();
                return Page();
            }

            Micrometer_Calibration.CustomerName = customer.CustomerName;
            AuditStamp.MarkCreated(Micrometer_Calibration, AuditStamp.ResolveUserName(User));
            _context.Micrometer_Calibration.Add(Micrometer_Calibration);
            await _context.SaveChangesAsync();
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

            CustomerList = new SelectList(customers, "CustomerID", "CustomerName");
            MicrometerList = new SelectList(micrometers, "MicrometerID", "MicrometerID");
        }
    }
}
