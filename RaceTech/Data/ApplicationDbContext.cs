using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RaceTech.Models;

namespace RaceTech.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<RaceTech.Models.Customer> Customer { get; set; }
        public DbSet<RaceTech.Models.Micrometer> Micrometer { get; set; }
        public DbSet<RaceTech.Models.Micrometer_Calibration> Micrometer_Calibration { get; set; }
    }
}
