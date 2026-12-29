using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.UncertaintyModel_Data
{
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public IndexModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public IList<UncertaintyModel> Models { get; set; }
        public bool CanWrite { get; set; }

        public async Task OnGetAsync()
        {
            var access = await _access.GetAsync(User);
            CanWrite = access.CanWrite;
            Models = await _context.UncertaintyModel
                .AsNoTracking()
                .Include(m => m.Dimension)
                .Include(m => m.Contributors)
                .OrderBy(m => m.Name)
                .ToListAsync();
        }
    }
}
