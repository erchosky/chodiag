using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;


namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private static void AppendKnowledgeBasePremium(StringBuilder sb, ReasoningReport reasoning)
    {
        sb.AppendLine("<h2>Coincidencias con casos conocidos</h2>");
        if (reasoning.KnowledgeBaseMatches.Count == 0)
        {
            sb.AppendLine("<div class=\"card\"><p>No se activaron reglas conocidas con evidencia suficiente.</p></div>");
            return;
        }

        sb.AppendLine("<section class=\"grid\">");
        foreach (var match in reasoning.KnowledgeBaseMatches.Take(12))
        {
            sb.AppendLine("<div class=\"card\">");
            sb.AppendLine($"<strong>{H(match.RuleId)}</strong><span>{H(match.Title)}</span>");
            sb.AppendLine($"<p>{H(match.Explanation)}</p>");
            sb.AppendLine($"<p class=\"small\">Prioridad: {H(match.Priority)} · Evidencia: {H(string.Join("; ", match.Evidence))}</p>");
            sb.AppendLine("</div>");
        }
        sb.AppendLine("</section>");
    }

    private static void AppendStorageRecoveryPremium(StringBuilder sb, IReadOnlyList<StorageRecoveryCandidate> recovery)
    {
        sb.AppendLine("<section><h2>Dónde recuperaría espacio primero</h2>");
        if (recovery.Count == 0)
        {
            sb.AppendLine("<div class=\"card\"><p>No hay carpetas pesadas suficientes para priorizar limpieza.</p></div></section>");
            return;
        }

        var total = recovery.Take(8).Sum(item => item.SizeBytes);
        sb.AppendLine("<div class=\"storage-pie\" style=\"background:conic-gradient(");
        var offset = 0d;
        var colors = new[] { "#22c55e", "#38bdf8", "#f59e0b", "#ef4444", "#a78bfa", "#14b8a6", "#f97316", "#84cc16" };
        for (var i = 0; i < recovery.Take(8).Count(); i++)
        {
            var item = recovery[i];
            var pct = total <= 0 ? 0 : item.SizeBytes * 100d / total;
            sb.Append($"{colors[i % colors.Length]} {offset:0.0}% {offset + pct:0.0}%");
            offset += pct;
            if (i < recovery.Take(8).Count() - 1) sb.Append(",");
        }
        sb.AppendLine(")\"><span>Top carpetas</span></div>");
        sb.AppendLine("<table><tr><th>#</th><th>Carpeta</th><th>Unidad</th><th>Tamaño</th><th>Riesgo</th><th>Qué haría</th><th>Impacto</th></tr>");
        for (var i = 0; i < recovery.Take(12).Count(); i++)
        {
            var item = recovery[i];
            sb.AppendLine($"<tr><td>{i + 1}</td><td>{H(item.Name)}<br><code>{H(item.Path)}</code></td><td>{H(item.Drive)}</td><td>{FormatGb(item.SizeBytes)} GB</td><td>{H(item.Risk)}</td><td>{H(item.Action)}</td><td>{H(item.Impact)}{(item.Incomplete ? " · parcial" : string.Empty)}</td></tr>");
        }
        sb.AppendLine("</table>");
        sb.AppendLine("<div class=\"card cta\"><p>Regla Chosky: juegos/Downloads se revisan primero; AppData solo cachés concretas; Windows/System32/WinSxS no se borran a mano.</p></div></section>");
    }

}
