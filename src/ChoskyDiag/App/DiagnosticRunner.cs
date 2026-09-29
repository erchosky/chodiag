using ChoskyDiag.Analysis;
using ChoskyDiag.Collectors;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;
using ChoskyDiag.Packaging;
using ChoskyDiag.Personality;
using ChoskyDiag.Reports;

namespace ChoskyDiag.App;

/// <summary>
/// Orquesta un diagnóstico completo: recogida (en paralelo, con timeouts), análisis,
/// informes y support-pack opcional. Todo en modo lectura.
/// </summary>
internal static class DiagnosticRunner
{
    private static readonly TimeSpan GlobalTimeout = TimeSpan.FromMinutes(5);

    /// <returns>0 ok, 2 faltan informes, 3 estado crítico detectado.</returns>
    public static async Task<int> RunAsync(CliOptions options, AppPaths paths, SimpleLogger logger, bool menuMode)
    {
        using var cts = new CancellationTokenSource(GlobalTimeout);
        using var ticker = new ConsoleTrollProgressTicker(
            logger,
            options.NoTrollProgress || options.Quiet,
            options.Professional ? "--professional" : options.Quiet ? "--quiet" : options.NoTrollProgress ? "--no-troll-progress" : null);
        logger.Info($"DIAGNOSTIC_START mode={options.Mode};supportPack={options.SupportPack};fullPrivateData={options.FullPrivateData};eventDays={options.EventDays};online={options.Online};menuMode={menuMode}");

        Console.WriteLine();
        Console.WriteLine("DIAGNOSTIC_START");
        Console.WriteLine("Iniciando diagnóstico. Si algo falla, quedará en el log:");
        Console.WriteLine(paths.LogPath);
        Console.WriteLine();
        ticker.Start();
        ticker.SetPhase("Sistema");

        try
        {
            MusicController.StartIfAvailable(options, menuMode, logger);
            var matrixIntroActive = MatrixConsoleRenderer.RunIntroIfEnabled(options, menuMode, logger);
            var executionContext = ExecutionContextInfo.FromOptions(options, matrixIntroActive);
            PrintHeader(options, paths);

            var snapshot = await CollectSnapshotAsync(options, paths, logger, ticker, matrixIntroActive, cts.Token);

            var result = new DiagnosticEngine().Analyze(snapshot);
            var reportResult = options.FullPrivateData ? result : PrivacyRedactor.Sanitize(result);
            var renderer = new TemplateRenderer();
            new DashboardPrinter(renderer).Print(reportResult, options.Mode);

            ticker.SetPhase("Reportes");
            MatrixConsoleRenderer.ShowProgressLine("reports", matrixIntroActive);
            logger.Info("REPORT_GENERATION_START");
            var reportPaths = new ReportGenerationService(renderer).GenerateAndWrite(reportResult, options.Mode, executionContext, paths);
            logger.Info("REPORT_GENERATION_OK");

            ticker.SetPhase("Validación final");
            var reportsOk = OutputValidationService.ValidateRequiredReports(reportPaths, paths, logger);
            if (!reportsOk)
            {
                Console.WriteLine();
                Console.WriteLine("ERROR: faltan informes obligatorios. Revisa el log:");
                Console.WriteLine(paths.LogPath);
                Console.WriteLine();
            }

            if (options.SupportPack)
            {
                ticker.SetPhase("Support-pack");
                CreateSupportPack(reportPaths, paths, executionContext, reportResult, logger);
            }

            ticker.SetPhase("Validación final");
            logger.Info($"FINAL_OUTPUTS html={reportPaths.Html};txt={reportPaths.Txt};technical={reportPaths.TechnicalTxt};chatgpt={reportPaths.ChatGptTxt};json={reportPaths.Json};log={paths.LogPath}");
            ConsoleSummaryRenderer.PrintFinalSummary(reportPaths, paths);

            Console.WriteLine("Acciones seguras disponibles:");
            Console.WriteLine("  Chodiag --open downloads");
            Console.WriteLine("  Chodiag --open storage");
            Console.WriteLine("  Chodiag --open windowsupdate");
            Console.WriteLine("  Chodiag --open nvidia");
            Console.WriteLine();

            return !reportsOk ? 2 : result.OverallSeverity == Severity.Critical ? 3 : 0;
        }
        finally
        {
            ticker.Stop();
        }
    }

