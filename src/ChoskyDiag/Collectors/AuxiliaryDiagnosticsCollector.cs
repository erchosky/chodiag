using System.Diagnostics;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed partial class AuxiliaryDiagnosticsCollector
{
    private readonly SimpleLogger _logger;

    public AuxiliaryDiagnosticsCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public async Task<AuxiliaryDiagnosticsReport> CollectAsync(string reportsDirectory, bool supportPack, bool fullPrivateData, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(reportsDirectory);
        _logger.Info("AUX_START");
        var includeExternalArtifacts = supportPack && fullPrivateData;
        var skipMessage = supportPack
            ? "omitido por privacidad en modo enmascarado. Usa --support-pack --full-private-data si necesitas incluir artefactos externos brutos."
            : "omitido en ejecución normal para no bloquear. Usa --support-pack --full-private-data si lo necesitas.";

        var dxdiag = includeExternalArtifacts
            ? await CollectDxDiagSafeAsync(reportsDirectory, cancellationToken)
            : new DxDiagReport(false, $"dxdiag {skipMessage}", Path.Combine(reportsDirectory, "dxdiag.txt"), false, "Omitido", EmptyDxDiagSummary());
        var msInfo = includeExternalArtifacts
            ? await CollectMsInfoSafeAsync(reportsDirectory, cancellationToken)
            : new MsInfoReport(false, $"msinfo {skipMessage}", Path.Combine(reportsDirectory, "msinfo32.txt"), false, "Omitido", EmptyMsInfoSummary());
        var power = includeExternalArtifacts
            ? await CollectPowerCfgSafeAsync(reportsDirectory, cancellationToken)
            : new PowerCfgReport(false, $"powercfg /energy {skipMessage}", Path.Combine(reportsDirectory, "powercfg-energy.html"), false);
        var battery = includeExternalArtifacts
            ? await CollectBatterySafeAsync(reportsDirectory, cancellationToken)
            : new BatteryReport(false, $"batteryreport {skipMessage}", false, Path.Combine(reportsDirectory, "battery-report.html"));
        var reliability = CollectReliability();
        var minidumps = CollectMinidumps();
        var devices = CollectDevices();
        _logger.Info("AUX_FINISHED");
        return new AuxiliaryDiagnosticsReport(dxdiag, msInfo, power, battery, reliability, minidumps, devices);
    }

    private async Task<DxDiagReport> CollectDxDiagSafeAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        _logger.Info("AUX_DXDIAG_START");
        try
        {
            var report = await CollectDxDiagAsync(reportsDirectory, cancellationToken);
            LogAuxResult("AUX_DXDIAG", report.Available, report.TimedOut, report.Message);
            return report;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn("AUX_DXDIAG_FAILED", ex);
            return new DxDiagReport(false, "dxdiag falló y se omitió; el diagnóstico continúa.", Path.Combine(reportsDirectory, "dxdiag.txt"), false, "dxdiag no pudo completarse.", EmptyDxDiagSummary("dxdiag falló."));
        }
    }

    private async Task<MsInfoReport> CollectMsInfoSafeAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        _logger.Info("AUX_MSINFO_START");
        try
        {
            var report = await CollectMsInfoAsync(reportsDirectory, cancellationToken);
            LogAuxResult("AUX_MSINFO", report.Available, report.TimedOut, report.Message);
            return report;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn("AUX_MSINFO_FAILED", ex);
            return new MsInfoReport(false, "msinfo falló y se omitió; el diagnóstico continúa.", Path.Combine(reportsDirectory, "msinfo32.txt"), false, "msinfo no pudo completarse.", EmptyMsInfoSummary("msinfo falló."));
        }
    }

    private async Task<PowerCfgReport> CollectPowerCfgSafeAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        _logger.Info("AUX_POWERCFG_START");
        try
        {
            var report = await CollectPowerCfgAsync(reportsDirectory, cancellationToken);
            LogAuxResult("AUX_POWERCFG", report.Available, report.EnergyTimedOut, report.Message);
            return report;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn("AUX_POWERCFG_FAILED", ex);
            return new PowerCfgReport(false, "powercfg /energy falló y se omitió; el diagnóstico continúa.", Path.Combine(reportsDirectory, "powercfg-energy.html"), false);
        }
    }

    private async Task<BatteryReport> CollectBatterySafeAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        _logger.Info("AUX_BATTERY_START");
        try
        {
            var report = await CollectBatteryAsync(reportsDirectory, cancellationToken);
            var timedOut = report.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
                           report.Message.Contains("agotó", StringComparison.OrdinalIgnoreCase);
            LogAuxResult("AUX_BATTERY", report.Available || !report.BatteryDetected, timedOut, report.Message);
            return report;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn("AUX_BATTERY_FAILED", ex);
            return new BatteryReport(false, "batteryreport falló y se omitió; el diagnóstico continúa.", false, Path.Combine(reportsDirectory, "battery-report.html"));
        }
    }

    private void LogAuxResult(string prefix, bool available, bool timedOut, string message)
    {
        if (timedOut)
        {
            _logger.Warn($"{prefix}_TIMEOUT {message}");
        }
        else if (available)
        {
            _logger.Info($"{prefix}_OK {message}");
        }
        else
        {
            _logger.Warn($"{prefix}_FAILED {message}");
        }
    }

    private async Task<DxDiagReport> CollectDxDiagAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return new DxDiagReport(false, "dxdiag solo disponible en Windows.", string.Empty, false, "No disponible", EmptyDxDiagSummary());
        }

        var path = Path.Combine(reportsDirectory, "dxdiag.txt");
        var result = await RunToolAsync("dxdiag.exe", $"/t \"{path}\"", path, TimeSpan.FromSeconds(30), cancellationToken);
        if (result.TimedOut)
        {
            return new DxDiagReport(false, "dxdiag tardó demasiado y se omitió.", path, true, "dxdiag no pudo completarse.", EmptyDxDiagSummary("dxdiag no pudo completarse."));
        }

        if (!File.Exists(path))
        {
            return new DxDiagReport(false, "dxdiag no generó informe.", path, false, result.Message, EmptyDxDiagSummary("dxdiag no generó informe."));
        }

        var details = ParseDxDiag(path);
        return new DxDiagReport(true, "dxdiag generado en modo lectura.", path, false, BuildDxDiagSummary(details), details);
    }

    private async Task<MsInfoReport> CollectMsInfoAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return new MsInfoReport(false, "msinfo solo disponible en Windows.", string.Empty, false, "No disponible", EmptyMsInfoSummary());
        }

        var path = Path.Combine(reportsDirectory, "msinfo32.txt");
        var result = await RunToolAsync("msinfo32.exe", $"/report \"{path}\"", path, TimeSpan.FromSeconds(75), cancellationToken);
        if (result.TimedOut)
        {
            return new MsInfoReport(false, "msinfo tardó demasiado y se omitió.", path, true, "msinfo no pudo completarse.", EmptyMsInfoSummary("msinfo no pudo completarse."));
        }

        if (!File.Exists(path))
        {
            return new MsInfoReport(false, "msinfo no generó informe legible.", path, false, result.Message, EmptyMsInfoSummary("msinfo no generó informe legible."));
        }

        var details = ParseMsInfo(path);
        return new MsInfoReport(true, "msinfo generado en modo lectura.", path, false, BuildMsInfoSummary(details), details);
    }

    private async Task<PowerCfgReport> CollectPowerCfgAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return new PowerCfgReport(false, "powercfg solo disponible en Windows.", string.Empty, false);
        }

        var path = Path.Combine(reportsDirectory, "powercfg-energy.html");
        var result = await RunToolAsync("powercfg.exe", $"/energy /duration 15 /output \"{path}\"", path, TimeSpan.FromSeconds(25), cancellationToken);
        return new PowerCfgReport(File.Exists(path), File.Exists(path) ? "powercfg /energy generado en modo lectura." : result.Message, path, result.TimedOut);
    }

    private async Task<BatteryReport> CollectBatteryAsync(string reportsDirectory, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return new BatteryReport(false, "batteryreport solo disponible en Windows.", false, string.Empty);
        }

        var hasBattery = Wmi.Query("SELECT BatteryStatus FROM Win32_Battery", _logger).Count > 0;
        if (!hasBattery)
        {
            return new BatteryReport(false, "No se detectó batería. Se omite batteryreport.", false, string.Empty);
        }

        var path = Path.Combine(reportsDirectory, "battery-report.html");
        var result = await RunToolAsync("powercfg.exe", $"/batteryreport /output \"{path}\"", path, TimeSpan.FromSeconds(30), cancellationToken);
        return new BatteryReport(File.Exists(path), File.Exists(path) ? "batteryreport generado en modo lectura." : result.Message, true, path);
    }

    /// <param name="outputPath">Fichero que genera la herramienta. Se borra antes para no
    /// confundir el resultado de una ejecución anterior con el de esta.</param>
    private async Task<(bool TimedOut, string Message)> RunToolAsync(string fileName, string arguments, string outputPath, TimeSpan timeout, CancellationToken cancellationToken)
    {
        try
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }

            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            process.Start();
            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            try
            {
                await process.WaitForExitAsync(cancellationToken).WaitAsync(timeout, cancellationToken);
            }
            catch (TimeoutException)
            {
                TryKill(process);
                return (true, $"{fileName} agotó timeout de {timeout.TotalSeconds:0}s.");
            }
            catch (OperationCanceledException)
            {
                // Si el collector se cancela, no dejar dxdiag/msinfo32/powercfg huérfanos.
                TryKill(process);
                throw;
            }

            var output = await outputTask;
            var error = await errorTask;
            return (false, string.IsNullOrWhiteSpace(error) ? output.Trim() : error.Trim());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn($"{fileName} failed.", ex);
            return (false, $"{fileName} no disponible o falló.");
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch
        {
            // Process already exited.
        }
    }
}
