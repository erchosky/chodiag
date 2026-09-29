using System.Globalization;
using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;


namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private string ExportPremium(DiagnosticResult result, PersonalityMode mode, ExecutionContextInfo context)
    {
        var snapshot = result.Snapshot;
        var reasoning = ReportInsights.BuildReasoning(result);
        var attackPlan = ReportInsights.BuildAttackPlan(result);
        var recovery = StorageRecoveryAdvisor.Build(snapshot);
        var current = CurrentHealthCard(result);
        var stability = StabilityHealthCard(result);
        var storage = StorageHealthCard(result);
        var network = NetworkHealthCard(result);
        var streaming = StreamingHealthCard(result);
        var confidence = ReportInsights.BuildConfidence(result);
        var shutdownReasoning = BsodShutdownReasoningAnalyzer.Analyze(snapshot);
        var runType = context.SupportPack || context.FullPrivateData ? "Diagnóstico completo" : "Diagnóstico normal";
        var privacyLabel = context.FullPrivateData ? "Completa" : "Normal";
        var networkLabel = context.Online || context.FullPrivateData ? "Test online" : context.SkipNetwork || context.SafeMode ? "Omitida" : "Test básico";
        var sb = new StringBuilder();

        sb.AppendLine("<!doctype html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>Chodiag</title>");
        sb.AppendLine("<style>");
        sb.AppendLine(HtmlStyles.ReportCss);
        sb.AppendLine("</style></head><body><div class=\"shell\"><aside class=\"side-nav\"><strong>Chodiag</strong><a href=\"#resumen\">Resumen</a><a href=\"#plan\">Plan</a><a href=\"#problemas\">Problemas</a><a href=\"#sospechas\">Sospechas</a><a href=\"#bueno\">Lo bueno</a><a href=\"#ruido\">Ruido</a><a href=\"#evidencias\">Evidencias</a><a href=\"#tecnica\">Técnica</a><a href=\"#top\">Arriba</a></aside><main id=\"top\">");
        sb.AppendLine("<nav class=\"topnav\"><a href=\"#resumen\">Resumen</a><a href=\"#plan\">Plan</a><a href=\"#problemas\">Problemas</a><a href=\"#sospechas\">Sospechas</a><a href=\"#bueno\">Lo bueno</a><a href=\"#ruido\">Ruido</a><a href=\"#evidencias\">Evidencias</a><a href=\"#tecnica\">Técnica</a></nav>");

        sb.AppendLine("<section id=\"resumen\" class=\"hero premium-hero\">");
        sb.AppendLine($"<div class=\"gauge\" style=\"--score:{current.Score}\" data-score=\"{current.Score}/100\"></div>");
        sb.AppendLine("<div>");
        sb.AppendLine("<h1>Chodiag</h1>");
        sb.AppendLine($"<p class=\"muted\">{H(runType)} · {H(privacyLabel)} privacidad · {H(networkLabel)} · {H(snapshot.CollectedAt.ToString("yyyy-MM-dd HH:mm:ss zzz"))}</p>");
        sb.AppendLine($"<h2 style=\"margin-top:8px;border:0;padding:0\">{H(ExecutiveState(result))}</h2>");
        sb.AppendLine($"<p class=\"lead\">{H(BuildHeroDiagnosis(result))}</p>");
        sb.AppendLine($"<p class=\"small\">Confianza del diagnóstico: {H(confidence.Label)} ({confidence.Points}/{confidence.MaxPoints}). Top sospechoso: {H(reasoning.TopSuspects.FirstOrDefault()?.Title ?? "no destacado")}.</p>");
        sb.AppendLine("</div></section>");

        sb.AppendLine("<section class=\"metrics-row\">");
        MetricCard(sb, "Estado actual", current);
        MetricCard(sb, "Historial estabilidad", stability);
        MetricCard(sb, "Almacenamiento", storage);
        MetricCard(sb, "Red", network);
        MetricCard(sb, "Gaming/Streaming", streaming);
        MetricCard(sb, "Problema principal", new HealthCard(current.Score, reasoning.TopSuspects.FirstOrDefault()?.Title ?? "No destacado", reasoning.TopSuspects.FirstOrDefault()?.WhyItMatters ?? "Sin sospechoso principal claro con evidencias suficientes."));
        sb.AppendLine("</section>");
        AppendRadarChart(sb, result);

        sb.AppendLine("<section id=\"plan\"><h2>Plan de ataque de Chosky</h2>");
        if (attackPlan.Count == 0)
        {
            sb.AppendLine("<div class=\"card\"><p>No hay prioridad clara con las evidencias actuales. No tocaría nada por tocar.</p></div>");
        }
        for (var i = 0; i < attackPlan.Count; i++)
        {
            var step = attackPlan[i];
            sb.AppendLine("<article class=\"plan-step\">");
            sb.AppendLine($"<div class=\"step-index\">{i + 1}</div><div>");
            sb.AppendLine($"<p><span class=\"badge\">Prioridad {H(step.Confidence)}</span></p>");
            sb.AppendLine($"<h3>{H(step.Title)}</h3>");
            sb.AppendLine($"<p><b>Error/señal detectada:</b> {H(step.SignalDetected)}</p>");
            sb.AppendLine($"<p><b>Traducción humana:</b> {H(step.HumanTranslation)}</p>");
            sb.AppendLine($"<p><b>Evidencia:</b> {H(step.Evidence)}</p>");
            sb.AppendLine($"<p><b>Por qué importa:</b> {H(step.Why)}</p>");
            sb.AppendLine("<p><b>Qué probaría primero:</b></p><ol class=\"compact\">");
            foreach (var action in step.WhatToTry ?? new[] { step.Action })
            {
                sb.AppendLine($"<li>{H(action)}</li>");
            }
            sb.AppendLine("</ol>");
            sb.AppendLine($"<p><b>Si mejora:</b> {H(step.ExpectedIfImproves)}</p>");
            sb.AppendLine($"<p><b>Si no mejora:</b> {H(step.IfNoChange)}</p>");
            sb.AppendLine($"<p><b>Riesgo:</b> {H(step.Risk)}</p>");
            sb.AppendLine($"<p class=\"small\"><b>Qué NO confirma:</b> {H(step.NotConfirmed)}</p>");
            sb.AppendLine("</div></article>");
        }
        sb.AppendLine("</section>");

        AppendBsodShutdownReasoning(sb, shutdownReasoning);

        sb.AppendLine("<section id=\"problemas\"><h2>Problemas reales</h2>");
        var realProblems = ReportInsights.RealProblems(result);
        if (realProblems.Count == 0)
        {
            sb.AppendLine("<div class=\"card\"><p>No hay problemas fuertes con evidencia clara en esta lectura.</p></div>");
        }
        foreach (var issue in realProblems)
        {
            sb.AppendLine($"<div class=\"issue {issue.Severity}\"><strong>{H(FormatSeverity(issue.Severity))}</strong> {H(_renderer.Render(issue, mode))}</div>");
        }
        sb.AppendLine("</section>");

        sb.AppendLine("<section id=\"sospechas\"><h2>Sospechas razonables</h2>");
        if (reasoning.TopSuspects.Count == 0)
        {
            sb.AppendLine("<div class=\"card\"><p>No hay sospechosos fuertes con evidencias suficientes.</p></div>");
        }
        foreach (var suspect in reasoning.TopSuspects)
        {
            sb.AppendLine("<article class=\"suspect-card\">");
            sb.AppendLine($"<header><h3>{H(suspect.Title)}</h3><span class=\"badge {SeverityClass(suspect.Severity)}\">{suspect.ConfidencePercent}% · {H(suspect.Confidence)}</span></header>");
            sb.AppendLine($"<p>{H(suspect.WhyItMatters)}</p>");
            sb.AppendLine("<div class=\"twocol compact\"><div><strong>A favor</strong><ul>");
            foreach (var evidence in suspect.Evidence)
            {
                sb.AppendLine($"<li>{H(evidence)}</li>");
            }
            sb.AppendLine("</ul></div><div><strong>En contra / freno</strong><ul>");
            foreach (var evidence in suspect.CounterEvidence)
            {
                sb.AppendLine($"<li>{H(evidence)}</li>");
            }
            sb.AppendLine("</ul></div></div>");
            sb.AppendLine($"<p><b>Prueba que haría:</b> {H(suspect.TestToRun)}</p>");
            sb.AppendLine($"<p class=\"small\"><b>No se puede confirmar todavía:</b> {H(suspect.NotConfirmed)}</p>");
            sb.AppendLine("</article>");
        }
        sb.AppendLine("</section>");

        sb.AppendLine("<section id=\"bueno\"><h2>Lo bueno / no tocaría primero</h2><div class=\"card\"><ul>");
        foreach (var line in ReportInsights.GoodSignals(result))
        {
            sb.AppendLine($"<li>{H(line)}</li>");
        }
        sb.AppendLine("</ul></div></section>");

        sb.AppendLine("<section id=\"ruido\"><h2>Ruido / puedes ignorarlo de momento</h2><div class=\"card\"><ul>");
        foreach (var line in ReportInsights.IgnorableNoise(result))
        {
            sb.AppendLine($"<li>{H(line)}</li>");
        }
        sb.AppendLine("</ul></div></section>");

        sb.AppendLine("<section id=\"evidencias\">");
        AppendTechnicalEvidence(sb, snapshot);
        AppendAdvancedDiagnosticsPremium(sb, snapshot);
        AppendGamingHardwareIntelligencePremium(sb, snapshot);
        AppendGamingDiagnosticsPremium(sb, snapshot);
        AppendStorageRecoveryPremium(sb, recovery);
        AppendKnowledgeBasePremium(sb, reasoning);
        sb.AppendLine("</section>");

        sb.AppendLine("<section id=\"tecnica\"><h2>Detalle técnico</h2>");
        sb.AppendLine("<details><summary>Ver tablas técnicas completas</summary>");
        AppendTechnicalDetails(sb, result, context);
        sb.AppendLine("</details>");
        sb.AppendLine("</section>");

        sb.AppendLine("<h2>Seguridad read-only</h2>");
        sb.AppendLine("<div class=\"card security\"><p>Este informe se generó en modo solo lectura. Chodiag no borra archivos, no toca el registro, no cambia servicios, no modifica firewall, no borra logs del Visor de eventos, no instala drivers y no repara automáticamente.</p></div>");
        sb.AppendLine("<a class=\"back-top\" href=\"#top\">↑</a>");
        AppendCopyScript(sb);
        sb.AppendLine("</main></div></body></html>");
        return sb.ToString();
    }

    private static string ExecutiveState(DiagnosticResult result)
    {
        var current = CurrentHealthCard(result);
        var stability = StabilityHealthCard(result);
        var storage = StorageHealthCard(result);
        if (current.Score >= 75 && stability.Score < 70)
        {
            return "El PC ahora mismo no parece ardiendo; el historial sí trae señales que revisar.";
        }

        if (storage.Score < 60)
        {
            return "El primer valor real está en recuperar margen de almacenamiento y luego revisar estabilidad.";
        }

        return result.OverallSeverity == Severity.Critical ? "Hay evidencias críticas que conviene priorizar." : "Diagnóstico orientativo: separar señales reales de ruido.";
    }

    private static void MetricCard(StringBuilder sb, string label, HealthCard card)
    {
        sb.AppendLine($"<div class=\"metric\"><strong>{H(label)}</strong><span>{H(card.State)}</span><div class=\"bar {BarClass(100 - card.Score)}\"><i style=\"width:{ClampPercent(card.Score):0}%\"></i></div><p>{H(card.Message)}</p></div>");
    }

    private static void AppendRadarChart(StringBuilder sb, DiagnosticResult result)
    {
        var stability = StabilityHealthCard(result).Score;
        var network = NetworkHealthCard(result).Score;
        var storage = StorageHealthCard(result).Score;
        var temperature = TemperatureScore(result);
        var security = SecurityScore(result);
        var gaming = GamingPowerScore(result);
        var labels = new[]
        {
            ("Estabilidad", stability, 100d, 16d),
            ("Red", network, 173d, 58d),
            ("Almacenamiento", storage, 173d, 142d),
            ("Temperatura", temperature, 100d, 184d),
            ("Seguridad", security, 27d, 142d),
            ("Gaming", gaming, 27d, 58d)
        };
        var centerX = 100d;
        var centerY = 100d;
        var points = labels.Select(item =>
        {
            var ratio = ClampPercent(item.Item2) / 100d;
            var x = centerX + (item.Item3 - centerX) * ratio;
            var y = centerY + (item.Item4 - centerY) * ratio;
            return $"{x.ToString("0.0", CultureInfo.InvariantCulture)},{y.ToString("0.0", CultureInfo.InvariantCulture)}";
        });

        sb.AppendLine("<section class=\"radar-card\"><div><h2>Radar rápido</h2><p>Seis áreas para orientar la conversación sin esconder la evidencia: estabilidad, red, almacenamiento, temperatura, seguridad y potencia/gaming.</p></div>");
        sb.AppendLine("<svg viewBox=\"0 0 200 200\" role=\"img\" aria-label=\"Radar de salud Chodiag\">");
        sb.AppendLine("<polygon class=\"radar-grid\" points=\"100,16 173,58 173,142 100,184 27,142 27,58\"/>");
        sb.AppendLine("<polygon class=\"radar-grid inner\" points=\"100,44 149,72 149,128 100,156 51,128 51,72\"/>");
        sb.AppendLine($"<polygon class=\"radar-fill\" points=\"{string.Join(" ", points)}\"/>");
        foreach (var item in labels)
        {
            sb.AppendLine($"<text x=\"{item.Item3.ToString("0", CultureInfo.InvariantCulture)}\" y=\"{item.Item4.ToString("0", CultureInfo.InvariantCulture)}\">{H(item.Item1)} {item.Item2}/100</text>");
        }
        sb.AppendLine("</svg></section>");
    }

}
