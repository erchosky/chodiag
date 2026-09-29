using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed record ReasoningReport(
    IReadOnlyList<ReasonedSuspect> TopSuspects,
    IReadOnlyList<KnowledgeBaseMatch> KnowledgeBaseMatches,
    IReadOnlyList<BsodInsight> BsodIntelligence,
    IReadOnlyList<string> NotLikelyProblems,
    IReadOnlyList<string> ActionPlan);

public sealed record ReasonedSuspect(
    string Title,
    int ConfidencePercent,
    string Confidence,
    Severity Severity,
    IReadOnlyList<string> Evidence,
    string WhyItMatters,
    IReadOnlyList<string> NextActions,
    IReadOnlyList<string> CounterEvidence,
    string TestToRun,
    string NotConfirmed);

public sealed record KnowledgeBaseMatch(
    string RuleId,
    string Title,
    string Priority,
    IReadOnlyList<string> Evidence,
    string Explanation,
    IReadOnlyList<string> Actions,
    string Category = "General",
    Severity Severity = Severity.Info,
    string NotConfirmed = "Esta regla orienta prioridad, no confirma causa raíz por sí sola.");

public sealed record BsodInsight(
    string Signal,
    string Component,
    string Explanation,
    IReadOnlyList<string> CompatibleWith,
    string Confidence);

internal sealed class ReasoningContext
{
    private readonly string _allText;

    private ReasoningContext(DiagnosticResult result, string allText)
    {
        Result = result;
        Snapshot = result.Snapshot;
        Events = Snapshot.Events;
        Codes = result.Issues.Select(i => i.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _allText = allText;
    }

    public DiagnosticResult Result { get; }
    public DiagnosticSnapshot Snapshot { get; }
    public EventLogReport Events { get; }
    public HashSet<string> Codes { get; }
    public NetworkReport Network => Snapshot.Network;
    public StreamingHealthReport Streaming => Result.StreamingHealth;
    public GamingDiagnosticsReport Gaming => Snapshot.GamingDiagnostics;
    public GamingHardwareIntelligenceReport GamingHardware => Snapshot.GamingHardware;
    public AdvancedDiagnosticsReport Advanced => Snapshot.AdvancedDiagnostics;
    public SupportCasesReport Support => Snapshot.SupportCases;
    public int BsodCount => Events.Summary.BugCheckCount30d;
    public int MinidumpCount => Snapshot.AuxiliaryDiagnostics.Minidumps.Count;
    public int UnexpectedShutdowns => Events.Summary.UnexpectedShutdowns30d;
    public int KernelPowerCount => Events.Summary.KernelPower41Count30d;
    public int EventLog6008Count => Events.Summary.EventLog6008Count30d;
    public int WheaCount => Events.Summary.WHEACount30d;
    public int DiskEventCount => Events.Summary.DiskEventCount30d;
    public int GpuEventCount => Events.Summary.GpuDriverEventCount30d;
    public bool GpuTempLooksOk => Codes.Contains("ISSUE_GPU_TEMP_OK");

    public static ReasoningContext From(DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        var textParts = result.Issues.SelectMany(issue => new[] { issue.Code, issue.Title, issue.Message })
            .Concat(snapshot.Events.Events.SelectMany(e => new[] { e.Provider, e.Message, e.Category, e.SuspectedArea, e.Recommendation }))
            .Concat(snapshot.AuxiliaryDiagnostics.Reliability.Records.SelectMany(r => new[] { r.SourceName, r.ProductName, r.Message }))
            .Concat(snapshot.AuxiliaryDiagnostics.Minidumps.Dumps.Select(d => d.NameMasked))
            .Concat(snapshot.Drivers.GpuDrivers.SelectMany(d => new[] { d.Name, d.Provider, d.DriverVersion }))
            .Concat(snapshot.GamingHardware.HardwareAcceleration.Apps.SelectMany(a => new[] { a.Process, a.Category, a.WhyItMatters }))
            .Concat(snapshot.GamingHardware.UsbTopology.Warnings)
            .Concat(snapshot.GamingHardware.UsbTopology.Controllers.SelectMany(c => c.Devices.Select(d => d.Name)));
        var text = string.Join("\n", textParts);
        return new ReasoningContext(result, text.ToLowerInvariant());
    }

    public bool HasText(params string[] tokens)
    {
        return tokens.Any(token => _allText.Contains(token.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase));
    }

    public int CountEvents(params string[] tokens)
    {
        return Events.Events
            .Where(e => tokens.Any(token =>
                e.Message.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                e.Provider.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                e.Category.Contains(token, StringComparison.OrdinalIgnoreCase) ||
                e.SuspectedArea.Contains(token, StringComparison.OrdinalIgnoreCase)))
            .Sum(e => e.Count);
    }
}
