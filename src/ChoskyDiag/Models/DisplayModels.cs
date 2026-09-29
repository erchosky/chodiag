namespace ChoskyDiag.Models;

public sealed record DisplayReport(
    bool Available,
    string Message,
    int DisplayCount,
    IReadOnlyList<DisplayInfo> Displays);

public sealed record DisplayInfo(
    string Name,
    string Manufacturer,
    string Model,
    string SerialMasked,
    bool EdidAvailable,
    string PnpName,
    string DeviceIdMasked,
    int? ResolutionWidth,
    int? ResolutionHeight,
    int? RefreshRateHz,
    int? MaxDetectedRefreshRateHz,
    int? BitsPerPixel,
    bool IsPrimary,
    string Position,
    bool IsActive,
    string HdrStatus,
    string GpuName,
    string Diagnosis);
