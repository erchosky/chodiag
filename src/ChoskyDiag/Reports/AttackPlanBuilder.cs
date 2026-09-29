using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

public sealed partial class AttackPlanBuilder
{
    public IReadOnlyList<AttackPlanStep> Build(DiagnosticResult result)
    {
        var steps = new List<AttackPlanStep>();
        var snapshot = result.Snapshot;
        var reasoning = ReportInsights.BuildReasoning(result);
        var codes = result.Issues.Select(issue => issue.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        AddStorageSteps(steps, snapshot, codes);
        AddDataRiskSteps(steps, snapshot, codes);
        AddStabilitySteps(steps, snapshot);
        AddSuspectSteps(steps, reasoning);
        AddGamingDiagnosticsSteps(steps, snapshot);
        AddGamingHardwareSteps(steps, snapshot);
        AddAdvancedDiagnosticsSteps(steps, snapshot);
        AddSupportCaseSteps(steps, snapshot);
        AddNetworkStreamingSteps(steps, result);

        if (steps.Count == 0)
        {
            steps.Add(new AttackPlanStep(
                "Guardar informe y repetir si aparecen síntomas",
                "No hay una evidencia fuerte que justifique tocar nada ahora mismo.",
                "Sin críticos claros en el resumen.",
                "No cambiar configuración por intuición; repetir diagnóstico tras jugar/streaming si aparece el problema.",
                "Bajo.",
                "Media",
                "No confirma que el PC esté perfecto; solo que esta lectura no trae una prioridad clara.",
                90));
        }

        return steps
            .GroupBy(step => step.Title, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderBy(step => step.Priority).First())
            .OrderBy(step => step.Priority)
            .Take(10)
            .Select(CompleteStep)
            .ToList();
    }

    private static AttackPlanStep CompleteStep(AttackPlanStep step)
    {
        return step with
        {
            SignalDetected = string.IsNullOrWhiteSpace(step.SignalDetected) ? step.Title : step.SignalDetected,
            HumanTranslation = string.IsNullOrWhiteSpace(step.HumanTranslation) ? step.Why : step.HumanTranslation,
            WhatToTry = step.WhatToTry is { Count: > 0 } ? step.WhatToTry : new[] { step.Action },
            ExpectedIfImproves = string.IsNullOrWhiteSpace(step.ExpectedIfImproves)
                ? "Si mejora, la señal queda como sospechosa razonable y conviene confirmar repitiendo la prueba antes de cambiar nada permanente."
                : step.ExpectedIfImproves,
            IfNoChange = string.IsNullOrWhiteSpace(step.IfNoChange)
                ? "Si no cambia nada, baja prioridad esta hipótesis y pasa al siguiente paso del plan."
                : step.IfNoChange,
            Hypothesis = string.IsNullOrWhiteSpace(step.Hypothesis) ? step.Why : step.Hypothesis
        };
    }

    private static void AddSuspectSteps(List<AttackPlanStep> steps, ReasoningReport reasoning)
    {
        foreach (var suspect in reasoning.TopSuspects.Take(5))
        {
            steps.Add(new AttackPlanStep(
                $"Revisar sospecha: {suspect.Title}",
                suspect.WhyItMatters,
                string.Join("; ", suspect.Evidence),
                suspect.TestToRun,
                "Bajo si se hacen pruebas reversibles y se evita cambiar piezas a ciegas.",
                suspect.Confidence,
                suspect.NotConfirmed,
                suspect.Severity == Severity.Critical ? 25 : suspect.Severity == Severity.Warning ? 35 : 60));
        }
    }

    private static void AddSupportCaseSteps(List<AttackPlanStep> steps, DiagnosticSnapshot snapshot)
    {
        foreach (var finding in snapshot.SupportCases.Findings.Where(f => f.Severity is "Urgente" or "Revisar").Take(6))
        {
            steps.Add(BuildSupportCaseStep(finding));
        }
    }

    private static AttackPlanStep BuildSupportCaseStep(SupportCaseFinding finding)
    {
        var evidence = finding.Evidence.Count == 0 ? finding.Category : string.Join("; ", finding.Evidence.Take(4));
        var confidence = finding.Severity == "Urgente" ? "Alta" : "Media";
        var priority = finding.Severity == "Urgente" ? 18 : 48;
        return finding.Id switch
        {
            "SUPPORT_ONEDRIVE_SYNCED_USER_FOLDERS" => new AttackPlanStep(
                finding.Title,
                finding.Explanation,
                evidence,
                "Pausar OneDrive para descartar y revisar si el juego/app guarda configs o logs en Documentos.",
                "Bajo si solo se pausa para probar; medio si se desactiva sincronización sin entender impacto.",
                confidence,
                finding.NotConfirmed,
                priority,
                SignalDetected: "Documentos/Escritorio/Imágenes bajo OneDrive o OneDrive activo",
                HumanTranslation: "OneDrive puede interferir si juegos/apps escriben saves, configs, logs o capturas en carpetas sincronizadas.",
                WhatToTry: new[] { "Pausar OneDrive temporalmente para descartar.", "Revisar si el juego guarda en Documentos/My Games.", "No borrar carpetas.", "No desactivar sincronización sin explicar impacto." },
                ExpectedIfImproves: "Si al pausar OneDrive mejora, revisar exclusiones o ubicación de saves/configs.",
                IfNoChange: "Si no cambia, OneDrive baja prioridad y se miran GPU/RAM/storage/red.",
                Hypothesis: "Sincronización en tiempo real afectando saves/configs/logs."),
            "SUPPORT_MULTIPLE_ANTIVIRUS" => new AttackPlanStep(
                finding.Title,
                finding.Explanation,
                evidence,
                "Dejar un antivirus principal y revisar protección en tiempo real, sin desinstalar automáticamente.",
                "Medio si se desinstala seguridad sin plan; bajo si solo se revisa estado.",
                confidence,
                finding.NotConfirmed,
                priority,
                SignalDetected: "Más de un AntiVirusProduct activo",
                HumanTranslation: "Varios motores pueden duplicar escaneos, bloquear archivos o meter latencia.",
                WhatToTry: new[] { "Identificar antivirus principal.", "Revisar protección en tiempo real.", "Evitar dos motores residentes a la vez.", "No desinstalar automáticamente desde Chodiag." },
                ExpectedIfImproves: "Si al dejar un motor residente baja stutter/bloqueos, seguridad duplicada era contexto relevante.",
                IfNoChange: "Si no cambia, restaurar criterio de seguridad y mirar storage/RAM/GPU.",
                Hypothesis: "Conflicto o doble escaneo de antivirus."),
            "SUPPORT_WINDOWS_UPDATE_SERVICING" => new AttackPlanStep(
                finding.Title,
                finding.Explanation,
                evidence,
                "Reinicio real, dejar terminar updates y revisar Windows Update; SFC/DISM manual solo si persiste.",
                "Bajo para revisar/reiniciar; medio si se manipula Windows Update sin entender.",
                confidence,
                finding.NotConfirmed,
                priority,
                SignalDetected: "TiWorker / TrustedInstaller / WindowsUpdateClient / servicing",
                HumanTranslation: "Windows Update o servicing puede estar trabajando o atascado en segundo plano.",
                WhatToTry: new[] { "Hacer reinicio real.", "Dejar terminar updates.", "Revisar Windows Update.", "Si persiste, SFC/DISM manual.", "No limpiar SoftwareDistribution automáticamente." },
                ExpectedIfImproves: "Si tras terminar updates desaparece carga/errores, era servicing temporal.",
                IfNoChange: "Si persiste, mirar eventos Windows Update, system files, storage y RAM.",
                Hypothesis: "Windows Update/servicing consumiendo recursos o fallando."),
            _ => new AttackPlanStep(
                finding.Title,
                finding.Explanation,
                evidence,
                finding.SuggestedActions.FirstOrDefault() ?? "Revisar manualmente sin cambios automáticos.",
                "Bajo si se revisa; medio si se cambian BIOS/drivers/configuración sin confirmar.",
                confidence,
                finding.NotConfirmed,
                priority,
                SignalDetected: finding.Title,
                HumanTranslation: finding.Explanation,
                WhatToTry: finding.SuggestedActions,
                ExpectedIfImproves: "Si mejora tras la prueba reversible, esta línea gana prioridad.",
                IfNoChange: "Si no mejora, baja prioridad y se revisa el siguiente sospechoso.",
                Hypothesis: finding.Category)
        };
    }

    private static string BuildGpuDriverHypothesis(DiagnosticSnapshot snapshot)
    {
        var drivers = snapshot.Drivers.GpuDrivers;
        if (drivers.Count == 0)
        {
            return "Driver gráfico/TDR con versión de driver no disponible en esta lectura.";
        }

        var parts = drivers.Select(driver =>
        {
            var age = driver.DriverDate is null
                ? "fecha no disponible"
                : driver.DriverDate.Value < DateTimeOffset.Now.AddYears(-2)
                    ? "driver antiguo"
                    : driver.DriverDate.Value > DateTimeOffset.Now.AddDays(-45)
                        ? "driver muy reciente"
                        : "driver en rango normal";
            return $"{driver.Name} {driver.DriverVersion} ({age})";
        });
        return "Contexto driver GPU: " + string.Join("; ", parts) + ". Si los errores empezaron tras actualizar, rollback; si el driver es antiguo, actualización limpia.";
    }

}

public sealed record AttackPlanStep(
    string Title,
    string Why,
    string Evidence,
    string Action,
    string Risk,
    string Confidence,
    string NotConfirmed,
    int Priority,
    string SignalDetected = "",
    string HumanTranslation = "",
    IReadOnlyList<string>? WhatToTry = null,
    string ExpectedIfImproves = "",
    string IfNoChange = "",
    string Hypothesis = "");
