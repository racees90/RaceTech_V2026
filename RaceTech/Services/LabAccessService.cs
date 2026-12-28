using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;

namespace RaceTech.Services
{
    public sealed class LabAccess
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsTechnician { get; set; }
        public bool IsCustomer { get; set; }
        public int? LinkedCustomerId { get; set; }

        public bool CanWrite => IsAdmin || IsTechnician;
        public bool CanManageUsers => IsAdmin;
        public bool CanManageCatalog => IsAdmin;
    }

    public class LabAccessService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public LabAccessService(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<LabAccess> GetAsync(ClaimsPrincipal principal)
        {
            var access = new LabAccess
            {
                UserName = AuditStamp.ResolveUserName(principal)
            };

            if (principal?.Identity?.IsAuthenticated != true)
            {
                return access;
            }

            var user = await _userManager.GetUserAsync(principal).ConfigureAwait(false);
            if (user == null)
            {
                return access;
            }

            access.UserId = user.Id;
            access.UserName = user.UserName ?? user.Email ?? access.UserName;
            access.LinkedCustomerId = user.LinkedCustomerId;
            access.IsAdmin = await _userManager.IsInRoleAsync(user, LabRoles.Admin).ConfigureAwait(false);
            access.IsTechnician = await _userManager.IsInRoleAsync(user, LabRoles.Technician).ConfigureAwait(false);
            access.IsCustomer = await _userManager.IsInRoleAsync(user, LabRoles.Customer).ConfigureAwait(false);

            if (!access.IsAdmin && !access.IsTechnician && !access.IsCustomer)
            {
                access.IsTechnician = true;
            }

            return access;
        }

        public IQueryable<Customer> ScopeCustomers(IQueryable<Customer> query, LabAccess access)
        {
            if (access.IsAdmin)
            {
                return query;
            }

            if (access.IsCustomer)
            {
                var linked = access.LinkedCustomerId ?? -1;
                return query.Where(c => c.CustomerID == linked);
            }

            return query.Where(c => c.CreatedBy == access.UserName);
        }

        public IQueryable<Instrument> ScopeInstruments(IQueryable<Instrument> query, LabAccess access)
        {
            if (access.IsAdmin)
            {
                return query;
            }

            query = query.Where(i => !i.IsDeleted);

            if (access.IsCustomer)
            {
                var linked = access.LinkedCustomerId ?? -1;
                return query.Where(i => i.CustomerID == linked);
            }

            return query.Where(i => i.CreatedBy == access.UserName);
        }

        public IQueryable<InstrumentCalibration> ScopeInstrumentCalibrations(IQueryable<InstrumentCalibration> query, LabAccess access)
        {
            if (access.IsAdmin)
            {
                return query;
            }

            if (access.IsCustomer)
            {
                var linked = access.LinkedCustomerId ?? -1;
                return query.Where(c => c.CustomerID == linked);
            }

            return query.Where(c => c.CreatedBy == access.UserName);
        }

        public IQueryable<Micrometer> ScopeMicrometers(IQueryable<Micrometer> query, LabAccess access)
        {
            if (access.IsAdmin)
            {
                return query;
            }

            if (access.IsCustomer)
            {
                var linked = access.LinkedCustomerId ?? -1;
                var micrometerIds = _context.Micrometer_Calibration
                    .Where(c => c.CustomerID == linked)
                    .Select(c => c.MicrometerID);
                return query.Where(m => micrometerIds.Contains(m.MicrometerID));
            }

            return query.Where(m => m.CreatedBy == access.UserName);
        }

        public IQueryable<Micrometer_Calibration> ScopeMicrometerCalibrations(IQueryable<Micrometer_Calibration> query, LabAccess access)
        {
            if (access.IsAdmin)
            {
                return query;
            }

            if (access.IsCustomer)
            {
                var linked = access.LinkedCustomerId ?? -1;
                return query.Where(c => c.CustomerID == linked);
            }

            return query.Where(c => c.CreatedBy == access.UserName);
        }

        public bool CanViewCustomer(Customer customer, LabAccess access)
        {
            if (customer == null)
            {
                return false;
            }

            if (access.IsAdmin)
            {
                return true;
            }

            if (access.IsCustomer)
            {
                return access.LinkedCustomerId == customer.CustomerID;
            }

            return string.Equals(customer.CreatedBy, access.UserName, StringComparison.OrdinalIgnoreCase);
        }

        public bool CanViewOwned(string createdBy, LabAccess access)
        {
            if (access.IsAdmin)
            {
                return true;
            }

            if (access.IsCustomer)
            {
                return false;
            }

            return string.Equals(createdBy, access.UserName, StringComparison.OrdinalIgnoreCase);
        }

        public bool CanViewInstrument(Instrument instrument, LabAccess access)
        {
            if (instrument == null)
            {
                return false;
            }

            if (access.IsAdmin)
            {
                return true;
            }

            if (access.IsCustomer)
            {
                return access.LinkedCustomerId.HasValue && instrument.CustomerID == access.LinkedCustomerId;
            }

            return string.Equals(instrument.CreatedBy, access.UserName, StringComparison.OrdinalIgnoreCase);
        }

        public bool CanViewInstrumentCalibration(InstrumentCalibration calibration, LabAccess access)
        {
            if (calibration == null)
            {
                return false;
            }

            if (access.IsAdmin)
            {
                return true;
            }

            if (access.IsCustomer)
            {
                return access.LinkedCustomerId.HasValue && calibration.CustomerID == access.LinkedCustomerId;
            }

            return string.Equals(calibration.CreatedBy, access.UserName, StringComparison.OrdinalIgnoreCase);
        }

        public bool CanViewMicrometerCalibration(Micrometer_Calibration calibration, LabAccess access)
        {
            if (calibration == null)
            {
                return false;
            }

            if (access.IsAdmin)
            {
                return true;
            }

            if (access.IsCustomer)
            {
                return access.LinkedCustomerId.HasValue && calibration.CustomerID == access.LinkedCustomerId;
            }

            return string.Equals(calibration.CreatedBy, access.UserName, StringComparison.OrdinalIgnoreCase);
        }

        public async Task<bool> AdminExistsAsync()
        {
            var admins = await _userManager.GetUsersInRoleAsync(LabRoles.Admin).ConfigureAwait(false);
            return admins.Count > 0;
        }
    }
}
