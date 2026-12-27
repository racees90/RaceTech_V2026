using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Admin.Users
{
    [Authorize(Roles = LabRoles.Admin)]
    public class CreateModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public CreateModel(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public SelectList CustomerList { get; set; }
        public SelectList RoleList { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            [StringLength(100, MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Initial Password")]
            public string Password { get; set; }

            [Required]
            public string Role { get; set; } = LabRoles.Technician;

            [Display(Name = "Linked Customer")]
            public int? LinkedCustomerId { get; set; }
        }

        public async Task OnGetAsync()
        {
            Input = new InputModel();
            await LoadListsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            await LoadListsAsync();
            if (!LabRoles.All.Contains(Input.Role))
            {
                ModelState.AddModelError("Input.Role", "Select a valid role.");
            }

            if (Input.Role == LabRoles.Customer && (!Input.LinkedCustomerId.HasValue || Input.LinkedCustomerId <= 0))
            {
                ModelState.AddModelError("Input.LinkedCustomerId", "Link this login to a Customer record.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = new ApplicationUser
            {
                UserName = Input.Email,
                Email = Input.Email,
                EmailConfirmed = true,
                LinkedCustomerId = Input.Role == LabRoles.Customer ? Input.LinkedCustomerId : null
            };
            var result = await _userManager.CreateAsync(user, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return Page();
            }

            await _userManager.AddToRoleAsync(user, Input.Role);
            return RedirectToPage("./Index");
        }

        private async Task LoadListsAsync()
        {
            var customers = await _context.Customer.AsNoTracking().OrderBy(c => c.CustomerName).ToListAsync();
            CustomerList = new SelectList(customers, "CustomerID", "CustomerName", Input?.LinkedCustomerId);
            RoleList = new SelectList(LabRoles.All, Input?.Role ?? LabRoles.Technician);
        }
    }
}
