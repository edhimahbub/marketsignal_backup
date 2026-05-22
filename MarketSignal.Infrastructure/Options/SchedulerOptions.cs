namespace MarketSignal.Infrastructure.Options;

public class SchedulerOptions
{
    public const string SectionName = "Scheduler";

    public bool Enabled { get; set; } = true;
    public bool RunOnStartup { get; set; } = true;
    public int FredIntervalMinutes { get; set; } = 15;
    public int EarningsIntervalMinutes { get; set; } = 15;
    public int SourceIntervalMinutes { get; set; } = 15;
}
