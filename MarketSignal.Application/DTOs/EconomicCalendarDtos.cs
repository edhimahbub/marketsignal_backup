namespace MarketSignal.Application.DTOs;

public sealed record EconomicEventDto(
    string Id,
    string SeriesId,
    string EventName,
    string Category,
    string Country,
    decimal? LatestValue,
    decimal? PreviousValue,
    decimal? ChangeValue,
    string? Units,
    string ImpactLevel,
    string MarketBias,
    DateTime ObservationDate,
    DateTime ReleasedAt,
    DateTime LastCheckedAt);
