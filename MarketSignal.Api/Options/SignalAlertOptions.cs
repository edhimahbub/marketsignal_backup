namespace MarketSignal.Api.Options;

public class SignalAlertOptions
{
    public bool Enabled { get; set; } = true;
    public string EmailEndpoint { get; set; } = string.Empty;
    public string EmailApiKey { get; set; } = string.Empty;
    public string EmailRecipients { get; set; } = string.Empty;
    public decimal MinRankingScore { get; set; } = 80;
    public decimal MinImpactScore { get; set; } = 70;
    public int MaxSignalAgeMinutes { get; set; } = 5;
    public int PollIntervalSeconds { get; set; } = 60;
    public int NewsRetentionMinutes { get; set; } = 360;
    public int CleanupIntervalMinutes { get; set; } = 60;
    public int SignalDeliveryRetentionMinutes { get; set; } = 1440;
    public int EarningsRetentionDays { get; set; } = 7;
    public int EconomicEventsRetentionDays { get; set; } = 30;

    public IReadOnlyList<string> GetRecipients()
    {
        return EmailRecipients
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
