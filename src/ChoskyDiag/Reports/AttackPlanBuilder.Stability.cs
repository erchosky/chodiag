using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

/// <summary>Pasos de estabilidad: apagados, BSOD, WHEA, TDR y sistema.</summary>
public sealed partial class AttackPlanBuilder
{
    private static void AddStabilitySteps(List<AttackPlanStep> steps, DiagnosticSnapshot snapshot)
    {
        var e = snapshot.Events.Summary;
        if (e.UnexpectedShutdowns30d > 0 || e.BugCheckCount30d > 0)
        {
            steps.Add(new AttackPlanStep(
                "Cruzar horas de apagados/BSOD con uso real",
                "Kernel-Power/EventLog/BugCheck dicen cuándo Windows cayó, no siempre por qué cayó.",
                $"{e.KernelPower41Count30d} Kernel-Power 41, {e.EventLog6008Count30d} EventLog 6008, {e.BugCheckCount30d} BugCheck en 30 días.",
                "Apuntar si coincide con juegos, carga GPU/CPU, Valorant/anticheats, streaming, regleta/cortes o suspensión.",
                "Bajo.",
                e.BugCheckCount30d > 0 || e.UnexpectedShutdowns30d >= 3 ? "Alta" : "Media",
                "No confirma fuente mala, RAM mala ni driver concreto por sí solo.",
                15,
                SignalDetected: "Kernel-Power 41 / EventLog 6008 / BugCheck",
                HumanTranslation: "Windows solo sabe que no se cerró correctamente. No dice la causa exacta.",
                WhatToTry: new[]
                {
                    "Cruzar hora de apagados con juego, carga, tormenta, regleta, suspensión o reset manual.",
                    "Si hay BugCheck cerca, priorizar análisis de BSOD/minidump.",
                    "Si no hay BugCheck, considerar corte seco, fuente, bloqueo duro, reset manual o protección térmica.",
                    "Mirar WHEA/GPU/Disk para afinar antes de culpar fuente."
                },
                ExpectedIfImproves: "Si desaparece al cambiar regleta/cable/carga concreta, esa línea gana prioridad.",
                IfNoChange: "Si se repite, pasar a minidumps, WHEA, GPU/TDR, RAM/XMP y storage según fechas.",
                Hypothesis: "Apagado inesperado o reinicio forzado por causa aún no aislada."));
        }

        if (e.BugCheckCount30d > 0 || snapshot.AuxiliaryDiagnostics.Minidumps.Count > 0)
        {
            steps.Add(new AttackPlanStep(
                "Analizar minidumps antes de cambiar piezas",
                "Un dump puede señalar driver, anticheat, GPU o memoria con más precisión que el contador de BSOD.",
                $"{e.BugCheckCount30d} BugChecks y {snapshot.AuxiliaryDiagnostics.Minidumps.Count} minidumps listados.",
                "Abrir dumps con WinDbg/BlueScreenView/WhoCrashed. Chodiag no los copia ni los sube.",
                "Bajo; solo lectura.",
                "Alta",
                "Sin análisis de dump no se puede afirmar causa raíz.",
                18,
                SignalDetected: "BugCheck / minidump",
                HumanTranslation: "Un BSOD deja más pistas que un contador de eventos. El dump puede apuntar a driver, anticheat, GPU, RAM o kernel genérico.",
                WhatToTry: new[]
                {
                    "Abrir dumps con WinDbg, BlueScreenView o WhoCrashed.",
                    "Anotar bugcheck code, módulo probable y hora.",
                    "Cruzar el módulo con GPU, anticheat, RAM/XMP o storage."
                },
                ExpectedIfImproves: "Si el dump apunta siempre al mismo driver/módulo, ese sospechoso sube prioridad.",
                IfNoChange: "Si los dumps son distintos o genéricos, priorizar RAM/XMP, WHEA, drivers kernel y estabilidad general.",
                Hypothesis: "BSOD con evidencia pendiente de analizar."));
        }

        if (e.WHEACount30d > 0 || e.BugCheckCount30d > 0 || snapshot.Events.Events.Any(item => item.Message.Contains("memory_corruption", StringComparison.OrdinalIgnoreCase)))
        {
            var memoryEvidence = new List<string>();
            if (e.WHEACount30d > 0) memoryEvidence.Add($"{e.WHEACount30d} WHEA en 30 días");
            if (e.BugCheckCount30d > 0) memoryEvidence.Add($"{e.BugCheckCount30d} BugCheck en 30 días");
            if (snapshot.Events.Events.Any(item => item.Message.Contains("memory_corruption", StringComparison.OrdinalIgnoreCase))) memoryEvidence.Add("memory_corruption aparece en eventos/datos");

            steps.Add(new AttackPlanStep(
                "Playbook RAM / XMP / EXPO",
                "WHEA, memory_corruption, BSOD aleatorios o reinicios sin causa clara son compatibles con inestabilidad de memoria, controlador de memoria, CPU, placa o voltajes.",
                string.Join("; ", memoryEvidence),
                "Si XMP/EXPO está activo, probar stock 24-48h; si se estabiliza, usar perfil más conservador o test de memoria con criterio técnico.",
                "Bajo si solo se prueba stock temporalmente; medio si se cambian voltajes/BIOS sin saber.",
                e.WHEACount30d > 0 || e.BugCheckCount30d >= 2 ? "Alta" : "Media",
                "No confirma RAM mala sin MemTest/OCCT/minidumps o reproducción estable.",
                21,
                SignalDetected: "WHEA 17/18/19, memory_corruption, BugCheck o reinicios sin BugCheck",
                HumanTranslation: "Compatible con inestabilidad de RAM/XMP/EXPO, controlador de memoria, CPU, placa o voltajes. También puede ser driver escribiendo mal memoria.",
                WhatToTry: new[]
                {
                    "Si XMP/EXPO está activo, probar valores stock 24-48h.",
                    "Si se estabiliza, probar un perfil más conservador.",
                    "Ejecutar MemTest/OCCT solo si el técnico lo considera.",
                    "Revisar BIOS si CPU/placa moderna y hay WHEA/USB/BSOD repetidos."
                },
                ExpectedIfImproves: "Si con XMP/EXPO off se estabiliza, la configuración de memoria gana prioridad.",
                IfNoChange: "Si no cambia, volver a priorizar minidumps, GPU/driver, anticheats, fuente y storage según evidencias.",
                Hypothesis: "Inestabilidad de memoria/plataforma o driver kernel afectando memoria."));
        }

        var vanguardCrashes = snapshot.Events.Events
            .Where(item => item.SuspectedArea.Contains("Vanguard", StringComparison.OrdinalIgnoreCase) ||
                           item.Message.Contains("vgm.exe", StringComparison.OrdinalIgnoreCase) ||
                           item.Message.Contains("vgk.sys", StringComparison.OrdinalIgnoreCase) ||
                           item.Message.Contains("riot vanguard", StringComparison.OrdinalIgnoreCase))
            .Sum(item => item.Count);
        if (vanguardCrashes > 0)
        {
            steps.Add(new AttackPlanStep(
                "Playbook Riot Vanguard / Valorant",
                "Vanguard aparece en fallos registrados y entra como sospechoso solo si hay eventos/crashes relacionados.",
                $"{vanguardCrashes} eventos/crashes relacionados con Vanguard/vgm/vgk.",
                "Reparar/reinstalar Vanguard, probar sin overlays y cruzar con actualizaciones de Riot; si también hay TDR mirar GPU/driver, si hay OOM mirar RAM/pagefile.",
                "Bajo si solo se repara Vanguard; medio si se desinstalan cosas sin aislar.",
                vanguardCrashes >= 5 ? "Alta" : "Media",
                "No confirma que Valorant o Vanguard sean culpables sin correlación temporal con el cierre/juego.",
                23,
                SignalDetected: "vgm.exe / vgk.sys / Application Error Riot",
                HumanTranslation: "Riot Vanguard es un anticheat a bajo nivel. Si falla repetidamente puede coincidir con crashes de juegos, anticheat o driver kernel.",
                WhatToTry: new[]
                {
                    "Reparar o reinstalar Vanguard.",
                    "Probar sin overlays durante Valorant/Riot.",
                    "Revisar si coincide con actualización reciente de Riot.",
                    "Si también hay TDR, revisar GPU/driver.",
                    "Si también hay OOM, revisar RAM/pagefile/C:."
                },
                ExpectedIfImproves: "Si al reparar Vanguard desaparecen esos crashes, Vanguard queda como sospechoso fuerte.",
                IfNoChange: "Si sigue igual, bajar prioridad de Vanguard y mirar GPU/TDR, RAM/XMP, OOM o minidumps.",
                Hypothesis: "Anticheat/juego participando en crashes o conflicto de bajo nivel."));
        }
    }

