using MarketSignal.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MarketSignal.Infrastructure.Services;

public class IngestionSchedulerHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<SchedulerOptions> schedulerOptions,
    ILogger<IngestionSchedulerHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = schedulerOptions.Value;
        if (!options.Enabled)
        {
            logger.LogInformation("Ingestion scheduler is disabled.");
            return;
        }

        if (options.RunOnStartup)
        {
            await RunFredJobAsync(stoppingToken);
        }

        var interval = TimeSpan.FromMinutes(Math.Max(5, options.FredIntervalMinutes));
        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunFredJobAsync(stoppingToken);
        }
    }

    private async Task RunFredJobAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IFredEconomicCalendarIngestionService>();
            var inserted = await service.IngestAsync(cancellationToken);
            logger.LogInformation("FRED economic calendar job completed. New rows: {Inserted}", inserted);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "FRED economic calendar job failed.");
        }
    }
}
