namespace ChoskyDiag.Models;

public sealed record PerformanceReport(
    bool Available,
    string Message,
    double? CpuUsagePercent,
    double? MemoryUsedPercent,
    long TotalMemoryBytes,
    long AvailableMemoryBytes,
    IReadOnlyList<ProcessUsageInfo> TopMemoryProcesses,
    IReadOnlyList<ProcessUsageInfo> TopCpuProcesses,
    IReadOnlyList<DetectedAppInfo> DetectedLaunchers,
    IReadOnlyList<DetectedAppInfo> DetectedOverlaysAndAnticheats,
    IReadOnlyList<StartupProgramInfo> StartupPrograms,
    bool DefenderScanningDetected,
    bool WindowsUpdateActiveDetected);

public sealed record ProcessUsageInfo(
    string Name,
    int ProcessId,
    double CpuPercent,
    long WorkingSetBytes,
    string MainWindowTitle);

public sealed record DetectedAppInfo(
    string Key,
    string DisplayName,
    int ProcessCount,
    long WorkingSetBytes);

public sealed record StartupProgramInfo(
    string Name,
    string CommandMasked,
    string Location,
    string UserMasked);
