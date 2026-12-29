using System;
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
    public class EditModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly PasswordResetService _resets;

        public EditModel(UserManager<ApplicationUser> userManager, ApplicationDbContext context, PasswordResetService resets)
        {
            _userManager = userManager;
            _context = context;
            _resets = resets;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public SelectList CustomerList { get; set; }
        public SelectList RoleList { get; set; }
        public string Status { get; set; }
        public bool IsSelf { get; set; }
        public string GeneratedResetUrl { get; set; }

        public class InputModel
        {
            public string Id { get; set; }
            public string Email { get; set; }

            [Required]
            public string Role { get; set; }

            public int? LinkedCustomerId { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Temporary Password")]
            public string NewPassword { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            await LoadAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.FindByIdAsync(Input.Id);
            if (user == null)
            {
                return NotFound();
            }

            if (Input.Role == LabRoles.Customer && (!Input.LinkedCustomerId.HasValue || Input.LinkedCustomerId <= 0))
            {
                ModelState.AddModelError("Input.LinkedCustomerId", "Link this login to a Customer record.");
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Contains(LabRoles.Admin) && Input.Role != LabRoles.Admin && await IsLastAdminAsync(user.Id))
            {
                ModelState.AddModelError(string.Empty, "The last Admin cannot be demoted.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAsync(user);
                return Page();
            }

            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, Input.Role);
            user.LinkedCustomerId = Input.Role == LabRoles.Customer ? Input.LinkedCustomerId : null;
            await _userManager.UpdateAsync(user);
            return RedirectToPage("./Index");
        }

        public async Task<IActionResult> OnPostLockAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (string.Equals(user.Id, _userManager.GetUserId(User), StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "You cannot lock your own account.");
                await LoadAsync(user);
                return Page();
            }

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            return RedirectToPage("./Index");
        }

        public async Task<IActionResult> OnPostUnlockAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            await _userManager.SetLockoutEndDateAsync(user, null);
            return RedirectToPage("./Index");
        }

        public async Task<IActionResult> OnPostGenerateResetLinkAsync()
        {
            var user = await _userManager.FindByIdAsync(Input.Id);
            if (user == null)
            {
                return NotFound();
            }

            if (await _resets.IsDisabledAsync(user))
            {
                ModelState.AddModelError(string.Empty, "Unlock this account before generating a reset link.");
                await LoadAsync(user);
                return Page();
            }

            GeneratedResetUrl = await _resets.CreateResetUrlAsync(Request, user);
            await LoadAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostResetPasswordAsync()
        {
            var user = await _userManager.FindByIdAsync(Input.Id);
            if (user == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(Input.NewPassword))
            {
                ModelState.AddModelError("Input.NewPassword", "Enter a temporary password.");
                await LoadAsync(user);
                return Page();
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, Input.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                await LoadAsync(user);
                return Page();
            }

            return RedirectToPage("./Index");
        }

        public async Task<IActionResult> OnPostDeleteAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (string.Equals(user.Id, _userManager.GetUserId(User), StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "You cannot delete your own account.");
                await LoadAsync(user);
                return Page();
            }

            if (await _userManager.IsInRoleAsync(user, LabRoles.Admin) && await IsLastAdminAsync(user.Id))
            {
                ModelState.AddModelError(string.Empty, "The last Admin cannot be deleted.");
                await LoadAsync(user);
                return Page();
            }

            await _userManager.DeleteAsync(user);
            return RedirectToPage("./Index");
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            Input = new InputModel
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName,
                Role = roles.FirstOrDefault() ?? LabRoles.Technician,
                LinkedCustomerId = user.LinkedCustomerId
            };
            Status = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow ? "Locked" : "Active";
            IsSelf = string.Equals(user.Id, _userManager.GetUserId(User), StringComparison.Ordinal);
            var customers = await _context.Customer.AsNoTracking().OrderBy(c => c.CustomerName).ToListAsync();
            CustomerList = new SelectList(customers, "CustomerID", "CustomerName", Input.LinkedCustomerId);
            RoleList = new SelectList(LabRoles.All, Input.Role);
        }

        private async Task<bool> IsLastAdminAsync(string userId)
        {
            var admins = await _userManager.GetUsersInRoleAsync(LabRoles.Admin);
            return admins.Count == 1 && admins[0].Id == userId;
        }
    }
}
