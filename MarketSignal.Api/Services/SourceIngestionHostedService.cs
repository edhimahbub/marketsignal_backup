using System.Diagnostics;
using MarketSignal.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace MarketSignal.Api.Services;

public class SourceIngestionHostedService(
    IOptions<SchedulerOptions> schedulerOptions,
    ILogger<SourceIngestionHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = schedulerOptions.Value;
        if (!options.Enabled)
        {
            logger.LogInformation("Source ingestion scheduler is disabled.");
            return;
        }

        if (options.RunOnStartup)
        {
            await RunAllSourcesAsync(stoppingToken);
        }

        var interval = TimeSpan.FromMinutes(Math.Max(5, options.SourceIntervalMinutes));
        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunAllSourcesAsync(stoppingToken);
        }
    }

    private async Task RunAllSourcesAsync(CancellationToken cancellationToken)
    {
        var apiDirectory = ResolveApiDirectory();
        if (apiDirectory is null)
        {
            logger.LogWarning("Source ingestion skipped because MarketSignal.Api directory was not found.");
            return;
        }

        await RunPythonJobAsync("Alpaca News", apiDirectory, "alpaca_news_ingest.py", cancellationToken);
        await RunPythonJobAsync("Reddit", apiDirectory, "reddit_ingest.py", cancellationToken);
        await RunPythonJobAsync("TruthSocial", apiDirectory, "truthbrush_ingest.py", cancellationToken);
        await RunTwitterJobAsync(apiDirectory, cancellationToken);
    }

    private async Task RunTwitterJobAsync(string apiDirectory, CancellationToken cancellationToken)
    {
        var twitterDirectory = Path.Combine(apiDirectory, "twitter-x");
        var collectorPath = Path.Combine(twitterDirectory, "collect_twitter.mjs");
        var importerPath = Path.Combine(apiDirectory, "twitter_ingest_from_file.py");

        if (!File.Exists(collectorPath) || !File.Exists(importerPath))
        {
            logger.LogWarning("Twitter/X ingestion skipped because collector or importer script was not found.");
            return;
        }

        var collected = await RunProcessAsync("Twitter/X collect", "node", [collectorPath], twitterDirectory, cancellationToken);
        if (!collected)
        {
            return;
        }

        await RunPythonJobAsync("Twitter/X ingest", apiDirectory, "twitter_ingest_from_file.py", cancellationToken);
    }

    private async Task RunPythonJobAsync(
        string jobName,
        string workingDirectory,
        string scriptName,
        CancellationToken cancellationToken)
    {
        var scriptPath = Path.Combine(workingDirectory, scriptName);
        if (!File.Exists(scriptPath))
        {
            logger.LogWarning("{JobName} ingestion skipped because {ScriptName} was not found.", jobName, scriptName);
            return;
        }

        var command = ResolvePythonCommand(workingDirectory);

        await RunProcessAsync(jobName, command, [scriptPath], workingDirectory, cancellationToken);
    }

    private static string ResolvePythonCommand(string workingDirectory)
    {
        var command = Environment.GetEnvironmentVariable("PYTHON_BIN");
        if (!string.IsNullOrWhiteSpace(command))
        {
            return command;
        }

        var venvPython = OperatingSystem.IsWindows()
            ? Path.Combine(workingDirectory, ".venv", "Scripts", "python.exe")
            : Path.Combine(workingDirectory, ".venv", "bin", "python");

        if (File.Exists(venvPython))
        {
            return venvPython;
        }

        return OperatingSystem.IsWindows() ? "python" : "python3";
    }

    private async Task<bool> RunProcessAsync(
        string jobName,
        string command,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = command,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            startInfo.Environment["PYTHONIOENCODING"] = "utf-8";

            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                logger.LogWarning("{JobName} ingestion skipped because the process could not start.", jobName);
                return false;
            }

            var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode == 0)
            {
                logger.LogInformation("{JobName} ingestion job completed. {Output}", jobName, stdout.Trim());
                return true;
            }

            logger.LogError(
                "{JobName} ingestion job failed with exit code {ExitCode}. Output: {Output}. Error: {Error}",
                jobName,
                process.ExitCode,
                stdout.Trim(),
                stderr.Trim());
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{JobName} ingestion job failed.", jobName);
            return false;
        }
    }

    private static string? ResolveApiDirectory()
    {
        var candidates = new[]
        {
            Directory.GetCurrentDirectory(),
            Path.Combine(Directory.GetCurrentDirectory(), "MarketSignal.Api"),
            AppContext.BaseDirectory
        };

        return candidates.FirstOrDefault(x => File.Exists(Path.Combine(x, "alpaca_news_ingest.py")));
    }
}
