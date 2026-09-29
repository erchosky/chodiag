using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;

namespace ChoskyDiag.Reports;

/// <summary>Secciones de equipo: discos, sensores, red y pantallas.</summary>
public sealed partial class HumanReportGenerator
{
    /// <summary>Equipo, discos, sensores, red y pantallas.</summary>
    private static void AppendHardware(StringBuilder sb, DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        sb.AppendLine("Resumen del equipo");
        sb.AppendLine($"- Equipo: {snapshot.System.MachineName}");
        sb.AppendLine($"- Windows: {snapshot.System.WindowsVersion} build {snapshot.System.WindowsBuild}");
        sb.AppendLine($"- Placa: {snapshot.BoardBios.BaseBoardManufacturer} {snapshot.BoardBios.BaseBoardModel}");
        sb.AppendLine($"- BIOS: {snapshot.BoardBios.BiosManufacturer} {snapshot.BoardBios.BiosVersion}");
        sb.AppendLine($"- Uptime: {FormatUptime(snapshot.BoardBios.Uptime)}");
        sb.AppendLine($"- CPU: {snapshot.System.CpuName}");
        sb.AppendLine($"- GPU: {(snapshot.System.GpuNames.Count == 0 ? "No disponible" : string.Join(", ", snapshot.System.GpuNames))}");
        sb.AppendLine($"- RAM total: {FormatGb(snapshot.Ram.TotalBytes)} GB");
        sb.AppendLine($"- Pantallas: {snapshot.Display.DisplayCount} detectadas");
        sb.AppendLine($"- Ejecutado como admin: {(snapshot.System.IsAdministrator ? "Sí" : "No")}");
        sb.AppendLine();

        sb.AppendLine("Discos");
        foreach (var drive in snapshot.Disks.Drives)
        {
            sb.AppendLine(drive.IsReady
                ? $"- {drive.Name} {drive.Label}: {drive.UsedPercent:0}% usado, {FormatGb(drive.FreeBytes)} GB libres de {FormatGb(drive.TotalBytes)} GB, medio {drive.MediaType}"
                : $"- {drive.Name}: no disponible");
        }

        var heavyFolders = snapshot.Disks.FolderSizes.Where(folder => folder.SizeBytes >= 20L * 1024 * 1024 * 1024).Take(12).ToList();
        if (heavyFolders.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Carpetas grandes");
            foreach (var folder in heavyFolders)
            {
                var suffix = folder.Incomplete ? " (escaneo parcial)" : string.Empty;
                sb.AppendLine($"- {folder.Name}: {FormatGb(folder.SizeBytes)} GB{suffix} - {folder.Path}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("Sensores importantes");
        var importantSensors = ReportInsights.ImportantSensors(snapshot);
        if (importantSensors.Count == 0)
        {
            sb.AppendLine("- No hay sensores importantes disponibles.");
        }
        else
        {
            foreach (var sensor in importantSensors.Take(20))
            {
                sb.AppendLine($"- {sensor.Category}: {sensor.Hardware} / {sensor.Name}: {sensor.Value:0.0} {sensor.Unit}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("Red gaming/streaming");
        sb.AppendLine($"- Network Score: {snapshot.Network.Health.Score}/100 ({snapshot.Network.Health.State})");
        sb.AppendLine($"- Diagnóstico red: {snapshot.Network.Scores.HumanDiagnosis}");
        sb.AppendLine($"- Confianza red: {snapshot.Network.Scores.Confidence}");
        sb.AppendLine($"- Latency Score: {snapshot.Network.Scores.LatencyScore}/100");
        sb.AppendLine($"- Packet Loss Score: {snapshot.Network.Scores.PacketLossScore}/100");
        sb.AppendLine($"- Jitter Score: {snapshot.Network.Scores.JitterScore}/100");
        sb.AppendLine($"- DNS Score: {snapshot.Network.Scores.DnsScore}/100");
        sb.AppendLine($"- Upload Score: {(snapshot.Network.Scores.UploadScore?.ToString() ?? "No medido")}");
        sb.AppendLine($"- Gaming Network Score: {snapshot.Network.Scores.GamingNetworkScore}/100");
        sb.AppendLine($"- Streaming Network Score: {snapshot.Network.Scores.StreamingNetworkScore}/100");
        sb.AppendLine($"- Latencia media: {snapshot.Network.AverageLatencyMs:0.0} ms");
        sb.AppendLine($"- Latencia min/max: {snapshot.Network.MinLatencyMs:0.0}/{snapshot.Network.MaxLatencyMs:0.0} ms");
        sb.AppendLine($"- Jitter aprox.: {snapshot.Network.JitterMs:0.0} ms");
        sb.AppendLine($"- Packet loss aprox.: {snapshot.Network.PacketLossPercent:0.0}%");
        sb.AppendLine($"- DNS: {snapshot.Network.DnsLookup.Message} ({snapshot.Network.DnsLookup.DurationMs:0.0} ms)");
        sb.AppendLine($"- Online speed test: {snapshot.Network.OnlineSpeedTest.Message}");
        if (snapshot.Network.OnlineSpeedTest.Executed)
        {
            sb.AppendLine($"- Download: {FormatNullable(snapshot.Network.OnlineSpeedTest.DownloadMbps)} Mbps");
            sb.AppendLine($"- Upload: {FormatNullable(snapshot.Network.OnlineSpeedTest.UploadMbps)} Mbps");
        }
        var suspiciousLink = snapshot.Network.Adapters.FirstOrDefault(adapter => adapter.LinkSpeedSuspicious);
        if (suspiciousLink is not null)
        {
            sb.AppendLine("- Ethernet Link Speed: revisar.");
            sb.AppendLine($"  - Señal exacta: {suspiciousLink.Name} negocia {FormatLinkSpeed(suspiciousLink.SpeedBitsPerSecond)}; capacidad inferida {FormatLinkSpeed(suspiciousLink.SupportedSpeedBitsPerSecond)}.");
            sb.AppendLine("  - Qué significa: el PC está conectado por cable, pero Windows negoció solo 100 Mbps. Si tu router/switch y tarjeta soportan 1Gbps o más, esto suele apuntar a cable Ethernet dañado, puerto malo, switch limitado o mala negociación.");
            sb.AppendLine("  - Qué probar: cambiar cable Ethernet; probar otro puerto del router/switch; revisar si el switch/router es Gigabit; reiniciar router/switch; revisar propiedades del adaptador solo como comprobación manual.");
            sb.AppendLine("  - Si mejora: cable, puerto, switch o negociación anterior ganan prioridad.");
            sb.AppendLine("  - Si no mejora: comprobar switch/router y propiedades del adaptador antes de sospechar de la tarjeta.");
            sb.AppendLine("  - Qué NO confirma: no confirma que la tarjeta de red esté rota.");
        }
        foreach (var reason in snapshot.Network.Health.Reasons)
        {
            sb.AppendLine($"- Motivo: {reason}");
        }
        foreach (var recommendation in snapshot.Network.Scores.Recommendations)
        {
            sb.AppendLine($"- Recomendación red: {recommendation}");
        }
        if (snapshot.Network.Adapters.Count == 0)
        {
            sb.AppendLine("- Adaptadores: no disponibles.");
        }
        else
        {
            foreach (var adapter in snapshot.Network.Adapters.Take(5))
            {
                var ips = adapter.IpAddressesMasked.Count == 0 ? "sin IP visible" : string.Join(", ", adapter.IpAddressesMasked);
                sb.AppendLine($"- Adaptador: {adapter.Name} ({adapter.AdapterType}), velocidad={FormatLinkSpeed(adapter.SpeedBitsPerSecond)}, capacidad inferida={FormatLinkSpeed(adapter.SupportedSpeedBitsPerSecond)}, DHCP={(adapter.DhcpEnabled ? "sí" : "no")}, IP={ips}, activo={(adapter.NetEnabled ? "sí" : "no")}. Lectura: {adapter.LinkSpeedDiagnosis}");
            }
        }
        sb.AppendLine($"- Gaming: {snapshot.Network.Gaming.Message}");
        if (snapshot.Network.Gaming.ExcellentFor.Count > 0)
        {
            sb.AppendLine($"- Parece adecuado para: {string.Join(", ", snapshot.Network.Gaming.ExcellentFor)}");
        }
        if (snapshot.Network.Gaming.CompatibleIssues.Count > 0)
        {
            sb.AppendLine($"- Compatible con: {string.Join(", ", snapshot.Network.Gaming.CompatibleIssues)}");
        }
        sb.AppendLine($"- Streaming: {snapshot.Network.Streaming.Message}");
        foreach (var recommendation in snapshot.Network.Streaming.Recommendations)
        {
            sb.AppendLine($"- Streaming recomendación: {recommendation}");
        }
        sb.AppendLine();

        AppendStreamingHealth(sb, result.StreamingHealth);

        sb.AppendLine("Pantallas / monitor");
        if (snapshot.Display.Displays.Count == 0)
        {
            sb.AppendLine($"- {snapshot.Display.Message}");
        }
        else
        {
            foreach (var display in snapshot.Display.Displays)
            {
                var resolution = display.ResolutionWidth is null || display.ResolutionHeight is null ? "No disponible" : $"{display.ResolutionWidth}x{display.ResolutionHeight}";
                sb.AppendLine($"- {(display.IsPrimary ? "Principal" : "Secundaria")}: {display.Name}, {resolution}, {display.RefreshRateHz?.ToString() ?? "N/D"} Hz, EDID={(display.EdidAvailable ? "sí" : "no")}. {display.Diagnosis}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("Disco y almacenamiento");
        sb.AppendLine($"- {snapshot.Disks.DiskHealth.Message}");
    }
}
