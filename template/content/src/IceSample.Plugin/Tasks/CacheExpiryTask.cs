using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace IceSample.Plugin.Tasks;

/// <summary>An upkeep job: deletes the plug-in's cache files older than the settings' cache days. Shows under
/// Dashboard → Scheduled Tasks, and runs daily at 03:00 unless an administrator changes its triggers.</summary>
public class CacheExpiryTask : IScheduledTask
{
    private readonly ILogger<CacheExpiryTask> _logger;
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="CacheExpiryTask"/> class. Jellyfin creates it.</summary>
    /// <param name="logger">The logger.</param>
    public CacheExpiryTask(ILogger<CacheExpiryTask> logger)
        : this(logger, TimeProvider.System)
    {
    }

    internal CacheExpiryTask(ILogger<CacheExpiryTask> logger, TimeProvider time)
    {
        _logger = logger;
        _time = time;
    }

    /// <inheritdoc />
    public string Name => "Expire IceSample cache";

    /// <inheritdoc />
    public string Key => "IceSampleCacheExpiry";

    /// <inheritdoc />
    public string Description => "Deletes IceSample's cache files older than the cache days in its settings.";

    /// <inheritdoc />
    public string Category => "IceSample";

    /// <inheritdoc />
    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return Task.CompletedTask;
        }

        var removed = Expire(plugin.CacheFolder, plugin.Configuration.CacheDays, progress, cancellationToken);
        _logger.LogInformation("Expired {Count} IceSample cache files", removed);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.DailyTrigger,
            TimeOfDayTicks = TimeSpan.FromHours(3).Ticks,
        };
    }

    /// <summary>Deletes files under <paramref name="folder"/> last written more than <paramref name="days"/> days ago.</summary>
    /// <param name="folder">The cache folder; a missing folder means nothing to do.</param>
    /// <param name="days">How many days to keep files.</param>
    /// <param name="progress">Progress from 0 to 100.</param>
    /// <param name="cancellationToken">Stops between files.</param>
    /// <returns>How many files were deleted.</returns>
    internal int Expire(string folder, int days, IProgress<double> progress, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(folder))
        {
            progress.Report(100);
            return 0;
        }

        var cutoff = _time.GetUtcNow().UtcDateTime.AddDays(-Math.Max(days, 1));
        var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
        var removed = 0;
        for (var i = 0; i < files.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (File.GetLastWriteTimeUtc(files[i]) < cutoff)
            {
                File.Delete(files[i]);
                removed++;
            }

            progress.Report(100.0 * (i + 1) / files.Length);
        }

        progress.Report(100);
        return removed;
    }
}
