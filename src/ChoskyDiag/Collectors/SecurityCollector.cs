using System.Management;
using Microsoft.Win32;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class SecurityCollector
{
    private readonly SimpleLogger _logger;

    public SecurityCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public SecurityReport Collect(BoardBiosInfo boardBios)
    {
        try
        {
            var antivirus = QuerySecurityCenter("SELECT displayName FROM AntiVirusProduct");
            var firewall = QuerySecurityCenter("SELECT displayName FROM FirewallProduct");
            return new SecurityReport(
                true,
                "Seguridad básica leída en modo solo lectura cuando Windows la expuso.",
                antivirus,
                firewall,
                boardBios.TpmAvailable,
                boardBios.SecureBootStatus,
                ReadBitLockerStatus(),
                ReadDefenderStatus(antivirus),
                ReadUacStatus());
        }
        catch (Exception ex)
        {
            _logger.Warn("Security collection failed.", ex);
            return new SecurityReport(false, "Seguridad básica no disponible.", Array.Empty<string>(), Array.Empty<string>(), boardBios.TpmAvailable, boardBios.SecureBootStatus, "No disponible", "No disponible", "No disponible");
        }
    }

    private string ReadBitLockerStatus()
    {
        try
        {
            var volumes = Wmi.Query("SELECT DriveLetter, ProtectionStatus FROM Win32_EncryptableVolume", _logger);
            if (volumes.Count == 0)
            {
                return "No disponible";
            }

            return string.Join("; ", volumes.Select(volume => $"{volume.StringValue("DriveLetter", "?")} ProtectionStatus={volume.StringValue("ProtectionStatus")}"));
        }
        catch (Exception ex)
        {
            _logger.Warn("BitLocker WMI query failed.", ex);
            return "No disponible";
        }
    }

    private string ReadDefenderStatus(IReadOnlyList<string> antivirus)
    {
        var defenderListed = antivirus.Any(name => name.Contains("Defender", StringComparison.OrdinalIgnoreCase));
        var defenderProcesses = Wmi.Query("SELECT Name FROM Win32_Process WHERE Name='MsMpEng.exe' OR Name='NisSrv.exe'", _logger).Count;
        if (defenderListed || defenderProcesses > 0)
        {
            return $"Detectado por lectura read-only. Procesos Defender visibles: {defenderProcesses}.";
        }

        return "No disponible o gestionado por otro antivirus.";
    }

    private string ReadUacStatus()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", writable: false);
            var enabled = key?.GetValue("EnableLUA")?.ToString();
            return enabled switch
            {
                "1" => "UAC activado",
                "0" => "UAC desactivado",
                _ => "No disponible"
            };
        }
        catch (Exception ex)
        {
            _logger.Warn("UAC registry read failed.", ex);
            return "No disponible";
        }
    }

    private IReadOnlyList<string> QuerySecurityCenter(string query)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Array.Empty<string>();
        }

        try
        {
            var scope = new ManagementScope(@"\\.\root\SecurityCenter2");
            using var searcher = new ManagementObjectSearcher(scope, new ObjectQuery(query));
            using var collection = searcher.Get();
            var names = new List<string>();
            foreach (ManagementObject item in collection)
            {
                using (item)
                {
                    var name = item["displayName"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        names.Add(name);
                    }
                }
            }

            return names
                .Where(name => !string.Equals(name, "No disponible", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Warn($"SecurityCenter query failed: {query}", ex);
            return Array.Empty<string>();
        }
    }
}
