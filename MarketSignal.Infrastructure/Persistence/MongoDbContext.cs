using MarketSignal.Domain.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;

namespace MarketSignal.Infrastructure.Persistence;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IConfiguration configuration)
    {
        var connectionString = configuration["MongoDb:ConnectionString"] ?? "mongodb://localhost:27017";
        var databaseName = configuration["MongoDb:DatabaseName"] ?? "marketsignal_db";

        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);

        EnsureIndexes();
    }

    public IMongoCollection<NewsItem> NewsItems => _database.GetCollection<NewsItem>("news_items");
    public IMongoCollection<SignalAlert> SignalAlerts => _database.GetCollection<SignalAlert>("signal_alerts");
    public IMongoCollection<EarningsEvent> EarningsEvents => _database.GetCollection<EarningsEvent>("earnings_events");
    public IMongoCollection<EconomicEvent> EconomicEvents => _database.GetCollection<EconomicEvent>("economic_events");
    public IMongoCollection<ApiHealthLog> ApiHealthLogs => _database.GetCollection<ApiHealthLog>("api_health_logs");

    public IMongoCollection<SystemStatusSnapshot> SystemStatusSnapshots => _database.GetCollection<SystemStatusSnapshot>("system_status_snapshots");

    private void EnsureIndexes()
    {
        var signalAlertKeys = Builders<SignalAlert>.IndexKeys
            .Ascending(x => x.NewsItemId)
            .Ascending(x => x.Channel)
            .Ascending(x => x.Recipient);

        SignalAlerts.Indexes.CreateOne(new CreateIndexModel<SignalAlert>(
            signalAlertKeys,
            new CreateIndexOptions { Unique = true, Name = "ux_signal_alert_news_channel_recipient" }));

        EconomicEvents.Indexes.CreateOne(new CreateIndexModel<EconomicEvent>(
            Builders<EconomicEvent>.IndexKeys.Ascending(x => x.ExternalId),
            new CreateIndexOptions { Unique = true, Name = "ux_economic_events_external_id" }));

        EconomicEvents.Indexes.CreateOne(new CreateIndexModel<EconomicEvent>(
            Builders<EconomicEvent>.IndexKeys.Descending(x => x.ReleasedAt),
            new CreateIndexOptions { Name = "ix_economic_events_released_at" }));
    }
}
