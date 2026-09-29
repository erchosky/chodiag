using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class ReasoningEngine
{
    public ReasoningReport Analyze(DiagnosticResult result)
    {
        var context = ReasoningContext.From(result);
        var suspects = BuildTopSuspects(context);
        var kb = BuildKnowledgeBase(context);
        var bsod = BuildBsodIntelligence(context);
        var notLikely = BuildNotLikelyProblems(context);
        var actions = BuildActions(suspects, kb, context);

        return new ReasoningReport(suspects, kb, bsod, notLikely, actions);
    }

}

