using System.Runtime.InteropServices;
using ChoskyDiag.Logging;

namespace ChoskyDiag.App;

public static class MusicController
{
    private const string Alias = "chodiag_soundtrack";
    private static readonly object Sync = new();

    public static void StartIfAvailable(CliOptions options, bool menuMode, SimpleLogger? logger = null)
    {
        logger?.Info("MUSIC_START");
        if (options.NoMusic)
        {
            logger?.Info("MusicSkipped reason=--no-music");
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            logger?.Info("MusicSkipped reason=not-windows");
            return;
        }

        if (!menuMode && !options.ForceMusic)
        {
            logger?.Info("MusicSkipped reason=not-menu-and-not-forced");
            return;
        }

        var path = FindSoundtrack(logger);
        if (path is null)
        {
            return;
        }

        _ = Task.Run(() => StartCore(path, logger));
    }

    public static void Stop()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                lock (Sync)
                {
                    Send($"stop {Alias}");
                    Send($"close {Alias}");
                }
            }
            catch
            {
                // Optional audio must never affect diagnostics.
            }
        });
    }

    private static void StartCore(string path, SimpleLogger? logger)
    {
        try
        {
            lock (Sync)
            {
                Send($"stop {Alias}");
                Send($"close {Alias}");

                var command = $"open \"{path}\" type mpegvideo alias {Alias}";
                var openResult = Send(command);
                if (openResult != 0)
                {
                    command = $"open \"{path}\" alias {Alias}";
                    openResult = Send(command);
                    if (openResult != 0)
                    {
                        logger?.Warn($"Música no reproducida: no se pudo abrir el archivo local {path}; mciCode={openResult}");
                        return;
                    }
                }

                var playResult = Send($"play {Alias} repeat");
                if (playResult == 0)
                {
                    logger?.Info($"MusicStarted path={path}");
                    return;
                }

                logger?.Warn($"Música no reproducida: MCI no pudo iniciar reproducción de {path}; mciCode={playResult}");
            }
        }
        catch (Exception ex)
        {
            logger?.Warn("Música no reproducida: error al iniciar audio opcional.", ex);
            // Optional audio must never affect diagnostics.
        }
    }

    private static string? FindSoundtrack(SimpleLogger? logger)
    {
        var assets = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "assets"));
        var mp3 = Path.GetFullPath(Path.Combine(assets, "soundtrack.mp3"));
        logger?.Info($"MusicAssetCheck path={mp3};exists={File.Exists(mp3)}");
        if (File.Exists(mp3))
        {
            return mp3;
        }

        var wav = Path.GetFullPath(Path.Combine(assets, "soundtrack.wav"));
        logger?.Info($"MusicAssetCheck path={wav};exists={File.Exists(wav)}");
        if (File.Exists(wav))
        {
            return wav;
        }

        logger?.Info($"MusicSkipped=file_not_found path={mp3}");
        return null;
    }

    private static int Send(string command)
    {
        return mciSendString(command, null, 0, IntPtr.Zero);
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern int mciSendString(string command, string? returnValue, int returnLength, IntPtr winHandle);
}
