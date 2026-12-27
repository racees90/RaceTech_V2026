using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RaceTech.Services;
using RaceTech.Sync;

namespace RaceTech.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/sync")]
    public class SyncController : ControllerBase
    {
        private readonly LabSyncService _syncService;

        public SyncController(LabSyncService syncService)
        {
            _syncService = syncService;
        }

        [HttpGet("ping")]
        [IgnoreAntiforgeryToken]
        public IActionResult Ping()
        {
            return Ok(new
            {
                status = "ok",
                user = User?.Identity?.Name
            });
        }

        [HttpPost("batch")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Batch([FromBody] SyncBatchRequest request)
        {
            if (User.IsInRole("Customer") && !User.IsInRole("Admin") && !User.IsInRole("Technician"))
            {
                return Forbid();
            }

            var userName = AuditStamp.ResolveUserName(User);
            var response = await _syncService.ApplyBatchAsync(request, userName, User).ConfigureAwait(false);
            return Ok(response);
        }
    }
}
