using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;


namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private static void AppendTechnicalDetails(StringBuilder sb, DiagnosticResult result, ExecutionContextInfo context)
    {
        var snapshot = result.Snapshot;
        sb.AppendLine("<h3>Sistema</h3><table><tr><th>Campo</th><th>Valor</th></tr>");
        Row(sb, "Versión", context.Version);
        Row(sb, "Windows", $"{snapshot.System.WindowsVersion} build {snapshot.System.WindowsBuild}");
        Row(sb, "Placa base", $"{snapshot.BoardBios.BaseBoardManufacturer} {snapshot.BoardBios.BaseBoardModel}");
        Row(sb, "BIOS", $"{snapshot.BoardBios.BiosManufacturer} {snapshot.BoardBios.BiosVersion} {snapshot.BoardBios.BiosDate:yyyy-MM-dd}");
        Row(sb, "CPU", snapshot.System.CpuName);
        Row(sb, "GPU", snapshot.System.GpuNames.Count == 0 ? "No disponible" : string.Join(", ", snapshot.System.GpuNames));
        Row(sb, "RAM", $"{FormatGb(snapshot.Ram.TotalBytes)} GB");
        Row(sb, "Admin", snapshot.System.IsAdministrator ? "Sí" : "No");
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>RAM</h3><table><tr><th>Banco</th><th>Fabricante</th><th>Capacidad</th><th>Speed</th><th>Configured</th><th>Tipo</th></tr>");
        if (snapshot.Ram.Modules.Count == 0) EmptyRow(sb, 6);
        foreach (var module in snapshot.Ram.Modules)
        {
            sb.AppendLine($"<tr><td>{H(module.BankLabel)}</td><td>{H(module.Manufacturer)}</td><td>{FormatGb(module.CapacityBytes)} GB</td><td>{module.SpeedMhz}</td><td>{module.ConfiguredClockSpeedMhz}</td><td>{H(module.MemoryType)}</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Discos</h3><table><tr><th>Unidad</th><th>Etiqueta</th><th>Formato</th><th>Tipo</th><th>Medio</th><th>Uso</th><th>Libre</th><th>Total</th></tr>");
        foreach (var drive in snapshot.Disks.Drives)
        {
            sb.AppendLine(drive.IsReady
                ? $"<tr><td>{H(drive.Name)}</td><td>{H(drive.Label)}</td><td>{H(drive.DriveFormat)}</td><td>{H(drive.DriveType)}</td><td>{H(drive.MediaType)}</td><td>{drive.UsedPercent:0.0}%</td><td>{FormatGb(drive.FreeBytes)} GB</td><td>{FormatGb(drive.TotalBytes)} GB</td></tr>"
                : $"<tr><td>{H(drive.Name)}</td><td colspan=\"7\">No disponible</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Sensores importantes</h3><table><tr><th>Categoría</th><th>Hardware</th><th>Sensor</th><th>Tipo</th><th>Valor</th></tr>");
        var sensors = ReportInsights.ImportantSensors(snapshot);
        if (sensors.Count == 0) EmptyRow(sb, 5);
        foreach (var sensor in sensors)
        {
            sb.AppendLine($"<tr><td>{H(sensor.Category)}</td><td>{H(sensor.Hardware)}</td><td>{H(sensor.Name)}</td><td>{H(sensor.SensorType)}</td><td>{sensor.Value:0.0} {H(sensor.Unit)}</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Pantallas</h3><table><tr><th>Monitor</th><th>Rol</th><th>Resolución</th><th>Hz actual</th><th>Máximo detectado</th><th>Diagnóstico</th></tr>");
        if (snapshot.Display.Displays.Count == 0) EmptyRow(sb, 6, snapshot.Display.Message);
        foreach (var display in snapshot.Display.Displays)
        {
            var resolution = display.ResolutionWidth is null || display.ResolutionHeight is null ? "No disponible" : $"{display.ResolutionWidth}x{display.ResolutionHeight}";
            sb.AppendLine($"<tr><td>{H(display.Name)}</td><td>{(display.IsPrimary ? "Principal" : "Secundario")}</td><td>{H(resolution)}</td><td>{display.RefreshRateHz?.ToString() ?? "N/D"}</td><td>{display.MaxDetectedRefreshRateHz?.ToString() ?? "N/D"}</td><td>{H(display.Diagnosis)}</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Eventos técnicos</h3><table><tr><th>Categoría</th><th>Count</th><th>Log</th><th>Provider</th><th>ID</th><th>Último</th><th>Lectura</th></tr>");
        if (snapshot.Events.Events.Count == 0) EmptyRow(sb, 7, snapshot.Events.Message);
        foreach (var item in snapshot.Events.Events.Take(60))
        {
            sb.AppendLine($"<tr><td>{H(item.Category)}</td><td>{item.Count}</td><td>{H(item.Log)}</td><td>{H(item.Provider)}</td><td>{item.EventId}</td><td>{item.LastSeen:yyyy-MM-dd HH:mm}</td><td>{H(item.Recommendation)}</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Procesos y dispositivos</h3><table><tr><th>Tipo</th><th>Nombre</th><th>Detalle</th></tr>");
        foreach (var process in snapshot.Performance.TopMemoryProcesses.Take(15))
        {
            sb.AppendLine($"<tr><td>Proceso RAM</td><td>{H(process.Name)}</td><td>{FormatMb(process.WorkingSetBytes)} MB · PID {process.ProcessId}</td></tr>");
        }
        foreach (var device in snapshot.AuxiliaryDiagnostics.Devices.ProblemDevices.Take(15))
        {
            sb.AppendLine($"<tr><td>Dispositivo</td><td>{H(device.Name)}</td><td>{H(device.Status)} · error {device.ConfigManagerErrorCode?.ToString() ?? "N/D"}</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Seguridad y auxiliares</h3><table><tr><th>Módulo</th><th>Estado</th><th>Detalle</th></tr>");
        Row(sb, "Antivirus", snapshot.Security.AntivirusProducts.Count == 0 ? "No disponible" : string.Join(", ", snapshot.Security.AntivirusProducts), snapshot.Security.DefenderStatus);
        Row(sb, "Firewall", snapshot.Security.FirewallProducts.Count == 0 ? "No disponible" : string.Join(", ", snapshot.Security.FirewallProducts), snapshot.Security.UacStatus);
        Row(sb, "dxdiag", snapshot.AuxiliaryDiagnostics.DxDiag.Message, snapshot.AuxiliaryDiagnostics.DxDiag.Summary);
        Row(sb, "msinfo", snapshot.AuxiliaryDiagnostics.MsInfo.Message, snapshot.AuxiliaryDiagnostics.MsInfo.Summary);
        Row(sb, "powercfg /energy", snapshot.AuxiliaryDiagnostics.PowerCfg.Message, snapshot.AuxiliaryDiagnostics.PowerCfg.EnergyReportPath);
        Row(sb, "batteryreport", snapshot.AuxiliaryDiagnostics.Battery.Message, snapshot.AuxiliaryDiagnostics.Battery.ReportPath);
        sb.AppendLine("</table>");
    }

    private static void AppendTechnicalEvidence(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        sb.AppendLine("<h2>Evidencias técnicas importantes</h2>");
        sb.AppendLine("<section class=\"twocol\">");
        sb.AppendLine("<div class=\"card\"><strong>Resumen dxdiag</strong>");
        sb.AppendLine($"<p>{H(snapshot.AuxiliaryDiagnostics.DxDiag.Summary)}</p>");
        if (!snapshot.AuxiliaryDiagnostics.DxDiag.Available)
        {
            sb.AppendLine("<p class=\"small\">dxdiag no pudo completarse o fue omitido por modo/privacidad.</p>");
        }
        if (snapshot.AuxiliaryDiagnostics.DxDiag.Details.Problems.Count == 0 && snapshot.AuxiliaryDiagnostics.DxDiag.Available)
        {
            sb.AppendLine("<p>dxdiag no muestra problemas evidentes.</p>");
        }
        sb.AppendLine("</div>");
        sb.AppendLine("<div class=\"card\"><strong>Resumen msinfo</strong>");
        sb.AppendLine($"<p>{H(snapshot.AuxiliaryDiagnostics.MsInfo.Summary)}</p>");
        if (!snapshot.AuxiliaryDiagnostics.MsInfo.Available)
        {
            sb.AppendLine("<p class=\"small\">msinfo no pudo completarse o fue omitido por modo/privacidad.</p>");
        }
        sb.AppendLine("</div>");
        sb.AppendLine("</section>");

        sb.AppendLine("<section class=\"grid\">");
        Card(sb, "dxdiag GPU", snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus.Count == 0 ? "No disponible" : snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus[0].Name);
        Card(sb, "DirectX", snapshot.AuxiliaryDiagnostics.DxDiag.Details.DirectXVersion);
        Card(sb, "Sonido dxdiag", snapshot.AuxiliaryDiagnostics.DxDiag.Details.SoundDevices.Count.ToString());
        Card(sb, "Captura/video dxdiag", snapshot.AuxiliaryDiagnostics.DxDiag.Details.CaptureDevices.Count.ToString());
        Card(sb, "msinfo problem devices", snapshot.AuxiliaryDiagnostics.MsInfo.Details.ProblemDevices.Count.ToString());
        Card(sb, "App crashes", snapshot.Events.Evidence.ApplicationCrashes.Sum(item => item.Count).ToString());
        Card(sb, "Driver GPU", snapshot.Drivers.GpuDrivers.Count == 0 ? "No disponible" : string.Join(", ", snapshot.Drivers.GpuDrivers.Select(d => $"{d.Name} {d.DriverVersion}").Take(2)));
        Card(sb, "Red", $"{snapshot.Network.Health.Score}/100 {snapshot.Network.Health.State}");
        Card(sb, "Almacenamiento", snapshot.Disks.Drives.FirstOrDefault(d => d.IsReady && d.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) is { } c ? $"C: {c.UsedPercent:0}% usado" : "No disponible");
        Card(sb, "Dispositivos", $"{snapshot.AuxiliaryDiagnostics.Devices.ProblemDevices.Count} con warning/error PnP");
        sb.AppendLine("</section>");

        sb.AppendLine("<h3>Eventos que importan</h3>");
        AppendEvidenceTable(sb, snapshot.Events.Evidence.Important, "No hay eventos importantes destacados.");
        sb.AppendLine("<details><summary>Eventos que probablemente son ruido</summary>");
        AppendEvidenceTable(sb, snapshot.Events.Evidence.Noise, "No hay ruido destacado.");
        sb.AppendLine("</details>");
        sb.AppendLine("<details><summary>Eventos que requieren contexto</summary>");
        AppendEvidenceTable(sb, snapshot.Events.Evidence.NeedsContext, "No hay eventos contextuales destacados.");
        sb.AppendLine("</details>");

        sb.AppendLine("<details open><summary>Application crashes</summary>");
        sb.AppendLine("<table><tr><th>Exe</th><th>Módulo</th><th>Excepción</th><th>Count</th><th>Último</th><th>Mensaje corto</th></tr>");
        if (snapshot.Events.Evidence.ApplicationCrashes.Count == 0)
        {
            EmptyRow(sb, 6, "No hay crashes de aplicación agrupados en los eventos leídos.");
        }
        foreach (var crash in snapshot.Events.Evidence.ApplicationCrashes.Take(12))
        {
            sb.AppendLine($"<tr><td>{H(crash.Executable)} {CopyButton(crash.Executable)}</td><td>{H(crash.Module)} {CopyButton(crash.Module)}</td><td>{H(crash.ExceptionCode)} {CopyButton(crash.ExceptionCode)}</td><td>{crash.Count}</td><td>{crash.LastSeen:yyyy-MM-dd HH:mm}</td><td>{H(crash.ShortMessage)}</td></tr>");
        }
        sb.AppendLine("</table>");
        sb.AppendLine("</details>");

        if (snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus.Count > 0)
        {
            sb.AppendLine("<details><summary>GPU según dxdiag</summary>");
            sb.AppendLine("<table><tr><th>GPU</th><th>Driver</th><th>Fecha driver</th></tr>");
            foreach (var gpu in snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus.Take(6))
            {
                sb.AppendLine($"<tr><td>{H(gpu.Name)} {CopyButton(gpu.Name)}</td><td>{H(gpu.DriverVersion)} {CopyButton(gpu.DriverVersion)}</td><td>{H(gpu.DriverDate)} {CopyButton(gpu.DriverDate)}</td></tr>");
            }
            sb.AppendLine("</table>");
            sb.AppendLine("</details>");
        }
    }

    private static void AppendEvidenceTable(StringBuilder sb, IReadOnlyList<EventEvidenceGroup> groups, string emptyMessage)
    {
        sb.AppendLine("<table><tr><th>Grupo</th><th>Importancia</th><th>Count</th><th>Primero</th><th>Último</th><th>Provider</th><th>ID</th><th>Mensaje</th><th>Lectura</th></tr>");
        if (groups.Count == 0)
        {
            EmptyRow(sb, 9, emptyMessage);
        }
        foreach (var item in groups.Take(16))
        {
            sb.AppendLine($"<tr><td>{H(item.GroupName)}</td><td>{H(item.Importance)}</td><td>{item.Count}</td><td>{item.FirstSeen:yyyy-MM-dd HH:mm}</td><td>{item.LastSeen:yyyy-MM-dd HH:mm}</td><td>{H(item.Provider)}</td><td>{item.EventId}</td><td>{H(item.ShortMessage)}</td><td>{H(item.Recommendation)}</td></tr>");
        }
        sb.AppendLine("</table>");
    }

    private static void AppendDiskEventDetails(StringBuilder sb, EventLogReport events)
    {
        var diskEvents = events.Events
            .Where(e => e.Category == "Disk")
            .OrderByDescending(e => e.Count)
            .ThenByDescending(e => e.LastSeen)
            .Take(12)
            .ToList();

        sb.AppendLine("<h2>Eventos Disk/storage detallados</h2>");
        if (diskEvents.Count == 0)
        {
            sb.AppendLine("<div class=\"card\"><p>No hay eventos Disk/Ntfs/storage reales clasificados con las reglas actuales.</p></div>");
            return;
        }

        sb.AppendLine("<table><tr><th>Proveedor</th><th>ID</th><th>Count</th><th>Última fecha</th><th>Severidad</th><th>Categoría</th><th>Mensaje corto</th></tr>");
        foreach (var item in diskEvents)
        {
            sb.AppendLine($"<tr><td>{H(item.Provider)}</td><td>{item.EventId}</td><td>{item.Count}</td><td>{FormatDate(item.LastSeen)}</td><td>{H(item.Level)}</td><td>{H(item.Category)}</td><td>{H(Short(item.Message, 180))}</td></tr>");
        }
        sb.AppendLine("</table>");
    }

}
