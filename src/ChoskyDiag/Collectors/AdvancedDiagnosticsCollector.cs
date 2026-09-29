using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class AdvancedDiagnosticsCollector
{
    public AdvancedDiagnosticsReport Collect(
        EventLogReport events,
        DisplayReport display,
        BoardBiosInfo boardBios,
        NetworkReport network,
        PerformanceReport performance)
    {
        return new AdvancedDiagnosticsReport(
            BuildTdr(events),
            BuildResourceExhaustion(events, performance),
            BuildCrashCorrelations(events),
            BuildMonitorRefresh(display),
            BuildUptime(boardBios, events),
            BuildSystemFileCrashes(events),
            BuildProcessorPowerLimits(events));
    }

    private static TdrDiagnosticsReport BuildTdr(EventLogReport events)
    {
        var tdrEvents = events.Events.Where(IsTdrEvent).ToList();
        var count = tdrEvents.Sum(e => e.Count);
        var last = tdrEvents.OrderByDescending(e => e.LastSeen).FirstOrDefault()?.LastSeen;
        var evidence = tdrEvents.Take(6).Select(e => $"{e.Provider} ID {e.EventId}: {e.Count} eventos; último {FormatShortDate(e.LastSeen)}").ToList();
        var state = count >= 3 ? "Repetido" : count > 0 ? "Aislado" : "No detectado";
        return new TdrDiagnosticsReport(
            count,
            last,
            state,
            count == 0
                ? "No hay eventos TDR/driver reset visibles en los eventos leídos."
                : "La pantalla negra de 1-2 segundos suele ser Windows reiniciando el driver gráfico porque la GPU/driver tardó demasiado en responder. No confirma GPU rota.",
            evidence,
            count == 0
                ? Array.Empty<string>()
                : new[] { "Revisar driver GPU.", "Revisar overlays/RTSS/MSI Afterburner.", "Revisar OC/undervolt.", "Revisar temperaturas GPU/hotspot.", "Si empezó tras actualizar, considerar rollback/instalación limpia." });
    }

    private static ResourceExhaustionReport BuildResourceExhaustion(EventLogReport events, PerformanceReport performance)
    {
        var oomEvents = events.Events.Where(IsResourceExhaustionEvent).ToList();
        var count = oomEvents.Sum(e => e.Count);
        var last = oomEvents.OrderByDescending(e => e.LastSeen).FirstOrDefault()?.LastSeen;
        var evidence = oomEvents.Take(6).Select(e => $"{e.Provider} ID {e.EventId}: {e.Count} eventos; último {FormatShortDate(e.LastSeen)}").ToList();
        var state = count >= 3 ? "Repetido" : count > 0 ? "Detectado" : "No detectado";
        var actions = new List<string>();
        if (count > 0)
        {
            actions.Add("Revisar RAM usada y apps pesadas.");
            actions.Add("Cerrar Chrome/launchers pesados si coincide con gaming/streaming.");
            actions.Add("Revisar archivo de paginación manualmente.");
            actions.Add("Revisar si C: está demasiado lleno.");
            actions.Add("16 GB puede ir justo para gaming + streaming + Chrome/Discord/OBS.");
        }

        if (performance.MemoryUsedPercent is > 85)
        {
            evidence.Add($"RAM actual usada {performance.MemoryUsedPercent:0.0}%.");
        }

        return new ResourceExhaustionReport(
            count,
            last,
            state,
            count == 0
                ? "No hay eventos Resource Exhaustion/OOM visibles."
                : "Windows ha cerrado o limitado programas porque se quedó sin memoria RAM o archivo de paginación suficiente.",
            evidence,
            actions);
    }

    private static CrashCorrelationReport BuildCrashCorrelations(EventLogReport events)
    {
        var systemSignals = events.Events
            .Where(e => IsTdrEvent(e) ||
                        IsResourceExhaustionEvent(e) ||
                        IsProcessorPowerLimitEvent(e) ||
                        e.Category == "Windows Update" ||
                        e.Category == "Anticheat Crash" ||
                        e.SuspectedArea.Contains("Vanguard", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var correlations = new List<CrashCorrelation>();
        foreach (var crash in events.Evidence.ApplicationCrashes.Where(c => c.LastSeen is not null).Take(30))
        {
            var crashTime = crash.LastSeen!.Value;
            var nearby = systemSignals
                .Where(e => e.LastSeen is not null)
                .Select(e => new { Event = e, Delta = Math.Abs((e.LastSeen!.Value - crashTime).TotalSeconds) })
                .Where(x => x.Delta <= 300)
                .OrderBy(x => x.Delta)
                .FirstOrDefault();
            if (nearby is null)
            {
                continue;
            }

            var window = nearby.Delta <= 30 ? "±30s" : "±5min";
            correlations.Add(new CrashCorrelation(
                crash.Executable,
                crash.LastSeen,
                $"{nearby.Event.Provider} ID {nearby.Event.EventId} ({nearby.Event.Category})",
                nearby.Event.LastSeen,
                nearby.Delta,
                window,
                ExplanationForCorrelation(crash.Executable, nearby.Event),
                nearby.Delta <= 30 ? "Alta" : "Media",
                SuggestedTestForCorrelation(crash.Executable, nearby.Event)));
        }

        return new CrashCorrelationReport(correlations.Take(12).ToList());
    }

    private static MonitorRefreshDiagnosticsReport BuildMonitorRefresh(DisplayReport display)
    {
        var findings = display.Displays.Select(d =>
        {
            var resolution = d.ResolutionWidth is null || d.ResolutionHeight is null ? "No disponible" : $"{d.ResolutionWidth}x{d.ResolutionHeight}";
            var state = d.IsPrimary && d.RefreshRateHz <= 60 && d.MaxDetectedRefreshRateHz is >= 120
                ? "Revisar"
                : !d.IsPrimary && d.RefreshRateHz <= 60
                    ? "Info"
                    : d.RefreshRateHz is > 60
                        ? "OK"
                        : "No confirmado";
            var diagnosis = state switch
            {
                "Revisar" => $"Te puedes haber comprado un {d.MaxDetectedRefreshRateHz} Hz y estar jugando a 60 Hz como un señor de 2009.",
                "Info" => "Monitor secundario a 60 Hz. Normalmente no es un problema si el principal está bien.",
                "OK" => $"Monitor configurado a {d.RefreshRateHz} Hz.",
                _ => "No se pudo confirmar Hz máximos soportados con las fuentes disponibles."
            };
            return new MonitorRefreshFinding(
                d.Name,
                d.IsPrimary,
                d.RefreshRateHz,
                d.MaxDetectedRefreshRateHz,
                resolution,
                state,
                diagnosis,
                "Windows > Pantalla > Pantalla avanzada > Frecuencia de actualización.");
        }).ToList();

        return new MonitorRefreshDiagnosticsReport(findings);
    }

    private static UptimeDiagnosticsReport BuildUptime(BoardBiosInfo boardBios, EventLogReport events)
    {
        var uptime = boardBios.Uptime ?? events.Summary.Uptime;
        if (uptime is null)
        {
            return new UptimeDiagnosticsReport(null, "No disponible", "No se pudo calcular uptime.", "Reiniciar manualmente si hay síntomas raros y no se ha reiniciado en días.");
        }

        var state = uptime.Value.TotalDays switch
        {
            > 60 => "Fuerte",
            > 30 => "Revisar",
            > 14 => "Aviso",
            _ => "OK"
        };
        var explanation = state == "OK"
            ? $"Uptime razonable: {FormatUptime(uptime)}."
            : $"Uptime largo: {FormatUptime(uptime)}. Apagar Windows con Inicio rápido activado no siempre reinicia el kernel. Reiniciar sí.";
        return new UptimeDiagnosticsReport(uptime, state, explanation, "Recomendar reinicio real. No se desactiva Fast Startup automáticamente.");
    }

    private static SystemFileCrashReport BuildSystemFileCrashes(EventLogReport events)
    {
        var baseModules = new[] { "ntdll.dll", "kernelbase.dll", "kernel32.dll", "ucrtbase.dll" };
        var crashes = events.Evidence.ApplicationCrashes
            .Where(c => baseModules.Any(m => c.Module.Contains(m, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        var distinctApps = crashes.Select(c => c.Executable).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var total = crashes.Sum(c => c.Count);
        var modules = crashes.Select(c => c.Module).Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToList();
        var state = distinctApps >= 3 && total >= 5 ? "Revisar" : crashes.Count > 0 ? "Contexto" : "No detectado";
        return new SystemFileCrashReport(
            distinctApps,
            total,
            modules,
            state,
            state == "Revisar"
                ? "Muchas apps distintas fallan en módulos base de Windows. Compatible con corrupción del sistema, runtime roto, actualización problemática o RAM inestable."
                : "No hay patrón fuerte de muchas apps distintas fallando en módulos base de Windows.",
            state == "Revisar"
                ? new[] { "Ejecutar manualmente sfc /scannow.", "Ejecutar manualmente DISM /Online /Cleanup-Image /RestoreHealth.", "Revisar Windows Update.", "Revisar RAM si también hay BSOD/memory_corruption." }
                : Array.Empty<string>());
    }

    private static ProcessorPowerLimitReport BuildProcessorPowerLimits(EventLogReport events)
    {
        var items = events.Events.Where(IsProcessorPowerLimitEvent).ToList();
        var count = items.Sum(i => i.Count);
        var last = items.OrderByDescending(i => i.LastSeen).FirstOrDefault()?.LastSeen;
        return new ProcessorPowerLimitReport(
            count,
            last,
            count > 0 ? "Detectado" : "No detectado",
            count > 0
                ? "El procesador ha sido limitado por firmware/energía/temperatura. Compatible con bajones de FPS tras un rato jugando, pero no confirma causa sin temperaturas."
                : "No hay eventos Kernel-Processor-Power 37 visibles.",
            count > 0
                ? new[] { "Revisar temperaturas CPU.", "Revisar plan de energía.", "Limpiar polvo/pasta térmica si procede.", "Portátil: cargador original / modo rendimiento.", "BIOS/limits solo si técnico avanzado." }
                : Array.Empty<string>());
    }

    private static bool IsTdrEvent(EventLogSummary item)
    {
        var text = $"{item.Provider} {item.Message}".ToLowerInvariant();
        return item.Category == "GPU/Driver TDR" ||
               item.EventId == 4101 && item.Provider.Contains("Display", StringComparison.OrdinalIgnoreCase) ||
               text.Contains("display driver stopped responding") ||
               text.Contains("tdr") ||
               text.Contains("driver reset") ||
               text.Contains("driver timeout") ||
               text.Contains("nvlddmkm") ||
               text.Contains("amdkmdag") ||
               text.Contains("atikmdag") ||
               text.Contains("igdkmd64");
    }

    private static bool IsResourceExhaustionEvent(EventLogSummary item)
    {
        var text = $"{item.Provider} {item.Message}".ToLowerInvariant();
        return item.Category == "Memory/OOM" ||
               item.EventId == 2004 && item.Provider.Contains("Resource-Exhaustion", StringComparison.OrdinalIgnoreCase) ||
               text.Contains("resource-exhaustion") ||
               text.Contains("virtual memory") ||
               text.Contains("low virtual memory") ||
               text.Contains("memoria virtual") ||
               text.Contains("falta de recursos");
    }

    private static bool IsProcessorPowerLimitEvent(EventLogSummary item)
    {
        return item.Category == "CPU Throttling" ||
               item.EventId == 37 && item.Provider.Contains("Kernel-Processor-Power", StringComparison.OrdinalIgnoreCase);
    }

    private static string ExplanationForCorrelation(string app, EventLogSummary nearby)
    {
        if (IsTdrEvent(nearby)) return $"{app} se cerró cerca de un evento TDR/GPU. Compatible con reinicio del driver gráfico, no con cierre normal del juego.";
        if (IsResourceExhaustionEvent(nearby)) return $"{app} se cerró cerca de Resource Exhaustion/OOM. Compatible con falta de RAM/paginación.";
        if (nearby.SuspectedArea.Contains("Vanguard", StringComparison.OrdinalIgnoreCase)) return $"{app} se cerró cerca de eventos Vanguard/vgm/vgk. Compatible con anticheat/juego, sin confirmar causa.";
        if (nearby.Category == "Windows Update") return $"{app} se cerró cerca de Windows Update/driver update. Requiere contexto.";
        return $"{app} se cerró cerca de {nearby.Category}. Requiere correlación con hora y síntomas.";
    }

    private static string SuggestedTestForCorrelation(string app, EventLogSummary nearby)
    {
        if (IsTdrEvent(nearby)) return "Probar sin overlays/OC, revisar driver GPU y temperaturas; rollback si empezó tras actualizar.";
        if (IsResourceExhaustionEvent(nearby)) return "Revisar RAM/paginación/C: y cerrar apps pesadas antes de jugar/emitir.";
        if (nearby.SuspectedArea.Contains("Vanguard", StringComparison.OrdinalIgnoreCase)) return "Reparar/reinstalar Vanguard solo si el juego afectado coincide.";
        return "Cruzar hora exacta, repetir prueba y evitar cambios masivos.";
    }

    private static string FormatUptime(TimeSpan? value) => value is null ? "No disponible" : $"{value.Value.Days}d {value.Value.Hours}h";
}
