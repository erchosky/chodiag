using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace Chodiag.Tests;

internal static class TestDiagnosticFactory
{
    public static DiagnosticResult ResultWithIssues(params Issue[] issues)
    {
        return ResultWithSnapshot(Snapshot(), issues);
    }

    public static DiagnosticResult ResultWithSnapshot(DiagnosticSnapshot snapshot, params Issue[] issues)
    {
        return new DiagnosticResult(
            issues.Any(issue => issue.Severity == Severity.Critical) ? Severity.Critical : issues.Any(issue => issue.Severity == Severity.Warning) ? Severity.Warning : Severity.Ok,
            80,
            "Test",
            issues,
            snapshot,
            StreamingHealth());
    }

    public static DiagnosticSnapshot Snapshot()
    {
        return new DiagnosticSnapshot(
            DateTimeOffset.UtcNow,
            new SystemInfo("[equipo]", "Windows", "22631", "x64", "CPU", Array.Empty<string>(), 32L * 1024 * 1024 * 1024, true),
            new BoardBiosInfo("Board", "Model", "Serial", "BIOS", "1.0", null, "OEM", "PC", "WORKGROUP", "USER", null, null, null, null, "No disponible", "UEFI"),
            new SensorSummary(false, "No disponible", Array.Empty<SensorReading>()),
            new DiskReport(
                Array.Empty<DiskInfo>(),
                Array.Empty<FolderSizeInfo>(),
                new DiskHealthReport("Señales visibles")),
            new RamInfo(32L * 1024 * 1024 * 1024, Array.Empty<RamModuleInfo>()),
            new DriverReport(Array.Empty<GpuDriverInfo>(), new DriverUpdateCheckResult(false, "No disponible", null)),
            Network(),
            new DisplayReport(false, "No disponible", 0, Array.Empty<DisplayInfo>()),
            Events(),
            new SecurityReport(true, "OK", new[] { "Microsoft Defender" }, new[] { "Windows Firewall" }, true, "Enabled", "No disponible", "OK", "OK"),
            new PerformanceReport(false, "No disponible", null, null, 32L * 1024 * 1024 * 1024, 16L * 1024 * 1024 * 1024, Array.Empty<ProcessUsageInfo>(), Array.Empty<ProcessUsageInfo>(), Array.Empty<DetectedAppInfo>(), Array.Empty<DetectedAppInfo>(), Array.Empty<StartupProgramInfo>(), false, false),
            Auxiliary(),
            GamingDiagnostics(),
            Advanced(),
            new SupportCasesReport(Array.Empty<SupportCaseFinding>(), Array.Empty<GameOnHddFinding>()),
            GamingHardware());
    }

    private static EventLogReport Events()
    {
        return new EventLogReport(
            true,
            "Test",
            new EventSummary(0, 0, 3, 2, 1, 0, 1, 0, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(4), 0, Array.Empty<string>()),
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            new EventEvidenceSummary(Array.Empty<EventEvidenceGroup>(), Array.Empty<EventEvidenceGroup>(), Array.Empty<EventEvidenceGroup>(), Array.Empty<AppCrashEvidence>()),
            Array.Empty<EventLogSummary>());
    }

    private static NetworkReport Network()
    {
        return new NetworkReport(
            Array.Empty<PingTargetReport>(),
            Array.Empty<NetworkAdapterInfo>(),
            new DnsLookupReport(false, "example.com", 0, 0, "No disponible"),
            new OnlineSpeedTestReport(false, false, "No ejecutado", null, null, null, null, null, "No ejecutado", Array.Empty<string>()),
            new NetworkHealthScore(100, "Excelente", Array.Empty<string>()),
            new NetworkScoreDetails(100, 100, 100, 100, null, 100, 100, "Alta", "OK", Array.Empty<string>()),
            new GamingNetworkAnalysis("Excelente", Array.Empty<string>(), Array.Empty<string>(), "OK"),
            new StreamingNetworkAnalysis("Excelente", "OK", Array.Empty<string>()),
            new BufferbloatReport(false, false, null, null, null, null, "No medido", "No medido", Array.Empty<string>()),
            1,
            1,
            1,
            0,
            0,
            "OK");
    }

