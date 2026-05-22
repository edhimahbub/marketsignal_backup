namespace MarketSignal.Application.DTOs;

public sealed record NewsCardDto(
    string Id,
    string Title,
    string SourceName,
    string Sentiment,
    decimal ImpactScore,
    decimal RankingScore,
    DateTime PublishedAt,
    DateTime? AnalyzedAt = null,
    string? SourceUrl = null,
    string? Summary = null,
    string? AssetName = null,
    string? Category = null,
    string? SourceType = null,
    string IngestionStatus = "Synced",
    string? ExternalId = null,
    DateTime? UpdatedAt = null);

public sealed record DashboardApiResponseDto(
 IReadOnlyList<DashboardSummaryStatDto> SummaryStats,
 IReadOnlyList<DashboardNewsFeedItemDto> NewsFeedItems,
 IReadOnlyList<DashboardApiStatusItemDto> ApiStatusItems,
 IReadOnlyList<DashboardSummaryStatDto> AnalyticsSummary,
 IReadOnlyList<DashboardMetricBreakdownDto> SourceWiseCounts,
 IReadOnlyList<DashboardMetricBreakdownDto> SentimentDistribution,
 IReadOnlyList<DashboardMetricBreakdownDto> RankingDistribution,
 DashboardChartSummaryDto? ChartSummary,
 DashboardRefreshMetaDto RefreshMeta,
 FearGreedIndexDto? FearGreedIndex);


public sealed record DashboardSummaryStatDto(
    string Label,
    string Value,
    string Change,
    string Tone);

public sealed record DashboardNewsFeedItemDto(
    string Id,
    string Title,
    string Source,
    string PublishedAt,
    string AnalyzedAt,
    string ExpiresAt,
    bool IsExpired,
    string Asset,
    string Category,
    string Sentiment,
    decimal RelevanceScore,
    decimal TradeScore,
    string TradeBias,
    string ActionTag,
    string Impact,
    string Status,
    string SyncState,
    string? Summary = null,
    string? Url = null);

public sealed record DashboardApiStatusItemDto(
    string Name,
    string State,
    string Status,
    string ResponseTime,
    string SyncState,
    string LastChecked);

public sealed record ApiHealthDto(
    string ServiceName,
    bool IsHealthy,
    int StatusCode,
    long ResponseTimeMs,
    DateTime CheckedAt);

public sealed record DashboardOverviewDto(
    int TotalNewsItems,
    int HealthyApis,
    int UnhealthyApis,
    DateTime LastSyncAt);

public sealed record DashboardMetricBreakdownDto(
    string Label,
    decimal Value,
    decimal Percent,
    string? Color = null);

public sealed record DashboardChartSummaryDto(
    IReadOnlyList<int> AnalyticsVolume,
    IReadOnlyList<int> AnalyticsSuccess);

public sealed record DashboardRefreshMetaDto(
    DateTime GeneratedAt,
    int RefreshIntervalSeconds);

public sealed record DashboardNewsQueryDto(
    string? Search = null,
    string? Source = null,
    string? Sentiment = null,
    string? Status = null,
    string? Sort = null,
    int Page = 1,
    int PageSize = 20);

public sealed record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
public sealed record SocialSentimentTickerDto(
 string Symbol,
 int Positive,
 int Negative,
 int Neutral,
 int TotalMentions);

public sealed record SocialSentimentResponseDto(
 string Source,
 string Timeframe,
 IReadOnlyList<SocialSentimentTickerDto> Items);


public sealed record FearGreedIndicatorDto(
 string Name,
 decimal Value,
 string Tone,
 string Description);

public sealed record FearGreedIndexDto(
 decimal Score,
 string Label,
 string Tone,
 IReadOnlyList<FearGreedIndicatorDto> Indicators,
 DateTime CalculatedAt);

public sealed record EarningsEventDto(
    string Id,
    string Symbol,
    string CompanyName,
    DateTime ReportDate,
    string FiscalPeriod,
    int? FiscalYear,
    string TimeOfDay,
    decimal? EpsEstimate,
    decimal? EpsActual,
    decimal? RevenueEstimate,
    decimal? RevenueActual,
    decimal? SurprisePercent,
    string Status,
    string SourceName,
    decimal ImportanceScore,
    string ResultLabel,
    string MarketBias,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record EarningsSummaryDto(
    int TodayCount,
    int UpcomingCount,
    int ReportedCount,
    int HighImpactCount);

public sealed record EarningsDashboardDto(
    EarningsSummaryDto Summary,
    IReadOnlyList<EarningsEventDto> Upcoming,
    IReadOnlyList<EarningsEventDto> Reported,
    IReadOnlyList<EarningsEventDto> TopSurprises);
