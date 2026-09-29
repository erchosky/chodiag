using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;

namespace ChoskyDiag.Reports;

public sealed partial class HumanReportGenerator
{
    private readonly TemplateRenderer _renderer;

    public HumanReportGenerator(TemplateRenderer renderer)
    {
        _renderer = renderer;
    }

    public string Generate(DiagnosticResult result, PersonalityMode mode, ExecutionContextInfo context)
    {
        var snapshot = result.Snapshot;
        var sb = new StringBuilder();

        sb.AppendLine("Chodiag - Informe para colega");
        sb.AppendLine("=================================");
        sb.AppendLine($"Versión: {context.Version}");
        sb.AppendLine($"Fecha: {snapshot.CollectedAt:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine($"Modo: {context.Mode}; eventos={context.EventDays} días; red={context.NetworkMode}; support-pack={(context.SupportPack ? "sí" : "no")}; privacidad={context.PrivacyMode}; safe-mode={(context.SafeMode ? "sí" : "no")}; intro Matrix={(context.MatrixIntroActive ? "sí" : "no")}");
        sb.AppendLine($"Estado general: {FormatSeverity(result.OverallSeverity)}");
        sb.AppendLine($"Score: {result.Score}/100 ({result.ScoreLabel})");
        var scoreBreakdown = ReportInsights.BuildScoreBreakdown(result);
        var confidence = ReportInsights.BuildConfidence(result);
        sb.AppendLine($"Lectura del score: {scoreBreakdown.Critical} críticos, {scoreBreakdown.Warnings} avisos y {scoreBreakdown.InfoLimitations} limitaciones de datos penalizan {scoreBreakdown.Penalty} puntos.");
        foreach (var penalty in scoreBreakdown.Penalties)
        {
            sb.AppendLine($"- Penalización: {penalty.Label} -{penalty.Points}: {penalty.Reason}");
        }
        sb.AppendLine();
        sb.AppendLine($"Confianza del diagnóstico: {confidence.Label} ({confidence.Points}/{confidence.MaxPoints})");
        foreach (var reason in confidence.Reasons)
        {
            sb.AppendLine($"- {reason}");
        }
        sb.AppendLine();

        AppendOverview(sb, result);
        sb.AppendLine();
        AppendAttackPlanAndShutdowns(sb, result);
        sb.AppendLine();
        AppendFindings(sb, result, mode);
        sb.AppendLine();
        AppendHardware(sb, result);
        sb.AppendLine();
        AppendHistoryAndLimits(sb, result);
        return sb.ToString();
    }

    /// <summary>Resumen, lectura por capas y diagnóstico real.</summary>
    private static void AppendOverview(StringBuilder sb, DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        sb.AppendLine("Resumen rápido");
        sb.AppendLine(ReportInsights.BuildDiagnosis(result));
        sb.AppendLine($"Disco: {snapshot.Disks.DiskHealth.Message}");
        sb.AppendLine($"Eventos: {snapshot.Events.Summary.UnexpectedShutdowns30d} apagados inesperados en 30 días, {snapshot.Events.Summary.BugCheckCount30d} BSOD, {snapshot.Events.Summary.WHEACount30d} WHEA.");
        sb.AppendLine();

        sb.AppendLine("Estado actual vs historial");
        sb.AppendLine("- Estado actual: " + BuildCurrentStateLine(result));
        sb.AppendLine("- Historial: " + BuildHistoryLine(snapshot));
        sb.AppendLine();

        sb.AppendLine("Lo que NO parece el problema");
        foreach (var line in ReportInsights.WhatDoesNotLookLikeProblem(result))
        {
            sb.AppendLine($"- {line}");
        }
        sb.AppendLine();

        sb.AppendLine("Diagnóstico por capas");
        foreach (var layer in ReportInsights.DiagnosticLayers(result))
        {
            sb.AppendLine($"- {layer}");
        }
        sb.AppendLine();

        sb.AppendLine("Diagnóstico real de este PC");
        sb.AppendLine(BuildRealWorldDiagnosis(result));
    }

    /// <summary>Plan de ataque e interpretación de reinicios/pantallazos.</summary>
    private static void AppendAttackPlanAndShutdowns(StringBuilder sb, DiagnosticResult result)
    {
        var shutdownReasoning = BsodShutdownReasoningAnalyzer.Analyze(result.Snapshot);
        sb.AppendLine("Plan de ataque");
        var attackPlan = ReportInsights.BuildAttackPlan(result);
        if (attackPlan.Count == 0)
        {
            sb.AppendLine("- No hay prioridad clara con las evidencias actuales.");
        }
        else
        {
            for (var i = 0; i < attackPlan.Count; i++)
            {
                var step = attackPlan[i];
                sb.AppendLine($"{i + 1}. {step.Title} ({step.Confidence})");
                sb.AppendLine($"   Error/señal detectada: {step.SignalDetected}");
                sb.AppendLine($"   Traducción humana: {step.HumanTranslation}");
                sb.AppendLine($"   Evidencia: {step.Evidence}");
                sb.AppendLine($"   Por qué importa: {step.Why}");
                sb.AppendLine("   Qué probaría primero:");
                foreach (var action in step.WhatToTry ?? new[] { step.Action })
                {
                    sb.AppendLine($"   - {action}");
                }
                sb.AppendLine($"   Si mejora: {step.ExpectedIfImproves}");
                sb.AppendLine($"   Si no mejora: {step.IfNoChange}");
                sb.AppendLine($"   Riesgo: {step.Risk}");
                sb.AppendLine($"   No confirmado: {step.NotConfirmed}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("Interpretación de Reinicios y Pantallazos");
        sb.AppendLine($"Estado: {shutdownReasoning.State}");
        sb.AppendLine("1. Evidencia observada");
        foreach (var line in shutdownReasoning.Evidence)
        {
            sb.AppendLine($"   - {line}");
        }
        sb.AppendLine("2. Qué significa");
        foreach (var line in shutdownReasoning.Meaning)
        {
            sb.AppendLine($"   - {line}");
        }
        sb.AppendLine("3. Qué NO significa");
        foreach (var line in shutdownReasoning.NotMeaning)
        {
            sb.AppendLine($"   - {line}");
        }
        sb.AppendLine("4. Qué probaría primero");
        foreach (var line in shutdownReasoning.FirstActions)
        {
            sb.AppendLine($"   - {line}");
        }
    }

    /// <summary>Problemas, sospechosos, señales buenas y recomendaciones.</summary>
    private void AppendFindings(StringBuilder sb, DiagnosticResult result, PersonalityMode mode)
    {
        var snapshot = result.Snapshot;
        var positives = ReportInsights.PositiveIssues(result);
        var review = ReportInsights.ReviewIssues(result);
        var reasoning = ReportInsights.BuildReasoning(result);
        sb.AppendLine("Problemas reales");
        var realProblems = ReportInsights.RealProblems(result);
        if (realProblems.Count == 0)
        {
            sb.AppendLine("- No hay problemas fuertes con evidencia clara.");
        }
        else
        {
            foreach (var issue in realProblems)
            {
                sb.AppendLine($"- [{FormatSeverity(issue.Severity)}] {_renderer.Render(issue, mode)}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("Top Suspects");
        if (reasoning.TopSuspects.Count == 0)
        {
            sb.AppendLine("- No hay sospechosos fuertes con evidencias suficientes.");
        }
        foreach (var suspect in reasoning.TopSuspects)
        {
            sb.AppendLine($"- {suspect.Title}: {suspect.ConfidencePercent}% ({suspect.Confidence}) [{FormatSeverity(suspect.Severity)}]");
            sb.AppendLine($"  Evidencia: {string.Join("; ", suspect.Evidence)}");
            sb.AppendLine($"  Contraevidencia: {string.Join("; ", suspect.CounterEvidence)}");
            sb.AppendLine($"  Por qué importa: {suspect.WhyItMatters}");
            sb.AppendLine($"  Prueba segura: {suspect.TestToRun}");
            sb.AppendLine($"  No confirmado: {suspect.NotConfirmed}");
            sb.AppendLine("  Nota: la confianza orienta prioridad, no confirma causa raíz por sí sola.");
            if (suspect.NextActions.Count > 0)
            {
                sb.AppendLine($"  Siguiente: {string.Join("; ", suspect.NextActions)}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("Knowledge Base Matches");
        if (reasoning.KnowledgeBaseMatches.Count == 0)
        {
            sb.AppendLine("- No se activaron reglas conocidas con evidencia suficiente.");
        }
        foreach (var match in reasoning.KnowledgeBaseMatches)
        {
            sb.AppendLine($"- {match.Title} [{match.Priority}]");
            sb.AppendLine($"  Evidencia: {string.Join("; ", match.Evidence)}");
            sb.AppendLine($"  Lectura: {match.Explanation}");
            sb.AppendLine($"  Acciones: {string.Join("; ", match.Actions)}");
        }
        sb.AppendLine();

        sb.AppendLine("BSOD Intelligence");
        if (reasoning.BsodIntelligence.Count == 0)
        {
            sb.AppendLine("- No hay módulos BSOD reconocidos en los datos disponibles.");
        }
        foreach (var insight in reasoning.BsodIntelligence)
        {
            sb.AppendLine($"- {insight.Signal}: {insight.Component} ({insight.Confidence})");
            sb.AppendLine($"  {insight.Explanation}");
            sb.AppendLine($"  Compatible con: {string.Join("; ", insight.CompatibleWith)}");
        }
        sb.AppendLine();

        sb.AppendLine("Qué miraría Chosky primero");
        if (reasoning.ActionPlan.Count == 0)
        {
            sb.AppendLine("- No hay prioridad clara con las evidencias actuales.");
        }
        else
        {
            for (var i = 0; i < reasoning.ActionPlan.Count; i++)
            {
                sb.AppendLine($"{i + 1}. {reasoning.ActionPlan[i]}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("Lo bueno");
        var goodSignals = ReportInsights.GoodSignals(result);
        if (positives.Count == 0 && goodSignals.Count == 0)
        {
            sb.AppendLine("- No hay señales positivas destacadas con los datos disponibles. Eso no significa que esté mal; solo que faltan datos claros.");
        }
        else
        {
            foreach (var line in goodSignals)
            {
                sb.AppendLine($"- {line}");
            }

            foreach (var issue in positives)
            {
                sb.AppendLine($"- OK: {_renderer.Render(issue, mode)}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("Cosas ignorables o de bajo contexto");
        foreach (var line in ReportInsights.IgnorableNoise(result))
        {
            sb.AppendLine($"- {line}");
        }

        sb.AppendLine();
        sb.AppendLine("Lo que hay que revisar");
        if (review.Count == 0)
        {
            sb.AppendLine("- No hay nada importante que revisar con las pruebas disponibles.");
        }
        else
        {
            foreach (var issue in review)
            {
                sb.AppendLine($"- [{FormatSeverity(issue.Severity)}] {_renderer.Render(issue, mode)}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("Qué haría yo");
        var index = 1;
        foreach (var recommendation in ReportInsights.Recommendations(result))
        {
            sb.AppendLine($"{index}. {recommendation}");
            index++;
        }

        sb.AppendLine();
        AppendGamingDiagnostics(sb, snapshot);
        sb.AppendLine();
        AppendGamingHardware(sb, snapshot);
        sb.AppendLine();
        AppendAdvancedDiagnostics(sb, snapshot);
        sb.AppendLine();
        AppendSupportCases(sb, snapshot);

        sb.AppendLine();
        sb.AppendLine("No tocar");
        sb.AppendLine("- No borres AppData a lo loco. Mejor revisa carpetas concretas como Temp, caches de launchers, Discord, NVIDIA, navegadores y programas concretos.");
        sb.AppendLine("- No uses limpiadores mágicos ni scripts de optimización. Este diagnóstico es solo lectura.");
    }

    private static string BuildRealWorldDiagnosis(DiagnosticResult result)
    {
        var cDrive = result.Snapshot.Disks.Drives.FirstOrDefault(d => d.IsReady && d.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase));
        var steamFolders = result.Snapshot.Disks.FolderSizes
            .Where(folder => folder.Path.Contains("steamapps", StringComparison.OrdinalIgnoreCase) &&
                             folder.Path.Contains("common", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(folder => folder.SizeBytes)
            .Take(3)
            .ToList();
        var appDataLocal = result.Snapshot.Disks.FolderSizes.FirstOrDefault(folder =>
            folder.Path.Contains(@"\AppData\Local", StringComparison.OrdinalIgnoreCase) ||
            folder.Path.Contains($"{Path.DirectorySeparatorChar}AppData{Path.DirectorySeparatorChar}Local", StringComparison.OrdinalIgnoreCase));

        var parts = new List<string> { ReportInsights.BuildDiagnosis(result) };
        if (cDrive is not null)
        {
            parts.Add($"C: está al {cDrive.UsedPercent:0}% y quedan {FormatGb(cDrive.FreeBytes)} GB libres.");
        }

        if (steamFolders.Count > 0)
        {
            parts.Add("Steam ocupa bastante: " + string.Join(", ", steamFolders.Select(folder => $"{FormatGb(folder.SizeBytes)} GB en {folder.Path}")) + ".");
        }

        if (appDataLocal is not null && appDataLocal.SizeBytes >= 20L * 1024 * 1024 * 1024)
        {
            parts.Add($"AppData Local pesa {FormatGb(appDataLocal.SizeBytes)} GB; revisa caches y launchers con cuidado.");
        }

        return string.Join(" ", parts);
    }

    private static string BuildCurrentStateLine(DiagnosticResult result)
    {
        var codes = result.Issues.Select(issue => issue.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var parts = new List<string>();
        if (codes.Contains("ISSUE_GPU_TEMP_OK")) parts.Add("GPU temp OK");
        if (codes.Contains("ISSUE_RAM_OK")) parts.Add("RAM detectada OK");
        if (codes.Contains("ISSUE_NETWORK_OK")) parts.Add("red OK");
        if (codes.Contains("ISSUE_SSD_TEMP_OK")) parts.Add("SSD temp OK");
        return parts.Count == 0 ? "sin señales OK claras en la foto instantánea" : string.Join(", ", parts);
    }

    private static string BuildHistoryLine(DiagnosticSnapshot snapshot)
    {
        return $"{snapshot.Events.Summary.BugCheckCount30d} BSOD, {snapshot.Events.Summary.UnexpectedShutdowns30d} apagados inesperados, {snapshot.Events.Summary.DiskEventCount30d} eventos disk/storage, {snapshot.Events.Summary.GpuDriverEventCount30d} eventos GPU/driver, {snapshot.Events.Events.Where(e => e.Category.Contains("Crash", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Count)} app crashes.";
    }

    private static string FormatFloat(float? value)
    {
        return value is null ? "N/D" : value.Value.ToString("0.0");
    }

    private static string FormatFloat(double? value)
    {
        return value is null ? "N/D" : value.Value.ToString("0.0");
    }

    private static string FormatNullable(double? value)
    {
        return value is null ? "N/D" : value.Value.ToString("0.0");
    }
}
