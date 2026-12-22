using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;
using ChoskyDiag.Reports;

namespace Chodiag.Tests;

/// <summary>
/// Informe completo de un PC inventado, pasado por el motor real. Con CHODIAG_EXAMPLE_REPORT=ruta.html
/// además lo guarda, para poder ver el informe sin tener un Windows delante.
/// </summary>
public class ExampleReportTests
{
    private const long Gb = 1024L * 1024 * 1024;

    [Fact]
    public void Example_report_covers_the_main_sections()
    {
        var context = new ExecutionContextInfo("0.8.19-private", PersonalityMode.Colega, 30, false, false, false, false, false, false, false, false, true);
        var html = new HtmlExporter(new TemplateRenderer()).Export(new DiagnosticEngine().Analyze(ExampleSnapshot()), PersonalityMode.Colega, context);

        Assert.Contains("<html lang=\"es\"", html);
        Assert.Contains("name=\"viewport\"", html);
        Assert.Contains("RTX 4060", html);

        var path = Environment.GetEnvironmentVariable("CHODIAG_EXAMPLE_REPORT");
        if (!string.IsNullOrWhiteSpace(path))
        {
            File.WriteAllText(path, html);
        }
    }

    private static DiagnosticSnapshot ExampleSnapshot()
    {
        var now = new DateTimeOffset(2026, 12, 20, 18, 30, 0, TimeSpan.FromHours(1));
        var baseline = TestDiagnosticFactory.Snapshot();
        return baseline with
        {
            CollectedAt = now,
            System = new SystemInfo("PC-DEMO", "Windows 11 Pro 24H2", "26100", "x64", "AMD Ryzen 5 7600", new[] { "NVIDIA GeForce RTX 4060" }, 32 * Gb, true),
            Sensors = new SensorSummary(true, "Lectura de ejemplo", new[]
            {
                new SensorReading("AMD Ryzen 5 7600", "Temperature", "Core (Tctl/Tdie)", 71, "°C", "Cpu"),
                new SensorReading("NVIDIA GeForce RTX 4060", "Temperature", "GPU Core", 64, "°C", "GpuNvidia")
            }),
            Disks = new DiskReport(
                new[]
                {
                    new DiskInfo("C:\\", "Sistema", "NTFS", "Fixed", "SSD", true, 500 * Gb, 28 * Gb, 94.4),
                    new DiskInfo("D:\\", "Juegos", "NTFS", "Fixed", "HDD", true, 2000 * Gb, 910 * Gb, 54.5)
                },
                Array.Empty<FolderSizeInfo>(),
                DiskHealthReport.NotIncluded),
            Ram = new RamInfo(32 * Gb, new[]
            {
                new RamModuleInfo("BANK 0", "Marca A", "DDR5-6000", 16 * Gb, 6000, 4800, "DDR5"),
                new RamModuleInfo("BANK 1", "Marca A", "DDR5-6000", 16 * Gb, 6000, 4800, "DDR5")
            }),
            Drivers = new DriverReport(
                new[] { new GpuDriverInfo("NVIDIA GeForce RTX 4060", "NVIDIA", "32.0.15.6094", now.AddMonths(-9), true) },
                new DriverUpdateCheckResult(false, "No comprobado en internet", null)),
            Events = baseline.Events with
            {
                Message = "Eventos de ejemplo",
                Summary = new EventSummary(0, 1, 2, 2, 2, 0, 0, 0, 3, 1, now.AddDays(-2), now.AddHours(-6), TimeSpan.FromHours(6), 0, Array.Empty<string>()),
                UnexpectedShutdownsLast7Days = 1,
                GpuDriverEventsLast7Days = 1
            },
            Network = baseline.Network with
            {
                Targets = new[] { new PingTargetReport("Cloudflare", "1.1.1.1", 10, 10, 0, 14, 2, new long[] { 13, 14, 15, 14, 13, 16, 14, 13, 14, 14 }) },
                AverageLatencyMs = 14,
                MinLatencyMs = 13,
                MaxLatencyMs = 16,
                JitterMs = 2
            }
        };
    }
}
