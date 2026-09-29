using System.Security.Principal;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class SystemInfoCollector
{
    private readonly SimpleLogger _logger;

    public SystemInfoCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public SystemInfo Collect()
    {
        try
        {
            var osName = "No disponible";
            var osBuild = "No disponible";
            var architecture = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit";
            var totalMemory = 0L;

            var os = Wmi.Query("SELECT Caption, Version, BuildNumber, OSArchitecture, TotalVisibleMemorySize FROM Win32_OperatingSystem", _logger).FirstOrDefault();
            if (os is not null)
            {
                osName = $"{os.StringValue("Caption")} {os.StringValue("Version", string.Empty)}".Trim();
                osBuild = os.StringValue("BuildNumber");
                architecture = os.StringValue("OSArchitecture", architecture);
                totalMemory = os.LongValue("TotalVisibleMemorySize") * 1024;
            }
            else
            {
                osName = Environment.OSVersion.VersionString;
            }

            var cpu = Wmi.Query("SELECT Name FROM Win32_Processor", _logger).FirstOrDefault()?.StringValue("Name") ?? "No disponible";
            var gpus = Wmi.Query("SELECT Name FROM Win32_VideoController", _logger)
                .Select(gpu => gpu.StringValue("Name"))
                .Where(name => !string.Equals(name, "No disponible", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new SystemInfo(
                Environment.MachineName,
                osName,
                osBuild,
                architecture,
                cpu,
                gpus,
                totalMemory,
                IsAdministrator());
        }
        catch (Exception ex)
        {
            _logger.Warn("System info collection failed.", ex);
            return Fallback();
        }
    }

    /// <summary>Datos mínimos que no requieren WMI.</summary>
    public static SystemInfo Fallback()
    {
        return new SystemInfo(
            Environment.MachineName,
            Environment.OSVersion.VersionString,
            "No disponible",
            Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit",
            "No disponible",
            Array.Empty<string>(),
            0,
            false);
    }

    private bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch (Exception ex)
        {
            _logger.Warn("Could not detect administrator status.", ex);
            return false;
        }
    }
}
