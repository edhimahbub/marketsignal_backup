using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MarketSignal.Domain.Entities;

[BsonIgnoreExtraElements]
public class EarningsEvent
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string Symbol { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public DateTime ReportDate { get; set; }
    public string? FiscalPeriod { get; set; }
    public int? FiscalYear { get; set; }
    public string? TimeOfDay { get; set; }
    public decimal? EpsEstimate { get; set; }
    public decimal? EpsActual { get; set; }
    public decimal? RevenueEstimate { get; set; }
    public decimal? RevenueActual { get; set; }
    public decimal? SurprisePercent { get; set; }
    public string Status { get; set; } = "Upcoming";
    public string SourceName { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}