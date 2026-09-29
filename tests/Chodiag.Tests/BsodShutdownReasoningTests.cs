using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace Chodiag.Tests;

public sealed class BsodShutdownReasoningTests
{
    [Fact]
    public void Kernel_power_without_bugcheck_prioritizes_non_bsod_shutdown_reading()
    {
        var snapshot = WithEvents(new EventSummary(0, 1, 2, 2, 1, 0, 0, 0, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>()));

        var report = BsodShutdownReasoningAnalyzer.Analyze(snapshot);

        Assert.Equal("Reinicio sin evidencia BSOD", report.State);
        Assert.Contains(report.Meaning, line => line.Contains("No se encontró evidencia de pantallazo azul", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.NotMeaning, line => line.Contains("No confirma que la fuente esté mala", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Bugcheck_with_minidumps_prioritizes_bsod_analysis_over_power_supply()
    {
        var summary = new EventSummary(0, 1, 2, 1, 1, 2, 0, 0, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>());
        var snapshot = WithEvents(summary) with
        {
            AuxiliaryDiagnostics = TestDiagnosticFactory.Snapshot().AuxiliaryDiagnostics with
            {
                Minidumps = new MinidumpReport(true, "Minidumps listados sin copiarlos.", 2, DateTimeOffset.UtcNow, new[]
                {
                    new MinidumpInfo("dump-****-01.dmp", DateTimeOffset.UtcNow, 1024),
                    new MinidumpInfo("dump-****-02.dmp", DateTimeOffset.UtcNow, 2048)
                })
            }
        };

        var report = BsodShutdownReasoningAnalyzer.Analyze(snapshot);

        Assert.Equal("BSOD priorizado", report.State);
        Assert.Contains(report.Evidence, line => line.Contains("BugCheck", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.Evidence, line => line.Contains("minidumps", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.Meaning, line => line.Contains("Antes de culpar a la fuente", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.NotMeaning, line => line.Contains("No significa automáticamente que la fuente esté mal", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Whea_with_restart_adds_ram_xmp_cpu_suspicion_without_confirming_bad_hardware()
    {
        var summary = new EventSummary(0, 1, 2, 1, 1, 0, 3, 0, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>());
        var snapshot = WithEvents(summary);

        var report = BsodShutdownReasoningAnalyzer.Analyze(snapshot);

        Assert.Contains(report.Meaning, line => line.Contains("RAM", StringComparison.OrdinalIgnoreCase) && line.Contains("XMP/EXPO", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.NotMeaning, line => line.Contains("No confirma hardware defectuoso", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.FirstActions, line => line.Contains("stock", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Display_4101_with_restart_adds_gpu_driver_tdr_reading()
    {
        var summary = new EventSummary(0, 1, 2, 1, 1, 0, 0, 0, 2, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>());
        var snapshot = WithEvents(summary, new[]
        {
            Event("System", "Display", 4101, "Warning", "Display driver nvlddmkm stopped responding and has recovered.", "GPU/Driver TDR", "Driver GPU reset / TDR")
        });

        var report = BsodShutdownReasoningAnalyzer.Analyze(snapshot);

        Assert.Contains(report.Meaning, line => line.Contains("reinicios del controlador gráfico", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.FirstActions, line => line.Contains("overlays", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.NotMeaning, line => line.Contains("No confirma GPU rota", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Storage_events_with_restart_add_storage_controller_reading()
    {
        var summary = new EventSummary(0, 1, 2, 1, 1, 0, 0, 2, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>());
        var snapshot = WithEvents(summary, new[]
        {
            Event("System", "stornvme", 129, "Warning", "Reset to device, \\Device\\RaidPort0, was issued.", "Disk", "Disco o sistema de archivos")
        });

        var report = BsodShutdownReasoningAnalyzer.Analyze(snapshot);

        Assert.Contains(report.Meaning, line => line.Contains("eventos de almacenamiento", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.FirstActions, line => line.Contains("SMART real", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.NotMeaning, line => line.Contains("No confirma disco roto", StringComparison.OrdinalIgnoreCase));
    }

    private static DiagnosticSnapshot WithEvents(EventSummary summary, IReadOnlyList<EventLogSummary>? events = null)
    {
        var snapshot = TestDiagnosticFactory.Snapshot();
        return snapshot with
        {
            Events = snapshot.Events with
            {
                Summary = summary,
                Events = events ?? Array.Empty<EventLogSummary>()
            }
        };
    }

    private static EventLogSummary Event(string log, string provider, int id, string level, string message, string category, string area)
    {
        return new EventLogSummary(DateTimeOffset.UtcNow, log, provider, id, level, message, category, area, "Revisar", 1, DateTimeOffset.UtcNow.AddMinutes(-10), DateTimeOffset.UtcNow);
    }
}
