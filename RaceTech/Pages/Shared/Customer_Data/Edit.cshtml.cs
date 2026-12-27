using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Customer_Data
{
    [Authorize]
    public class EditModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public EditModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Customer Customer { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Customer = await _context.Customer.AsNoTracking().FirstOrDefaultAsync(m => m.CustomerID == id);

            if (Customer == null)
            {
                return NotFound();
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var existing = await _context.Customer.FirstOrDefaultAsync(c => c.CustomerID == Customer.CustomerID);
            if (existing == null)
            {
                return NotFound();
            }

            if (!string.Equals(existing.ConcurrencyStamp, Customer.ConcurrencyStamp, System.StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "This customer was updated by another user. Reload the page and try again.");
                Customer.ConcurrencyStamp = existing.ConcurrencyStamp;
                return Page();
            }

            existing.CustomerName = Customer.CustomerName;
            existing.CustomerAddress = Customer.CustomerAddress;
            existing.Email = Customer.Email;
            existing.Mobile = Customer.Mobile;
            existing.EnrollmentCustomer = Customer.EnrollmentCustomer;
            AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CustomerExists(Customer.CustomerID))
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, "This customer was updated by another user. Reload the page and try again.");
                return Page();
            }

            return RedirectToPage("./Index");
        }

        private bool CustomerExists(int id)
        {
            return _context.Customer.Any(e => e.CustomerID == id);
        }
    }
}
