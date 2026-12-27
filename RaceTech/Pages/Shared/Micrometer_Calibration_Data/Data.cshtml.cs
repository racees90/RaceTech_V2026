using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;

namespace RaceTech.Pages.Shared.Micrometer_Calibration_Data
{
    public class DataModel : PageModel
    {
        private readonly RaceTech.Data.ApplicationDbContext _context;

        public DataModel(RaceTech.Data.ApplicationDbContext context)
        {
            _context = context;
        }


        public Micrometer_Calibration Micrometer_Calibration { get; set; }


        public Micrometer Micrometer { get; set; }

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



            return Page();
        }


    }
}
