using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

/// <summary>Pasos de almacenamiento y riesgo de datos.</summary>
public sealed partial class AttackPlanBuilder
{
    private static void AddStorageSteps(List<AttackPlanStep> steps, DiagnosticSnapshot snapshot, HashSet<string> codes)
    {
        var c = snapshot.Disks.Drives.FirstOrDefault(drive => drive.IsReady && drive.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase));
        if (c is not null && c.UsedPercent >= 90)
        {
            var targets = StorageRecoveryAdvisor.Build(snapshot).Take(5).ToList();
            var evidence = $"C: está al {c.UsedPercent:0}%: quedan {FormatGb(c.FreeBytes)} GB libres de {FormatGb(c.TotalBytes)} GB.";
            if (targets.Count > 0)
            {
                evidence += " Primeros sitios: " + string.Join("; ", targets.Select(t => $"{t.Name} {FormatGb(t.SizeBytes)} GB ({t.Risk})"));
            }

            steps.Add(new AttackPlanStep(
                "Liberar margen en C:",
                "Windows, juegos, updates, capturas y shaders sufren cuando C: va demasiado justo.",
                evidence,
                "Revisar launchers/juegos/Downloads primero. AppData solo cachés concretas y con cuidado. No borrar carpetas de Windows a ciegas.",
                "Bajo si se revisan juegos/descargas; medio si se toca AppData sin saber.",
                c.UsedPercent >= 95 ? "Alta" : "Media",
                "No explica por sí solo apagados secos, BSOD o fallos de fuente.",
                c.UsedPercent >= 95 ? 10 : 20,
                SignalDetected: $"C: al {c.UsedPercent:0}%",
                HumanTranslation: "Windows, shaders, juegos, updates, pagefile y capturas necesitan margen libre. Un C: muy lleno puede causar lentitud o stutter sin que el disco esté roto.",
                WhatToTry: new[]
                {
                    "Liberar margen revisando primero juegos, Downloads, capturas y launchers.",
                    "Revisar AppData solo por caches concretas, nunca borrar AppData entera.",
                    "No tocar Windows, System32, WinSxS ni carpetas del sistema a mano."
                },
                ExpectedIfImproves: "Si al dejar más margen el PC va más fluido o dejan de fallar updates/juegos, el espacio era parte del problema.",
                IfNoChange: "Si no cambia nada, no seguir borrando a ciegas: pasar a eventos de disco, RAM o GPU según evidencias.",
                Hypothesis: "Margen insuficiente en el disco del sistema."));
        }

        if (codes.Contains("ISSUE_APPDATA_LOCAL_HEAVY"))
        {
            steps.Add(new AttackPlanStep(
                "Revisar AppData Local con cuidado",
                "Puede acumular cachés enormes de launchers, navegadores, Discord, NVIDIA o herramientas de juego.",
                "AppData Local aparece como carpeta pesada.",
                "Buscar cachés concretas desde la app correspondiente o con revisión manual. No borrar AppData entera.",
                "Medio si se borra a ciegas; bajo si se limpian cachés conocidas.",
                "Media",
                "No confirma malware ni fallo de disco.",
                45,
                SignalDetected: "AppData Local pesada",
                HumanTranslation: "Hay caches o datos de aplicaciones ocupando mucho, pero no significa que haya que borrar AppData entera.",
                WhatToTry: new[]
                {
                    "Revisar caches concretas de launchers, navegadores, Discord, NVIDIA o programas conocidos.",
                    "Vaciar desde la propia app cuando exista opción de limpieza.",
                    "No borrar carpetas completas de AppData sin saber qué contienen."
                },
                ExpectedIfImproves: "Si recuperas espacio, Windows/juegos tendrán más margen para shaders, updates, pagefile y capturas.",
                IfNoChange: "Si el espacio sigue justo, priorizar juegos/Downloads/archivos grandes antes de tocar carpetas internas.",
                Hypothesis: "Falta de margen por caches acumuladas o datos de usuario."));
        }
    }

    private static void AddDataRiskSteps(List<AttackPlanStep> steps, DiagnosticSnapshot snapshot, HashSet<string> codes)
    {
        if (codes.Contains("ISSUE_DISK_HEALTH_FAILED") ||
            codes.Contains("ISSUE_DISK_BAD_SECTORS") ||
            codes.Contains("ISSUE_DISK_HEALTH_OFFLINE_UNCORRECTABLE") ||
            codes.Contains("ISSUE_DISK_HEALTH_CRITICAL_WARNING") ||
            codes.Contains("ISSUE_NVME_MEDIA_ERRORS") ||
            snapshot.Events.Summary.DiskEventCount30d > 0)
        {
            steps.Add(new AttackPlanStep(
                "Proteger datos antes de seguir probando",
                "Las señales de disco/storage tienen prioridad porque el riesgo no es rendimiento: es pérdida de datos.",
                $"{snapshot.Events.Summary.DiskEventCount30d} eventos Disk/Ntfs/storage reales en 30 días. {snapshot.Disks.DiskHealth.Message}",
                "Hacer copia de seguridad de lo importante y revisar salud profunda manualmente si los eventos se repiten.",
                "Bajo para backup; no requiere tocar Windows.",
                snapshot.Events.Summary.DiskEventCount30d > 0 ? "Media" : "Alta",
                "No confirma disco muerto sin lectura profunda/pruebas, pero sí justifica no ignorarlo.",
                5,
                SignalDetected: "Disk/Ntfs/stornvme/volmgr/storage",
                HumanTranslation: "Las señales de almacenamiento importan porque pueden afectar datos, no solo FPS.",
                WhatToTry: new[]
                {
                    "Si hay eventos repetidos reales, hacer backup antes de tocar nada.",
                    "Revisar eventos concretos Disk/Ntfs/stornvme/volmgr por ID y hora.",
                    "Usar herramienta externa de salud de disco manualmente si hace falta.",
                    "Si hay juegos modernos en HDD, moverlos a SSD cuando sea viable."
                },
                ExpectedIfImproves: "Si tras liberar margen o mover carga bajan tirones/cuelgues, almacenamiento era parte del cuello de botella.",
                IfNoChange: "Si no cambia y siguen eventos storage, priorizar salud de disco/cable/controladora y backup.",
                Hypothesis: "Almacenamiento con poco margen, eventos reales o salud insuficiente."));
        }
    }
}
