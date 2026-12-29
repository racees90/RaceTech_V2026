using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly LabAccessService _access;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            LabAccessService access,
            ILogger<RegisterModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _access = access;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public bool RegistrationOpen { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            RegistrationOpen = await IsBootstrapRegistrationOpenAsync();
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl = returnUrl ?? Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            await BootstrapRegistrationLock.WaitAsync().ConfigureAwait(false);
            try
            {
                RegistrationOpen = await IsBootstrapRegistrationOpenAsync();
                if (!RegistrationOpen)
                {
                    ModelState.AddModelError(string.Empty, "Accounts are managed by the lab administrator.");
                    return Page();
                }

                if (ModelState.IsValid)
                {
                    var isFirstAdmin = !await _access.AdminExistsAsync();
                    var user = new ApplicationUser
                    {
                        UserName = Input.Email,
                        Email = Input.Email,
                        EmailConfirmed = isFirstAdmin
                    };
                    var result = await _userManager.CreateAsync(user, Input.Password);
                    if (result.Succeeded)
                    {
                        _logger.LogInformation("User created a new account with password.");
                        if (isFirstAdmin && !await _access.AdminExistsAsync())
                        {
                            await _userManager.AddToRoleAsync(user, LabRoles.Admin);
                        }
                        else
                        {
                            await _userManager.AddToRoleAsync(user, LabRoles.Technician);
                        }

                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return LocalRedirect(returnUrl);
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }

                return Page();
            }
            finally
            {
                BootstrapRegistrationLock.Release();
            }
        }

        private static readonly SemaphoreSlim BootstrapRegistrationLock = new SemaphoreSlim(1, 1);

        private async Task<bool> IsBootstrapRegistrationOpenAsync()
        {
            if (await _access.AdminExistsAsync())
            {
                return false;
            }

            return _userManager.Users.Count() == 0;
        }
    }
}
