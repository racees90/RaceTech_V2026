using System.Collections.Generic;
using System.Text.Json;

namespace RaceTech.Sync
{
    public class SyncBatchRequest
    {
        public List<SyncItemRequest> Items { get; set; } = new List<SyncItemRequest>();
    }

    public class SyncItemRequest
    {
        public string EntityType { get; set; }
        public string Operation { get; set; }
        public string ClientSyncId { get; set; }
        public JsonElement Payload { get; set; }
    }

    public class SyncBatchResponse
    {
        public List<SyncItemResult> Results { get; set; } = new List<SyncItemResult>();
    }

    public class SyncItemResult
    {
        public string ClientSyncId { get; set; }
        public string EntityType { get; set; }
        public string Status { get; set; }
        public bool Duplicate { get; set; }
        public string ServerId { get; set; }
        public string Error { get; set; }
    }
}
