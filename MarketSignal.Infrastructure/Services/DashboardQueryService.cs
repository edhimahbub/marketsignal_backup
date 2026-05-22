using MarketSignal.Application.DTOs;
using MarketSignal.Application.Interfaces;
using MarketSignal.Infrastructure.Persistence;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using System.Globalization;

namespace MarketSignal.Infrastructure.Services;

public class DashboardQueryService(MongoDbContext dbContext) : IDashboardQueryService
{
    public async Task<IReadOnlyList<NewsCardDto>> GetLatestNewsAsync(CancellationToken cancellationToken = default)
    {
        var result = await GetNewsAsync(new DashboardNewsQueryDto(Page: 1, PageSize: 20, Sort: "latest"), cancellationToken);
        return result.Items;
    }

    public async Task<PagedResultDto<NewsCardDto>> GetNewsAsync(DashboardNewsQueryDto query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize,
        };

        var sourceFilter = query.Source?.Trim();
        var sentimentFilter = query.Sentiment?.Trim();
        var statusFilter = query.Status?.Trim();
        var search = query.Search?.Trim();
        var sort = query.Sort?.Trim().ToLowerInvariant();

        var newsQuery = dbContext.NewsItems.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var loweredSearch = search.ToLower();
            newsQuery = newsQuery.Where(x =>
                x.Title.ToLower().Contains(loweredSearch)
                || (x.Summary != null && x.Summary.ToLower().Contains(loweredSearch))
                || x.SourceName.ToLower().Contains(loweredSearch)
                || (x.AssetName != null && x.AssetName.ToLower().Contains(loweredSearch))
                || (x.Category != null && x.Category.ToLower().Contains(loweredSearch)));
        }

        if (!string.IsNullOrWhiteSpace(sourceFilter) && !sourceFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            newsQuery = newsQuery.Where(x => x.SourceName == sourceFilter);
        }

        if (!string.IsNullOrWhiteSpace(sentimentFilter) && !sentimentFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            newsQuery = newsQuery.Where(x => x.Sentiment == sentimentFilter);
        }

        if (!string.IsNullOrWhiteSpace(statusFilter) && !statusFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            newsQuery = statusFilter.ToLowerInvariant() switch
            {
                "ranked" => newsQuery.Where(x => x.RankingScore >= 75),
                "processed" => newsQuery.Where(x => x.RankingScore < 75),
                "caution" => newsQuery.Where(x => x.RankingScore < 60),
                _ => newsQuery.Where(x => x.IngestionStatus == statusFilter),
            };
        }

        newsQuery = sort switch
        {
            "impact" => newsQuery.OrderByDescending(x => x.ImpactScore).ThenByDescending(x => x.PublishedAt),
            "rank" => newsQuery.OrderByDescending(x => x.RankingScore).ThenByDescending(x => x.PublishedAt),
            "source" => newsQuery.OrderBy(x => x.SourceName).ThenByDescending(x => x.PublishedAt),
            _ => newsQuery.OrderByDescending(x => x.PublishedAt),
        };

        var totalCount = await newsQuery.CountAsync();

        var items = await newsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new NewsCardDto(
                x.Id.ToString(),
                x.Title,
                x.SourceName,
                x.Sentiment,
                x.ImpactScore,
                x.RankingScore,
                x.PublishedAt,
                x.AnalyzedAt,
                x.SourceUrl,
                x.Summary,
                x.AssetName,
                x.Category,
                x.SourceType,
                x.IngestionStatus,
                x.ExternalId,
                x.UpdatedAt))
            .ToListAsync();

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResultDto<NewsCardDto>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<DashboardApiResponseDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var overview = await GetOverviewAsync();
        var news = await GetLatestNewsAsync();
        var apiHealth = await GetApiHealthAsync();
        var totalNewsCount = await dbContext.NewsItems.AsQueryable().CountAsync();
        var todayStartUtc = DateTime.UtcNow.Date;
        var yesterdayStartUtc = todayStartUtc.AddDays(-1);

        var todayNewsCount = await dbContext.NewsItems
            .AsQueryable()
            .CountAsync(x => x.PublishedAt >= todayStartUtc);

        var yesterdayNewsCount = await dbContext.NewsItems
            .AsQueryable()
            .CountAsync(x => x.PublishedAt >= yesterdayStartUtc && x.PublishedAt < todayStartUtc);

        var highPriorityCount = await dbContext.NewsItems
            .AsQueryable()
            .CountAsync(x => x.RankingScore >= 80);

        var successRate = apiHealth.Count == 0
            ? 100m
            : Math.Round(apiHealth.Count(x => x.IsHealthy) * 100m / apiHealth.Count, 1);

        var averageTradeScore = news.Count == 0
            ? 0m
            : Math.Round(news.Average(x => x.RankingScore), 0);

        var liveTotalNewsItems = overview.TotalNewsItems > 0 ? overview.TotalNewsItems : totalNewsCount;
        var healthyApiCount = apiHealth.Count(x => x.IsHealthy);
        var displayedHealthyApiCount = healthyApiCount > 0 ? healthyApiCount : overview.HealthyApis;
        var hasAnyApiSignal = apiHealth.Count > 0 || overview.HealthyApis > 0 || overview.UnhealthyApis > 0;

        var summaryStats = new List<DashboardSummaryStatDto>
        {
            new("Total News Items", liveTotalNewsItems.ToString(), "Live from database", "info"),
            new("Healthy APIs", displayedHealthyApiCount.ToString(), hasAnyApiSignal ? $"{Math.Max(apiHealth.Count, overview.HealthyApis + overview.UnhealthyApis)} recent checks" : "No health checks yet", displayedHealthyApiCount > 0 ? "success" : "warning"),
            new("Average Trade Score", $"{averageTradeScore:0}%", "Latest ranked feed items", averageTradeScore >= 75 ? "success" : "warning"),
            new("System Health", apiHealth.Any(x => !x.IsHealthy) ? "Degraded" : "Stable", $"Last sync {overview.LastSyncAt:yyyy-MM-dd HH:mm}", apiHealth.Any(x => !x.IsHealthy) ? "warning" : "success")
        };

        var analyticsSummary = new List<DashboardSummaryStatDto>
        {
            new("Total News Today", todayNewsCount.ToString(), BuildDailyDeltaText(todayNewsCount, yesterdayNewsCount), "info"),
            new("High Priority News", highPriorityCount.ToString(), totalNewsCount == 0 ? "No ranked items yet" : $"{Math.Round(highPriorityCount * 100m / totalNewsCount, 0)}% of all items", highPriorityCount > 0 ? "warning" : "info"),
            new("Processing Success Rate", $"{successRate:0.0}%", apiHealth.Count == 0 ? "Waiting for health checks" : "Based on recent provider checks", successRate >= 90 ? "success" : "warning"),
            new("Average Trade Score", $"{averageTradeScore:0}%", news.Count == 0 ? "No scored news yet" : "From latest live news feed", averageTradeScore >= 75 ? "success" : "warning")
        };

        var newsFeedItems = news.Select(MapToDashboardNewsFeedItem).ToList();

        var apiStatusItems = apiHealth.Select(x => new DashboardApiStatusItemDto(
            x.ServiceName,
            x.IsHealthy ? "Online" : "Issue detected",
            x.IsHealthy ? "Healthy" : "Failed",
            $"{x.ResponseTimeMs}ms",
            x.IsHealthy ? "Running" : "Needs retry",
            x.CheckedAt.ToLocalTime().ToString("HH:mm"))).ToList();

        var sourceWiseCounts = await BuildSourceWiseCountsAsync(totalNewsCount, cancellationToken);
        var sentimentDistribution = await BuildSentimentDistributionAsync(totalNewsCount, cancellationToken);
        var rankingDistribution = await BuildRankingDistributionAsync(totalNewsCount, cancellationToken);
        var chartSummary = await BuildChartSummaryAsync(cancellationToken);
        var refreshMeta = new DashboardRefreshMetaDto(DateTime.UtcNow, 30);
        var fearGreedIndex = await GetFearGreedIndexAsync(cancellationToken);

        return new DashboardApiResponseDto(
        summaryStats,
        newsFeedItems,
        apiStatusItems,
        analyticsSummary,
        sourceWiseCounts,
        sentimentDistribution,
        rankingDistribution,
        chartSummary,
        refreshMeta,
        fearGreedIndex);
    }

    private static DashboardNewsFeedItemDto MapToDashboardNewsFeedItem(NewsCardDto x)
    {
        var sourceLabel = x.SourceName.Contains("Truth", StringComparison.OrdinalIgnoreCase) || x.SourceName.Contains("Trump", StringComparison.OrdinalIgnoreCase)
            ? "Trump / Truth Social"
            : x.SourceName;

        var category = !string.IsNullOrWhiteSpace(x.Category)
            ? x.Category
            : x.SourceName.Contains("Truth", StringComparison.OrdinalIgnoreCase) ? "Social Feed" : "News Feed";

        var asset = !string.IsNullOrWhiteSpace(x.AssetName)
            ? x.AssetName
            : sourceLabel;

        var sentiment = string.IsNullOrWhiteSpace(x.Sentiment) ? "Neutral" : x.Sentiment;
        var analyzedAt = x.AnalyzedAt ?? x.UpdatedAt ?? x.PublishedAt;
        var expiresAt = x.PublishedAt.AddMinutes(5);
        var isExpired = DateTime.UtcNow > expiresAt;

        return new DashboardNewsFeedItemDto(
            x.Id.ToString(),
            x.Title,
            x.SourceName,
            x.PublishedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
            analyzedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
            expiresAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
            isExpired,
            asset,
            category,
            sentiment,
            x.ImpactScore,
            x.RankingScore,
            sentiment.Equals("Positive", StringComparison.OrdinalIgnoreCase) ? "Long Bias" : sentiment.Equals("Negative", StringComparison.OrdinalIgnoreCase) ? "Short Bias" : "Neutral",
            x.RankingScore >= 80 ? "Tradeable" : x.RankingScore >= 60 ? "Watchlist" : "Caution",
            x.ImpactScore >= 80 ? "High" : x.ImpactScore >= 50 ? "Medium" : "Low",
            isExpired ? "Expired" : x.RankingScore >= 75 ? "Ranked" : "Processed",
            string.IsNullOrWhiteSpace(x.IngestionStatus) ? "Synced" : x.IngestionStatus,
            x.Summary,
            x.SourceUrl);
    }

    private async Task<IReadOnlyList<DashboardMetricBreakdownDto>> BuildSourceWiseCountsAsync(int totalNewsCount, CancellationToken cancellationToken)
    {
        var items = await dbContext.NewsItems
            .AsQueryable()
            .GroupBy(x => x.SourceName)
            .Select(group => new { Label = group.Key, Value = group.Count() })
            .OrderByDescending(x => x.Value)
            .Take(20)
            .ToListAsync();

        var maxValue = items.Count == 0 ? 0 : items.Max(x => x.Value);

        return items
            .Select(item => new DashboardMetricBreakdownDto(
                item.Label,
                item.Value,
                maxValue == 0 ? 0 : Math.Round(item.Value * 100m / maxValue, 0)))
            .ToList();
    }

    private async Task<IReadOnlyList<DashboardMetricBreakdownDto>> BuildSentimentDistributionAsync(int totalNewsCount, CancellationToken cancellationToken)
    {
        var colorMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Positive"] = "#22c55e",
            ["Neutral"] = "#94a3b8",
            ["Negative"] = "#f87171"
        };

        var rawItems = await dbContext.NewsItems
            .AsQueryable()
            .Select(x => x.Sentiment)
            .ToListAsync(cancellationToken);

        var items = rawItems
            .Select(x => string.IsNullOrWhiteSpace(x) ? "Neutral" : x)
            .GroupBy(x => x)
            .Select(group => new { Label = group.Key, Value = group.Count() })
            .OrderByDescending(x => x.Value)
            .ToList();

        return items
            .Select(item => new DashboardMetricBreakdownDto(
                ToTitleCase(item.Label),
                item.Value,
                totalNewsCount == 0 ? 0 : Math.Round(item.Value * 100m / totalNewsCount, 0),
                colorMap.TryGetValue(item.Label, out var color) ? color : "#38bdf8"))
            .ToList();
    }

    private async Task<IReadOnlyList<DashboardMetricBreakdownDto>> BuildRankingDistributionAsync(int totalNewsCount, CancellationToken cancellationToken)
    {
        var rankingScores = await dbContext.NewsItems
            .AsQueryable()
            .Select(x => x.RankingScore)
            .ToListAsync(cancellationToken);

        var counts = rankingScores
            .GroupBy(GetRankingBucket)
            .Select(group => new { Label = group.Key, Value = group.Count() })
            .ToList();

        string[] order = ["80%+ Tradeable", "70-79% Watchlist", "60-69% Caution", "50-59% Low Conviction", "Below 50% Avoid"];
        var maxValue = counts.Count == 0 ? 0 : counts.Max(x => x.Value);

        return order
            .Select(label => counts.FirstOrDefault(x => x.Label == label) is { } item
                ? new DashboardMetricBreakdownDto(label, item.Value, maxValue == 0 ? 0 : Math.Round(item.Value * 100m / maxValue, 0))
                : new DashboardMetricBreakdownDto(label, 0, 0))
            .ToList();
    }

    private async Task<DashboardChartSummaryDto> BuildChartSummaryAsync(CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var start = today.AddDays(-5);

        var dailyNews = await dbContext.NewsItems
            .AsQueryable()
            .Where(x => x.PublishedAt >= start)
            .Select(x => x.PublishedAt)
            .ToListAsync(cancellationToken);

        var dailyHealth = await dbContext.ApiHealthLogs
            .AsQueryable()
            .Where(x => x.CheckedAt >= start)
            .Select(x => new { x.CheckedAt, x.IsHealthy })
            .ToListAsync(cancellationToken);

        var volume = new List<int>();
        var success = new List<int>();

        for (var day = start.Date; day <= today; day = day.AddDays(1))
        {
            volume.Add(dailyNews.Count(x => x.Date == day));

            var healthItems = dailyHealth.Where(x => x.CheckedAt.Date == day).ToList();
            var successRate = healthItems.Count == 0
                ? 0
                : (int)Math.Round(healthItems.Count(x => x.IsHealthy) * 100m / healthItems.Count, 0);

            success.Add(successRate);
        }

        return new DashboardChartSummaryDto(volume, success);
    }

    private static string BuildDailyDeltaText(int todayCount, int yesterdayCount)
    {
        if (yesterdayCount == 0)
        {
            return todayCount == 0 ? "No items yet today" : "Fresh activity detected today";
        }

        var change = Math.Round(((todayCount - yesterdayCount) * 100m) / yesterdayCount, 1);
        var prefix = change > 0 ? "+" : string.Empty;
        return $"{prefix}{change.ToString("0.0", CultureInfo.InvariantCulture)}% vs yesterday";
    }

    private static string GetRankingBucket(decimal rankingScore)
    {
        return rankingScore >= 80 ? "80%+ Tradeable"
            : rankingScore >= 70 ? "70-79% Watchlist"
            : rankingScore >= 60 ? "60-69% Caution"
            : rankingScore >= 50 ? "50-59% Low Conviction"
            : "Below 50% Avoid";
    }
    private static string ToTitleCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Unknown";
        }

        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.Trim().ToLowerInvariant());
    }

    public async Task<IReadOnlyList<ApiHealthDto>> GetApiHealthAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.ApiHealthLogs
            .AsQueryable()
            .OrderByDescending(x => x.CheckedAt)
            .Take(10)
            .Select(x => new ApiHealthDto(
                x.ServiceName,
                x.IsHealthy,
                x.StatusCode,
                x.ResponseTimeMs,
                x.CheckedAt))
            .ToListAsync();
    }

    public async Task<SocialSentimentResponseDto> GetSocialSentimentAsync(string source, string timeframe, CancellationToken cancellationToken = default)
    {
    var normalizedSource = NormalizeSourceFilter(source);
    var fromTime = ResolveFromTime(timeframe);

    var query = dbContext.NewsItems
    .AsQueryable()
    .Where(x => x.PublishedAt >= fromTime);

    if (normalizedSource == "truthsocial")
    {
    query = query.Where(x =>
    x.SourceName.ToLower().Contains("truth")
    || x.SourceName.ToLower().Contains("trump"));
    }
    else if (normalizedSource == "alpaca")
    {
    query = query.Where(x => x.SourceName.ToLower().Contains("alpaca"));
    }
    else if (normalizedSource == "reddit")
    {
     query = query.Where(x => x.SourceName.ToLower().Contains("reddit"));
    }
     else if (normalizedSource == "twitter")
    {
     query = query.Where(x =>
         x.SourceName == "Twitter / X"
         || x.SourceName.ToLower().Contains("twitter"));
    }
    var rawItems = await query
    .Select(x => new
    {
    Symbol = x.AssetName,
    x.Sentiment
    })
    .ToListAsync();

    var items = rawItems
    .Where(x => !string.IsNullOrWhiteSpace(x.Symbol))
    .GroupBy(x => NormalizeSymbol(x.Symbol!))
    .Where(g => !string.IsNullOrWhiteSpace(g.Key))
    .Select(g => new SocialSentimentTickerDto(
    g.Key,
    g.Count(x => string.Equals(x.Sentiment, "Positive", StringComparison.OrdinalIgnoreCase)),
    g.Count(x => string.Equals(x.Sentiment, "Negative", StringComparison.OrdinalIgnoreCase)),
    g.Count(x => string.Equals(x.Sentiment, "Neutral", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(x.Sentiment)),
    g.Count()))
    .OrderByDescending(x => x.TotalMentions)
    .ThenByDescending(x => x.Positive)
    .Take(12)
    .ToList();

    return new SocialSentimentResponseDto(normalizedSource, timeframe.ToLowerInvariant(), items);
    }

    private static string NormalizeSourceFilter(string? source)
    {
    if (string.IsNullOrWhiteSpace(source))
    {
    return "truthsocial";
    }

    var value = source.Trim().ToLowerInvariant();

    return value switch
    {
    "truthsocial" => "truthsocial",
    "truth" => "truthsocial",
    "alpaca" => "alpaca",
    "alpacanews" => "alpaca",
    "reddit" => "reddit",
    "twitter" => "twitter",
    "x" => "twitter",
    "twitterx" => "twitter",
    _ => "truthsocial"
    };
    }

    private static DateTime ResolveFromTime(string? timeframe)
    {
    var value = timeframe?.Trim().ToLowerInvariant();

    return value switch
    {
    "12h" => DateTime.UtcNow.AddHours(-12),
    "1w" => DateTime.UtcNow.AddDays(-7),
    _ => DateTime.UtcNow.AddDays(-1)
    };
    }

    private static string NormalizeSymbol(string raw)
    {
    var value = raw.Trim().ToUpperInvariant();

    if (string.IsNullOrWhiteSpace(value))
    {
    return string.Empty;
    }

    if (value.Contains(','))
    {
    value = value.Split(',', StringSplitOptions.RemoveEmptyEntries)[0].Trim();
    }

    if (value.Contains('/'))
    {
    value = value.Split('/', StringSplitOptions.RemoveEmptyEntries)[0].Trim();
    }

    return value;
    }

    public async Task<EarningsDashboardDto> GetEarningsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var fromDate = today.AddDays(-7);
        var toDate = today.AddDays(21);

        var events = await dbContext.EarningsEvents
            .AsQueryable()
            .Where(x => x.ReportDate >= fromDate && x.ReportDate <= toDate)
            .OrderBy(x => x.ReportDate)
            .ThenBy(x => x.Symbol)
            .ToListAsync();

        var mapped = events.Select(MapToEarningsEventDto).ToList();
        var upcoming = mapped
            .Where(x => x.Status.Equals("Upcoming", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.ReportDate)
            .ThenByDescending(x => x.ImportanceScore)
            .Take(20)
            .ToList();

        var reported = mapped
            .Where(x => x.Status.Equals("Reported", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.ReportDate)
            .ThenByDescending(x => x.ImportanceScore)
            .Take(20)
            .ToList();

        var topSurprises = reported
            .Where(x => x.SurprisePercent.HasValue)
            .OrderByDescending(x => Math.Abs(x.SurprisePercent!.Value))
            .Take(5)
            .ToList();

        var todayCount = mapped.Count(x => x.ReportDate.Date == today);
        var highImpactCount = mapped.Count(x => x.ImportanceScore >= 80);

        return new EarningsDashboardDto(
            new EarningsSummaryDto(todayCount, upcoming.Count, reported.Count, highImpactCount),
            upcoming,
            reported,
            topSurprises);
    }

    private static EarningsEventDto MapToEarningsEventDto(MarketSignal.Domain.Entities.EarningsEvent item)
    {
        var isReported = item.EpsActual.HasValue || item.RevenueActual.HasValue || item.Status.Equals("Reported", StringComparison.OrdinalIgnoreCase);
        var surprisePercent = item.SurprisePercent;
        var resultLabel = BuildEarningsResultLabel(item, isReported);
        var marketBias = resultLabel switch
        {
            "Beat" => "Bullish",
            "Miss" => "Bearish",
            "Mixed" => "Neutral",
            _ => "Watch"
        };

        var proximityScore = Math.Max(0m, 100m - Math.Min(Math.Abs((item.ReportDate.Date - DateTime.UtcNow.Date).Days), 21) * 4m);
        var surpriseScore = surprisePercent.HasValue ? Math.Min(100m, Math.Abs(surprisePercent.Value) * 8m) : 0m;
        var sourceScore = item.SourceName.Contains("+", StringComparison.OrdinalIgnoreCase) ? 90m : 84m;
        var importanceScore = Math.Round(isReported
            ? Math.Clamp((surpriseScore * 0.55m) + (proximityScore * 0.25m) + (sourceScore * 0.20m), 0m, 100m)
            : Math.Clamp((proximityScore * 0.65m) + (sourceScore * 0.35m), 0m, 100m), 0);

        return new EarningsEventDto(
            item.Id.ToString(),
            item.Symbol,
            string.IsNullOrWhiteSpace(item.CompanyName) ? item.Symbol : item.CompanyName,
            item.ReportDate,
            string.IsNullOrWhiteSpace(item.FiscalPeriod) ? "-" : item.FiscalPeriod,
            item.FiscalYear,
            string.IsNullOrWhiteSpace(item.TimeOfDay) ? "Unknown" : item.TimeOfDay,
            item.EpsEstimate,
            item.EpsActual,
            item.RevenueEstimate,
            item.RevenueActual,
            surprisePercent,
            isReported ? "Reported" : "Upcoming",
            string.IsNullOrWhiteSpace(item.SourceName) ? "Earnings" : item.SourceName,
            importanceScore,
            resultLabel,
            marketBias,
            item.CreatedAt,
            item.UpdatedAt);
    }

    private static string BuildEarningsResultLabel(MarketSignal.Domain.Entities.EarningsEvent item, bool isReported)
    {
        if (!isReported)
        {
            return "Upcoming";
        }

        var hasEps = item.EpsActual.HasValue && item.EpsEstimate.HasValue;
        var hasRevenue = item.RevenueActual.HasValue && item.RevenueEstimate.HasValue;
        var epsBeat = hasEps && item.EpsActual >= item.EpsEstimate;
        var revenueBeat = hasRevenue && item.RevenueActual >= item.RevenueEstimate;

        if ((hasEps || hasRevenue) && (!hasEps || epsBeat) && (!hasRevenue || revenueBeat))
        {
            return "Beat";
        }

        if ((hasEps || hasRevenue) && (!hasEps || !epsBeat) && (!hasRevenue || !revenueBeat))
        {
            return "Miss";
        }

        return "Mixed";
    }

    public async Task<FearGreedIndexDto> GetFearGreedIndexAsync(CancellationToken cancellationToken = default)
    {
     var now = DateTime.UtcNow;
     var fromTime = now.AddDays(-1);
     var previousFromTime = now.AddDays(-2);

     var items = await dbContext.NewsItems
     .AsQueryable()
     .Where(x => x.PublishedAt >= fromTime)
     .ToListAsync();

     if (items.Count == 0)
     {
     return new FearGreedIndexDto(
     50,
     "Neutral",
     "neutral",
     new List<FearGreedIndicatorDto>
     {
     new("Sentiment Balance", 50, "neutral", "No recent sentiment data available"),
     new("Average Trade Score", 50, "neutral", "No recent ranked news available"),
     new("Average Impact Score", 50, "neutral", "No recent impact data available"),
     new("News Momentum", 50, "neutral", "No recent volume trend available"),
     new("Social Breadth", 50, "neutral", "No recent asset breadth available"),
     },
     now);
     }

     var positiveCount = items.Count(x => string.Equals(x.Sentiment, "Positive", StringComparison.OrdinalIgnoreCase));
     var negativeCount = items.Count(x => string.Equals(x.Sentiment, "Negative", StringComparison.OrdinalIgnoreCase));
     var neutralCount = items.Count - positiveCount - negativeCount;

     var sentimentBalanceScore = Math.Round(
     Math.Clamp((((positiveCount - negativeCount) / (decimal)items.Count) + 1m) * 50m, 0m, 100m), 1);

     var averageTradeScore = Math.Round(items.Average(x => x.RankingScore), 1);
     var averageImpactScore = Math.Round(items.Average(x => x.ImpactScore), 1);

     var previousCount = await dbContext.NewsItems
     .AsQueryable()
     .CountAsync(x => x.PublishedAt >= previousFromTime && x.PublishedAt < fromTime, cancellationToken);

     decimal newsMomentumScore;
     if (previousCount == 0)
     {
     newsMomentumScore = 50m;
     }
     else
     {
     var deltaRatio = (items.Count - previousCount) / (decimal)previousCount;
     newsMomentumScore = Math.Round(Math.Clamp(50m + (deltaRatio * 50m), 0m, 100m), 1);
     }

     var assetGroups = items
     .Where(x => !string.IsNullOrWhiteSpace(x.AssetName))
     .GroupBy(x => x.AssetName!.Trim().ToUpperInvariant())
     .ToList();

     decimal socialBreadthScore;
     if (assetGroups.Count == 0)
     {
     socialBreadthScore = 50m;
     }
     else
     {
     var positiveAssets = assetGroups.Count(g =>
     g.Count(x => string.Equals(x.Sentiment, "Positive", StringComparison.OrdinalIgnoreCase)) >
     g.Count(x => string.Equals(x.Sentiment, "Negative", StringComparison.OrdinalIgnoreCase)));

     var negativeAssets = assetGroups.Count(g =>
     g.Count(x => string.Equals(x.Sentiment, "Negative", StringComparison.OrdinalIgnoreCase)) >
     g.Count(x => string.Equals(x.Sentiment, "Positive", StringComparison.OrdinalIgnoreCase)));

     socialBreadthScore = Math.Round(
     Math.Clamp((((positiveAssets - negativeAssets) / (decimal)assetGroups.Count) + 1m) * 50m, 0m, 100m), 1);
     }

     var finalScore = Math.Round(Math.Clamp(
     (sentimentBalanceScore * 0.30m) +
     (averageTradeScore * 0.25m) +
     (averageImpactScore * 0.15m) +
     (newsMomentumScore * 0.15m) +
     (socialBreadthScore * 0.15m),
     0m,
     100m), 0);

     var (label, tone) = MapFearGreedBand(finalScore);

     var indicators = new List<FearGreedIndicatorDto>
     {
     new("Sentiment Balance", sentimentBalanceScore, GetIndicatorTone(sentimentBalanceScore), $"Positive: {positiveCount}, Negative: {negativeCount}, Neutral: {neutralCount}"),
     new("Average Trade Score", averageTradeScore, GetIndicatorTone(averageTradeScore), "Average ranking score from recent news"),
     new("Average Impact Score", averageImpactScore, GetIndicatorTone(averageImpactScore), "Average impact score from recent news"),
     new("News Momentum", newsMomentumScore, GetIndicatorTone(newsMomentumScore), $"Last 24h: {items.Count} items vs previous 24h: {previousCount}"),
     new("Social Breadth", socialBreadthScore, GetIndicatorTone(socialBreadthScore), $"Asset groups tracked: {assetGroups.Count}"),
     };

     return new FearGreedIndexDto(
     finalScore,
     label,
     tone,
     indicators,
     now);
     }

     private static (string Label, string Tone) MapFearGreedBand(decimal score)
     {
     if (score <= 24)
     {
     return ("Extreme Fear", "danger");
     }

     if (score <= 44)
     {
     return ("Fear", "warning");
     }

     if (score <= 55)
     {
     return ("Neutral", "neutral");
     }

     if (score <= 74)
     {
     return ("Greed", "success");
     }

     return ("Extreme Greed", "success");
     }

     private static string GetIndicatorTone(decimal score)
     {
     if (score <= 24)
     {
     return "danger";
     }

     if (score <= 44)
     {
     return "warning";
     }

     if (score <= 55)
     {
     return "neutral";
     }

     return "success";
    }

    public async Task<DashboardOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var latest = await dbContext.SystemStatusSnapshots
            .AsQueryable()
            .OrderByDescending(x => x.CapturedAt)
            .FirstOrDefaultAsync();

        return new DashboardOverviewDto(
            latest?.TotalNewsItems ?? 0,
            latest?.HealthyApis ?? 0,
            latest?.UnhealthyApis ?? 0,
            latest?.LastSyncAt ?? DateTime.UtcNow);
    }
}
