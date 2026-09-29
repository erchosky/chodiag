using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public static class BsodShutdownReasoningAnalyzer
{
    public static BsodShutdownReasoningReport Analyze(DiagnosticSnapshot snapshot)
    {
        var events = snapshot.Events;
        var minidumps = snapshot.AuxiliaryDiagnostics.Minidumps;
        var evidence = new List<string>();
        var meaning = new List<string>();
        var notMeans = new List<string>();
        var firstActions = new List<string>();

        var hasBugCheck = events.Summary.BugCheckCount30d > 0;
        var hasMinidumps = minidumps.Count > 0;
        var hasBsodEvidence = hasBugCheck || hasMinidumps;
        var hasUnexpectedShutdown = events.Summary.KernelPower41Count30d > 0 ||
                                    events.Summary.EventLog6008Count30d > 0 ||
                                    events.Summary.UnexpectedShutdowns30d > 0;
        var hasWhea = events.Summary.WHEACount30d > 0;
        var hasGpuDriver = HasGpuDriverEvidence(events);
        var hasStorage = HasStorageEvidence(events);

        if (hasBugCheck)
        {
            evidence.Add($"{events.Summary.BugCheckCount30d} BugCheck 1001/BSOD en 30 días.");
        }

        if (hasMinidumps)
        {
            evidence.Add($"{minidumps.Count} minidumps detectados, listados sin copiarlos.");
        }

        if (events.Summary.KernelPower41Count30d > 0)
        {
            evidence.Add($"{events.Summary.KernelPower41Count30d} Kernel-Power 41 en 30 días.");
        }

        if (events.Summary.EventLog6008Count30d > 0)
        {
            evidence.Add($"{events.Summary.EventLog6008Count30d} EventLog 6008 en 30 días.");
        }

        if (hasWhea)
        {
            evidence.Add($"{events.Summary.WHEACount30d} eventos WHEA en la ventana leída.");
        }

        if (hasGpuDriver)
        {
            evidence.Add("Eventos Display 4101 / nvlddmkm / amdkmdag o TDR en la ventana leída.");
        }

        if (hasStorage)
        {
            evidence.Add("Eventos Disk/Ntfs/StorNVMe/Storahci/almacenamiento en la ventana leída.");
        }

        if (hasBsodEvidence)
        {
            meaning.Add("Se detectó evidencia de pantallazo azul (BSOD). Antes de culpar a la fuente o a la alimentación conviene analizar los minidumps disponibles.");
            meaning.Add("Kernel-Power 41 puede aparecer después de un BSOD porque Windows se reinicia sin apagado limpio; no separa por sí solo BSOD de corte eléctrico.");
            notMeans.Add("No significa automáticamente que la fuente esté mal.");
            notMeans.Add("No confirma un corte eléctrico seco si hay BugCheck o minidumps.");
            firstActions.Add("Priorizar análisis manual de minidumps con herramientas externas, fuera de Chodiag.");
            firstActions.Add("Cruzar hora de BugCheck/minidump con juegos, drivers, WHEA, GPU/TDR y almacenamiento.");
        }
        else if (hasUnexpectedShutdown)
        {
            meaning.Add("No se encontró evidencia de pantallazo azul. El reinicio pudo producirse por un corte de alimentación, protección térmica, bloqueo completo o reinicio manual.");
            notMeans.Add("No confirma que la fuente esté mala solo por Kernel-Power 41 o EventLog 6008.");
            notMeans.Add("No descarta BSOD si Windows no pudo escribir dump, pero en los datos leídos no hay evidencia de BSOD.");
            firstActions.Add("Cruzar la hora del reinicio con carga fuerte, juegos, temperatura, regleta/cable, botón físico o bloqueo completo.");
            firstActions.Add("Si se repite sin BugCheck/minidump, revisar alimentación, temperaturas, reset manual y estabilidad general antes de cambiar piezas.");
        }
        else
        {
            meaning.Add("No hay señales fuertes de BSOD o apagado inesperado en la ventana de eventos leída.");
            notMeans.Add("No descarta fallos antiguos o eventos fuera del rango analizado.");
            firstActions.Add("Si el problema ocurrió fuera del rango, repetir diagnóstico aumentando event-days.");
        }

        if (hasWhea)
        {
            meaning.Add("Hay WHEA cerca o en la misma ventana temporal de los reinicios: sube la sospecha de RAM, XMP/EXPO, IMC o CPU.");
            notMeans.Add("No confirma hardware defectuoso.");
            firstActions.Add("Probar configuración stock sin XMP/EXPO durante 24-48h si los reinicios se repiten.");
        }

        if (hasGpuDriver)
        {
            meaning.Add("Se observaron reinicios del controlador gráfico cerca de los fallos. Conviene revisar drivers, estabilidad de GPU y overlays.");
            notMeans.Add("No confirma GPU rota; puede ser driver, overlay, undervolt/OC, temperatura o conflicto de captura.");
            firstActions.Add("Revisar si empezó tras actualizar driver GPU; probar rollback o instalación limpia según contexto y cerrar overlays para descartar.");
        }

        if (hasStorage)
        {
            meaning.Add("Se detectaron eventos de almacenamiento que podrían estar relacionados con los bloqueos observados.");
            notMeans.Add("No confirma disco roto sin SMART real, errores de medio o repetición clara.");
            firstActions.Add("Revisar SMART real si está disponible y observar si los eventos coinciden con cargas/juegos ubicados en ese disco.");
        }

        return new BsodShutdownReasoningReport(
            hasBsodEvidence ? "BSOD priorizado" : hasUnexpectedShutdown ? "Reinicio sin evidencia BSOD" : "Sin señales fuertes",
            DistinctOrFallback(evidence, "Sin evidencia de BSOD/reinicio inesperado en los datos leídos."),
            DistinctOrFallback(meaning, "No hay interpretación fuerte con las evidencias actuales."),
            DistinctOrFallback(notMeans, "No confirma causa raíz por sí solo."),
            DistinctOrFallback(firstActions, "No tocaría piezas ni configuración sin repetir o ampliar evidencias."));
    }

    private static bool HasGpuDriverEvidence(EventLogReport events)
    {
        return events.Summary.GpuDriverEventCount30d > 0 ||
               events.Events.Any(item =>
                   item.Category.Contains("GPU/Driver", StringComparison.OrdinalIgnoreCase) ||
                   item.Provider.Contains("Display", StringComparison.OrdinalIgnoreCase) && item.EventId == 4101 ||
                   item.Provider.Contains("nvlddmkm", StringComparison.OrdinalIgnoreCase) ||
                   item.Provider.Contains("amdkmdag", StringComparison.OrdinalIgnoreCase) ||
                   item.Message.Contains("nvlddmkm", StringComparison.OrdinalIgnoreCase) ||
                   item.Message.Contains("amdkmdag", StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasStorageEvidence(EventLogReport events)
    {
        return events.Summary.DiskEventCount30d > 0 ||
               events.Events.Any(item =>
                   item.Category.Equals("Disk", StringComparison.OrdinalIgnoreCase) ||
                   item.Provider.Contains("Disk", StringComparison.OrdinalIgnoreCase) ||
                   item.Provider.Contains("Ntfs", StringComparison.OrdinalIgnoreCase) ||
                   item.Provider.Contains("StorNVMe", StringComparison.OrdinalIgnoreCase) ||
                   item.Provider.Contains("Storahci", StringComparison.OrdinalIgnoreCase) ||
                   item.Message.Contains("StorNVMe", StringComparison.OrdinalIgnoreCase) ||
                   item.Message.Contains("Storahci", StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<string> DistinctOrFallback(List<string> values, string fallback)
    {
        var distinct = values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return distinct.Count == 0 ? new[] { fallback } : distinct;
    }
}

public sealed record BsodShutdownReasoningReport(
    string State,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Meaning,
    IReadOnlyList<string> NotMeaning,
    IReadOnlyList<string> FirstActions);
