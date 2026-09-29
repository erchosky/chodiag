using System.Text;
using ChoskyDiag.Analysis;

namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private static void AppendBsodShutdownReasoning(StringBuilder sb, BsodShutdownReasoningReport report)
    {
        sb.AppendLine("<section id=\"reinicios\"><h2>Interpretación de Reinicios y Pantallazos</h2>");
        sb.AppendLine("<div class=\"card\">");
        sb.AppendLine($"<p><span class=\"badge\">{H(report.State)}</span></p>");
        sb.AppendLine("<div class=\"twocol compact\">");
        AppendReasoningList(sb, "1. Evidencia observada", report.Evidence);
        AppendReasoningList(sb, "2. Qué significa", report.Meaning);
        AppendReasoningList(sb, "3. Qué NO significa", report.NotMeaning);
        AppendReasoningList(sb, "4. Qué probaría primero", report.FirstActions);
        sb.AppendLine("</div>");
        sb.AppendLine("</div></section>");
    }

    private static void AppendReasoningList(StringBuilder sb, string title, IReadOnlyList<string> items)
    {
        sb.AppendLine("<div>");
        sb.AppendLine($"<strong>{H(title)}</strong><ul>");
        foreach (var item in items)
        {
            sb.AppendLine($"<li>{H(item)}</li>");
        }

        sb.AppendLine("</ul></div>");
    }
}
