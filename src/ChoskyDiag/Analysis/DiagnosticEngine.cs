using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class DiagnosticEngine
{
    public DiagnosticResult Analyze(DiagnosticSnapshot snapshot)
    {
        var issues = new List<Issue>();

        AnalyzeSystem(snapshot.System, issues);
        AnalyzeDisks(snapshot.Disks, issues);
        AnalyzeRam(snapshot.Ram, issues);
        AnalyzeDrivers(snapshot.Drivers, issues);
        AnalyzeNetwork(snapshot.Network, issues);
        AnalyzeDisplay(snapshot.Display, issues);
        AnalyzeSensors(snapshot.Sensors, issues);
        AnalyzeEvents(snapshot.Events, issues);
        AnalyzePerformance(snapshot.Performance, issues);
        AnalyzeGamingDiagnostics(snapshot.GamingDiagnostics, issues);
        AnalyzeAdvancedDiagnostics(snapshot, issues);
        AnalyzeSupportCases(snapshot.SupportCases, issues);
        AnalyzeGamingHardware(snapshot.GamingHardware, issues);

        if (issues.Count == 0)
        {
            issues.Add(new Issue(
                "SYSTEM_OK",
                Severity.Ok,
                "Sin problemas críticos",
                "No se han detectado problemas importantes con las comprobaciones disponibles.",
                new Dictionary<string, string>()));
        }

        var overall = issues.Where(i => i.Severity != Severity.Ok).Select(i => i.Severity).DefaultIfEmpty(Severity.Ok).Max();
        var score = CalculateScore(issues);
        var orderedIssues = issues.OrderByDescending(i => i.Severity).ThenBy(i => i.Code).ToList();
        var streamingHealth = new StreamingHealthEngine().Analyze(snapshot);
        return new DiagnosticResult(overall, score, ScoreLabel(score), orderedIssues, snapshot, streamingHealth);
    }

    /// <summary>
    /// Cada código de problema penaliza una sola vez (con su peor severidad): varios
    /// dispositivos o sensores con el mismo problema no hunden el score por repetición.
    /// </summary>
    internal static int CalculateScore(IReadOnlyList<Issue> issues)
    {
        var score = 100;
        var worstPerCode = issues
            .GroupBy(issue => issue.Code, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.MaxBy(issue => issue.Severity)!);
        foreach (var issue in worstPerCode)
        {
            score -= issue.Severity switch
            {
                Severity.Critical => 25,
                Severity.Warning => 10,
                Severity.Info when issue.Code.Contains("NOT_AVAILABLE", StringComparison.OrdinalIgnoreCase) ||
                                   issue.Code.Contains("MISSING", StringComparison.OrdinalIgnoreCase) => 3,
                _ => 0
            };
        }

        return Math.Clamp(score, 0, 100);
    }

    private static string ScoreLabel(int score)
    {
        return score switch
        {
            >= 90 => "Excelente",
            >= 75 => "Bien / revisar",
            >= 50 => "Problemas",
            _ => "Crítico"
        };
    }
}
