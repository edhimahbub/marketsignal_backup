namespace MarketSignal.Infrastructure.Options;

public class FredOptions
{
    public const string SectionName = "Fred";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.stlouisfed.org/fred";
    public List<FredSeriesOptions> Series { get; set; } = [];
}

public class FredSeriesOptions
{
    public string SeriesId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ImpactLevel { get; set; } = "Medium";
    public string Units { get; set; } = string.Empty;
}