    private static async Task<DiagnosticSnapshot> CollectSnapshotAsync(
        CliOptions options,
        AppPaths paths,
        SimpleLogger logger,
        ConsoleTrollProgressTicker ticker,
        bool matrixIntroActive,
        CancellationToken token)
    {
        MatrixConsoleRenderer.ShowProgressLine("system", matrixIntroActive);
        var system = await CollectorRunner.Run("SystemInfoCollector", () => new SystemInfoCollector(logger).Collect(), TimeSpan.FromSeconds(30), SystemInfoCollector.Fallback(), logger, token);
        var boardBios = await CollectorRunner.Run("BoardBiosCollector", () => new BoardBiosCollector(logger).Collect(), TimeSpan.FromSeconds(30), BoardBiosCollector.Fallback(), logger, token);

        // A partir de aquí los collectors son independientes y corren en paralelo.
        MatrixConsoleRenderer.ShowProgressLine("ram", matrixIntroActive);
        var ramTask = CollectorRunner.Run("RamCollector", () => new RamCollector(logger).Collect(system.TotalMemoryBytes), TimeSpan.FromSeconds(20), new RamInfo(system.TotalMemoryBytes, Array.Empty<RamModuleInfo>()), logger, token);

        ticker.SetPhase("Sensores");
        var sensorsTask = CollectorRunner.Run("SensorCollector", () => new SensorCollector(logger).Collect(), TimeSpan.FromSeconds(30), FallbackReports.Sensors("Sensores no disponibles: timeout del collector."), logger, token);

        ticker.SetPhase("Discos");
        MatrixConsoleRenderer.ShowProgressLine("disks", matrixIntroActive);
        MatrixConsoleRenderer.ShowProgressLine("appdata", matrixIntroActive);
        var disksTask = CollectorRunner.RunAsync("DiskCollector", t => new DiskCollector(logger).CollectAsync(t), TimeSpan.FromSeconds(45), FallbackReports.Disks("Discos no disponibles: timeout del collector."), logger, token);

        ticker.SetPhase("Streaming");
        MatrixConsoleRenderer.ShowProgressLine("overlays", matrixIntroActive);
        MatrixConsoleRenderer.ShowProgressLine("anticheats", matrixIntroActive);
        var onlineDrivers = options.OnlineDrivers && !options.Offline && !options.SafeMode;
        var driversTask = CollectorRunner.RunAsync("DriverCollector", t => new DriverCollector(new OfficialLinkDriverUpdateChecker(), logger).CollectAsync(onlineDrivers, t), TimeSpan.FromSeconds(20), FallbackReports.Drivers("Drivers no disponibles: timeout del collector."), logger, token);

        ticker.SetPhase("Red");
        var runOnlineNetworkTests = options.Online || options.FullPrivateData;
        var networkTask = options.SkipNetwork || options.SafeMode
            ? Task.FromResult(NetworkCollector.Empty("Test de red omitido por --skip-network/--safe-mode."))
            : CollectorRunner.RunAsync("NetworkCollector", t => new NetworkCollector(logger).CollectAsync(runOnlineNetworkTests, t), runOnlineNetworkTests ? TimeSpan.FromSeconds(45) : TimeSpan.FromSeconds(20), NetworkCollector.Empty("Red no disponible: timeout del collector."), logger, token);

        ticker.SetPhase("Monitores");
        var displayTask = CollectorRunner.Run("DisplayCollector", () => new DisplayCollector(logger).Collect(), TimeSpan.FromSeconds(20), FallbackReports.Display("Pantallas no disponibles: timeout del collector."), logger, token);
        var securityTask = CollectorRunner.Run("SecurityCollector", () => new SecurityCollector(logger).Collect(boardBios), TimeSpan.FromSeconds(30), FallbackReports.Security("Seguridad básica no disponible: timeout del collector.", boardBios), logger, token);
        var performanceTask = options.SafeMode
            ? Task.FromResult(FallbackReports.Performance("Procesos/rendimiento omitidos por --safe-mode.", system.TotalMemoryBytes))
            : CollectorRunner.RunAsync("PerformanceCollector", t => new PerformanceCollector(logger).CollectAsync(system.TotalMemoryBytes, t), TimeSpan.FromSeconds(20), FallbackReports.Performance("Procesos/rendimiento no disponibles: timeout del collector.", system.TotalMemoryBytes), logger, token);

        ticker.SetPhase("Auxiliares");
        MatrixConsoleRenderer.ShowProgressLine("devices", matrixIntroActive);
        MatrixConsoleRenderer.ShowProgressLine("dumps", matrixIntroActive);
        var auxiliaryTask = options.SafeMode
            ? Task.FromResult(FallbackReports.Auxiliary("Diagnósticos auxiliares omitidos por --safe-mode."))
            : CollectorRunner.RunAsync("AuxiliaryDiagnosticsCollector", t => new AuxiliaryDiagnosticsCollector(logger).CollectAsync(paths.ReportsDirectory, options.SupportPack, options.FullPrivateData, t), options.FullPrivateData ? TimeSpan.FromSeconds(180) : TimeSpan.FromSeconds(30), FallbackReports.Auxiliary("Diagnósticos auxiliares no disponibles: timeout del collector."), logger, token);

        ticker.SetPhase("Eventos");
        MatrixConsoleRenderer.ShowProgressLine("events", matrixIntroActive);
        var eventsTask = options.SafeMode
            ? Task.FromResult(FallbackReports.Events("Visor de eventos omitido por --safe-mode."))
            : CollectorRunner.RunAsync("EventLogCollector", t => new EventLogCollector(logger, options.EventDays).CollectAsync(t), TimeSpan.FromSeconds(120), FallbackReports.Events("Visor de eventos no disponible: timeout del collector."), logger, token);

        await Task.WhenAll(ramTask, sensorsTask, disksTask, driversTask, networkTask, displayTask, securityTask, performanceTask, auxiliaryTask, eventsTask);
        var (ram, sensors, disks, drivers, network) = (ramTask.Result, sensorsTask.Result, disksTask.Result, driversTask.Result, networkTask.Result);
        var (display, security, performance, auxiliary, events) = (displayTask.Result, securityTask.Result, performanceTask.Result, auxiliaryTask.Result, eventsTask.Result);

        ticker.SetPhase("Monitores");
        var usbFlapping = options.SafeMode
            ? FallbackReports.UsbFlapping("USB/periféricos omitidos por --safe-mode.")
            : await CollectorRunner.RunAsync("UsbFlappingCollector", t => new UsbFlappingCollector(logger).CollectAsync(Math.Min(options.EventDays, 30), auxiliary.Devices, t), TimeSpan.FromSeconds(25), FallbackReports.UsbFlapping("USB/periféricos no disponibles: timeout del collector."), logger, token);

        var gamingDiagnostics = new GamingDiagnosticsCollector().Collect(usbFlapping, performance, sensors, events, auxiliary);
        var advancedDiagnostics = new AdvancedDiagnosticsCollector().Collect(events, display, boardBios, network, performance);
        var gamingHardware = options.SafeMode
            ? FallbackReports.GamingHardware("Inteligencia gaming/hardware omitida por --safe-mode.")
            : new GamingHardwareIntelligenceCollector(logger).Collect(sensors, performance, events, display);

        var snapshot = new DiagnosticSnapshot(
            DateTimeOffset.Now,
            system,
            boardBios,
            sensors,
            disks,
            ram,
            drivers,
            network,
            display,
            events,
            security,
            performance,
            auxiliary,
            gamingDiagnostics,
            advancedDiagnostics,
            FallbackReports.SupportCases(),
            gamingHardware);
        return snapshot with { SupportCases = new SupportCasesCollector().Collect(snapshot) };
    }

