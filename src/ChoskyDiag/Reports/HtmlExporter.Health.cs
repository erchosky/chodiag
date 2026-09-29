using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;


namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private static void AppendHealthCards(StringBuilder sb, DiagnosticResult result)
    {
        var current = CurrentHealthCard(result);
        var stability = StabilityHealthCard(result);
        var storage = StorageHealthCard(result);
        var network = NetworkHealthCard(result);
        var streaming = StreamingHealthCard(result);

        sb.AppendLine("<h2>Dashboard</h2>");
        sb.AppendLine("<section class=\"grid\">");
        PremiumCard(sb, "Estado actual", current);
        PremiumCard(sb, "Estabilidad histórica", stability);
        PremiumCard(sb, "Almacenamiento", storage);
        PremiumCard(sb, "Red", network);
        PremiumCard(sb, "Streaming", streaming);
        sb.AppendLine("</section>");
    }

    private static void PremiumCard(StringBuilder sb, string label, HealthCard card)
    {
        sb.AppendLine($"<div class=\"card\"><strong>{H(label)}</strong><span>{H(card.State)}</span><p>{H(card.Message)}</p><p class=\"small\">Score orientativo: {card.Score}/100</p></div>");
    }

    private static HealthCard CurrentHealthCard(DiagnosticResult result)
    {
        var s = result.Snapshot;
        var score = 100;
        if (s.Events.Summary.BugCheckCount30d > 0) score -= 25;
        if (s.Events.Summary.WHEACount30d > 0) score -= 20;
        if (s.Events.Summary.GpuDriverEventCount30d > 0) score -= 15;
        if (result.Issues.Any(i => i.Code.Contains("TEMP_CRITICAL", StringComparison.OrdinalIgnoreCase))) score -= 25;
        if (score >= 75 && s.Events.Summary.BugCheckCount30d == 0 && s.Events.Summary.WHEACount30d == 0)
        {
            return new HealthCard(score, "Bueno", "El PC no parece roto ahora mismo; no hay BSOD ni WHEA recientes en los datos leídos.");
        }

        return new HealthCard(Math.Clamp(score, 0, 100), score >= 60 ? "Revisar" : "Malo", "Hay señales actuales o recientes que conviene revisar antes de exigir el PC.");
    }

    private static HealthCard StabilityHealthCard(DiagnosticResult result)
    {
        var e = result.Snapshot.Events.Summary;
        var score = 100 - Math.Min(60, e.UnexpectedShutdowns30d * 6) - Math.Min(30, e.BugCheckCount30d * 15) - Math.Min(25, e.WHEACount30d * 5);
        var state = score >= 80 ? "Buena" : score >= 50 ? "Mala" : "Revisar urgente";
        return new HealthCard(Math.Clamp(score, 0, 100), state, $"{e.UnexpectedShutdowns30d} apagados inesperados, {e.BugCheckCount30d} BSOD y {e.WHEACount30d} WHEA en 30 días.");
    }

    private static HealthCard StorageHealthCard(DiagnosticResult result)
    {
        var c = result.Snapshot.Disks.Drives.FirstOrDefault(d => d.IsReady && d.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase));
        if (c is null)
        {
            return new HealthCard(50, "No disponible", "No se pudo evaluar la unidad C:.");
        }

        var score = c.UsedPercent >= 95 ? 25 : c.UsedPercent >= 90 ? 40 : c.UsedPercent >= 80 ? 65 : 90;
        var state = c.UsedPercent >= 90 ? "Revisar urgente" : c.UsedPercent >= 80 ? "Revisar" : "Bien";
        return new HealthCard(score, state, $"C: está al {c.UsedPercent:0}%: {FormatGb(c.FreeBytes)} GB libres de {FormatGb(c.TotalBytes)} GB.");
    }

    private static HealthCard NetworkHealthCard(DiagnosticResult result)
    {
        var n = result.Snapshot.Network;
        return new HealthCard(n.Health.Score, n.Health.State, n.Scores.HumanDiagnosis);
    }

    private static HealthCard StreamingHealthCard(DiagnosticResult result)
    {
        var s = result.StreamingHealth;
        return new HealthCard(s.GeneralScore, s.GeneralState, $"Estimación orientativa: {s.RecommendedSetup.Resolution} con {s.RecommendedSetup.Encoder}. Confianza {s.Confidence}.");
    }

    private static int TemperatureScore(DiagnosticResult result)
    {
        var codes = result.Issues.Select(i => i.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (codes.Any(code => code.Contains("TEMP_CRITICAL", StringComparison.OrdinalIgnoreCase))) return 25;
        if (result.Snapshot.GamingHardware.GpuHotspotDelta.Level is "Muy sospechoso") return 35;
        if (result.Snapshot.GamingHardware.GpuHotspotDelta.Level is "Fuerte sospecha") return 50;
        if (result.Snapshot.GamingHardware.GpuHotspotDelta.Level is "Sospechoso" or "Vigilar") return 70;
        return 90;
    }

    private static int SecurityScore(DiagnosticResult result)
    {
        var security = result.Snapshot.Security;
        var score = 80;
        if (security.AntivirusProducts.Count > 0) score += 10;
        if (security.FirewallProducts.Count > 0) score += 5;
        if (security.AntivirusProducts.Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1) score -= 25;
        return Math.Clamp(score, 0, 100);
    }

    private static int GamingPowerScore(DiagnosticResult result)
    {
        var score = result.StreamingHealth.GamingStreamingScore > 0 ? result.StreamingHealth.GamingStreamingScore : 75;
        if (result.Snapshot.AdvancedDiagnostics.Tdr.Count30d > 0) score -= 20;
        if (result.Snapshot.GamingDiagnostics.Throttling.State == "Revisar") score -= 15;
        return Math.Clamp(score, 0, 100);
    }

    private static string BuildHeroDiagnosis(DiagnosticResult result)
    {
        var current = CurrentHealthCard(result);
        var storage = StorageHealthCard(result);
        var stability = StabilityHealthCard(result);
        if (current.Score >= 75 && (storage.Score < 60 || stability.Score < 60))
        {
            return $"El PC no parece roto ahora mismo, pero el historial muestra incidencias y {storage.Message}";
        }

        return ReportInsights.BuildDiagnosis(result);
    }

    private sealed record HealthCard(int Score, string State, string Message);

    private static IReadOnlyList<string> CurrentStateLines(DiagnosticResult result)
    {
        var codes = result.Issues.Select(issue => issue.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var lines = new List<string>();
        if (codes.Contains("ISSUE_GPU_TEMP_OK")) lines.Add("GPU temp OK");
        if (codes.Contains("ISSUE_RAM_OK")) lines.Add("RAM detectada OK");
        if (codes.Contains("ISSUE_NETWORK_OK")) lines.Add("Red OK");
        if (codes.Contains("ISSUE_SSD_TEMP_OK")) lines.Add("SSD temp OK");
        if (codes.Contains("ISSUE_GPU_DRIVER_RECENT")) lines.Add("Driver GPU reciente");
        if (lines.Count == 0) lines.Add("Sin OK instantáneos claros");
        return lines;
    }


}
