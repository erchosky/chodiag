using ChoskyDiag.App;

namespace ChoskyDiag.Logging;

public sealed class SimpleLogger
{
    private readonly string _logPath;
    private readonly object _sync = new();

    public string LogPath => _logPath;

    /// <summary>
    /// Cada ejecución empieza un log nuevo; el de la ejecución anterior se conserva como
    /// .previous.log. Así el log no crece sin límite y un support-pack solo contiene
    /// la ejecución actual (nunca datos de una ejecución anterior con --full-private-data).
    /// </summary>
    public SimpleLogger(string logsDirectory)
    {
        Directory.CreateDirectory(logsDirectory);
        _logPath = Path.Combine(logsDirectory, $"{AppInfo.ProductName}.log");
        PreviousLogPath = Path.Combine(logsDirectory, $"{AppInfo.ProductName}.previous.log");
        try
        {
            if (File.Exists(_logPath))
            {
                File.Move(_logPath, PreviousLogPath, overwrite: true);
            }
        }
        catch
        {
            // Logging must never break diagnostics.
        }
    }

    public string PreviousLogPath { get; }

    public void Info(string message)
    {
        Write("INFO", message, null);
    }

    public void Warn(string message, Exception? exception = null)
    {
        Write("WARN", message, exception);
    }

    public void Error(string message, Exception? exception = null)
    {
        Write("ERROR", message, exception);
    }

    private void Write(string level, string message, Exception? exception)
    {
        try
        {
            var line = $"{DateTimeOffset.Now:O} [{level}] {message}";
            if (exception is not null)
            {
                line += $" | {exception}";
            }

            lock (_sync)
            {
                File.AppendAllText(_logPath, line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging must never break diagnostics.
        }
    }
}
