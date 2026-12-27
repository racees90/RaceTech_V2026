using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;
using RaceTech.Services;

namespace RaceTech.Pages.Shared.Instrument_Data
{
    [Authorize]
    public class DeleteModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DeleteModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Instrument Instrument { get; set; }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            Instrument = await _context.Instrument.AsNoTracking().FirstOrDefaultAsync(i => i.InstrumentID == id);
            return Instrument == null ? NotFound() : Page();
        }

        public async Task<IActionResult> OnPostAsync(string id)
        {
            var existing = await _context.Instrument.FirstOrDefaultAsync(i => i.InstrumentID == id);
            if (existing != null)
            {
                existing.IsActive = false;
                AuditStamp.MarkUpdated(existing, AuditStamp.ResolveUserName(User));
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
