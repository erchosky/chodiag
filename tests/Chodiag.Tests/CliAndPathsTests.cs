using ChoskyDiag.App;
using ChoskyDiag.Collectors;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace Chodiag.Tests;

public sealed class CliAndPathsTests
{
    [Theory]
    [InlineData("--offline", "--online")]
    [InlineData("--online", "--offline")]
    [InlineData("--online-drivers", "--safe-mode")]
    public void Restrictive_network_flags_win_regardless_of_order(string first, string second)
    {
        var options = CliOptions.Parse(new[] { first, second });

        Assert.False(options.Online);
        Assert.False(options.OnlineDrivers);
        Assert.True(options.SkipNetwork);
    }

    [Fact]
    public void Unknown_arguments_are_collected_instead_of_silently_ignored()
    {
        var options = CliOptions.Parse(new[] { "--no-puase", "--mode", "tecnico", "--event-days", "999" });

        Assert.Equal(new[] { "--no-puase" }, options.UnknownArguments);
        Assert.Equal(365, options.EventDays);
    }

    [Fact]
    public void AppPaths_falls_back_when_portable_folder_is_not_writable()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChodiagPathsTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            // Un fichero donde debería ir la carpeta impide escribir en ella.
            var readOnlyBase = Path.Combine(root, "exe");
            Directory.CreateDirectory(readOnlyBase);
            File.WriteAllText(Path.Combine(readOnlyBase, "logs"), "not a directory");
            var fallback = Path.Combine(root, "fallback");

            var paths = AppPaths.Create(null, readOnlyBase, fallback);

            Assert.True(paths.UsingFallbackLocation);
            Assert.StartsWith(fallback, paths.ReportsDirectory);
            Assert.StartsWith(fallback, paths.LogPath);
            Assert.True(Directory.Exists(paths.LogsDirectory));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Logger_starts_a_fresh_log_each_run_and_keeps_the_previous_one()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChodiagLogRotation-" + Guid.NewGuid().ToString("N"));
        try
        {
            new SimpleLogger(root).Info("first-run");
            var second = new SimpleLogger(root);
            second.Info("second-run");

            Assert.DoesNotContain("first-run", File.ReadAllText(second.LogPath));
            Assert.Contains("first-run", File.ReadAllText(second.PreviousLogPath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Network_jitter_is_averaged_per_target_not_across_targets()
    {
        var gateway = Target(1, 1, 1, 1, 1, 1);
        var internet = Target(40, 40, 40, 40, 40, 40);

        Assert.Equal(0, NetworkCollector.AggregateJitter(new[] { gateway, internet }));
    }

    [Fact]
    public async Task Collector_runner_times_out_synchronous_work_and_returns_fallback()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChodiagRunner-" + Guid.NewGuid().ToString("N"));
        try
        {
            var logger = new SimpleLogger(root);
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            var result = await CollectorRunner.Run("SlowCollector", () =>
            {
                Thread.Sleep(3000);
                return "real";
            }, TimeSpan.FromMilliseconds(200), "fallback", logger, CancellationToken.None);

            Assert.Equal("fallback", result);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2), $"El timeout no se aplicó: {stopwatch.Elapsed}");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static PingTargetReport Target(params long[] pings) =>
        new("t", "h", pings.Length, pings.Length, 0, pings.Average(), NetworkCollector.CalculateJitter(pings), pings);
}
