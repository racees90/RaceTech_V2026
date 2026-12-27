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
    public class DetailsModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public DetailsModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public Customer Customer { get; set; }
        public bool CanWrite { get; set; }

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

            var access = await _access.GetAsync(User);
            if (!_access.CanViewCustomer(Customer, access))
            {
                return Forbid();
            }

            CanWrite = access.CanWrite;
            return Page();
        }
    }
}
