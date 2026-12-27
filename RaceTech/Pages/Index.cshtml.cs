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

        public IndexModel(DashboardService dashboard)
        {
            _dashboard = dashboard;
        }

        public DashboardSnapshot Snapshot { get; set; }

        public async Task OnGetAsync()
        {
            if (User?.Identity?.IsAuthenticated == true)
            {
                Snapshot = await _dashboard.LoadAsync();
            }
        }
    }
}
