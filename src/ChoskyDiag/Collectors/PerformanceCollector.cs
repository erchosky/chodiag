using System.Diagnostics;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class PerformanceCollector
{
    private readonly SimpleLogger _logger;

    public PerformanceCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public async Task<PerformanceReport> CollectAsync(long totalMemoryBytes, CancellationToken cancellationToken)
    {
        var processes = Array.Empty<Process>();
        try
        {
            processes = Process.GetProcesses();
            var firstCpu = processes.ToDictionary(p => p.Id, SafeTotalProcessorTime);
            await Task.Delay(600, cancellationToken);

            var top = new List<ProcessUsageInfo>();
            foreach (var process in processes)
            {
                try
                {
                    if (process.HasExited)
                    {
                        continue;
                    }

                    var cpuDelta = SafeTotalProcessorTime(process) - (firstCpu.TryGetValue(process.Id, out var first) ? first : TimeSpan.Zero);
                    var cpuPercent = Math.Max(0, cpuDelta.TotalMilliseconds / 600d / Environment.ProcessorCount * 100d);
                    top.Add(new ProcessUsageInfo(process.ProcessName, process.Id, cpuPercent, process.WorkingSet64, SafeWindowTitle(process)));
                }
                catch
                {
                    // Individual processes can disappear or deny access.
                }
            }

            var available = GetAvailableMemoryBytes();
            double? usedPercent = totalMemoryBytes > 0 && available >= 0 ? (totalMemoryBytes - available) * 100d / totalMemoryBytes : null;
            return new PerformanceReport(
                true,
                "Procesos y uso básico leídos sin modificar nada.",
                top.Sum(p => p.CpuPercent),
                usedPercent,
                totalMemoryBytes,
                available,
                top.OrderByDescending(p => p.WorkingSetBytes).Take(10).ToList(),
                top.OrderByDescending(p => p.CpuPercent).Take(10).ToList(),
                DetectLaunchers(top),
                DetectOverlaysAndAnticheats(top),
                CollectStartupPrograms(),
                top.Any(p => p.Name.Equals("MsMpEng", StringComparison.OrdinalIgnoreCase) && p.CpuPercent >= 5),
                top.Any(p => p.Name.Equals("TiWorker", StringComparison.OrdinalIgnoreCase) ||
                             p.Name.Equals("TrustedInstaller", StringComparison.OrdinalIgnoreCase) ||
                             p.Name.Contains("wuauclt", StringComparison.OrdinalIgnoreCase)));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Warn("Performance collection failed.", ex);
            return new PerformanceReport(false, "Rendimiento/procesos no disponible.", null, null, totalMemoryBytes, 0, Array.Empty<ProcessUsageInfo>(), Array.Empty<ProcessUsageInfo>(), Array.Empty<DetectedAppInfo>(), Array.Empty<DetectedAppInfo>(), Array.Empty<StartupProgramInfo>(), false, false);
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }

    private static TimeSpan SafeTotalProcessorTime(Process process)
    {
        try
        {
            return process.TotalProcessorTime;
        }
        catch
        {
            return TimeSpan.Zero;
        }
    }

    private static string SafeWindowTitle(Process process)
    {
        try
        {
            return process.MainWindowTitle;
        }
        catch
        {
            return string.Empty;
        }
    }

    private long GetAvailableMemoryBytes()
    {
        try
        {
            var os = Wmi.Query("SELECT FreePhysicalMemory FROM Win32_OperatingSystem", _logger).FirstOrDefault();
            return (os?.LongValue("FreePhysicalMemory") ?? 0) * 1024;
        }
        catch
        {
            return 0;
        }
    }

    private IReadOnlyList<StartupProgramInfo> CollectStartupPrograms()
    {
        try
        {
            return Wmi.Query("SELECT Name, Command, Location, User FROM Win32_StartupCommand", _logger)
                .Select(item => new StartupProgramInfo(
                    item.StringValue("Name"),
                    MaskUserPath(item.StringValue("Command")),
                    item.StringValue("Location"),
                    MaskIdentity(item.StringValue("User"))))
                .Where(item => !string.IsNullOrWhiteSpace(item.Name))
                .OrderBy(item => item.Name)
                .Take(80)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Warn("Startup program collection failed.", ex);
            return Array.Empty<StartupProgramInfo>();
        }
    }

    private static IReadOnlyList<DetectedAppInfo> DetectLaunchers(IReadOnlyList<ProcessUsageInfo> processes)
    {
        var definitions = new (string Key, string DisplayName, string[] Names)[]
        {
            ("steam", "Steam", new[] { "steam", "steamwebhelper" }),
            ("epic", "Epic Games", new[] { "epicgameslauncher" }),
            ("riot", "Riot", new[] { "riotclientservices", "riotclientux" }),
            ("battlenet", "Battle.net", new[] { "battle.net", "agent" }),
            ("ea", "EA app", new[] { "eadesktop", "eabackgroundservice" }),
            ("ubisoft", "Ubisoft Connect", new[] { "upc", "ubisoftconnect" }),
            ("discord", "Discord", new[] { "discord" }),
            ("obs", "OBS", new[] { "obs64", "obs" }),
            ("streamlabs", "Streamlabs", new[] { "streamlabs obs", "streamlabs" }),
            ("twitchstudio", "Twitch Studio", new[] { "twitchstudio", "twitch studio" }),
            ("xsplit", "XSplit", new[] { "xsplit", "xsplit.core" }),
            ("chrome", "Chrome", new[] { "chrome" }),
            ("edge", "Edge", new[] { "msedge" }),
            ("opera", "Opera", new[] { "opera", "opera_gx" }),
            ("brave", "Brave", new[] { "brave" }),
            ("onedrive", "OneDrive", new[] { "onedrive" }),
            ("icloud", "iCloud", new[] { "icloud", "icloudservices" })
        };

        var detected = new List<DetectedAppInfo>();
        foreach (var definition in definitions)
        {
            var matches = processes
                .Where(process => definition.Names.Any(name => process.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (matches.Count == 0)
            {
                continue;
            }

            detected.Add(new DetectedAppInfo(
                definition.Key,
                definition.DisplayName,
                matches.Count,
                matches.Sum(process => process.WorkingSetBytes)));
        }

        return detected.OrderByDescending(item => item.WorkingSetBytes).ToList();
    }

    private static IReadOnlyList<DetectedAppInfo> DetectOverlaysAndAnticheats(IReadOnlyList<ProcessUsageInfo> processes)
    {
        var definitions = new (string Key, string DisplayName, string[] Names)[]
        {
            ("vanguard", "Riot Vanguard", new[] { "vgtray", "vgc" }),
            ("easyanticheat", "EasyAntiCheat", new[] { "easyanticheat", "easyanticheat_eos" }),
            ("battleye", "BattlEye", new[] { "beservice", "beclient" }),
            ("faceit", "FACEIT", new[] { "faceit", "faceitclient" }),
            ("overwolf", "Overwolf", new[] { "overwolf", "overwolfhelper" }),
            ("nvidia-overlay", "NVIDIA Overlay", new[] { "nvidia share", "nvcontainer" }),
            ("xbox-gamebar", "Xbox Game Bar", new[] { "gamebar", "gamebarftserver" }),
            ("afterburner", "MSI Afterburner", new[] { "msiafterburner" }),
            ("rtss", "RTSS", new[] { "rtss", "rtsshooksloader" }),
            ("icue", "Corsair iCUE", new[] { "icue", "corsair.service" }),
            ("armoury", "Armoury Crate", new[] { "armourycrate", "armourycrateservice" }),
            ("razer", "Razer Synapse", new[] { "razer synapse", "razersynapse" }),
            ("ghub", "Logitech G HUB", new[] { "lghub", "lghub_agent" }),
            ("steelseries", "SteelSeries GG", new[] { "steelseriesgg", "steelseriesengine" }),
            ("obs", "OBS", new[] { "obs64", "obs" }),
            ("streamlabs", "Streamlabs", new[] { "streamlabs obs", "streamlabs" }),
            ("xsplit", "XSplit", new[] { "xsplit", "xsplit.core" }),
            ("twitchstudio", "Twitch Studio", new[] { "twitchstudio", "twitch studio" }),
            ("streamdeck", "Stream Deck", new[] { "streamdeck" }),
            ("elgato", "Elgato software", new[] { "elgato", "camerahub", "wave link" }),
            ("nvidia-broadcast", "NVIDIA Broadcast", new[] { "nvidia broadcast", "nvidiabroadcast" }),
            ("voicemeeter", "Voicemeeter", new[] { "voicemeeter", "voicemeeterpro", "voicemeeter8" }),
            ("wavelink", "Wave Link", new[] { "wave link", "wavelink" }),
            ("goxlr", "GoXLR app", new[] { "goxlr", "goxlr app" }),
            ("sonar", "SteelSeries Sonar", new[] { "steelseries sonar", "sonar" })
        };

        var detected = new List<DetectedAppInfo>();
        foreach (var definition in definitions)
        {
            var matches = processes
                .Where(process => definition.Names.Any(name => process.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (matches.Count == 0)
            {
                continue;
            }

            detected.Add(new DetectedAppInfo(definition.Key, definition.DisplayName, matches.Count, matches.Sum(process => process.WorkingSetBytes)));
        }

        return detected.OrderByDescending(item => item.WorkingSetBytes).ToList();
    }

    private static string MaskUserPath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Replace('/', '\\');
        var marker = "\\Users\\";
        var index = normalized.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return value;
        }

        var userStart = index + marker.Length;
        var userEnd = normalized.IndexOf('\\', userStart);
        return userEnd < 0
            ? normalized[..userStart] + "[usuario]"
            : normalized[..userStart] + "[usuario]" + normalized[userEnd..];
    }

    private static string MaskIdentity(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        if (value.Contains('\\'))
        {
            var parts = value.Split('\\', 2);
            return $"{parts[0]}\\[usuario]";
        }

        return "[oculto]";
    }
}
