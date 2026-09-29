using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace Chodiag.Tests;

public sealed class ReasoningEngineRegressionTests
{
    [Fact]
    public void Kernel_power_and_whea_memory_corruption_keep_same_reasoning_signals()
    {
        var snapshot = WithEvents(
            summary: new EventSummary(0, 2, 4, 3, 2, 2, 3, 0, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>()),
            events: new[] { Event("System", "BugCheck", 1001, "Error", "memory_corruption 0x0000001e", "BugCheck", "BSOD") });

        var report = Analyze(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        Assert.Contains(report.TopSuspects, suspect => suspect.Title.Contains("RAM/XMP", StringComparison.OrdinalIgnoreCase) &&
                                                        suspect.Evidence.Any(e => e.Contains("WHEA", StringComparison.OrdinalIgnoreCase)));
        Assert.Contains(report.TopSuspects, suspect => suspect.Title.Contains("Fuente eléctrica", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_POWER_UNEXPECTED");
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_MEMORY_BSOD");
    }

    [Fact]
    public void Ethernet_100mbps_keeps_suspect_and_knowledge_base_match()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            Network = TestDiagnosticFactory.Snapshot().Network with
            {
                Adapters = new[]
                {
                    new NetworkAdapterInfo(
                        "Realtek PCIe 2.5GbE",
                        "Realtek Gaming 2.5GbE",
                        "Ethernet",
                        "[mac]",
                        true,
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        100_000_000,
                        true,
                        false,
                        2_500_000_000,
                        true,
                        "Ethernet negociado a 100 Mbps con capacidad inferida 2.5 Gbps.")
                }
            }
        };

        var report = Analyze(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        Assert.Contains(report.TopSuspects, suspect => suspect.Title == "Cable/puerto Ethernet negociando a 100 Mbps");
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_ETHERNET_100");
    }

    [Fact]
    public void Tdr_vanguard_and_usb_flapping_keep_reasoning_matches()
    {
        var snapshot = WithEvents(
            summary: new EventSummary(0, 0, 0, 0, 0, 1, 0, 0, 2, 0, null, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>()),
            events: new[]
            {
                Event("Application", "Application Error", 1000, "Error", "Faulting application name: vgm.exe Riot Vanguard", "Anticheat Crash", "Riot Vanguard / vgm.exe"),
                Event("System", "Display", 4101, "Warning", "Display driver nvlddmkm stopped responding and has recovered", "GPU", "GPU/Driver")
            }) with
        {
            AdvancedDiagnostics = TestDiagnosticFactory.Snapshot().AdvancedDiagnostics with
            {
                Tdr = new TdrDiagnosticsReport(2, DateTimeOffset.UtcNow, "Revisar", "Display 4101 / nvlddmkm detectado.", new[] { "Display 4101", "nvlddmkm" }, Array.Empty<string>())
            },
            GamingDiagnostics = TestDiagnosticFactory.Snapshot().GamingDiagnostics with
            {
                UsbFlapping = new UsbFlappingReport(
                    true,
                    "USB flapping detectado.",
                    new[]
                    {
                        new UsbFlappingDevice("USB Camera", "capturadora", 2, 8, 10, 12, DateTimeOffset.UtcNow, "Sospechoso fuerte", "Cortes de vídeo/audio", "Probar puerto/cable")
                    })
            }
        };

        var report = Analyze(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        Assert.Contains(report.TopSuspects, suspect => suspect.Title == "Riot Vanguard");
        Assert.Contains(report.TopSuspects, suspect => suspect.Title == "TDR / driver GPU reset");
        Assert.Contains(report.TopSuspects, suspect => suspect.Title == "Periférico/cable/hub USB");
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_VANGUARD");
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_TDR_GPU");
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_USB_FLAPPING");
    }

    [Fact]
    public void Antivirus_and_onedrive_support_findings_keep_reasoning_matches()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            SupportCases = new SupportCasesReport(
                new[]
                {
                    new SupportCaseFinding(
                        "SUPPORT_MULTIPLE_ANTIVIRUS",
                        "Varios antivirus/motores activos",
                        "Seguridad",
                        "Revisar",
                        "Hay más de un motor antivirus activo.",
                        new[] { "Más de un AntiVirusProduct activo" },
                        new[] { "Dejar solo un antivirus principal" },
                        "No confirma que el antivirus sea la causa."),
                    new SupportCaseFinding(
                        "SUPPORT_ONEDRIVE_SYNCED_USER_FOLDERS",
                        "OneDrive en carpetas de usuario",
                        "OneDrive",
                        "Revisar",
                        "OneDrive sincroniza carpetas de usuario.",
                        new[] { "Documentos bajo OneDrive", "Escritorio bajo OneDrive" },
                        new[] { "Pausar OneDrive temporalmente" },
                        "No confirma que OneDrive sea culpable.")
                },
                Array.Empty<GameOnHddFinding>())
        };

        var report = Analyze(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        Assert.Contains(report.TopSuspects, suspect => suspect.Title == "Varios antivirus/motores activos");
        Assert.Contains(report.TopSuspects, suspect => suspect.Title == "OneDrive en carpetas de usuario");
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_MULTIPLE_ANTIVIRUS");
        Assert.Contains(report.KnowledgeBaseMatches, match => match.RuleId == "KB_ONEDRIVE_SYNCED_USER_FOLDERS");
    }

    private static ReasoningReport Analyze(DiagnosticResult result)
    {
        return new ReasoningEngine().Analyze(result);
    }

    private static DiagnosticSnapshot WithEvents(EventSummary summary, IReadOnlyList<EventLogSummary> events)
    {
        var snapshot = TestDiagnosticFactory.Snapshot();
        return snapshot with
        {
            Events = snapshot.Events with
            {
                Summary = summary,
                Events = events
            }
        };
    }

    private static EventLogSummary Event(string log, string provider, int id, string level, string message, string category, string area)
    {
        return new EventLogSummary(DateTimeOffset.UtcNow, log, provider, id, level, message, category, area, "Revisar", 6, DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow);
    }
}
