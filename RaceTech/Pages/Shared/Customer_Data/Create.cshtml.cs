using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Customer_Data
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
        public Customer Customer { get; set; }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            AuditStamp.MarkCreated(Customer, AuditStamp.ResolveUserName(User));
            _context.Customer.Add(Customer);
            await _context.SaveChangesAsync().ConfigureAwait(false);

            return RedirectToPage("./Index");
        }
    }
}
