using Microsoft.AspNetCore.Identity;

namespace RaceTech.Models
{
    public class ApplicationUser : IdentityUser
    {
        public int? LinkedCustomerId { get; set; }
    }
}
