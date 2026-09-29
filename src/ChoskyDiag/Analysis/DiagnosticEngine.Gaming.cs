using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

/// <summary>Reglas de rendimiento, gaming, periféricos y casos de soporte.</summary>
public sealed partial class DiagnosticEngine
{
    private static void AnalyzePerformance(PerformanceReport performance, List<Issue> issues)
    {
        if (!performance.Available)
        {
            return;
        }

        if (performance.DetectedLaunchers.Count >= 4)
        {
            issues.Add(new Issue(
                "ISSUE_BACKGROUND_APPS_HEAVY",
                Severity.Info,
                "Varias apps abiertas",
                "Hay varios launchers/apps abiertos. Puede explicar consumo de RAM o arranque más pesado sin que el PC esté roto.",
                new Dictionary<string, string>
                {
                    ["apps"] = string.Join(", ", performance.DetectedLaunchers.Select(app => app.DisplayName))
                }));
        }

        if (performance.StartupPrograms.Count >= 12)
        {
            issues.Add(new Issue(
                "ISSUE_STARTUP_HEAVY",
                Severity.Info,
                "Muchos programas de inicio",
                $"Hay {performance.StartupPrograms.Count} programas de inicio detectados. No se cambia nada; conviene revisar si el arranque va lento.",
                new Dictionary<string, string>
                {
                    ["count"] = performance.StartupPrograms.Count.ToString()
                }));
        }
    }

    private static void AnalyzeGamingDiagnostics(GamingDiagnosticsReport gaming, List<Issue> issues)
    {
        foreach (var device in gaming.UsbFlapping.Devices)
        {
            if (device.Risk == "Sospechoso fuerte")
            {
                issues.Add(new Issue(
                    "ISSUE_USB_FLAPPING_STRONG",
                    Severity.Warning,
                    "USB/periférico reconectándose",
                    $"{device.DeviceName} aparece reconectándose varias veces ({device.Count24h} eventos en 24h). Compatible con microcortes, stutter, cortes de audio o capturadora inestable.",
                    UsbData(device)));
            }
            else if (device.Risk == "Revisar")
            {
                issues.Add(new Issue(
                    "ISSUE_USB_FLAPPING_REVIEW",
                    Severity.Info,
                    "USB/periférico a revisar",
                    $"{device.DeviceName} tiene eventos USB/PnP repetidos. No confirma causa, pero conviene cruzarlo con síntomas.",
                    UsbData(device)));
            }
        }

        foreach (var item in gaming.OverlayRisk.Items.Where(item => item.Risk == "Sospechoso si coincide").Take(6))
        {
            issues.Add(new Issue(
                item.Category == "Anticheat" ? "ISSUE_GAMING_ANTICHEAT_RISK" : "ISSUE_GAMING_OVERLAY_RISK",
                Severity.Info,
                "Overlay/Gaming Risk Radar",
                $"{item.Process}: {item.Trigger} Esto no significa que esté mal; es sospechoso habitual si coincide con crashes, stutter o eventos.",
                OverlayData(item)));
        }

        if (gaming.OverlayRisk.Items.Count(item => item.Category == "Anticheat") >= 2)
        {
            issues.Add(new Issue(
                "ISSUE_MULTIPLE_ANTICHEATS",
                Severity.Info,
                "Varios anticheats detectados",
                "Hay varios anticheats en procesos actuales. No es malo por sí solo, pero puede ser contexto útil si hay cierres raros de juegos.",
                new Dictionary<string, string>
                {
                    ["count"] = gaming.OverlayRisk.Items.Count(item => item.Category == "Anticheat").ToString()
                }));
        }

        if (gaming.Throttling.State == "Revisar")
        {
            issues.Add(new Issue(
                "ISSUE_THROTTLING_POSSIBLE",
                Severity.Warning,
                "Posible throttling",
                gaming.Throttling.Message,
                new Dictionary<string, string>
                {
                    ["cpuTemp"] = gaming.Throttling.CpuTemperatureCelsius?.ToString("0") ?? "No disponible",
                    ["gpuTemp"] = gaming.Throttling.GpuTemperatureCelsius?.ToString("0") ?? "No disponible",
                    ["evidence"] = string.Join("; ", gaming.Throttling.Evidence)
                }));
        }
    }

