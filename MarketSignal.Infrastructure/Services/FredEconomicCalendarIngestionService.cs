using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MarketSignal.Domain.Entities;
using MarketSignal.Infrastructure.Options;
using MarketSignal.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MarketSignal.Infrastructure.Services;

public interface IFredEconomicCalendarIngestionService
{
    Task<int> IngestAsync(CancellationToken cancellationToken = default);
}

public class FredEconomicCalendarIngestionService(
    HttpClient httpClient,
    MongoDbContext dbContext,
    IOptions<FredOptions> fredOptions,
    ILogger<FredEconomicCalendarIngestionService> logger) : IFredEconomicCalendarIngestionService
{
    public async Task<int> IngestAsync(CancellationToken cancellationToken = default)
    {
        var options = fredOptions.Value;
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            logger.LogWarning("FRED ingestion skipped because Fred:ApiKey is missing.");
            return 0;
        }

        var inserted = 0;
        foreach (var series in options.Series.Where(x => !string.IsNullOrWhiteSpace(x.SeriesId)))
        {
            var observations = await GetLatestObservationsAsync(options, series.SeriesId, cancellationToken);
            if (observations.Count == 0)
            {
                continue;
            }

            var latest = observations[^1];
            var previous = observations.Count > 1 ? observations[^2] : null;
            var externalId = $"FRED:{series.SeriesId}:{latest.Date:yyyy-MM-dd}:{latest.Value}";

            var exists = await dbContext.EconomicEvents
                .Find(x => x.ExternalId == externalId)
                .AnyAsync(cancellationToken);

            if (exists)
            {
                continue;
            }

            var change = previous is null ? (decimal?)null : latest.Value - previous.Value;
            var marketBias = ResolveMarketBias(series.SeriesId, change);
            var eventName = string.IsNullOrWhiteSpace(series.Name) ? series.SeriesId : series.Name;
            var releasedAt = DateTime.UtcNow;
            var sourceUrl = $"https://fred.stlouisfed.org/series/{series.SeriesId}";

            await dbContext.EconomicEvents.InsertOneAsync(new EconomicEvent
            {
                ExternalId = externalId,
                SeriesId = series.SeriesId,
                EventName = eventName,
                Category = string.IsNullOrWhiteSpace(series.Category) ? "Macro" : series.Category,
                Country = "US",
                SourceName = "FRED",
                SourceUrl = sourceUrl,
                Units = series.Units,
                LatestValue = latest.Value,
                PreviousValue = previous?.Value,
                ChangeValue = change,
                ImpactLevel = string.IsNullOrWhiteSpace(series.ImpactLevel) ? "Medium" : series.ImpactLevel,
                MarketBias = marketBias,
                ObservationDate = latest.Date,
                ReleasedAt = releasedAt,
                LastCheckedAt = releasedAt,
                CreatedAt = releasedAt
            }, cancellationToken: cancellationToken);

            if (IsHighImpact(series.ImpactLevel))
            {
                await dbContext.NewsItems.InsertOneAsync(new NewsItem
                {
                    Title = $"Macro update: {eventName} {FormatValue(latest.Value, series.Units)}",
                    Summary = BuildSummary(eventName, latest.Value, previous?.Value, change, series.Units, marketBias),
                    SourceName = "FRED Economic Calendar",
                    SourceUrl = sourceUrl,
                    Sentiment = marketBias.Contains("Bullish", StringComparison.OrdinalIgnoreCase)
                        ? "Positive"
                        : marketBias.Contains("Bearish", StringComparison.OrdinalIgnoreCase)
                            ? "Negative"
                            : "Neutral",
                    ImpactScore = 85,
                    RankingScore = 82,
                    PublishedAt = releasedAt,
                    CreatedAt = releasedAt,
                    IngestionStatus = "Synced",
                    ExternalId = externalId,
                    Category = "Economic Calendar",
                    SourceType = "Macro"
                }, cancellationToken: cancellationToken);
            }

            inserted++;
        }

        return inserted;
    }

    private async Task<List<FredObservation>> GetLatestObservationsAsync(
        FredOptions options,
        string seriesId,
        CancellationToken cancellationToken)
    {
        var url = $"{options.BaseUrl.TrimEnd('/')}/series/observations" +
            $"?series_id={Uri.EscapeDataString(seriesId)}" +
            $"&api_key={Uri.EscapeDataString(options.ApiKey!)}" +
            "&file_type=json&sort_order=desc&limit=2";

        var response = await httpClient.GetFromJsonAsync<FredObservationResponse>(url, cancellationToken);
        return response?.Observations?
            .Where(x => decimal.TryParse(x.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
            .Select(x => new FredObservation(
                DateTime.SpecifyKind(DateTime.Parse(x.Date, CultureInfo.InvariantCulture), DateTimeKind.Utc),
                decimal.Parse(x.Value, NumberStyles.Any, CultureInfo.InvariantCulture)))
            .OrderBy(x => x.Date)
            .ToList() ?? [];
    }

    private static bool IsHighImpact(string impactLevel)
        => impactLevel.Equals("High", StringComparison.OrdinalIgnoreCase);

    private static string ResolveMarketBias(string seriesId, decimal? change)
    {
        if (change is null || change == 0)
        {
            return "Neutral";
        }

        var increased = change > 0;
        return seriesId.ToUpperInvariant() switch
        {
            "CPIAUCSL" or "CPILFESL" or "PCEPI" => increased
                ? "Hot inflation: bearish equities, bullish USD/yields"
                : "Cooler inflation: bullish equities, bearish USD/yields",
            "UNRATE" => increased
                ? "Labor weakening: bearish growth, potentially dovish Fed"
                : "Labor strengthening: bullish growth, potentially hawkish Fed",
            "PAYEMS" => increased
                ? "Jobs stronger: bullish growth, potentially hawkish Fed"
                : "Jobs weaker: bearish growth, potentially dovish Fed",
            "FEDFUNDS" => increased
                ? "Rates higher: bearish equities, bullish USD/yields"
                : "Rates lower: bullish equities, bearish USD/yields",
            "GDP" => increased
                ? "Growth stronger: bullish equities"
                : "Growth weaker: bearish equities",
            _ => increased ? "Value increased" : "Value decreased"
        };
    }

    private static string BuildSummary(
        string eventName,
        decimal latestValue,
        decimal? previousValue,
        decimal? change,
        string units,
        string marketBias)
    {
        var previous = previousValue is null ? "no previous value" : FormatValue(previousValue.Value, units);
        var changeText = change is null ? "n/a" : FormatValue(change.Value, units);
        return $"{eventName} updated to {FormatValue(latestValue, units)} from {previous}. Change: {changeText}. Market bias: {marketBias}.";
    }

    private static string FormatValue(decimal value, string units)
        => string.IsNullOrWhiteSpace(units)
            ? value.ToString("0.####", CultureInfo.InvariantCulture)
            : $"{value.ToString("0.####", CultureInfo.InvariantCulture)} {units}";

    private sealed record FredObservation(DateTime Date, decimal Value);

    private sealed class FredObservationResponse
    {
        [JsonPropertyName("observations")]
        public List<FredObservationDto>? Observations { get; set; }
    }

    private sealed class FredObservationDto
    {
        [JsonPropertyName("date")]
        public string Date { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
