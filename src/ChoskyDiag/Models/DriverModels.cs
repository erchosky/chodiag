namespace ChoskyDiag.Models;

public sealed record DriverReport(
    IReadOnlyList<GpuDriverInfo> GpuDrivers,
    DriverUpdateCheckResult UpdateCheck);

public sealed record GpuDriverInfo(
    string Name,
    string Provider,
    string DriverVersion,
    DateTimeOffset? DriverDate,
    bool IsNvidia);

public sealed record DriverUpdateCheckResult(
    bool CheckedOnline,
    string Message,
    string? OfficialUrl);