    private static void AnalyzeSupportCases(SupportCasesReport supportCases, List<Issue> issues)
    {
        foreach (var finding in supportCases.Findings)
        {
            var severity = finding.Severity switch
            {
                "Urgente" => Severity.Warning,
                "Revisar" => Severity.Warning,
                _ => Severity.Info
            };

            issues.Add(new Issue(
                finding.Id,
                severity,
                finding.Title,
                finding.Explanation,
                new Dictionary<string, string>
                {
                    ["category"] = finding.Category,
                    ["severity"] = finding.Severity,
                    ["evidence"] = string.Join("; ", finding.Evidence.Take(5)),
                    ["actions"] = string.Join("; ", finding.SuggestedActions.Take(5)),
                    ["notConfirmed"] = finding.NotConfirmed
                }));
        }
    }

    private static void AnalyzeGamingHardware(GamingHardwareIntelligenceReport report, List<Issue> issues)
    {
        if (report.GpuHotspotDelta.Available)
        {
            var severity = report.GpuHotspotDelta.Level switch
            {
                "Muy sospechoso" => Severity.Warning,
                "Fuerte sospecha" => Severity.Warning,
                "Sospechoso" => Severity.Info,
                "Vigilar" => Severity.Info,
                _ => Severity.Ok
            };

            issues.Add(new Issue(
                severity == Severity.Ok ? "ISSUE_GPU_HOTSPOT_DELTA_OK" : "ISSUE_GPU_HOTSPOT_DELTA_CONTEXT",
                severity,
                severity == Severity.Ok ? "Delta GPU Core/Hotspot normal" : "Delta GPU Core/Hotspot elevado",
                $"{report.GpuHotspotDelta.Explanation} Core {report.GpuHotspotDelta.CoreTemperatureCelsius:0.0} C, hotspot {report.GpuHotspotDelta.HotspotTemperatureCelsius:0.0} C, delta {report.GpuHotspotDelta.DeltaCelsius:0.0} C ({report.GpuHotspotDelta.Level}).",
                new Dictionary<string, string>
                {
                    ["coreC"] = report.GpuHotspotDelta.CoreTemperatureCelsius?.ToString("0.0") ?? "No disponible",
                    ["hotspotC"] = report.GpuHotspotDelta.HotspotTemperatureCelsius?.ToString("0.0") ?? "No disponible",
                    ["deltaC"] = report.GpuHotspotDelta.DeltaCelsius?.ToString("0.0") ?? "No disponible",
                    ["level"] = report.GpuHotspotDelta.Level,
                    ["notConfirmed"] = report.GpuHotspotDelta.NotConfirmed
                }));
        }

        if (report.HardwareAcceleration.State == "Contexto relevante" && report.HardwareAcceleration.Apps.Count > 0)
        {
            issues.Add(new Issue(
                "ISSUE_HARDWARE_ACCELERATION_CONTEXT",
                Severity.Info,
                "Apps con aceleración gráfica en contexto GPU/monitor",
                report.HardwareAcceleration.Explanation,
                new Dictionary<string, string>
                {
                    ["apps"] = string.Join(", ", report.HardwareAcceleration.Apps.Take(6).Select(app => app.Process)),
                    ["notConfirmed"] = report.HardwareAcceleration.NotConfirmed
                }));
        }

        if (report.UsbTopology.Warnings.Count > 0)
        {
            issues.Add(new Issue(
                "ISSUE_USB_TOPOLOGY_CONTEXT",
                Severity.Info,
                "Topología USB a revisar si hay cortes",
                "Hay dispositivos USB de alto tráfico compartiendo controlador. No es crítico ni afecta al score, pero ayuda si hay cortes de audio, cámara, capturadora o ratón.",
                new Dictionary<string, string>
                {
                    ["warnings"] = string.Join("; ", report.UsbTopology.Warnings.Take(4)),
                    ["notConfirmed"] = "No confirma fallo USB sin síntomas correlacionados."
                }));
        }
    }

    private static IReadOnlyDictionary<string, string> UsbData(UsbFlappingDevice device)
    {
        return new Dictionary<string, string>
        {
            ["device"] = device.DeviceName,
            ["type"] = device.DeviceType,
            ["count1h"] = device.Count1h.ToString(),
            ["count24h"] = device.Count24h.ToString(),
            ["count7d"] = device.Count7d.ToString(),
            ["risk"] = device.Risk
        };
    }

    private static IReadOnlyDictionary<string, string> OverlayData(OverlayRiskItem item)
    {
        return new Dictionary<string, string>
        {
            ["process"] = item.Process,
            ["category"] = item.Category,
            ["risk"] = item.Risk,
            ["trigger"] = item.Trigger,
            ["ramMb"] = (item.WorkingSetBytes / 1024d / 1024d).ToString("0")
        };
    }
}
