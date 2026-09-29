using ChoskyDiag.Models;

namespace ChoskyDiag.App;

/// <summary>Informes vacíos para collectors omitidos, fallidos o que agotan su timeout.</summary>
internal static class FallbackReports
{
    public static AuxiliaryDiagnosticsReport Auxiliary(string message)
    {
        return new AuxiliaryDiagnosticsReport(
            new DxDiagReport(false, message, string.Empty, false, "No disponible", new DxDiagSummary("No disponible", Array.Empty<DxDiagGpuInfo>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())),
            new MsInfoReport(false, message, string.Empty, false, "No disponible", new MsInfoSummary("No disponible", "No disponible", "No disponible", "No disponible", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())),
            new PowerCfgReport(false, message, string.Empty, false),
            new BatteryReport(false, message, false, string.Empty),
            new ReliabilityReport(false, message, Array.Empty<ReliabilityRecordInfo>()),
            new MinidumpReport(false, message, 0, null, Array.Empty<MinidumpInfo>()),
            new DeviceReport(false, message, Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>()));
    }

    public static DiskReport Disks(string message)
    {
        return new DiskReport(Array.Empty<DiskInfo>(), Array.Empty<FolderSizeInfo>(), new DiskHealthReport(message));
    }

    public static DriverReport Drivers(string message)
    {
        return new DriverReport(Array.Empty<GpuDriverInfo>(), new DriverUpdateCheckResult(false, message, null));
    }

    public static EventLogReport Events(string message)
    {
        return new EventLogReport(
            false,
            message,
            new EventSummary(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, null, null, null, 0, Array.Empty<string>()),
            0, 0, 0, 0, 0, 0, 0,
            new EventEvidenceSummary(Array.Empty<EventEvidenceGroup>(), Array.Empty<EventEvidenceGroup>(), Array.Empty<EventEvidenceGroup>(), Array.Empty<AppCrashEvidence>()),
            Array.Empty<EventLogSummary>());
    }

    public static PerformanceReport Performance(string message, long totalMemoryBytes)
    {
        return new PerformanceReport(false, message, null, null, totalMemoryBytes, 0, Array.Empty<ProcessUsageInfo>(), Array.Empty<ProcessUsageInfo>(), Array.Empty<DetectedAppInfo>(), Array.Empty<DetectedAppInfo>(), Array.Empty<StartupProgramInfo>(), false, false);
    }

    public static UsbFlappingReport UsbFlapping(string message)
    {
        return new UsbFlappingReport(false, message, Array.Empty<UsbFlappingDevice>());
    }

    public static SensorSummary Sensors(string message)
    {
        return new SensorSummary(false, message, Array.Empty<SensorReading>());
    }

    public static DisplayReport Display(string message)
    {
        return new DisplayReport(false, message, 0, Array.Empty<DisplayInfo>());
    }

    public static SecurityReport Security(string message, BoardBiosInfo boardBios)
    {
        return new SecurityReport(false, message, Array.Empty<string>(), Array.Empty<string>(), boardBios.TpmAvailable, boardBios.SecureBootStatus, "No disponible", "No disponible", "No disponible");
    }

    public static SupportCasesReport SupportCases()
    {
        return new SupportCasesReport(Array.Empty<SupportCaseFinding>(), Array.Empty<GameOnHddFinding>());
    }

    public static GamingHardwareIntelligenceReport GamingHardware(string message)
    {
        return new GamingHardwareIntelligenceReport(
            new GpuHotspotDeltaReport(false, null, null, null, "No disponible", message, Array.Empty<string>(), Array.Empty<string>(), "No descarta problemas bajo carga."),
            new HardwareAccelerationReport(Array.Empty<HardwareAccelerationApp>(), "No disponible", message, Array.Empty<string>(), "No confirma ni descarta conflictos de aceleración."),
            new UsbTopologyReport(false, message, Array.Empty<UsbControllerTopology>(), Array.Empty<string>()));
    }
}
