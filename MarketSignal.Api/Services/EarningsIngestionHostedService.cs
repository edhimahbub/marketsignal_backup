using System.Diagnostics;
using MarketSignal.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace MarketSignal.Api.Services;

public class EarningsIngestionHostedService(
    IOptions<SchedulerOptions> schedulerOptions,
    ILogger<EarningsIngestionHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = schedulerOptions.Value;
        if (!options.Enabled)
        {
            logger.LogInformation("Earnings ingestion scheduler is disabled.");
            return;
        }

        if (options.RunOnStartup)
        {
            await RunEarningsJobAsync(stoppingToken);
        }

        var interval = TimeSpan.FromMinutes(Math.Max(5, options.EarningsIntervalMinutes));
        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunEarningsJobAsync(stoppingToken);
        }
    }

    private async Task RunEarningsJobAsync(CancellationToken cancellationToken)
    {
        try
        {
            var scriptPath = ResolveScriptPath();
            if (scriptPath is null)
            {
                logger.LogWarning("Earnings ingestion skipped because earnings_ingest.py was not found.");
                return;
            }

            var command = Environment.GetEnvironmentVariable("EARNINGS_COMMAND");
            if (string.IsNullOrWhiteSpace(command))
            {
                command = OperatingSystem.IsWindows() ? "python" : "python3";
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = command,
                WorkingDirectory = Path.GetDirectoryName(scriptPath)!,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(scriptPath);
            startInfo.Environment["PYTHONIOENCODING"] = "utf-8";

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                logger.LogWarning("Earnings ingestion skipped because the Python process could not start.");
                return;
            }

            var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode == 0)
            {
                logger.LogInformation("Earnings ingestion job completed. {Output}", stdout.Trim());
                return;
            }

            logger.LogError(
                "Earnings ingestion job failed with exit code {ExitCode}. Output: {Output}. Error: {Error}",
                process.ExitCode,
                stdout.Trim(),
                stderr.Trim());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Earnings ingestion job failed.");
        }
    }

    private static string? ResolveScriptPath()
    {
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "earnings_ingest.py"),
            Path.Combine(Directory.GetCurrentDirectory(), "MarketSignal.Api", "earnings_ingest.py"),
            Path.Combine(AppContext.BaseDirectory, "earnings_ingest.py")
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}
