using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class ReasoningEngine
{
    private static void AddBsod(List<BsodInsight> insights, ReasoningContext c, string token, string component, string explanation, IReadOnlyList<string> compatibleWith)
    {
        if (!c.HasText(token))
        {
            return;
        }

        insights.Add(new BsodInsight(token, component, explanation, compatibleWith, c.BsodCount > 0 ? "Media" : "Baja"));
    }

    private static void AddIf(List<KnowledgeBaseMatch> matches, bool condition, string id, string title, string priority, IReadOnlyList<string> evidence, string explanation, IReadOnlyList<string> actions)
    {
        if (condition)
        {
            matches.Add(new KnowledgeBaseMatch(id, title, priority, evidence, explanation, actions));
        }
    }

    private static IReadOnlyList<string> EvidenceList(params string?[] items)
    {
        return items.Where(item => !string.IsNullOrWhiteSpace(item)).Select(item => item!).ToList();
    }

    private static IReadOnlyList<string> CounterEvidenceList(params string?[] items)
    {
        var result = EvidenceList(items);
        return result.Count == 0 ? new[] { "No hay contraevidencias fuertes en los datos disponibles." } : result;
    }

    private static int Clamp(int value)
    {
        return Math.Clamp(value, 1, 95);
    }

    private static string Confidence(int points)
    {
        return points >= 75 ? "Alta" : points >= 45 ? "Media" : "Baja";
    }

    private static Severity SeverityFor(int points)
    {
        return points >= 75 ? Severity.Critical : points >= 45 ? Severity.Warning : Severity.Info;
    }
}
