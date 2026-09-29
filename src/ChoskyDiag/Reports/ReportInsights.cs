using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

public static partial class ReportInsights
{
    private static readonly HashSet<string> UrgentCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ISSUE_DISK_HEALTH_FAILED",
        "ISSUE_DISK_BAD_SECTORS",
        "ISSUE_DISK_HEALTH_OFFLINE_UNCORRECTABLE",
        "ISSUE_DISK_HEALTH_CRITICAL_WARNING",
        "ISSUE_NVME_MEDIA_ERRORS",
        "ISSUE_BUGCHECK_RECENT",
        "ISSUE_NETWORK_PACKET_LOSS_SERIOUS",
        "ISSUE_CPU_TEMP_CRITICAL",
        "ISSUE_GPU_TEMP_CRITICAL",
        "ISSUE_DISK_HEALTH_TEMP_CRITICAL"
    };

    private static readonly HashSet<string> SoonCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ISSUE_DISK_ALMOST_FULL",
        "ISSUE_DISK_HEALTH_NOT_AVAILABLE",
        "ISSUE_CPU_TEMP_MISSING",
        "ISSUE_APPDATA_LOCAL_HEAVY",
        "ISSUE_EVENT_WINDOWS_UPDATE",
        "ISSUE_EVENTLOG_PARSE_WARNING",
        "ISSUE_RIOT_VANGUARD_CRASHES",
        "ISSUE_GPU_DRIVER_OLD",
        "ISSUE_GPU_DRIVER_VERY_OLD",
        "ISSUE_MONITOR_GENERIC",
        "ISSUE_MONITOR_60HZ_GAMING",
        "ISSUE_STARTUP_HEAVY",
        "ISSUE_BACKGROUND_APPS_HEAVY"
    };

    public static IReadOnlyList<Issue> PositiveIssues(DiagnosticResult result)
    {
        return result.Issues
            .Where(issue => issue.Severity == Severity.Ok)
            .OrderBy(issue => issue.Code)
            .ToList();
    }

    public static IReadOnlyList<Issue> ReviewIssues(DiagnosticResult result)
    {
        return result.Issues
            .Where(issue => issue.Severity is Severity.Critical or Severity.Warning ||
                            issue.Code is "ISSUE_DISK_HEALTH_NOT_AVAILABLE" or
                                          "ISSUE_EVENTLOG_NOT_AVAILABLE" or
                                          "ISSUE_EVENT_WINDOWS_UPDATE" or
                                          "ISSUE_STEAM_LIBRARY_HEAVY" or
                                          "ISSUE_APPDATA_LOCAL_HEAVY" or
                                          "ISSUE_RIOT_VANGUARD_CRASHES" or
                                          "ISSUE_MONITOR_60HZ_GAMING" or
                                          "ISSUE_STARTUP_HEAVY" or
                                          "ISSUE_BACKGROUND_APPS_HEAVY")
            .OrderByDescending(issue => issue.Severity)
            .ThenBy(issue => issue.Code)
            .ToList();
    }

    public static IReadOnlyList<Issue> UrgentIssues(DiagnosticResult result)
    {
        return result.Issues
            .Where(issue => issue.Severity == Severity.Critical || UrgentCodes.Contains(issue.Code))
            .OrderByDescending(issue => issue.Severity)
            .ThenBy(issue => issue.Code)
            .ToList();
    }

    public static IReadOnlyList<Issue> SoonIssues(DiagnosticResult result)
    {
        return result.Issues
            .Where(issue => !UrgentCodes.Contains(issue.Code) &&
                            (issue.Severity == Severity.Warning || SoonCodes.Contains(issue.Code)))
            .OrderByDescending(issue => issue.Severity)
            .ThenBy(issue => issue.Code)
            .ToList();
    }

    public static IReadOnlyList<Issue> UsefulInfoIssues(DiagnosticResult result)
    {
        return result.Issues
            .Where(issue => issue.Severity == Severity.Ok ||
                            issue.Code is "ISSUE_STEAM_LIBRARY_HEAVY" or "ISSUE_NVME_WEAR_INFO" or "ISSUE_DISK_HEALTH_UNSAFE_SHUTDOWNS" or "ISSUE_MONITOR_OK")
            .OrderBy(issue => issue.Severity)
            .ThenBy(issue => issue.Code)
            .ToList();
    }

    public static Issue? PrimaryProblem(DiagnosticResult result)
    {
        return UrgentIssues(result).FirstOrDefault() ?? SoonIssues(result).FirstOrDefault() ?? ReviewIssues(result).FirstOrDefault();
    }

    public static ScoreBreakdown BuildScoreBreakdown(DiagnosticResult result)
    {
        var critical = result.Issues.Count(issue => issue.Severity == Severity.Critical);
        var warnings = result.Issues.Count(issue => issue.Severity == Severity.Warning);
        var infoLimitations = result.Issues.Count(issue =>
            issue.Severity == Severity.Info &&
            (issue.Code.Contains("NOT_AVAILABLE", StringComparison.OrdinalIgnoreCase) ||
             issue.Code.Contains("MISSING", StringComparison.OrdinalIgnoreCase)));
        var penalty = critical * 25 + warnings * 10 + infoLimitations * 3;
        var penalties = BuildScorePenalties(result);
        return new ScoreBreakdown(critical, warnings, infoLimitations, penalty, penalties);
    }

    private static IReadOnlyList<ScorePenalty> BuildScorePenalties(DiagnosticResult result)
    {
        var penalties = new List<ScorePenalty>();
        var codes = result.Issues.Select(issue => issue.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var events = result.Snapshot.Events.Summary;

        AddIf(penalties, events.BugCheckCount30d > 0, "BSOD recientes", Math.Min(35, events.BugCheckCount30d * 8), $"{events.BugCheckCount30d} bugchecks en 30 días");
        AddIf(penalties, events.UnexpectedShutdowns30d > 0, "Apagados inesperados", Math.Min(30, events.UnexpectedShutdowns30d * 3), $"{events.UnexpectedShutdowns30d} apagados/reinicios sin cierre limpio");
        AddIf(penalties, events.DiskEventCount30d > 0, "Eventos disco/storage reales", 10, $"{events.DiskEventCount30d} eventos clasificados como Disk");
        AddIf(penalties, events.GpuDriverEventCount30d > 0, "Eventos GPU/driver reales", 8, $"{events.GpuDriverEventCount30d} eventos de driver/reset");
        AddIf(penalties, codes.Contains("ISSUE_RIOT_VANGUARD_CRASHES"), "Riot Vanguard / vgm.exe", 8, "crashes repetidos de anticheat");
        AddIf(penalties, codes.Contains("ISSUE_DISK_CRITICAL_FULL") || codes.Contains("ISSUE_DISK_ALMOST_FULL"), "Disco C: lleno", 5, "margen bajo en unidad principal");
        AddIf(penalties, codes.Contains("ISSUE_DISK_HEALTH_NOT_AVAILABLE"), "Lectura profunda de disco no incluida", 1, "Se revisan señales visibles, no salud interna profunda");
        AddIf(penalties, codes.Contains("ISSUE_ETHERNET_LINK_100MBPS"), "Ethernet negociando a 100 Mbps", 8, "posible cable/puerto/switch limitado o mala negociación");
        AddIf(penalties, codes.Contains("ISSUE_CPU_TEMP_MISSING"), "Limitación sensores", 2, "temperatura CPU no disponible");
        return penalties;
    }

    private static void AddIf(List<ScorePenalty> penalties, bool condition, string label, int points, string reason)
    {
        if (condition && points > 0)
        {
            penalties.Add(new ScorePenalty(label, points, reason));
        }
    }

    public static IReadOnlyList<string> Recommendations(DiagnosticResult result)
    {
        var recommendations = new List<string>();
        var codes = result.Issues.Select(i => i.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (codes.Contains("ISSUE_DISK_CRITICAL_FULL") || codes.Contains("ISSUE_DISK_ALMOST_FULL"))
        {
            recommendations.Add("Revisar primero el disco principal C: y dejar margen para updates, juegos y capturas.");
        }

        if (codes.Contains("ISSUE_STEAM_LIBRARY_HEAVY"))
        {
            recommendations.Add("Mirar bibliotecas de Steam antes de tocar carpetas raras de Windows; mover o desinstalar juegos que no uses.");
        }

        if (codes.Contains("ISSUE_APPDATA_LOCAL_HEAVY"))
        {
            recommendations.Add("Revisar AppData Local con cuidado: caches de launchers, Discord, NVIDIA, navegadores y temporales. No borrar a ciegas.");
        }

        if (codes.Contains("ISSUE_DISK_HEALTH_NOT_AVAILABLE"))
        {
            recommendations.Add("Si hay sospecha real de disco, revisar salud interna con una herramienta especializada fuera de Chodiag.");
        }

        if ((codes.Contains("ISSUE_EVENT_DISK_ERRORS") || codes.Contains("ISSUE_UNEXPECTED_SHUTDOWN")) && codes.Contains("ISSUE_DISK_HEALTH_NOT_AVAILABLE"))
        {
            recommendations.Add("Chodiag ve eventos/señales visibles de almacenamiento, pero no confirma ni descarta salud interna del disco.");
        }

        if (codes.Contains("ISSUE_DISK_HEALTH_CRITICAL_WARNING") || codes.Contains("ISSUE_DISK_BAD_SECTORS") || codes.Contains("ISSUE_NVME_MEDIA_ERRORS"))
        {
            recommendations.Insert(0, "Hacer copia de seguridad antes de seguir probando si la lectura de disco o eventos storage muestran errores.");
        }

        if (codes.Contains("ISSUE_BUGCHECK_RECENT") || codes.Contains("ISSUE_KERNEL_POWER_41"))
        {
            recommendations.Add("Revisar historial de eventos: drivers, RAM/XMP, temperaturas, fuente, cortes de luz y estabilidad general.");
        }

        if (codes.Contains("ISSUE_ETHERNET_LINK_100MBPS"))
        {
            recommendations.Add("Probar otro cable Ethernet y otro puerto del router/switch: Windows negoció solo 100 Mbps aunque la tarjeta parece soportar más.");
        }

        if (result.Snapshot.AuxiliaryDiagnostics.Minidumps.Count > 0)
        {
            recommendations.Add("Analizar los minidumps encontrados con WinDbg o herramienta equivalente antes de cambiar piezas.");
        }

        if (codes.Contains("ISSUE_BUGCHECK_RECENT") || codes.Contains("ISSUE_UNEXPECTED_SHUTDOWN"))
        {
            recommendations.Add("Probar XMP/EXPO desactivado temporalmente si los BSOD o reinicios continúan, solo como prueba de estabilidad.");
        }

        if (codes.Contains("ISSUE_RIOT_VANGUARD_CRASHES"))
        {
            recommendations.Add("Revisar o reinstalar Riot Vanguard si vgm.exe sigue fallando; es sospechoso habitual para crashes/anticheat/juegos.");
        }

        if (result.Snapshot.Events.Summary.KernelPower41Count30d > 0 || result.Snapshot.Events.Summary.EventLog6008Count30d > 0)
        {
            recommendations.Add("Si los apagones son secos, revisar fuente, cable de corriente, regleta/SAI, enchufe y cortes eléctricos.");
        }

        if (codes.Contains("ISSUE_GPU_DRIVER_OLD") || codes.Contains("ISSUE_GPU_DRIVER_VERY_OLD"))
        {
            recommendations.Add("Revisar driver de GPU desde la web oficial. No instalar desde herramientas raras.");
        }
        else if (codes.Contains("ISSUE_GPU_DRIVER_RECENT"))
        {
            recommendations.Add("Mantener el driver NVIDIA actual; parece reciente.");
        }

        if (recommendations.Count == 0)
        {
            recommendations.Add("No tocar nada por tocar. Guardar el informe y repetir diagnóstico si aparecen síntomas.");
        }

        return recommendations;
    }

    public static IReadOnlyList<string> PrimarySuspects(DiagnosticResult result)
    {
        var suspects = BuildPrimarySuspects(result);
        return suspects.Count == 0
            ? new[] { "No hay un sospechoso principal único con las evidencias disponibles." }
            : suspects.Select(suspect => $"{suspect.Title}: {string.Join("; ", suspect.Evidence)}").ToList();
    }

    public static IReadOnlyList<PrimarySuspect> BuildPrimarySuspects(DiagnosticResult result)
    {
        return BuildReasoning(result).TopSuspects
            .Select(suspect => new PrimarySuspect(
                suspect.Title,
                suspect.Severity,
                suspect.Evidence,
                suspect.WhyItMatters,
                suspect.NextActions,
                suspect.ConfidencePercent,
                suspect.Confidence,
                suspect.CounterEvidence,
                suspect.TestToRun,
                suspect.NotConfirmed))
            .ToList();
    }

    public static ReasoningReport BuildReasoning(DiagnosticResult result)
    {
        return new ReasoningEngine().Analyze(result);
    }

    public static IReadOnlyList<AttackPlanStep> BuildAttackPlan(DiagnosticResult result)
    {
        return new AttackPlanBuilder().Build(result);
    }

    public static IReadOnlyList<Issue> RealProblems(DiagnosticResult result)
    {
        var strongCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ISSUE_DISK_CRITICAL_FULL",
            "ISSUE_DISK_ALMOST_FULL",
            "ISSUE_UNEXPECTED_SHUTDOWN",
            "ISSUE_KERNEL_POWER_41",
            "ISSUE_EVENTLOG_6008",
            "ISSUE_BUGCHECK_RECENT",
            "ISSUE_WHEA_RECENT",
            "ISSUE_EVENT_DISK_ERRORS",
            "ISSUE_EVENT_GPU_DRIVER",
            "ISSUE_RIOT_VANGUARD_CRASHES",
            "ISSUE_GPU_TDR",
            "ISSUE_RESOURCE_EXHAUSTION",
            "ISSUE_SYSTEM_MODULE_CRASH_PATTERN",
            "ISSUE_CPU_POWER_LIMIT_EVENT",
            "ISSUE_BUFFERBLOAT",
            "ISSUE_NETWORK_PACKET_LOSS",
            "ISSUE_NETWORK_PACKET_LOSS_SERIOUS",
            "ISSUE_ETHERNET_LINK_100MBPS",
            "ISSUE_CPU_TEMP_CRITICAL",
            "ISSUE_GPU_TEMP_CRITICAL",
            "ISSUE_DISK_HEALTH_TEMP_CRITICAL"
        };

        return result.Issues
            .Where(issue => issue.Severity == Severity.Critical ||
                            strongCodes.Contains(issue.Code) ||
                            issue.Severity == Severity.Warning && issue.Code.StartsWith("SUPPORT_", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(issue => issue.Severity)
            .ThenBy(issue => issue.Code)
            .Take(12)
            .ToList();
    }

    public static IReadOnlyList<string> IgnorableNoise(DiagnosticResult result)
    {
        var lines = new List<string>();
        lines.AddRange(result.Snapshot.Events.Evidence.Noise.Take(8).Select(item => $"{item.GroupName}: {item.Recommendation}"));

        if (result.Snapshot.Display.Displays.Any(display => !display.IsPrimary && display.RefreshRateHz is <= 60))
        {
            lines.Add("Monitor secundario a 60 Hz: normalmente no importa si el principal está bien configurado.");
        }

        if (result.Snapshot.AuxiliaryDiagnostics.PowerCfg.Message.Contains("AnyDesk", StringComparison.OrdinalIgnoreCase))
        {
            lines.Add("AnyDesk impidiendo suspensión durante soporte remoto suele ser normal; no lo trataría como crítico.");
        }

        return lines.Count == 0 ? new[] { "No hay ruido claro destacado; si aparece DistributedCOM/TPM/VBS aislado, no lo priorizaría sin síntomas." } : lines.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static IReadOnlyList<string> GoodSignals(DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        var lines = new List<string>();
        lines.AddRange(WhatDoesNotLookLikeProblem(result).Where(line => !line.Contains("No hay descartes", StringComparison.OrdinalIgnoreCase)));
        if (snapshot.Security.AntivirusProducts.Count > 0) lines.Add("✓ Antivirus detectado: " + string.Join(", ", snapshot.Security.AntivirusProducts.Take(2)) + ".");
        if (snapshot.Security.FirewallProducts.Count > 0) lines.Add("✓ Firewall detectado: " + string.Join(", ", snapshot.Security.FirewallProducts.Take(2)) + ".");
        if (snapshot.Display.Displays.Any(d => d.IsPrimary && d.RefreshRateHz is >= 120)) lines.Add("✓ Monitor principal con Hz altos detectados.");
        if (snapshot.Network.OnlineSpeedTest.UploadMbps is >= 20) lines.Add($"✓ Upload medido bueno para streaming: {snapshot.Network.OnlineSpeedTest.UploadMbps:0.0} Mbps.");
        return lines.Count == 0 ? new[] { "No hay señales positivas fuertes, pero tampoco conviene tocar nada sin evidencia." } : lines.Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList();
    }

    public static ConfidenceAssessment BuildConfidence(DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        var points = 0;
        var max = 4;
        // Limitación fija del producto: no cuenta para la confianza, pero se declara.
        var reasons = new List<string> { "Lectura profunda de salud interna del disco no incluida." };

        if (HasCpuTemperature(snapshot))
        {
            points++;
            reasons.Add("Temperatura CPU disponible.");
        }
        else
        {
            reasons.Add("Temperatura CPU no disponible.");
        }

        if (snapshot.Events.Available && snapshot.Events.Summary.ParseWarningCount == 0)
        {
            points++;
            reasons.Add("Visor de eventos leído sin avisos de parseo.");
        }
        else
        {
            reasons.Add("Eventos parciales/no disponibles o con avisos.");
        }

        if (snapshot.System.IsAdministrator)
        {
            points++;
            reasons.Add("Ejecutado como administrador.");
        }
        else
        {
            reasons.Add("No ejecutado como administrador; algunos sensores/logs pueden faltar.");
        }

        if (snapshot.Security.Available && snapshot.Performance.Available)
        {
            points++;
            reasons.Add("Seguridad y procesos disponibles.");
        }
        else
        {
            reasons.Add("Algún collector de seguridad/procesos no está completo.");
        }

        var label = points >= 4 ? "Alta" : points >= 2 ? "Media" : "Baja";
        return new ConfidenceAssessment(label, points, max, reasons);
    }

    /// <summary>Límites de lo que este diagnóstico puede afirmar (informes TXT y HTML).</summary>
    public static IReadOnlyList<string> BuildLimitations(DiagnosticResult result)
    {
        var limitations = new List<string>
        {
            "Lectura profunda de salud interna del disco no incluida; se revisan señales visibles."
        };

        if (result.Issues.Any(issue => issue.Code == "ISSUE_CPU_TEMP_MISSING"))
        {
            limitations.Add("Temperatura CPU puede no estar disponible en algunos equipos.");
        }

        if (result.Snapshot.Events.Summary.ParseWarningCount > 0)
        {
            limitations.Add("Algunos logs pueden requerir admin o no pudieron leerse/parsearse completamente.");
        }

        limitations.Add("Algunos monitores virtuales/capturadoras pueden aparecer como genéricos.");
        limitations.Add("Algunos datos de seguridad pueden no exponerse por WMI.");
        limitations.Add("Chodiag no repara automáticamente, solo diagnostica.");
        return limitations;
    }

    public static IReadOnlyList<string> WhatDoesNotLookLikeProblem(DiagnosticResult result)
    {
        return BuildReasoning(result).NotLikelyProblems;
    }

}

public sealed record ImportantSensor(
    string Category,
    string Hardware,
    string Name,
    string SensorType,
    float Value,
    string Unit);

public sealed record ScoreBreakdown(
    int Critical,
    int Warnings,
    int InfoLimitations,
    int Penalty,
    IReadOnlyList<ScorePenalty> Penalties);

public sealed record ScorePenalty(
    string Label,
    int Points,
    string Reason);

public sealed record PrimarySuspect(
    string Title,
    Severity Severity,
    IReadOnlyList<string> Evidence,
    string WhyItMatters,
    IReadOnlyList<string> NextActions,
    int ConfidencePercent = 0,
    string Confidence = "No disponible",
    IReadOnlyList<string>? CounterEvidence = null,
    string TestToRun = "No disponible",
    string NotConfirmed = "No disponible");

public sealed record ConfidenceAssessment(
    string Label,
    int Points,
    int MaxPoints,
    IReadOnlyList<string> Reasons);
