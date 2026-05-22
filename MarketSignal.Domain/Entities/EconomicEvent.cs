using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MarketSignal.Domain.Entities;

[BsonIgnoreExtraElements]
public class EconomicEvent
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public string SeriesId { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Country { get; set; } = "US";
    public string SourceName { get; set; } = "FRED";
    public string? SourceUrl { get; set; }
    public string? Units { get; set; }
    public decimal? LatestValue { get; set; }
    public decimal? PreviousValue { get; set; }
    public decimal? ChangeValue { get; set; }
    public string ImpactLevel { get; set; } = "Medium";
    public string MarketBias { get; set; } = "Neutral";
    public DateTime ObservationDate { get; set; }
    public DateTime ReleasedAt { get; set; }
    public DateTime LastCheckedAt { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
