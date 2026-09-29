namespace ChoskyDiag.Models;

public sealed record RamInfo(
    long TotalBytes,
    IReadOnlyList<RamModuleInfo> Modules);

public sealed record RamModuleInfo(
    string BankLabel,
    string Manufacturer,
    string PartNumber,
    long CapacityBytes,
    int? SpeedMhz,
    int? ConfiguredClockSpeedMhz,
    string MemoryType);
