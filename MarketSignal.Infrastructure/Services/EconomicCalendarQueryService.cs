using MarketSignal.Application.DTOs;
using MarketSignal.Application.Interfaces;
using MarketSignal.Infrastructure.Persistence;
using MongoDB.Driver;
using MongoDB.Driver.Linq;

namespace MarketSignal.Infrastructure.Services;

public class EconomicCalendarQueryService(MongoDbContext dbContext) : IEconomicCalendarQueryService
{
    public async Task<IReadOnlyList<EconomicEventDto>> GetLatestEventsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.EconomicEvents
            .AsQueryable()
            .OrderByDescending(x => x.ReleasedAt)
            .Take(50)
            .Select(x => new EconomicEventDto(
                x.Id,
                x.SeriesId,
                x.EventName,
                x.Category,
                x.Country,
                x.LatestValue,
                x.PreviousValue,
                x.ChangeValue,
                x.Units,
                x.ImpactLevel,
                x.MarketBias,
                x.ObservationDate,
                x.ReleasedAt,
                x.LastCheckedAt))
            .ToListAsync(cancellationToken);
    }
}
