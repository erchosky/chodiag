namespace ChoskyDiag.Models;

public sealed record AuxiliaryDiagnosticsReport(
    DxDiagReport DxDiag,
    MsInfoReport MsInfo,
    PowerCfgReport PowerCfg,
    BatteryReport Battery,
    ReliabilityReport Reliability,
    MinidumpReport Minidumps,
    DeviceReport Devices);

public sealed record DxDiagReport(
    bool Available,
    string Message,
    string OutputPath,
    bool TimedOut,
    string Summary,
    DxDiagSummary Details);

public sealed record DxDiagSummary(
    string DirectXVersion,
    IReadOnlyList<DxDiagGpuInfo> Gpus,
    IReadOnlyList<string> SoundDevices,
    IReadOnlyList<string> CaptureDevices,
    IReadOnlyList<string> Problems,
    IReadOnlyList<string> DisplayIssues,
    IReadOnlyList<string> SoundIssues,
    IReadOnlyList<string> InputIssues);

public sealed record DxDiagGpuInfo(
    string Name,
    string DriverVersion,
    string DriverDate);

public sealed record MsInfoReport(
    bool Available,
    string Message,
    string OutputPath,
    bool TimedOut,
    string Summary,
    MsInfoSummary Details);

public sealed record MsInfoSummary(
    string BoardModel,
    string Bios,
    string SecureBoot,
    string BiosMode,
    IReadOnlyList<string> ProblemDevices,
    IReadOnlyList<string> Conflicts,
    IReadOnlyList<string> LoadedDrivers,
    IReadOnlyList<string> Services,
    IReadOnlyList<string> WindowsErrors);

public sealed record PowerCfgReport(
    bool Available,
    string Message,
    string EnergyReportPath,
    bool EnergyTimedOut);

public sealed record BatteryReport(
    bool Available,
    string Message,
    bool BatteryDetected,
    string ReportPath);

public sealed record ReliabilityReport(
    bool Available,
    string Message,
    IReadOnlyList<ReliabilityRecordInfo> Records);

public sealed record ReliabilityRecordInfo(
    DateTimeOffset? TimeGenerated,
    string SourceName,
    string ProductName,
    string Message);

public sealed record MinidumpReport(
    bool Available,
    string Message,
    int Count,
    DateTimeOffset? LastDumpTime,
    IReadOnlyList<MinidumpInfo> Dumps);

public sealed record MinidumpInfo(
    string NameMasked,
    DateTimeOffset LastWriteTime,
    long SizeBytes);

public sealed record DeviceReport(
    bool Available,
    string Message,
    IReadOnlyList<DeviceInfo> Devices,
    IReadOnlyList<DeviceInfo> ProblemDevices,
    IReadOnlyList<DeviceInfo> StreamingDevices);

public sealed record DeviceInfo(
    string Name,
    string ClassName,
    string Manufacturer,
    string Status,
    string DeviceIdMasked,
    int? ConfigManagerErrorCode,
    string Category);
