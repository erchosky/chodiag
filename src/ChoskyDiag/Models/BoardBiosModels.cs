namespace ChoskyDiag.Models;

public sealed record BoardBiosInfo(
    string BaseBoardManufacturer,
    string BaseBoardModel,
    string BaseBoardSerialMasked,
    string BiosManufacturer,
    string BiosVersion,
    DateTimeOffset? BiosDate,
    string ComputerManufacturer,
    string ComputerModel,
    string DomainOrWorkgroup,
    string CurrentUser,
    DateTimeOffset? LastBootTime,
    TimeSpan? Uptime,
    bool? VirtualizationEnabled,
    bool? TpmAvailable,
    string SecureBootStatus,
    string FirmwareMode);
