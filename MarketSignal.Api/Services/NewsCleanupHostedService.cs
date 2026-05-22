using MarketSignal.Api.Options;
using MarketSignal.Domain.Entities;
using MarketSignal.Infrastructure.Persistence;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace MarketSignal.Api.Services;

public class NewsCleanupHostedService(
    MongoDbContext dbContext,
    IOptions<SignalAlertOptions> options,
    ILogger<NewsCleanupHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await CleanupAsync(stoppingToken);

            var interval = TimeSpan.FromMinutes(Math.Max(1, options.Value.CleanupIntervalMinutes));
            await Task.Delay(interval, stoppingToken);
        }
    }

    private async Task CleanupAsync(CancellationToken cancellationToken)
    {
        try
        {
            var now = DateTime.UtcNow;
            var newsCutoff = now.AddMinutes(-Math.Max(1, options.Value.NewsRetentionMinutes));
            var signalCutoff = now.AddMinutes(-Math.Max(1, options.Value.SignalDeliveryRetentionMinutes));
            var earningsCutoff = now.AddDays(-Math.Max(1, options.Value.EarningsRetentionDays));
            var economicEventsCutoff = now.AddDays(-Math.Max(1, options.Value.EconomicEventsRetentionDays));
            var earningsFilter = Builders<NewsItem>.Filter.Or(
                Builders<NewsItem>.Filter.Regex(x => x.Category, new BsonRegularExpression("earnings?", "i")),
                Builders<NewsItem>.Filter.Regex(x => x.SourceType, new BsonRegularExpression("earnings?", "i")));

            var deletedNews = await dbContext.NewsItems.DeleteManyAsync(
                Builders<NewsItem>.Filter.And(
                    Builders<NewsItem>.Filter.Lt(x => x.CreatedAt, newsCutoff),
                    Builders<NewsItem>.Filter.Not(earningsFilter)),
                cancellationToken);

            var deletedEarnings = await dbContext.NewsItems.DeleteManyAsync(
                Builders<NewsItem>.Filter.And(
                    Builders<NewsItem>.Filter.Lt(x => x.CreatedAt, earningsCutoff),
                    earningsFilter),
                cancellationToken);

            var deletedSignalAlerts = await dbContext.SignalAlerts.DeleteManyAsync(
                Builders<SignalAlert>.Filter.Lt(x => x.CreatedAt, signalCutoff),
                cancellationToken);

            var deletedEarningsEvents = await dbContext.EarningsEvents.DeleteManyAsync(
                Builders<EarningsEvent>.Filter.Lt(x => x.ReportDate, earningsCutoff),
                cancellationToken);

            var deletedEconomicEvents = await dbContext.EconomicEvents.DeleteManyAsync(
                Builders<EconomicEvent>.Filter.Lt(x => x.ReleasedAt, economicEventsCutoff),
                cancellationToken);

            logger.LogInformation(
                "Cleanup completed. Deleted {NewsCount} market news, {EarningsCount} earnings news, {SignalAlertCount} signal alerts, {EarningsEventCount} earnings events, and {EconomicEventCount} economic events.",
                deletedNews.DeletedCount,
                deletedEarnings.DeletedCount,
                deletedSignalAlerts.DeletedCount,
                deletedEarningsEvents.DeletedCount,
                deletedEconomicEvents.DeletedCount);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "News cleanup job failed.");
        }
    }
}
