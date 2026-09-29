namespace ChoskyDiag.Models;

public sealed record GamingHardwareIntelligenceReport(
    GpuHotspotDeltaReport GpuHotspotDelta,
    HardwareAccelerationReport HardwareAcceleration,
    UsbTopologyReport UsbTopology);

public sealed record GpuHotspotDeltaReport(
    bool Available,
    float? CoreTemperatureCelsius,
    float? HotspotTemperatureCelsius,
    float? DeltaCelsius,
    string Level,
    string Explanation,
    IReadOnlyList<string> PossibleCauses,
    IReadOnlyList<string> SuggestedActions,
    string NotConfirmed);

public sealed record HardwareAccelerationReport(
    IReadOnlyList<HardwareAccelerationApp> Apps,
    string State,
    string Explanation,
    IReadOnlyList<string> SuggestedActions,
    string NotConfirmed);

public sealed record HardwareAccelerationApp(
    string Process,
    string Category,
    int ProcessCount,
    long WorkingSetBytes,
    string WhyItMatters);

public sealed record UsbTopologyReport(
    bool Available,
    string Message,
    IReadOnlyList<UsbControllerTopology> Controllers,
    IReadOnlyList<string> Warnings);

public sealed record UsbControllerTopology(
    string Controller,
    int DeviceCount,
    int HighTrafficDeviceCount,
    IReadOnlyList<UsbTopologyDevice> Devices);

public sealed record UsbTopologyDevice(
    string Name,
    string Category,
    string Status);
