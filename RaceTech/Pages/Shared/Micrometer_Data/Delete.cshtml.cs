using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Micrometer_Data
{
    public class DeleteModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DeleteModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Micrometer Micrometer { get; set; }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer = await _context.Micrometer.FirstOrDefaultAsync(m => m.MicrometerID == id);

            if (Micrometer == null)
            {
                return NotFound();
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer = await _context.Micrometer.FindAsync(id);

            if (Micrometer != null)
            {
                _context.Micrometer.Remove(Micrometer);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