    private static AuxiliaryDiagnosticsReport Auxiliary()
    {
        return new AuxiliaryDiagnosticsReport(
            new DxDiagReport(false, "No disponible", string.Empty, false, "No disponible", new DxDiagSummary("No disponible", Array.Empty<DxDiagGpuInfo>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())),
            new MsInfoReport(false, "No disponible", string.Empty, false, "No disponible", new MsInfoSummary("No disponible", "No disponible", "No disponible", "No disponible", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())),
            new PowerCfgReport(false, "No disponible", string.Empty, false),
            new BatteryReport(false, "No disponible", false, string.Empty),
            new ReliabilityReport(false, "No disponible", Array.Empty<ReliabilityRecordInfo>()),
            new MinidumpReport(false, "No disponible", 0, null, Array.Empty<MinidumpInfo>()),
            new DeviceReport(false, "No disponible", Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>()));
    }

    private static GamingDiagnosticsReport GamingDiagnostics()
    {
        return new GamingDiagnosticsReport(
            new UsbFlappingReport(false, "No disponible", Array.Empty<UsbFlappingDevice>()),
            new OverlayRiskReport("No disponible", Array.Empty<OverlayRiskItem>()),
            new ThrottlingReport(false, "No disponible", "No disponible", null, null, null, null, null, null, null, null, Array.Empty<string>(), Array.Empty<string>()));
    }

    private static AdvancedDiagnosticsReport Advanced()
    {
        return new AdvancedDiagnosticsReport(
            new TdrDiagnosticsReport(0, null, "OK", "No disponible", Array.Empty<string>(), Array.Empty<string>()),
            new ResourceExhaustionReport(0, null, "OK", "No disponible", Array.Empty<string>(), Array.Empty<string>()),
            new CrashCorrelationReport(Array.Empty<CrashCorrelation>()),
            new MonitorRefreshDiagnosticsReport(Array.Empty<MonitorRefreshFinding>()),
            new UptimeDiagnosticsReport(null, "No disponible", "No disponible", "No disponible"),
            new SystemFileCrashReport(0, 0, Array.Empty<string>(), "OK", "No disponible", Array.Empty<string>()),
            new ProcessorPowerLimitReport(0, null, "OK", "No disponible", Array.Empty<string>()));
    }

    private static GamingHardwareIntelligenceReport GamingHardware()
    {
        return new GamingHardwareIntelligenceReport(
            new GpuHotspotDeltaReport(false, null, null, null, "No disponible", "No disponible", Array.Empty<string>(), Array.Empty<string>(), "No disponible"),
            new HardwareAccelerationReport(Array.Empty<HardwareAccelerationApp>(), "No disponible", "No disponible", Array.Empty<string>(), "No disponible"),
            new UsbTopologyReport(false, "No disponible", Array.Empty<UsbControllerTopology>(), Array.Empty<string>()));
    }

    private static StreamingHealthReport StreamingHealth()
    {
        return new StreamingHealthReport(
            100,
            "Excelente",
            100,
            100,
            100,
            100,
            "Alta",
            new EncoderAssessment("NVENC", "NVIDIA", "No disponible", true, false, Array.Empty<string>(), "No disponible"),
            Array.Empty<StreamingProfileAssessment>(),
            new StreamingSoftwareReport(Array.Empty<string>(), false, false, "No disponible"),
            new StreamingDeviceSummary(0, 0, 0, 0, 0, 0, Array.Empty<string>(), Array.Empty<string>()),
            new RecommendedStreamingSetup("1080p60", "NVENC", "6000", "9000", "Bajo", Array.Empty<string>()),
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
    }
}
