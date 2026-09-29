using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class GamingDiagnosticsCollector
{
    public GamingDiagnosticsReport Collect(
        UsbFlappingReport usb,
        PerformanceReport performance,
        SensorSummary sensors,
        EventLogReport events,
        AuxiliaryDiagnosticsReport auxiliary)
    {
        return new GamingDiagnosticsReport(
            usb,
            BuildOverlayRisk(performance, events, auxiliary),
            BuildThrottling(sensors, auxiliary)
            );
    }

    private static OverlayRiskReport BuildOverlayRisk(PerformanceReport performance, EventLogReport events, AuxiliaryDiagnosticsReport auxiliary)
    {
        if (!performance.Available)
        {
            return new OverlayRiskReport(performance.Message, Array.Empty<OverlayRiskItem>());
        }

        var gpuEvents = events.Summary.GpuDriverEventCount30d > 0 || events.GpuDriverEventsLast7Days > 0 || HasText(events, "nvlddmkm");
        var crashes = events.Evidence.ApplicationCrashes.Sum(crash => crash.Count) > 0;
        var audioComplex = auxiliary.Devices.StreamingDevices.Count(device => device.Category.Equals("Audio", StringComparison.OrdinalIgnoreCase)) >= 4 ||
                           auxiliary.Devices.StreamingDevices.Count(device => device.Name.Contains("virtual", StringComparison.OrdinalIgnoreCase) ||
                                                                               device.Name.Contains("voicemeeter", StringComparison.OrdinalIgnoreCase) ||
                                                                               device.Name.Contains("sonar", StringComparison.OrdinalIgnoreCase)) >= 2;
        var anticheats = performance.DetectedOverlaysAndAnticheats.Count(app => CategoryFor(app.Key) == "Anticheat");
        var items = new List<OverlayRiskItem>();

        foreach (var app in performance.DetectedOverlaysAndAnticheats)
        {
            var category = CategoryFor(app.Key);
            var trigger = TriggerFor(app, category, gpuEvents, crashes, audioComplex, anticheats);
            items.Add(new OverlayRiskItem(
                app.DisplayName,
                category,
                app.ProcessCount,
                app.WorkingSetBytes,
                RiskFor(category, trigger),
                WhyItMatters(category, app.DisplayName),
                trigger));
        }

        foreach (var browser in performance.TopMemoryProcesses
                     .Where(p => p.Name.Equals("chrome", StringComparison.OrdinalIgnoreCase) ||
                                 p.Name.Equals("msedge", StringComparison.OrdinalIgnoreCase))
                     .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
        {
            var total = browser.Sum(p => p.WorkingSetBytes);
            if (total < 1024L * 1024L * 1024L)
            {
                continue;
            }

            items.Add(new OverlayRiskItem(
                browser.Key.Equals("msedge", StringComparison.OrdinalIgnoreCase) ? "Edge con mucha RAM" : "Chrome con mucha RAM",
                "Navegador pesado",
                browser.Count(),
                total,
                "Revisar",
                "Navegador con mucha RAM puede competir con juegos/OBS si el sistema va justo.",
                "Uso de RAM elevado observado en procesos actuales."));
        }

        var message = items.Count == 0
            ? "No se detectan overlays, anticheats o herramientas gaming destacadas en procesos actuales."
            : "Esto no significa que esté mal. Son sospechosos habituales si coinciden con cierres, stutter, cortes de Discord/OBS o eventos GPU.";

        return new OverlayRiskReport(message, items.OrderByDescending(i => RiskOrder(i.Risk)).ThenByDescending(i => i.WorkingSetBytes).Take(25).ToList());
    }

    private static ThrottlingReport BuildThrottling(SensorSummary sensors, AuxiliaryDiagnosticsReport auxiliary)
    {
        var evidence = new List<string>();
        var limitations = new List<string>();
        var cpuTemp = MaxSensor(sensors, "Temperature", s => s.IsCpuTemperature());
        var cpuClock = MaxSensor(sensors, "Clock", s => s.IsCpu());
        var cpuLoad = MaxSensor(sensors, "Load", s => s.IsCpu());
        var gpuTemp = MaxSensor(sensors, "Temperature", s => s.IsGpuCoreTemperature());
        var gpuHotspot = MaxSensor(sensors, "Temperature", s => s.IsGpuHotspot());
        var gpuClock = MaxSensor(sensors, "Clock", s => s.IsGpu());
        var gpuLoad = MaxSensor(sensors, "Load", s => s.IsGpu());
        var gpuPower = MaxSensor(sensors, "Power", s => s.IsGpu());

        AddIf(evidence, cpuTemp is >= 95, $"CPU a {cpuTemp:0} C: compatible con limitación térmica.");
        AddIf(evidence, cpuTemp is >= 85 and < 95, $"CPU caliente ({cpuTemp:0} C): posible limitación bajo carga si se repite.");
        AddIf(evidence, gpuTemp is >= 90, $"GPU a {gpuTemp:0} C: compatible con limitación térmica/power.");
        AddIf(evidence, gpuHotspot is >= 105, $"GPU hotspot a {gpuHotspot:0} C: compatible con throttling térmico.");
        AddIf(evidence, gpuLoad is >= 90 && gpuClock is < 500, $"GPU con carga alta y reloj bajo ({gpuClock:0} MHz): posible limitación, requiere prueba bajo carga.");

        if (auxiliary.PowerCfg.Available)
        {
            if (auxiliary.PowerCfg.Message.Contains("error", StringComparison.OrdinalIgnoreCase) ||
                auxiliary.PowerCfg.Message.Contains("warning", StringComparison.OrdinalIgnoreCase) ||
                auxiliary.PowerCfg.Message.Contains("advertencia", StringComparison.OrdinalIgnoreCase))
            {
                evidence.Add("powercfg /energy generó advertencias; revisar artefacto en modo completo si afecta a rendimiento/energía.");
            }
        }
        else
        {
            limitations.Add("powercfg /energy no disponible en esta ejecución; solo se usan sensores instantáneos.");
        }

        if (!sensors.Available || sensors.Readings.Count == 0)
        {
            limitations.Add("Sensores no disponibles; no se puede estimar throttling.");
            return new ThrottlingReport(false, "No disponible", "No hay sensores suficientes para evaluar throttling.", null, null, null, null, null, null, null, null, evidence, limitations);
        }

        if (cpuTemp is null)
        {
            limitations.Add("Temperatura CPU no disponible.");
        }

        if (gpuTemp is null)
        {
            limitations.Add("Temperatura GPU no disponible.");
        }

        var state = evidence.Any(line => line.Contains("compatible", StringComparison.OrdinalIgnoreCase)) ? "Revisar" : "Sin evidencia clara";
        var message = state == "Revisar"
            ? "Hay indicios compatibles con limitación térmica/power, pero se necesita prueba bajo carga para confirmarlo."
            : "No hay evidencia de throttling en esta lectura. Si el PC estaba en reposo, no descarta throttling bajo carga.";

        return new ThrottlingReport(true, state, message, cpuTemp, cpuClock, cpuLoad, gpuTemp, gpuHotspot, gpuClock, gpuLoad, gpuPower, evidence, limitations);
    }

    private static bool HasText(EventLogReport events, params string[] tokens)
    {
        return events.Events.Any(e => tokens.Any(token =>
            e.Provider.Contains(token, StringComparison.OrdinalIgnoreCase) ||
            e.Message.Contains(token, StringComparison.OrdinalIgnoreCase) ||
            e.SuspectedArea.Contains(token, StringComparison.OrdinalIgnoreCase)));
    }

    private static string TriggerFor(DetectedAppInfo app, string category, bool gpuEvents, bool crashes, bool audioComplex, int anticheats)
    {
        if (category == "Anticheat" && anticheats >= 2) return "Varios anticheats simultáneos detectados.";
        if (category == "Anticheat" && crashes) return "Hay crashes/eventos de aplicaciones; anticheat es sospechoso habitual si coincide con el juego.";
        if (category is "Overlay" or "OC/monitorización" && gpuEvents) return "Overlay/herramienta GPU coincide con eventos GPU/driver.";
        if (category == "Audio/streaming" && audioComplex) return "Audio/streaming complejo con varios dispositivos o audio virtual.";
        if (app.WorkingSetBytes >= 1024L * 1024L * 1024L) return "RAM elevada en proceso actual.";
        return "Detectado en procesos actuales, solo informativo si no hay síntomas.";
    }

    private static string RiskFor(string category, string trigger)
    {
        if (trigger.Contains("coincide", StringComparison.OrdinalIgnoreCase) ||
            trigger.Contains("varios anticheats", StringComparison.OrdinalIgnoreCase) ||
            trigger.Contains("crashes", StringComparison.OrdinalIgnoreCase))
        {
            return "Sospechoso si coincide";
        }

        if (category is "OC/monitorización" or "Audio/streaming" || trigger.Contains("RAM elevada", StringComparison.OrdinalIgnoreCase))
        {
            return "Revisar";
        }

        return "Info";
    }

    private static int RiskOrder(string risk)
    {
        return risk switch
        {
            "Sospechoso si coincide" => 2,
            "Revisar" => 1,
            _ => 0
        };
    }

    private static string CategoryFor(string key)
    {
        return key switch
        {
            "vanguard" or "easyanticheat" or "battleye" or "faceit" => "Anticheat",
            "afterburner" or "rtss" => "OC/monitorización",
            "obs" or "streamlabs" or "xsplit" or "twitchstudio" or "streamdeck" or "elgato" or "nvidia-broadcast" or "voicemeeter" or "wavelink" or "goxlr" or "sonar" => "Audio/streaming",
            "icue" or "armoury" or "razer" or "ghub" or "steelseries" => "Periféricos/RGB",
            _ => "Overlay"
        };
    }

    private static string WhyItMatters(string category, string displayName)
    {
        return category switch
        {
            "Anticheat" => $"{displayName} trabaja a bajo nivel y puede coincidir con crashes de juegos o drivers kernel.",
            "OC/monitorización" => $"{displayName} puede inyectar overlay, medir GPU o aplicar perfiles; útil, pero sospechoso si coincide con TDR/stutter.",
            "Audio/streaming" => $"{displayName} puede tocar audio/video/captura y afectar OBS, Discord o capturadoras si hay cortes.",
            "Periféricos/RGB" => $"{displayName} gestiona periféricos; revisar si hay microcortes USB, ratón/teclado o audio.",
            "Navegador pesado" => "Navegador con mucha RAM puede competir con juegos o streaming.",
            _ => $"{displayName} es overlay/herramienta gaming; no es malo por existir, pero se revisa si coincide con síntomas."
        };
    }

    private static float? MaxSensor(SensorSummary sensors, string type, Func<SensorReading, bool> predicate)
    {
        var values = sensors.Readings
            .Where(s => s.SensorType.Equals(type, StringComparison.OrdinalIgnoreCase) && predicate(s))
            .Select(s => (float?)s.Value)
            .ToList();
        return values.Count == 0 ? null : values.Max();
    }



    private static void AddIf(List<string> target, bool condition, string value)
    {
        if (condition)
        {
            target.Add(value);
        }
    }
}
