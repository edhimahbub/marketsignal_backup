using MarketSignal.Application.DTOs;

namespace MarketSignal.Application.Interfaces;

public interface IDashboardQueryService
{
    Task<IReadOnlyList<NewsCardDto>> GetLatestNewsAsync(CancellationToken cancellationToken = default);
    Task<PagedResultDto<NewsCardDto>> GetNewsAsync(DashboardNewsQueryDto query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApiHealthDto>> GetApiHealthAsync(CancellationToken cancellationToken = default);
    Task<DashboardOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<DashboardApiResponseDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<SocialSentimentResponseDto> GetSocialSentimentAsync(string source, string timeframe, CancellationToken cancellationToken = default);
    Task<FearGreedIndexDto> GetFearGreedIndexAsync(CancellationToken cancellationToken = default);
    Task<EarningsDashboardDto> GetEarningsAsync(CancellationToken cancellationToken = default);
}
