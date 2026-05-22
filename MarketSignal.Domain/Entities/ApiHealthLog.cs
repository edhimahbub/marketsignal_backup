using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MarketSignal.Domain.Entities;

[BsonIgnoreExtraElements]
public class ApiHealthLog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public bool IsHealthy { get; set; }
    public int StatusCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
}
