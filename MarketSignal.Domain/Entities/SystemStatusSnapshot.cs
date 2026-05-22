using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MarketSignal.Domain.Entities;

[BsonIgnoreExtraElements]
public class SystemStatusSnapshot
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;
    public int TotalNewsItems { get; set; }
    public int HealthyApis { get; set; }
    public int UnhealthyApis { get; set; }
    public DateTime LastSyncAt { get; set; }
    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
}
