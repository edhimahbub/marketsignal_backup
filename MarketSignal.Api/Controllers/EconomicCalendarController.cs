using MarketSignal.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MarketSignal.Api.Controllers;

[ApiController]
[Route("api/economic-calendar")]
public class EconomicCalendarController(IEconomicCalendarQueryService economicCalendarQueryService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLatestEvents(CancellationToken cancellationToken)
        => Ok(await economicCalendarQueryService.GetLatestEventsAsync(cancellationToken));
}
