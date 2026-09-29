using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class ReasoningEngine
{
    private static IReadOnlyList<string> BuildActions(IReadOnlyList<ReasonedSuspect> suspects, IReadOnlyList<KnowledgeBaseMatch> matches, ReasoningContext c)
    {
        var actions = new List<string>();
        foreach (var suspect in suspects.Take(5))
        {
            actions.Add(suspect.Title);
        }

        if (c.BsodCount > 0 && !actions.Any(a => a.Contains("minidump", StringComparison.OrdinalIgnoreCase)))
        {
            actions.Add("Analizar minidumps");
        }

        if (c.DiskEventCount > 0)
        {
            actions.Add("Revisión manual de salud de discos");
        }

        return actions.Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToList();
    }
}
