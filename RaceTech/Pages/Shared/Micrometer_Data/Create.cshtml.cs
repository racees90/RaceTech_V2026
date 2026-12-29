using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Micrometer_Data
{
    [Authorize(Roles = "Admin,Technician")]
    public class CreateModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public CreateModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult OnGet()
        {
            return Page();
        }

        [BindProperty]
        public Micrometer Micrometer { get; set; }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var exists = await _context.Micrometer.AnyAsync(m => m.MicrometerID == Micrometer.MicrometerID);
            if (exists)
            {
                ModelState.AddModelError("Micrometer.MicrometerID", "A micrometer with this ID already exists.");
                return Page();
            }

            AuditStamp.MarkCreated(Micrometer, AuditStamp.ResolveUserName(User));
            _context.Micrometer.Add(Micrometer);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            LabCatalogSeeder.BackfillMicrometers(_context);

            return RedirectToPage("./Index");
        }
    }
}
