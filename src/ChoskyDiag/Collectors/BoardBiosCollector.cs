using System.Globalization;
using System.Management;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class BoardBiosCollector
{
    private readonly SimpleLogger _logger;

    public BoardBiosCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public BoardBiosInfo Collect()
    {
        try
        {
            var board = Wmi.Query("SELECT Manufacturer, Product, SerialNumber FROM Win32_BaseBoard", _logger).FirstOrDefault();
            var bios = Wmi.Query("SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate, SerialNumber FROM Win32_BIOS", _logger).FirstOrDefault();
            var computer = Wmi.Query("SELECT Manufacturer, Model, Domain, UserName FROM Win32_ComputerSystem", _logger).FirstOrDefault();
            var os = Wmi.Query("SELECT LastBootUpTime FROM Win32_OperatingSystem", _logger).FirstOrDefault();
            var processor = Wmi.Query("SELECT VirtualizationFirmwareEnabled FROM Win32_Processor", _logger).FirstOrDefault();
            var lastBoot = ParseWmiDate(os?.StringValue("LastBootUpTime", string.Empty) ?? string.Empty);

            return new BoardBiosInfo(
                board?.StringValue("Manufacturer") ?? "No disponible",
                board?.StringValue("Product") ?? "No disponible",
                MaskSerial(board?.StringValue("SerialNumber") ?? bios?.StringValue("SerialNumber") ?? string.Empty),
                bios?.StringValue("Manufacturer") ?? "No disponible",
                bios?.StringValue("SMBIOSBIOSVersion") ?? "No disponible",
                ParseWmiDate(bios?.StringValue("ReleaseDate", string.Empty) ?? string.Empty),
                computer?.StringValue("Manufacturer") ?? "No disponible",
                computer?.StringValue("Model") ?? "No disponible",
                computer?.StringValue("Domain") ?? "No disponible",
                computer?.StringValue("UserName", Environment.UserName) ?? Environment.UserName,
                lastBoot,
                lastBoot is null ? null : DateTimeOffset.Now - lastBoot.Value,
                ParseNullableBool(processor?.StringValue("VirtualizationFirmwareEnabled", string.Empty)),
                TryReadTpmAvailable(),
                "No disponible sin consultar SecureBoot cmdlet/registro",
                "No disponible");
        }
        catch (Exception ex)
        {
            _logger.Warn("Board/BIOS collection failed.", ex);
            return Fallback();
        }
    }

    /// <summary>Placa/BIOS sin datos (solo el usuario actual, que no requiere WMI).</summary>
    public static BoardBiosInfo Fallback()
    {
        return new BoardBiosInfo(
            "No disponible",
            "No disponible",
            "No disponible",
            "No disponible",
            "No disponible",
            null,
            "No disponible",
            "No disponible",
            "No disponible",
            Environment.UserName,
            null,
            null,
            null,
            null,
            "No disponible",
            "No disponible");
    }

    private bool? TryReadTpmAvailable()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        try
        {
            var scope = new ManagementScope(@"\\.\root\CIMV2\Security\MicrosoftTpm");
            using var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT IsEnabled_InitialValue, IsActivated_InitialValue FROM Win32_Tpm"));
            using var collection = searcher.Get();
            foreach (ManagementObject tpm in collection)
            {
                using (tpm)
                {
                    return ParseNullableBool(tpm["IsEnabled_InitialValue"]?.ToString()) == true ||
                           ParseNullableBool(tpm["IsActivated_InitialValue"]?.ToString()) == true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.Warn("TPM collection failed.", ex);
            return null;
        }
    }

    private static DateTimeOffset? ParseWmiDate(string value)
    {
        if (value.Length < 14)
        {
            return null;
        }

        return DateTimeOffset.TryParseExact(value[..14], "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)
            ? parsed
            : null;
    }

    private static bool? ParseNullableBool(string? value)
    {
        return bool.TryParse(value, out var parsed) ? parsed : null;
    }

    private static string MaskSerial(string value)
    {
        value = value.Trim();
        if (value.Length == 0 || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        return value.Length <= 4 ? "****" : new string('*', Math.Max(0, value.Length - 4)) + value[^4..];
    }
}
