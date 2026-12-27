using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Micrometer_Calibration_Data
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public IndexModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public IList<Micrometer_Calibration> Micrometer_Calibration { get; set; }
        public bool CanWrite { get; set; }

        public async Task OnGetAsync()
        {
            var access = await _access.GetAsync(User);
            CanWrite = access.CanWrite;
            Micrometer_Calibration = await _access.ScopeMicrometerCalibrations(
                    _context.Micrometer_Calibration.AsNoTracking().Include(m => m.Customer).Include(m => m.Micrometer),
                    access)
                .OrderByDescending(m => m.CalDate)
                .ToListAsync();
        }
    }
}
