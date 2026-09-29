namespace ChoskyDiag.Models;

public sealed record GamingDiagnosticsReport(
    UsbFlappingReport UsbFlapping,
    OverlayRiskReport OverlayRisk,
    ThrottlingReport Throttling);

public sealed record UsbFlappingReport(
    bool Available,
    string Message,
    IReadOnlyList<UsbFlappingDevice> Devices);

public sealed record UsbFlappingDevice(
    string DeviceName,
    string DeviceType,
    int Count1h,
    int Count24h,
    int Count7d,
    int CountTotal,
    DateTimeOffset? LastSeen,
    string Risk,
    string PossibleImpact,
    string SuggestedTest);

public sealed record OverlayRiskReport(
    string Message,
    IReadOnlyList<OverlayRiskItem> Items);

public sealed record OverlayRiskItem(
    string Process,
    string Category,
    int ProcessCount,
    long WorkingSetBytes,
    string Risk,
    string WhyItMatters,
    string Trigger);

public sealed record ThrottlingReport(
    bool Available,
    string State,
    string Message,
    float? CpuTemperatureCelsius,
    float? CpuClockMhz,
    float? CpuLoadPercent,
    float? GpuTemperatureCelsius,
    float? GpuHotspotCelsius,
    float? GpuClockMhz,
    float? GpuLoadPercent,
    float? GpuPowerWatts,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Limitations);

