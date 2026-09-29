using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class GamingHardwareIntelligenceCollector
{
    private readonly SimpleLogger _logger;

    public GamingHardwareIntelligenceCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public GamingHardwareIntelligenceReport Collect(SensorSummary sensors, PerformanceReport performance, EventLogReport events, DisplayReport display)
    {
        return new GamingHardwareIntelligenceReport(
            BuildGpuHotspotDelta(sensors),
            BuildHardwareAcceleration(performance, events, display),
            BuildUsbTopology());
    }

    private static GpuHotspotDeltaReport BuildGpuHotspotDelta(SensorSummary sensors)
    {
        var core = sensors.Readings
            .Where(s => s.IsGpuCoreTemperature() &&
                        (s.Name.Contains("core", StringComparison.OrdinalIgnoreCase) ||
                         s.Name.Contains("gpu", StringComparison.OrdinalIgnoreCase)))
            .Select(s => (float?)s.Value)
            .Max();
        var hotspot = sensors.Readings
            .Where(s => s.IsTemperature() && s.IsGpuHotspot())
            .Select(s => (float?)s.Value)
            .Max();

        if (core is null || hotspot is null)
        {
            return new GpuHotspotDeltaReport(
                false,
                core,
                hotspot,
                null,
                "No disponible",
                "No se pudo calcular delta GPU Core/Hotspot porque falta alguno de los sensores.",
                Array.Empty<string>(),
                Array.Empty<string>(),
                "No descarta problemas térmicos bajo carga.");
        }

        var delta = hotspot.Value - core.Value;
        var level = delta switch
        {
            < 15 => "Normal",
            < 20 => "Vigilar",
            < 25 => "Sospechoso",
            < 30 => "Fuerte sospecha",
            _ => "Muy sospechoso"
        };

        return new GpuHotspotDeltaReport(
            true,
            core,
            hotspot,
            delta,
            level,
            level == "Normal"
                ? "La diferencia entre GPU Core y Hotspot está dentro de un margen normal en esta lectura."
                : "Existe una diferencia anormalmente alta entre la temperatura general de la GPU y el punto más caliente del chip.",
            level == "Normal"
                ? Array.Empty<string>()
                : new[] { "pasta térmica degradada", "pump-out", "presión irregular del disipador", "envejecimiento térmico", "hotspot localizado" },
            level == "Normal"
                ? Array.Empty<string>()
                : new[] { "Revisar temperaturas bajo carga.", "Revisar ventilación.", "Si la gráfica es antigua, considerar mantenimiento térmico." },
            "No confirma daño físico ni avería de GPU por sí solo.");
    }

    private static HardwareAccelerationReport BuildHardwareAcceleration(PerformanceReport performance, EventLogReport events, DisplayReport display)
    {
        var definitions = new (string Key, string Display, string Category, string[] Names)[]
        {
            ("chrome", "Chrome", "Navegador", new[] { "chrome" }),
            ("edge", "Edge", "Navegador", new[] { "msedge" }),
            ("discord", "Discord", "Chat/overlay", new[] { "discord" }),
            ("opera", "Opera", "Navegador", new[] { "opera", "opera_gx" }),
            ("brave", "Brave", "Navegador", new[] { "brave" }),
            ("obs", "OBS", "Captura/streaming", new[] { "obs64", "obs" }),
            ("streamlabs", "Streamlabs", "Captura/streaming", new[] { "streamlabs", "streamlabs obs" })
        };

        var source = performance.TopMemoryProcesses
            .Concat(performance.TopCpuProcesses)
            .GroupBy(p => new { p.Name, p.ProcessId })
            .Select(g => g.First())
            .ToList();
        var apps = new List<HardwareAccelerationApp>();
        foreach (var definition in definitions)
        {
            var matches = source
                .Where(p => definition.Names.Any(name => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (matches.Count == 0)
            {
                continue;
            }

            apps.Add(new HardwareAccelerationApp(
                definition.Display,
                definition.Category,
                matches.Count,
                matches.Sum(p => p.WorkingSetBytes),
                $"{definition.Display} puede usar aceleración gráfica por hardware y aparecer en diagnósticos con microstutters, conflictos multi-monitor o problemas de captura."));
        }

        foreach (var detected in performance.DetectedLaunchers.Concat(performance.DetectedOverlaysAndAnticheats))
        {
            var definition = definitions.FirstOrDefault(item => item.Key.Equals(detected.Key, StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrWhiteSpace(definition.Key) ||
                apps.Any(app => app.Process.Equals(definition.Display, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            apps.Add(new HardwareAccelerationApp(
                definition.Display,
                definition.Category,
                detected.ProcessCount,
                detected.WorkingSetBytes,
                $"{definition.Display} puede usar aceleración gráfica por hardware y aparecer en diagnósticos con microstutters, conflictos multi-monitor o problemas de captura."));
        }

        var gpuSignals = events.Summary.GpuDriverEventCount30d > 0 ||
                         events.Events.Any(e => e.Category is "GPU/Driver" or "GPU/Driver TDR") ||
                         display.Displays.Count(d => d.IsActive) >= 2;
        var state = apps.Count == 0
            ? "Sin apps destacadas"
            : gpuSignals
                ? "Contexto relevante"
                : "Informativo";
        return new HardwareAccelerationReport(
            apps.OrderByDescending(a => a.WorkingSetBytes).ToList(),
            state,
            apps.Count == 0
                ? "No se detectan apps típicas de aceleración gráfica en los procesos destacados."
                : "Estas aplicaciones utilizan o suelen utilizar aceleración gráfica por hardware. No se puede confirmar que sean la causa.",
            apps.Count == 0
                ? Array.Empty<string>()
                : new[] { "Probar temporalmente sin ellas.", "Desactivar aceleración por hardware para descartar.", "Cerrar overlays innecesarios." },
            "No demuestra que Discord/Chrome/OBS sean culpables.");
    }

    private UsbTopologyReport BuildUsbTopology()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new UsbTopologyReport(false, "Topología USB solo disponible en Windows.", Array.Empty<UsbControllerTopology>(), Array.Empty<string>());
        }

        try
        {
            var controllers = new List<UsbControllerTopology>();
            foreach (var controller in Wmi.Query("SELECT DeviceID, Name FROM Win32_USBController", _logger).Take(16))
            {
                var controllerId = controller.StringValue("DeviceID");
                var controllerName = controller.StringValue("Name");
                if (string.IsNullOrWhiteSpace(controllerId))
                {
                    continue;
                }

                var escaped = controllerId.Replace("\\", "\\\\").Replace("\"", "\\\"");
                var devices = new List<UsbTopologyDevice>();
                foreach (var assoc in Wmi.Query($"ASSOCIATORS OF {{Win32_USBController.DeviceID=\"{escaped}\"}} WHERE AssocClass=Win32_USBControllerDevice", _logger).Take(60))
                {
                    var name = assoc.StringValue("Name");
                    if (string.IsNullOrWhiteSpace(name) || name.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    devices.Add(new UsbTopologyDevice(
                        name,
                        UsbCategory(name, assoc.StringValue("PNPClass")),
                        assoc.StringValue("Status")));
                }

                controllers.Add(new UsbControllerTopology(
                    controllerName,
                    devices.Count,
                    devices.Count(d => IsHighTrafficUsb(d.Category)),
                    devices.OrderByDescending(d => IsHighTrafficUsb(d.Category)).ThenBy(d => d.Name).Take(18).ToList()));
            }

            var warnings = controllers
                .Where(c => c.HighTrafficDeviceCount >= 2)
                .Select(c => $"Varios dispositivos de alto tráfico comparten controlador USB: {c.Controller}.")
                .ToList();
            return new UsbTopologyReport(
                true,
                controllers.Count == 0 ? "No se pudo construir topología USB por WMI." : "Topología USB leída en modo solo lectura.",
                controllers,
                warnings);
        }
        catch (Exception ex)
        {
            _logger.Warn("USB topology collection failed.", ex);
            return new UsbTopologyReport(false, "Topología USB no disponible. La app continúa sin romperse.", Array.Empty<UsbControllerTopology>(), Array.Empty<string>());
        }
    }

    private static string UsbCategory(string name, string pnpClass)
    {
        var text = $"{name} {pnpClass}".ToLowerInvariant();
        if (text.Contains("capture") || text.Contains("elgato") || text.Contains("cam link")) return "Capturadora";
        if (text.Contains("camera") || text.Contains("webcam") || text.Contains("video")) return "Cámara";
        if (text.Contains("audio") || text.Contains("dac") || text.Contains("microphone") || text.Contains("headset")) return "Audio USB";
        if (text.Contains("mouse")) return "Ratón";
        if (text.Contains("keyboard")) return "Teclado";
        if (text.Contains("hub")) return "Hub";
        return string.IsNullOrWhiteSpace(pnpClass) || pnpClass == "No disponible" ? "USB" : pnpClass;
    }

    private static bool IsHighTrafficUsb(string category)
    {
        return category is "Capturadora" or "Cámara" or "Audio USB" or "Ratón";
    }


}
