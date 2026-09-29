using ChoskyDiag.Logging;

namespace ChoskyDiag.App;

public static class MatrixConsoleRenderer
{
    private static readonly string[] IntroLines =
    [
        "[CHOSKOSCOPE MATRIX MODE ACTIVADO]",
        "[SYS] Despertando a Windows de la siesta...",
        "[RAM] Sobornando módulos DDR5 con Monster blanco...",
        "[POWER] Consultando al oráculo de los Kernel-Power 41...",
        "[DISCORD] Calculando cuánta RAM consume por respirar...",
        "[GPU] Preguntando a NVIDIA por qué cambia de driver cada dos días...",
        "[APPDATA] Mirando si AppData ha engordado sin permiso...",
        "[CHOSKY] Si esto tarda, culpa de Windows. Si va rápido, mérito mío."
    ];

    private static readonly string[] RainTokens =
    [
        "01001001", "DDR5", "BSOD", "C:\\", "nvlddmkm", "Kernel-Power", "RGB", "Steam",
        "Discord", "AppData", "DISK", "WHEA", "Vanguard", "EventLog", "SSD", "USB"
    ];

    private static readonly Dictionary<string, string> StageLines = new(StringComparer.OrdinalIgnoreCase)
    {
        ["system"] = "[BIOS] Preguntando a la placa si hoy se porta bien...",
        ["ram"] = "[RAM] Sobornando módulos DDR5 con Monster blanco...",
        ["events"] = "[EVENTLOG] Midiendo el nivel de drama del Visor de eventos...",
        ["disks"] = "[SSD] Recalculando autoestima del C:\\...",
        ["appdata"] = "[APPDATA] Mirando si AppData ha engordado sin permiso...",
        ["devices"] = "[USB] Escaneando fantasmas USB conectados desde 2014...",
        ["dumps"] = "[DUMP] Abriendo el cajón de los minidumps prohibidos...",
        ["overlays"] = "[OVERLAY] Buscando overlays escondidos debajo de la alfombra...",
        ["anticheats"] = "[ANTICHEAT] Detectando porteros de discoteca con kernel access...",
        ["reports"] = "[CHOSKY] Si esto tarda, culpa de Windows. Si va rápido, mérito mío."
    };

    public static bool ShouldShowIntro(CliOptions options, bool menuMode = false)
    {
        if (options.NoIntro)
        {
            return false;
        }

        if (options.ForceIntro)
        {
            return true;
        }

        return menuMode || !options.NoPause;
    }

    public static bool RunIntroIfEnabled(CliOptions options, bool menuMode = false, SimpleLogger? logger = null)
    {
        var enabled = ShouldShowIntro(options, menuMode);
        if (!enabled)
        {
            logger?.Info($"MatrixIntroSkipped reason={(options.NoIntro ? "--no-intro" : "not interactive/no-pause")}");
            return false;
        }

        logger?.Info("MATRIX_START");
        logger?.Info("MatrixIntroStarted");
        var originalForeground = Console.ForegroundColor;
        var originalBackground = Console.BackgroundColor;
        try
        {
            Console.BackgroundColor = ConsoleColor.Black;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Clear();
            RenderMatrixRain(TimeSpan.FromMilliseconds(900));
            RenderTrollLines();
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine("No se está enviando nada. Es broma: diagnóstico local, portable y read-only.");
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Modo Matrix troll terminado. Ahora va la radiografía seria.");
            Console.WriteLine();
            Thread.Sleep(450);
            logger?.Info("MatrixIntroFinished");
            return true;
        }
        catch (Exception ex)
        {
            logger?.Warn("MatrixIntroFailed; continuing with plain console.", ex);
            Console.WriteLine("Chodiag iniciando diagnóstico local read-only...");
            return false;
        }
        finally
        {
            RestoreConsoleColors(originalForeground, originalBackground);
        }
    }

    public static void ShowProgressLine(string stageName, bool enabled)
    {
        if (!enabled)
        {
            return;
        }

        var originalForeground = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine(StageLines.TryGetValue(stageName, out var line) ? line : $"[TRACE] {stageName}...");
        }
        finally
        {
            Console.ForegroundColor = originalForeground;
        }
    }

    public static void WriteSuccess(string message)
    {
        WriteColored(message, ConsoleColor.Green);
    }

    public static void WriteWarning(string message)
    {
        WriteColored(message, ConsoleColor.Yellow);
    }

    private static void RenderMatrixRain(TimeSpan duration)
    {
        var random = new Random();
        var end = DateTime.UtcNow + duration;
        while (DateTime.UtcNow < end)
        {
            var width = Math.Clamp(Console.WindowWidth > 0 ? Console.WindowWidth : 80, 40, 120);
            var line = string.Join(" ", Enumerable.Range(0, Math.Max(4, width / 12)).Select(_ => RainTokens[random.Next(RainTokens.Length)]));
            Console.WriteLine(line.Length > width ? line[..width] : line);
            Thread.Sleep(70);
        }
    }

    private static void RenderTrollLines()
    {
        foreach (var line in IntroLines)
        {
            Console.WriteLine(line);
            Thread.Sleep(230);
        }
    }

    private static void WriteColored(string message, ConsoleColor color)
    {
        var original = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            Console.WriteLine(message);
        }
        finally
        {
            Console.ForegroundColor = original;
        }
    }

    private static void RestoreConsoleColors(ConsoleColor foreground, ConsoleColor background)
    {
        Console.ForegroundColor = foreground;
        Console.BackgroundColor = background;
    }
}
