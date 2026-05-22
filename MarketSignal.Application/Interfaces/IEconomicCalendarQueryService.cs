using MarketSignal.Application.DTOs;

namespace MarketSignal.Application.Interfaces;

public interface IEconomicCalendarQueryService
{
    Task<IReadOnlyList<EconomicEventDto>> GetLatestEventsAsync(CancellationToken cancellationToken = default);
}
