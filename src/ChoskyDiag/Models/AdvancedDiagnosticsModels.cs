namespace ChoskyDiag.Models;

public sealed record AdvancedDiagnosticsReport(
    TdrDiagnosticsReport Tdr,
    ResourceExhaustionReport ResourceExhaustion,
    CrashCorrelationReport CrashCorrelations,
    MonitorRefreshDiagnosticsReport MonitorRefresh,
    UptimeDiagnosticsReport Uptime,
    SystemFileCrashReport SystemFileCrashes,
    ProcessorPowerLimitReport ProcessorPowerLimits);

public sealed record TdrDiagnosticsReport(
    int Count30d,
    DateTimeOffset? LastSeen,
    string State,
    string Explanation,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Actions);

public sealed record ResourceExhaustionReport(
    int Count30d,
    DateTimeOffset? LastSeen,
    string State,
    string Explanation,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Actions);

public sealed record CrashCorrelationReport(
    IReadOnlyList<CrashCorrelation> Items);

public sealed record CrashCorrelation(
    string App,
    DateTimeOffset? CrashTime,
    string NearbyEvent,
    DateTimeOffset? EventTime,
    double? DeltaSeconds,
    string Window,
    string Explanation,
    string Confidence,
    string SuggestedTest);

public sealed record MonitorRefreshDiagnosticsReport(
    IReadOnlyList<MonitorRefreshFinding> Findings);

public sealed record MonitorRefreshFinding(
    string Monitor,
    bool IsPrimary,
    int? CurrentRefreshHz,
    int? MaxDetectedRefreshHz,
    string Resolution,
    string State,
    string Diagnosis,
    string Action);

public sealed record UptimeDiagnosticsReport(
    TimeSpan? Uptime,
    string State,
    string Explanation,
    string Action);

public sealed record SystemFileCrashReport(
    int DistinctApps,
    int TotalCrashes,
    IReadOnlyList<string> Modules,
    string State,
    string Explanation,
    IReadOnlyList<string> Actions);

public sealed record ProcessorPowerLimitReport(
    int Count30d,
    DateTimeOffset? LastSeen,
    string State,
    string Explanation,
    IReadOnlyList<string> Actions);
