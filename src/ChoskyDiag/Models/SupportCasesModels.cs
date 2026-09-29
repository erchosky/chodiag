namespace ChoskyDiag.Models;

public sealed record SupportCasesReport(
    IReadOnlyList<SupportCaseFinding> Findings,
    IReadOnlyList<GameOnHddFinding> GamesOnHdd);

public sealed record SupportCaseFinding(
    string Id,
    string Title,
    string Category,
    string Severity,
    string Explanation,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> SuggestedActions,
    string NotConfirmed);

public sealed record GameOnHddFinding(
    string Path,
    string Drive,
    string MediaType,
    long SizeBytes,
    string Recommendation);
