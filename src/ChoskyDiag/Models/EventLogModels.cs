namespace ChoskyDiag.Models;

public sealed record EventLogReport(
    bool Available,
    string Message,
    EventSummary Summary,
    int CriticalLast7Days,
    int ErrorsLast7Days,
    int UnexpectedShutdownsLast7Days,
    int BugChecksLast7Days,
    int DiskEventsLast7Days,
    int GpuDriverEventsLast7Days,
    int WindowsUpdateErrorsLast7Days,
    EventEvidenceSummary Evidence,
    IReadOnlyList<EventLogSummary> Events);

public sealed record EventSummary(
    int UnexpectedShutdowns24h,
    int UnexpectedShutdowns7d,
    int UnexpectedShutdowns30d,
    int KernelPower41Count30d,
    int EventLog6008Count30d,
    int BugCheckCount30d,
    int WHEACount30d,
    int DiskEventCount30d,
    int GpuDriverEventCount30d,
    int WindowsUpdateErrorCount30d,
    DateTimeOffset? LastUnexpectedShutdownTime,
    DateTimeOffset? LastBootTime,
    TimeSpan? Uptime,
    int ParseWarningCount,
    IReadOnlyList<string> ParseWarnings);

public sealed record EventLogSummary(
    DateTimeOffset? Timestamp,
    string Log,
    string Provider,
    int? EventId,
    string Level,
    string Message,
    string Category,
    string SuspectedArea,
    string Recommendation,
    int Count,
    DateTimeOffset? FirstSeen,
    DateTimeOffset? LastSeen);

public sealed record EventEvidenceSummary(
    IReadOnlyList<EventEvidenceGroup> Important,
    IReadOnlyList<EventEvidenceGroup> Noise,
    IReadOnlyList<EventEvidenceGroup> NeedsContext,
    IReadOnlyList<AppCrashEvidence> ApplicationCrashes);

public sealed record EventEvidenceGroup(
    string GroupName,
    string Importance,
    int Count,
    DateTimeOffset? FirstSeen,
    DateTimeOffset? LastSeen,
    string Provider,
    int? EventId,
    string ShortMessage,
    string Recommendation);

public sealed record AppCrashEvidence(
    string Executable,
    string Module,
    string ExceptionCode,
    int Count,
    DateTimeOffset? FirstSeen,
    DateTimeOffset? LastSeen,
    string Provider,
    int? EventId,
    string ShortMessage);
