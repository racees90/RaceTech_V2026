using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Admin.Users
{
    [Authorize(Roles = LabRoles.Admin)]
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public IndexModel(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public IList<AdminUserRow> Users { get; set; } = new List<AdminUserRow>();

        public async Task OnGetAsync()
        {
            var customers = await _context.Customer.AsNoTracking().ToDictionaryAsync(c => c.CustomerID, c => c.CustomerName);
            foreach (var user in _userManager.Users.OrderBy(u => u.Email).ToList())
            {
                var roles = await _userManager.GetRolesAsync(user);
                var locked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
                Users.Add(new AdminUserRow
                {
                    Id = user.Id,
                    Email = user.Email ?? user.UserName,
                    Role = roles.FirstOrDefault() ?? LabRoles.Technician,
                    LinkedCustomer = user.LinkedCustomerId.HasValue && customers.ContainsKey(user.LinkedCustomerId.Value)
                        ? customers[user.LinkedCustomerId.Value]
                        : "—",
                    Status = locked ? "Locked" : "Active",
                    EmailConfirmed = user.EmailConfirmed
                });
            }
        }
    }

    public class AdminUserRow
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string LinkedCustomer { get; set; }
        public string Status { get; set; }
        public bool EmailConfirmed { get; set; }
    }
}
