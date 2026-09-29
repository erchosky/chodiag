using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed record DiagnosticResult(
    Severity OverallSeverity,
    int Score,
    string ScoreLabel,
    IReadOnlyList<Issue> Issues,
    DiagnosticSnapshot Snapshot,
    StreamingHealthReport StreamingHealth);
