using IceSample.Plugin.Tasks;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace IceSample.Plugin.Tests;

public sealed class CacheExpiryTaskTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "icesample-cache-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Deletes_only_files_older_than_the_cache_days()
    {
        var now = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
        Directory.CreateDirectory(Path.Combine(_folder, "sub"));
        var old = Path.Combine(_folder, "sub", "old.bin");
        var fresh = Path.Combine(_folder, "fresh.bin");
        File.WriteAllText(old, "x");
        File.WriteAllText(fresh, "x");
        File.SetLastWriteTimeUtc(old, now.UtcDateTime.AddDays(-8));
        File.SetLastWriteTimeUtc(fresh, now.UtcDateTime.AddDays(-6));

        var task = new CacheExpiryTask(NullLogger<CacheExpiryTask>.Instance, new FakeTimeProvider(now));
        var reports = new List<double>();
        var removed = task.Expire(_folder, 7, new Progress(reports), TestContext.Current.CancellationToken);

        Assert.Equal(1, removed);
        Assert.False(File.Exists(old));
        Assert.True(File.Exists(fresh));
        Assert.Equal(100, reports[^1]);
    }

    [Fact]
    public void A_missing_folder_is_nothing_to_do()
    {
        var task = new CacheExpiryTask(NullLogger<CacheExpiryTask>.Instance);
        Assert.Equal(0, task.Expire(_folder, 7, new Progress([]), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Runs_daily_by_default_and_has_a_stable_key()
    {
        var task = new CacheExpiryTask(NullLogger<CacheExpiryTask>.Instance);
        var trigger = Assert.Single(task.GetDefaultTriggers());
        Assert.Equal(TaskTriggerInfoType.DailyTrigger, trigger.Type);
        Assert.Equal("IceSampleCacheExpiry", task.Key);
    }

    private sealed class Progress(List<double> reports) : IProgress<double>
    {
        public void Report(double value) => reports.Add(value);
    }
}
