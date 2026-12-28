using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.UncertaintyModel_Data
{
    public class DetailsModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;
        private readonly LabAccessService _access;

        public DetailsModel(RaceTech.Data.ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public UncertaintyModel UncertaintyModel { get; set; }
        public bool CanWrite { get; set; }
        public double CombinedTypeB { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            UncertaintyModel = await _context.UncertaintyModel
                .AsNoTracking()
                .Include(m => m.Dimension)
                .Include(m => m.Contributors)
                .FirstOrDefaultAsync(m => m.UncertaintyModelID == id);
            if (UncertaintyModel == null)
            {
                return NotFound();
            }

            var access = await _access.GetAsync(User);
            CanWrite = access.CanWrite;
            var preview = GumUncertaintyMath.EvaluateModel(new double[0], UncertaintyModel, UncertaintyModel.Contributors);
            CombinedTypeB = preview.CombinedStandardUncertainty;
            UncertaintyModel.Contributors = UncertaintyModel.Contributors?.OrderBy(c => c.Name).ToList();
            return Page();
        }
    }
}
