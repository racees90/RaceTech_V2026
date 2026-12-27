using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RaceTech.Services;

namespace RaceTech.Pages
{
    [AllowAnonymous]
    public class IndexModel : PageModel
    {
        private readonly DashboardService _dashboard;
        private readonly LabAccessService _access;

        public IndexModel(DashboardService dashboard, LabAccessService access)
        {
            _dashboard = dashboard;
            _access = access;
        }

        public DashboardSnapshot Snapshot { get; set; }
        public bool CanWrite { get; set; }
        public bool CanManageCatalog { get; set; }
        public bool RegistrationOpen { get; set; }

        public async Task OnGetAsync()
        {
            RegistrationOpen = !await _access.AdminExistsAsync();
            if (User?.Identity?.IsAuthenticated == true)
            {
                var access = await _access.GetAsync(User);
                CanWrite = access.CanWrite;
                CanManageCatalog = access.CanManageCatalog;
                Snapshot = await _dashboard.LoadAsync(access, _access);
            }
        }
    }
}
