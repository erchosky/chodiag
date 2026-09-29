using System.Text;
using ChoskyDiag.App;
using ChoskyDiag.Logging;
using ChoskyDiag.SafeActions;

Console.OutputEncoding = Encoding.UTF8;

var options = CliOptions.Parse(args);
var exitCode = 0;
AppPaths? paths = null;
SimpleLogger? logger = null;

try
{
    paths = AppPaths.Create(options.OutputDirectory);
    logger = new SimpleLogger(paths.LogsDirectory);
    RegisterGlobalExceptionLogging(logger);
    logger.Info($"Chodiag {AppInfo.Version} started.");
    WarnAboutCliProblems(options, paths, logger);

    if (options.ShowHelp)
    {
        ConsoleHelp.PrintHelp();
    }
    else if (options.SelfTest)
    {
        ConsoleHelp.PrintSelfTest(paths);
        logger.Info("Self-test completed without executing diagnostics.");
    }
    else if (!OperatingSystem.IsWindows())
    {
        Console.WriteLine("Chodiag está diseñado solo para Windows. No se ejecutan diagnósticos en este sistema.");
        Console.WriteLine($"Log: {paths.LogPath}");
        exitCode = 1;
    }
    else if (options.SafeAction is not null)
    {
        var ok = new SafeActionRunner(logger).TryRun(options.SafeAction);
        Console.WriteLine(ok
            ? $"Acción segura abierta: {options.SafeAction}"
            : $"Acción no reconocida o no disponible: {options.SafeAction}");
        exitCode = ok ? 0 : 2;
    }
    else if (args.Length == 0 || options.Menu)
    {
        var selectedOptions = MenuRunner.ShowInteractiveMenu(options, logger);
        if (selectedOptions is null)
        {
            Console.WriteLine();
            Console.WriteLine("Saliendo sin ejecutar diagnóstico.");
        }
        else
        {
            options = selectedOptions;
            exitCode = await DiagnosticRunner.RunAsync(options, paths, logger, menuMode: true);
        }
    }
    else
    {
        exitCode = await DiagnosticRunner.RunAsync(options, paths, logger, menuMode: false);
    }
}
catch (OperationCanceledException ex)
{
    logger?.Error("Diagnostic timed out.", ex);
    PrintFailure(paths, "El diagnóstico tardó demasiado y fue cancelado.");
    exitCode = 124;
}
catch (Exception ex)
{
    logger?.Error("Unhandled diagnostic error.", ex);
    PrintFailure(paths, "Ha ocurrido un error, pero Chodiag no ha tocado nada del sistema.");
    exitCode = 1;
}
finally
{
    MusicController.Stop();
    logger?.Info($"Chodiag finished with exit code {exitCode}.");
    PauseIfNeeded(options);
}

return exitCode;

static void WarnAboutCliProblems(CliOptions options, AppPaths paths, SimpleLogger logger)
{
    if (options.UnknownArguments.Count > 0)
    {
        var unknown = string.Join(" ", options.UnknownArguments);
        logger.Warn($"Unknown CLI arguments ignored: {unknown}");
        Console.WriteLine($"Aviso: argumentos no reconocidos (se ignoran): {unknown}. Usa --help para ver las opciones.");
    }

    if (paths.UsingFallbackLocation)
    {
        logger.Warn($"Portable folder not writable; using {paths.BaseOutputDirectory}");
        Console.WriteLine($"Aviso: la carpeta de Chodiag no permite escribir; informes y logs en {paths.BaseOutputDirectory}");
    }
}

static void PrintFailure(AppPaths? paths, string message)
{
    Console.WriteLine();
    Console.WriteLine(message);
    if (paths is null)
    {
        Console.WriteLine("No se pudieron inicializar las rutas de logs/informes.");
    }
    else
    {
        Console.WriteLine("Revisa el log en:");
        Console.WriteLine(paths.LogPath);
    }

    Console.WriteLine();
}

static void RegisterGlobalExceptionLogging(SimpleLogger logger)
{
    AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
    {
        if (eventArgs.ExceptionObject is Exception ex)
        {
            logger.Error("Unhandled AppDomain exception.", ex);
        }
        else
        {
            logger.Error($"Unhandled AppDomain exception object: {eventArgs.ExceptionObject}");
        }
    };

    TaskScheduler.UnobservedTaskException += (_, eventArgs) =>
    {
        logger.Error("Unobserved task exception.", eventArgs.Exception);
        eventArgs.SetObserved();
    };
}

static void PauseIfNeeded(CliOptions options)
{
    if (options.NoPause || Console.IsInputRedirected)
    {
        return;
    }

    Console.WriteLine("Pulsa una tecla para salir...");
    Console.ReadKey(intercept: true);
}
