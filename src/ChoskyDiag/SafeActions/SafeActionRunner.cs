using System.Diagnostics;
using ChoskyDiag.Logging;

namespace ChoskyDiag.SafeActions;

public sealed class SafeActionRunner
{
    private readonly SimpleLogger _logger;

    public SafeActionRunner(SimpleLogger logger)
    {
        _logger = logger;
    }

    public bool TryRun(string action)
    {
        var normalized = action.Trim().ToLowerInvariant();
        return normalized switch
        {
            "downloads" => OpenPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")),
            "storage" => OpenUri("ms-settings:storagesense"),
            "windowsupdate" => OpenUri("ms-settings:windowsupdate"),
            "nvidia" => OpenUri("https://www.nvidia.com/Download/index.aspx"),
            _ => false
        };
    }

    public bool OpenPath(string path)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                return false;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not open path: {path}", ex);
            return false;
        }
    }

    private bool OpenUri(string uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = uri,
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not open URI: {uri}", ex);
            return false;
        }
    }
}
