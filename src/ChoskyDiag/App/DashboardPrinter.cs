using ChoskyDiag.Analysis;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;

namespace ChoskyDiag.App;

public sealed class DashboardPrinter
{
    private readonly TemplateRenderer _renderer;

    public DashboardPrinter(TemplateRenderer renderer)
    {
        _renderer = renderer;
    }

    public void Print(DiagnosticResult result, PersonalityMode mode)
    {
        var snapshot = result.Snapshot;
        Console.WriteLine($"Resumen de {AppInfo.ProductName} {AppInfo.Version}");
        Console.WriteLine("=======================");
        Console.WriteLine("La app analiza y recomienda. No borra, no repara, no instala y no toca el registro.");
        Console.WriteLine();
        Console.WriteLine($"Estado general: {FormatSeverity(result.OverallSeverity)}");
        Console.WriteLine($"Score: {result.Score}/100 ({result.ScoreLabel})");
        Console.WriteLine($"Equipo: {snapshot.System.MachineName}");
        Console.WriteLine($"Windows: {snapshot.System.WindowsVersion} build {snapshot.System.WindowsBuild}");
        Console.WriteLine($"CPU: {snapshot.System.CpuName}");
        Console.WriteLine($"GPU: {(snapshot.System.GpuNames.Count == 0 ? "No disponible" : string.Join(", ", snapshot.System.GpuNames))}");
        Console.WriteLine($"RAM total: {FormatGb(snapshot.Ram.TotalBytes)} GB");
        var primaryDisplay = snapshot.Display.Displays.FirstOrDefault(display => display.IsPrimary);
        Console.WriteLine($"Monitor: {(primaryDisplay is null ? snapshot.Display.Message : $"{primaryDisplay.Name} {primaryDisplay.RefreshRateHz?.ToString() ?? "N/D"} Hz")}");
        Console.WriteLine($"Admin: {(snapshot.System.IsAdministrator ? "Sí" : "No")}");
        Console.WriteLine();
        Console.WriteLine("Discos:");
        foreach (var drive in snapshot.Disks.Drives)
        {
            Console.WriteLine(drive.IsReady
                ? $"  {drive.Name} {drive.Label} - {drive.UsedPercent:0}% usado, {FormatGb(drive.FreeBytes)} GB libres"
                : $"  {drive.Name} - No disponible");
        }

        Console.WriteLine();
        Console.WriteLine($"Sensores: {snapshot.Sensors.Message}");
        Console.WriteLine($"Disco: {snapshot.Disks.DiskHealth.Message}");
        Console.WriteLine($"Red: score {snapshot.Network.Health.Score}/100 ({snapshot.Network.Health.State}), ping {snapshot.Network.AverageLatencyMs:0.0} ms, jitter {snapshot.Network.JitterMs:0.0} ms, loss {snapshot.Network.PacketLossPercent:0.0}%");
        Console.WriteLine($"Streaming: {result.StreamingHealth.GeneralScore}/100 ({result.StreamingHealth.GeneralState}), recomendado {result.StreamingHealth.RecommendedSetup.Resolution} con {result.StreamingHealth.RecommendedSetup.Encoder}");
        Console.WriteLine($"Eventos 7 días: {snapshot.Events.CriticalLast7Days} críticos, {snapshot.Events.ErrorsLast7Days} errores");
        Console.WriteLine($"Apagados/reinicios 30 días: {snapshot.Events.Summary.UnexpectedShutdowns30d} (Kernel-Power 41={snapshot.Events.Summary.KernelPower41Count30d}, EventLog 6008={snapshot.Events.Summary.EventLog6008Count30d})");
        Console.WriteLine($"Apps detectadas: {(snapshot.Performance.DetectedLaunchers.Count == 0 ? "No destacadas" : string.Join(", ", snapshot.Performance.DetectedLaunchers.Select(app => app.DisplayName)))}");
        Console.WriteLine();
        Console.WriteLine("Problemas priorizados:");
        foreach (var issue in result.Issues)
        {
            Console.WriteLine($"  [{FormatSeverity(issue.Severity)}] {_renderer.Render(issue, mode)}");
        }

        Console.WriteLine();
    }

}
