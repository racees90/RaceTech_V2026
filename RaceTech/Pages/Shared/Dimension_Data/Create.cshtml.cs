using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Dimension_Data
{
    [Authorize(Roles = "Admin")]
    public class CreateModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public CreateModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Dimension Dimension { get; set; }

        public IActionResult OnGet()
        {
            Dimension = new Dimension
            {
                IsActive = true,
                DefaultTolerance = 0.01,
                ColorAccent = "#38bdf8",
                Icon = "◆"
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var exists = await _context.Dimension.AnyAsync(d => d.Name == Dimension.Name);
            if (exists)
            {
                ModelState.AddModelError("Dimension.Name", "A dimension with this name already exists.");
                return Page();
            }

            Dimension.IsActive = true;
            AuditStamp.MarkCreated(Dimension, AuditStamp.ResolveUserName(User));
            _context.Dimension.Add(Dimension);
            await _context.SaveChangesAsync();
            return RedirectToPage("./Index");
        }
    }
}
