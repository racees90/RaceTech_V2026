using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RaceTech.Services;

namespace RaceTech.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ForgotPasswordModel : PageModel
    {
        private readonly PasswordResetService _resets;

        public ForgotPasswordModel(PasswordResetService resets)
        {
            _resets = resets;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public bool EmailConfigured { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }
        }

        public void OnGet()
        {
            EmailConfigured = _resets.EmailConfigured;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            EmailConfigured = _resets.EmailConfigured;
            if (!EmailConfigured)
            {
                return Page();
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            await _resets.RequestResetAsync(HttpContext, Input.Email);
            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}