    private static void PrintHeader(CliOptions options, AppPaths paths)
    {
        var runOnlineNetworkTests = options.Online || options.FullPrivateData;
        Console.WriteLine($"{AppInfo.ProductName} {AppInfo.Version}");
        Console.WriteLine("Radiografía portable para PCs Windows");
        Console.WriteLine("======================================");
        Console.WriteLine();
        Console.WriteLine("Recogiendo información...");
        Console.WriteLine(options.SafeMode || options.SkipNetwork
            ? "Modo safe/skip-network: se omite el diagnóstico de red."
            : runOnlineNetworkTests
                ? "Modo red completo: pings, DNS y speed test HTTP contra Cloudflare."
                : "Modo red básico: pings y DNS sin speed test HTTP.");
        Console.WriteLine($"Eventos: últimos {options.EventDays} días.");
        Console.WriteLine($"Informes: {paths.ReportsDirectory}");
        Console.WriteLine($"Logs: {paths.LogsDirectory}");
        Console.WriteLine();
    }

    private static void CreateSupportPack(ReportPaths reportPaths, AppPaths paths, ExecutionContextInfo context, DiagnosticResult reportResult, SimpleLogger logger)
    {
        logger.Info("SUPPORT_PACK_START");
        try
        {
            var supportPackPath = SupportPackService.Create(reportPaths, paths, context, reportResult.Snapshot.AuxiliaryDiagnostics);
            logger.Info($"SUPPORT_PACK_OK path={supportPackPath}");
            Console.WriteLine("Support pack:");
            Console.WriteLine(supportPackPath);
            Console.WriteLine();
        }
        catch (Exception ex)
        {
            logger.Error("SUPPORT_PACK_FAILED", ex);
            Console.WriteLine("Informes generados, pero el support-pack falló. Revisa el log:");
            Console.WriteLine(paths.LogPath);
            Console.WriteLine();
        }
    }
}
