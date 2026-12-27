using System;

namespace RaceTech.Models
{
    public interface IAuditableRecord
    {
        string CreatedBy { get; set; }
        DateTime CreatedAtUtc { get; set; }
        string UpdatedBy { get; set; }
        DateTime UpdatedAtUtc { get; set; }
        string ClientSyncId { get; set; }
        string ConcurrencyStamp { get; set; }
    }
}
