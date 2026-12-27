using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Micrometer_Calibration_Data
{
    public class EditModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public EditModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Micrometer_Calibration Micrometer_Calibration { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Micrometer_Calibration = await _context.Micrometer_Calibration
                .Include(m => m.Customer)
                .Include(m => m.Micrometer).FirstOrDefaultAsync(m => m.ID == id);

            if (Micrometer_Calibration == null)
            {
                return NotFound();
            }
           ViewData["CustomerID"] = new SelectList(_context.Customer, "CustomerID", "CustomerID");
           ViewData["MicrometerID"] = new SelectList(_context.Micrometer, "MicrometerID", "MicrometerID");
            return Page();
        }

        // To protect from overposting attacks, enable the specific properties you want to bind to, for
        // more details, see https://aka.ms/RazorPagesCRUD.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            _context.Attach(Micrometer_Calibration).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!Micrometer_CalibrationExists(Micrometer_Calibration.ID))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return RedirectToPage("./Index");
        }

        private bool Micrometer_CalibrationExists(int id)
        {
            return _context.Micrometer_Calibration.Any(e => e.ID == id);
        }
    }
}
