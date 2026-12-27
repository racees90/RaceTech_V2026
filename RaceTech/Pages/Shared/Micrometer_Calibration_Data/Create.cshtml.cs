using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using RaceTech.Data;
using RaceTech.Models;

namespace RaceTech.Pages.Micrometer_Calibration_Data
{
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public CreateModel(ApplicationDbContext context)
        {
            _context = context;
        }

        // ✔ These MUST exist
        public SelectList CustomerList { get; set; }
        public SelectList MicrometerList { get; set; }

        [BindProperty]
        public Micrometer_Calibration Micrometer_Calibration { get; set; }

        public async Task OnGetAsync()
        {
            CustomerList = new SelectList(
                _context.Customer,
                "CustomerID",
                "CustomerName"
            );

            MicrometerList = new SelectList(
                _context.Micrometer,
                "MicrometerID",
                "MicrometerID"
            );
        }

        public async Task<IActionResult> OnPostAsync()
        {

            var postedCustomerId = Micrometer_Calibration.CustomerID;

            if (!ModelState.IsValid)
            {
                CustomerList = new SelectList(_context.Customer, "CustomerID", "CustomerName");
                MicrometerList = new SelectList(_context.Micrometer, "MicrometerID", "MicrometerID");
                return Page();
            }

            _context.Micrometer_Calibration.Add(Micrometer_Calibration);
            await _context.SaveChangesAsync();
            return RedirectToPage("./Index");
        }
    }
}