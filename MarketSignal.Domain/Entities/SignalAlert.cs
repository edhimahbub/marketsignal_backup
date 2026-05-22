using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MarketSignal.Domain.Entities;

[BsonIgnoreExtraElements]
public class SignalAlert
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
    public string NewsItemId { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string Recipient { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Payload { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
