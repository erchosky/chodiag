namespace ChoskyDiag.Models;

public sealed record SystemInfo(
    string MachineName,
    string WindowsVersion,
    string WindowsBuild,
    string Architecture,
    string CpuName,
    IReadOnlyList<string> GpuNames,
    long TotalMemoryBytes,
    bool IsAdministrator);
