using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

/// <summary>Textos narrativos: diagnóstico, eventos, rendimiento y gaming/streaming.</summary>
public static partial class ReportInsights
{
    public static string BuildDiagnosis(DiagnosticResult result)
    {
        var parts = new List<string>();
        var codes = result.Issues.Select(i => i.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (codes.Contains("ISSUE_RAM_OK"))
        {
            parts.Add("RAM correcta");
        }

        if (codes.Contains("ISSUE_GPU_TEMP_OK"))
        {
            parts.Add("GPU en temperatura normal");
        }

        if (codes.Contains("ISSUE_NETWORK_OK"))
        {
            parts.Add("red excelente");
        }

        if (codes.Contains("ISSUE_GPU_DRIVER_RECENT"))
        {
            parts.Add("driver NVIDIA reciente");
        }

        if (codes.Contains("ISSUE_SSD_TEMP_OK"))
        {
            parts.Add("SSD con temperaturas normales");
        }

        if (codes.Contains("ISSUE_ADMIN_MODE"))
        {
            parts.Add("lectura ejecutada como admin");
        }

        var stabilityHistoryBad = result.Snapshot.Events.Summary.BugCheckCount30d > 0 ||
                                  result.Snapshot.Events.Summary.UnexpectedShutdowns30d >= 3 ||
                                  result.Snapshot.Events.Summary.KernelPower41Count30d >= 3 ||
                                  result.Snapshot.Events.Summary.EventLog6008Count30d >= 3;
        var review = ReviewIssues(result).Where(i => i.Code != "ISSUE_DISK_HEALTH_NOT_AVAILABLE").ToList();
        var diskHealthMissing = codes.Contains("ISSUE_DISK_HEALTH_NOT_AVAILABLE");
        var instant = parts.Count > 0 ? string.Join(", ", parts) : "no hay suficientes señales positivas instantáneas";
        var intro = stabilityHistoryBad
            ? $"Ahora mismo la foto instantánea muestra: {instant}. El problema principal no está en esa foto, sino en el historial: Windows registra pantallazos, apagados inesperados o reinicios sin cierre limpio."
            : parts.Count > 0
            ? $"El PC está bastante bien: {string.Join(", ", parts)}."
            : "El diagnóstico no tiene suficientes señales positivas claras, pero tampoco implica que haya cambios que hacer automáticamente.";

        var storage = review.Any(i => i.Code.Contains("DISK", StringComparison.OrdinalIgnoreCase) ||
                                      i.Code.Contains("STEAM", StringComparison.OrdinalIgnoreCase) ||
                                      i.Code.Contains("APPDATA", StringComparison.OrdinalIgnoreCase))
            ? " Lo principal a revisar es almacenamiento: disco C:, bibliotecas de juegos o carpetas de usuario pesadas."
            : string.Empty;

        var smart = diskHealthMissing
            ? " Chodiag revisa señales visibles de almacenamiento, pero no realiza lectura profunda de salud interna del disco."
            : string.Empty;

        return intro + storage + smart;
    }

    public static IReadOnlyList<string> RecentEventNarrative(EventLogReport events)
    {
        if (!events.Available)
        {
            return new[] { events.Message };
        }

        if (events.Events.Count == 0)
        {
            return new[] { "No se encontraron eventos relevantes en los últimos 7 días." };
        }

        var lines = new List<string>();
        AddWindow(lines, events, TimeSpan.FromDays(1), "Últimas 24h");
        AddWindow(lines, events, TimeSpan.FromDays(7), "Últimos 7 días");
        AddWindow(lines, events, TimeSpan.FromDays(30), "Últimos 30 días");
        return lines.Count == 0 ? new[] { "Hay eventos, pero no tienen fecha suficiente para construir una línea temporal fiable." } : lines;
    }

    public static IReadOnlyList<string> PerformanceNarrative(DiagnosticSnapshot snapshot)
    {
        var lines = new List<string>();
        var perf = snapshot.Performance;
        if (!perf.Available)
        {
            lines.Add(perf.Message);
            return lines;
        }

        if (perf.MemoryUsedPercent is >= 80)
        {
            lines.Add($"RAM usada alta: {perf.MemoryUsedPercent:0.0}%.");
        }

        if (perf.DetectedLaunchers.Count > 0)
        {
            lines.Add("Apps/launchers abiertos: " + string.Join(", ", perf.DetectedLaunchers.Select(app => app.DisplayName).Distinct()) + ".");
        }

        if (perf.StartupPrograms.Count >= 12)
        {
            lines.Add($"Hay {perf.StartupPrograms.Count} programas de inicio detectados. No se cambia nada; solo conviene revisar si el arranque va lento.");
        }

        if (perf.DefenderScanningDetected)
        {
            lines.Add("Defender parece activo/escaneando. Es compatible con picos temporales de CPU o disco.");
        }

        if (perf.WindowsUpdateActiveDetected)
        {
            lines.Add("Windows Update parece activo. Puede explicar lentitud temporal.");
        }

        if (lines.Count == 0)
        {
            lines.Add("No se ven señales claras de ralentización por procesos con la lectura disponible.");
        }

        return lines;
    }

    public static IReadOnlyList<string> GamingStreamingNarrative(DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        var lines = new List<string>();
        var codes = result.Issues.Select(issue => issue.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (codes.Contains("ISSUE_GPU_TEMP_OK"))
        {
            lines.Add("GPU OK con las temperaturas disponibles.");
        }

        if (codes.Contains("ISSUE_NETWORK_OK"))
        {
            lines.Add("Red OK en este test: sin pérdida y jitter bajo.");
        }
        else if (snapshot.Network.PacketLossPercent > 0 || snapshot.Network.JitterMs >= 30)
        {
            lines.Add("La red puede afectar gaming/streaming: revisar pérdida de paquetes, jitter, Wi-Fi/cable o router.");
        }

        if (codes.Contains("ISSUE_RAM_OK"))
        {
            lines.Add("RAM configurada correctamente según la lectura disponible.");
        }
        else if (codes.Contains("ISSUE_RAM_POSSIBLE_XMP_DISABLED"))
        {
            lines.Add("RAM/XMP: si esperabas más MHz, conviene revisar BIOS con cuidado.");
        }

        if (snapshot.Events.Summary.WHEACount30d > 0)
        {
            lines.Add("WHEA + gaming puede apuntar a posible inestabilidad hardware: RAM/XMP, CPU, PCIe, GPU o voltajes.");
        }

        if (snapshot.Events.Summary.GpuDriverEventCount30d > 0 || snapshot.Events.Events.Any(e => e.Provider.Contains("nvlddmkm", StringComparison.OrdinalIgnoreCase)))
        {
            lines.Add("Eventos GPU/nvlddmkm: posible problema de driver GPU, estabilidad gráfica, temperatura, overlay o undervolt/OC.");
        }

        if (snapshot.Events.Summary.KernelPower41Count30d > 0)
        {
            lines.Add("Kernel-Power 41: compatible con corte de energía, fuente, bloqueo duro, botón físico, protección térmica, OC/XMP inestable o reinicio forzado.");
        }

        if (snapshot.Performance.DetectedOverlaysAndAnticheats.Count > 0)
        {
            lines.Add("Overlays/anticheats/herramientas detectadas: " + string.Join(", ", snapshot.Performance.DetectedOverlaysAndAnticheats.Select(app => app.DisplayName).Distinct()) + ". Si hay crasheos o stutter, son sospechosos habituales.");
        }

        if (snapshot.Performance.DetectedLaunchers.Count > 0)
        {
            lines.Add("Launchers/apps abiertos: " + string.Join(", ", snapshot.Performance.DetectedLaunchers.Select(app => app.DisplayName).Distinct()) + ".");
        }

        if (snapshot.AuxiliaryDiagnostics.Devices.StreamingDevices.Count > 0)
        {
            lines.Add("Dispositivos de streaming/audio/video detectados: " + string.Join(", ", snapshot.AuxiliaryDiagnostics.Devices.StreamingDevices.Take(8).Select(device => device.Name)) + ".");
        }

        if (lines.Count == 0)
        {
            lines.Add("No se ven señales claras de problema gaming/streaming con los datos disponibles.");
        }

        return lines;
    }

    public static string ShutdownReading(EventSummary summary)
    {
        if (summary.UnexpectedShutdowns30d == 0 && summary.BugCheckCount30d == 0 && summary.WHEACount30d == 0)
        {
            return "Sin señales";
        }

        if (summary.BugCheckCount30d >= 2 ||
            summary.UnexpectedShutdowns30d >= 3 &&
            (summary.BugCheckCount30d > 0 || summary.WHEACount30d >= 3 || summary.DiskEventCount30d > 0))
        {
            return "Señales críticas";
        }

        return summary.UnexpectedShutdowns30d > 0 ? "Señales de apagado inesperado" : "Señales leves";
    }

    private static IReadOnlyList<string> CurrentInstantSignals(DiagnosticResult result)
    {
        var codes = result.Issues.Select(issue => issue.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var signals = new List<string>();
        if (codes.Contains("ISSUE_GPU_TEMP_OK")) signals.Add("GPU temp OK");
        if (codes.Contains("ISSUE_RAM_OK")) signals.Add("RAM OK");
        if (codes.Contains("ISSUE_NETWORK_OK")) signals.Add("red OK");
        if (codes.Contains("ISSUE_SSD_TEMP_OK")) signals.Add("SSD temp OK");
        return signals.Count == 0 ? new[] { "sin señales instantáneas concluyentes" } : signals;
    }

    public static IReadOnlyList<string> DiagnosticLayers(DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        return new[]
        {
            $"Foto actual del PC: {string.Join(", ", CurrentInstantSignals(result))}.",
            $"Historial de estabilidad: {snapshot.Events.Summary.BugCheckCount30d} BSOD, {snapshot.Events.Summary.UnexpectedShutdowns30d} apagados inesperados, {snapshot.Events.Summary.WHEACount30d} WHEA.",
            $"Almacenamiento/disco: {snapshot.Disks.DiskHealth.Message}",
            $"Gaming/streaming: {string.Join(" ", GamingStreamingNarrative(result).Take(3))}",
            $"Dispositivos/periféricos: {snapshot.AuxiliaryDiagnostics.Devices.ProblemDevices.Count} problemáticos, {snapshot.AuxiliaryDiagnostics.Devices.StreamingDevices.Count} audio/video/streaming.",
            $"Seguridad básica: Defender={snapshot.Security.DefenderStatus}, Firewall={string.Join(", ", snapshot.Security.FirewallProducts.Take(1))}.",
            $"Limitaciones: {string.Join("; ", BuildConfidence(result).Reasons.Where(reason => reason.Contains("ausente", StringComparison.OrdinalIgnoreCase) || reason.Contains("parcial", StringComparison.OrdinalIgnoreCase) || reason.Contains("no disponible", StringComparison.OrdinalIgnoreCase)))}"
        };
    }

    private static void AddWindow(List<string> lines, EventLogReport events, TimeSpan window, string label)
    {
        var since = DateTimeOffset.Now - window;
        var relevant = events.Events
            .Where(item => item.LastSeen is not null && item.LastSeen.Value >= since)
            .OrderByDescending(item => item.Count)
            .ThenByDescending(item => item.LastSeen)
            .Take(5)
            .ToList();

        if (relevant.Count == 0)
        {
            return;
        }

        var summary = string.Join("; ", relevant.Select(item => $"{item.Category} {item.Count}x: {item.Recommendation}"));
        lines.Add($"{label}: {summary}");
    }
}
