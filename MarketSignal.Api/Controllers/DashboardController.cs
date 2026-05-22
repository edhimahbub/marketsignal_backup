using MarketSignal.Application.DTOs;
using MarketSignal.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MarketSignal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController(IDashboardQueryService dashboardQueryService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
        => Ok(await dashboardQueryService.GetDashboardAsync(cancellationToken));

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
        => Ok(await dashboardQueryService.GetOverviewAsync(cancellationToken));

    [HttpGet("news")]
    public async Task<IActionResult> GetNews(
        [FromQuery] string? search,
        [FromQuery] string? source,
        [FromQuery] string? sentiment,
        [FromQuery] string? status,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await dashboardQueryService.GetNewsAsync(
            new DashboardNewsQueryDto(search, source, sentiment, status, sort, page, pageSize),
            cancellationToken));

    [HttpGet("api-health")]
    public async Task<IActionResult> GetApiHealth(CancellationToken cancellationToken)
        => Ok(await dashboardQueryService.GetApiHealthAsync(cancellationToken));

    [HttpGet("social-sentiment")]
    public async Task<IActionResult> GetSocialSentiment(
        [FromQuery] string source = "truthsocial",
        [FromQuery] string timeframe = "1d",
        CancellationToken cancellationToken = default)
        => Ok(await dashboardQueryService.GetSocialSentimentAsync(source, timeframe, cancellationToken));
    [HttpGet("earnings")]
    public async Task<IActionResult> GetEarnings(CancellationToken cancellationToken)
        => Ok(await dashboardQueryService.GetEarningsAsync(cancellationToken));
}
