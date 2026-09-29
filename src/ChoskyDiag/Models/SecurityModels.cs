namespace ChoskyDiag.Models;

public sealed record SecurityReport(
    bool Available,
    string Message,
    IReadOnlyList<string> AntivirusProducts,
    IReadOnlyList<string> FirewallProducts,
    bool? TpmAvailable,
    string SecureBootStatus,
    string BitLockerStatus,
    string DefenderStatus,
    string UacStatus);
