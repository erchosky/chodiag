namespace ChoskyDiag.Models;

public sealed record DiagnosticSnapshot(
    DateTimeOffset CollectedAt,
    SystemInfo System,
    BoardBiosInfo BoardBios,
    SensorSummary Sensors,
    DiskReport Disks,
    RamInfo Ram,
    DriverReport Drivers,
    NetworkReport Network,
    DisplayReport Display,
    EventLogReport Events,
    SecurityReport Security,
    PerformanceReport Performance,
    AuxiliaryDiagnosticsReport AuxiliaryDiagnostics,
    GamingDiagnosticsReport GamingDiagnostics,
    AdvancedDiagnosticsReport AdvancedDiagnostics,
    SupportCasesReport SupportCases,
    GamingHardwareIntelligenceReport GamingHardware);
