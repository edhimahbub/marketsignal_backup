using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace MarketSignal.Domain.Entities;

[BsonIgnoreExtraElements]
public class NewsItem
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public string Sentiment { get; set; } = "Neutral";
    public decimal ImpactScore { get; set; }
    public decimal RankingScore { get; set; }
    public string? AssetName { get; set; }
    public string? Category { get; set; }
    public string? SourceType { get; set; }
    public string IngestionStatus { get; set; } = "Synced";
    public string? ExternalId { get; set; }
    public DateTime PublishedAt { get; set; }
    public DateTime? AnalyzedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