    private static void AddAdvancedDiagnosticsSteps(List<AttackPlanStep> steps, DiagnosticSnapshot snapshot)
    {
        var advanced = snapshot.AdvancedDiagnostics;
        if (advanced.Tdr.Count30d > 0)
        {
            steps.Add(new AttackPlanStep(
                "Investigar TDR / pantallazos negros",
                advanced.Tdr.Explanation,
                $"{advanced.Tdr.Count30d} eventos TDR/driver reset en 30 días. Último: {advanced.Tdr.LastSeen:yyyy-MM-dd HH:mm}.",
                "Revisar driver GPU, overlays/RTSS/MSI Afterburner, OC/undervolt y temperaturas GPU/hotspot. Rollback/instalación limpia si empezó tras actualizar.",
                "Bajo si son pruebas reversibles; medio si se reinstalan drivers sin backup/punto claro.",
                advanced.Tdr.Count30d >= 3 ? "Alta" : "Media",
                "No confirma GPU rota.",
                24,
                SignalDetected: "Display 4101 / TDR / nvlddmkm / amdkmdag / atikmdag / igdkmd64",
                HumanTranslation: "Windows ha reiniciado o señalado el driver gráfico porque la GPU/driver tardó demasiado en responder.",
                WhatToTry: new[]
                {
                    "Si empezó tras actualizar driver, probar rollback a una versión anterior estable.",
                    "Si el driver es antiguo, probar actualización limpia.",
                    "Probar sin overlays: Discord, GeForce Overlay, RTSS, MSI Afterburner y Xbox Game Bar.",
                    "Revisar temperaturas GPU Core/Hotspot y delta hotspot.",
                    "Si sigue, mirar fuente, OC/undervolt y estabilidad general."
                },
                ExpectedIfImproves: "Si mejora tras rollback/limpieza o sin overlays, el driver/overlay queda como sospechoso fuerte.",
                IfNoChange: "Si no cambia, mirar minidumps, RAM/XMP, fuente/OC/undervolt, hotspot y errores WHEA/storage.",
                Hypothesis: BuildGpuDriverHypothesis(snapshot)));
        }

        if (advanced.ResourceExhaustion.Count30d > 0)
        {
            steps.Add(new AttackPlanStep(
                "Revisar memoria/RAM/paginación",
                advanced.ResourceExhaustion.Explanation,
                $"{advanced.ResourceExhaustion.Count30d} eventos Resource Exhaustion/OOM.",
                "Revisar RAM usada, Chrome/launchers/Discord/OBS, archivo de paginación y espacio libre en C:.",
                "Bajo; revisión manual sin tocar configuración desde Chodiag.",
                advanced.ResourceExhaustion.Count30d >= 2 ? "Alta" : "Media",
                "No confirma RAM defectuosa.",
                28,
                SignalDetected: "Resource Exhaustion / OOM",
                HumanTranslation: "Windows detectó falta de RAM o presión de memoria/paginación. Puede cerrar apps o provocar stutter.",
                WhatToTry: new[]
                {
                    "Revisar RAM usada antes de jugar/emitir.",
                    "Cerrar navegadores/launchers/OBS/Discord solo como prueba.",
                    "Revisar espacio libre en C: porque afecta al pagefile.",
                    "Si coincide con streaming, bajar perfil temporalmente."
                },
                ExpectedIfImproves: "Si al reducir apps o liberar C: mejora, la presión de memoria/paginación gana prioridad.",
                IfNoChange: "Si no cambia, mirar BSOD/minidumps, GPU/TDR, storage o perfil streaming.",
                Hypothesis: "Falta de RAM efectiva, pagefile limitado o apps pesadas durante juego/streaming."));
        }

        var monitor = advanced.MonitorRefresh.Findings.FirstOrDefault(f => f.State == "Revisar");
        if (monitor is not null)
        {
            steps.Add(new AttackPlanStep(
                "Subir Hz del monitor principal",
                monitor.Diagnosis,
                $"{monitor.Monitor}: actual {monitor.CurrentRefreshHz} Hz, máximo detectado {monitor.MaxDetectedRefreshHz} Hz.",
                monitor.Action,
                "Bajo; cambio manual reversible en Windows.",
                "Alta",
                "No explica BSOD/apagones; solo experiencia visual/latencia percibida.",
                12));
        }

        if (advanced.Uptime.Uptime is { TotalDays: > 14 })
        {
            steps.Add(new AttackPlanStep(
                "Hacer reinicio real de Windows",
                advanced.Uptime.Explanation,
                $"Uptime aproximado: {advanced.Uptime.Uptime.Value.Days} días.",
                advanced.Uptime.Action,
                "Bajo; no cambia configuración.",
                advanced.Uptime.Uptime.Value.TotalDays > 30 ? "Media" : "Baja",
                "No confirma causa raíz; solo elimina estado raro acumulado.",
                55));
        }

        if (advanced.SystemFileCrashes.State == "Revisar")
        {
            steps.Add(new AttackPlanStep(
                "Revisar integridad de Windows manualmente",
                advanced.SystemFileCrashes.Explanation,
                $"{advanced.SystemFileCrashes.DistinctApps} apps distintas, {advanced.SystemFileCrashes.TotalCrashes} crashes, módulos: {string.Join(", ", advanced.SystemFileCrashes.Modules)}.",
                "Ejecutar manualmente sfc /scannow y DISM /Online /Cleanup-Image /RestoreHealth; Chodiag no los ejecuta.",
                "Medio si se toca Windows sin entender salida; bajo si solo se consulta con técnico.",
                "Media",
                "No confirma corrupción sin ejecutar comprobaciones manuales.",
                42,
                SignalDetected: "ntdll.dll / kernelbase.dll / kernel32.dll / ucrtbase.dll repetidos",
                HumanTranslation: "Muchas apps distintas fallando en módulos base puede indicar runtime/Windows tocado, update problemática o RAM/driver afectando procesos.",
                WhatToTry: new[]
                {
                    "Ejecutar manualmente sfc /scannow.",
                    "Ejecutar manualmente DISM /Online /Cleanup-Image /RestoreHealth.",
                    "Revisar Windows Update.",
                    "Si también hay memory_corruption o BSOD, volver a RAM/XMP/minidumps."
                },
                ExpectedIfImproves: "Si SFC/DISM corrige y dejan de caer apps, la integridad de Windows/runtime era parte del problema.",
                IfNoChange: "Si no cambia, mirar RAM/XMP, drivers recientes, anticheats y crashes por aplicación concreta.",
                Hypothesis: "Integridad de Windows/runtime o corrupción inducida por RAM/driver."));
        }

        if (advanced.ProcessorPowerLimits.Count30d > 0)
        {
            steps.Add(new AttackPlanStep(
                "Comprobar límites CPU/energía",
                advanced.ProcessorPowerLimits.Explanation,
                $"{advanced.ProcessorPowerLimits.Count30d} eventos Kernel-Processor-Power 37.",
                "Revisar temperaturas CPU, plan de energía y alimentación/cargador. BIOS/limits solo con criterio técnico.",
                "Bajo en revisión; medio si se cambian límites/BIOS.",
                "Media",
                "No confirma causa sin temperaturas bajo carga.",
                30,
                SignalDetected: "Kernel-Processor-Power 37",
                HumanTranslation: "Windows registró que la CPU fue limitada por firmware, energía o temperatura.",
                WhatToTry: new[]
                {
                    "Revisar temperaturas CPU bajo carga.",
                    "En portátil, comprobar cargador/modo rendimiento.",
                    "Revisar plan de energía manualmente solo si tiene sentido.",
                    "BIOS/limits solo con criterio técnico."
                },
                ExpectedIfImproves: "Si al mejorar alimentación/temperatura desaparecen bajones, power/thermal gana prioridad.",
                IfNoChange: "Si no cambia, mirar GPU, RAM, red o storage según el síntoma.",
                Hypothesis: "Límite de energía/firmware/temperatura afectando rendimiento."));
        }

        if (snapshot.Network.Bufferbloat.DeltaMs is > 20)
        {
            steps.Add(new AttackPlanStep(
                "Revisar bufferbloat/ping bajo carga",
                snapshot.Network.Bufferbloat.Message,
                $"Base {snapshot.Network.Bufferbloat.BaseLatencyMs:0.0} ms, carga {snapshot.Network.Bufferbloat.LoadedLatencyMs:0.0} ms, delta +{snapshot.Network.Bufferbloat.DeltaMs:0.0} ms.",
                "Probar Ethernet, evitar saturar subida y revisar QoS/SQM/router/operador si se repite.",
                "Bajo; pruebas de red locales/manuales.",
                snapshot.Network.Bufferbloat.DeltaMs > 60 ? "Alta" : "Media",
                "Una medición no confirma ISP/router malo.",
                52,
                SignalDetected: "Ping bajo carga / bufferbloat",
                HumanTranslation: "Puedes tener muchos Mbps y aun así sufrir saltos de ping si el router acumula cola cuando hay tráfico.",
                WhatToTry: new[]
                {
                    "Probar Ethernet.",
                    "Evitar saturar subida mientras juegas/emites.",
                    "Revisar QoS/SQM/router/operador si sabes configurarlo.",
                    "Repetir medición en hora problemática."
                },
                ExpectedIfImproves: "Si evitando saturar subida o con QoS/SQM mejora, bufferbloat era parte del problema.",
                IfNoChange: "Si no cambia, mirar packet loss, WiFi, ISP o descartar red frente a GPU/RAM.",
                Hypothesis: "Latencia bajo carga causada por cola en router/red."));
        }
    }
}
