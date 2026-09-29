using System.Globalization;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

/// <summary>Confiabilidad, minidumps y dispositivos PnP.</summary>
public sealed partial class AuxiliaryDiagnosticsCollector
{
    private ReliabilityReport CollectReliability()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new ReliabilityReport(false, "Reliability Monitor solo disponible en Windows.", Array.Empty<ReliabilityRecordInfo>());
        }

        try
        {
            var records = Wmi.Query("SELECT TimeGenerated, SourceName, ProductName, Message FROM Win32_ReliabilityRecords", _logger)
                .Select(item => new ReliabilityRecordInfo(
                    ParseWmiDate(item.StringValue("TimeGenerated", string.Empty)),
                    item.StringValue("SourceName"),
                    item.StringValue("ProductName"),
                    item.StringValue("Message")))
                .Where(record => !string.Equals(record.SourceName, "No disponible", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(record => record.TimeGenerated)
                .Take(50)
                .ToList();

            return new ReliabilityReport(records.Count > 0, records.Count > 0 ? "Reliability Monitor leído en modo lectura." : "No se recibieron registros de confiabilidad.", records);
        }
        catch (Exception ex)
        {
            _logger.Warn("Reliability collection failed.", ex);
            return new ReliabilityReport(false, "Reliability Monitor no disponible.", Array.Empty<ReliabilityRecordInfo>());
        }
    }

    private MinidumpReport CollectMinidumps()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new MinidumpReport(false, "Minidumps solo disponibles en Windows.", 0, null, Array.Empty<MinidumpInfo>());
        }

        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump");
            if (!Directory.Exists(directory))
            {
                return new MinidumpReport(true, "No existe carpeta de minidumps de Windows o no hay minidumps.", 0, null, Array.Empty<MinidumpInfo>());
            }

            var dumps = Directory.EnumerateFiles(directory, "*.dmp", SearchOption.TopDirectoryOnly)
                .Select(path => new FileInfo(path))
                .OrderByDescending(info => info.LastWriteTimeUtc)
                .Take(20)
                .Select(info => new MinidumpInfo(MaskDumpName(info.Name), new DateTimeOffset(info.LastWriteTime), info.Length))
                .ToList();

            return new MinidumpReport(true, dumps.Count == 0 ? "No hay minidumps." : "Minidumps listados sin copiarlos.", dumps.Count, dumps.FirstOrDefault()?.LastWriteTime, dumps);
        }
        catch (Exception ex)
        {
            _logger.Warn("Minidump collection failed.", ex);
            return new MinidumpReport(false, "No se pudo listar la carpeta de minidumps de Windows.", 0, null, Array.Empty<MinidumpInfo>());
        }
    }

    private DeviceReport CollectDevices()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new DeviceReport(false, "Dispositivos solo disponibles en Windows.", Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>());
        }

        try
        {
            var all = Wmi.Query("SELECT Name, PNPClass, Manufacturer, Status, DeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity", _logger)
                .Select(item => new DeviceInfo(
                    item.StringValue("Name"),
                    item.StringValue("PNPClass"),
                    item.StringValue("Manufacturer"),
                    item.StringValue("Status"),
                    MaskDeviceId(item.StringValue("DeviceID")),
                    item.NullableIntValue("ConfigManagerErrorCode"),
                    CategorizeDevice(item.StringValue("Name"), item.StringValue("PNPClass"))))
                .Where(device => device.Category != "Otro")
                .OrderBy(device => device.Category)
                .ThenBy(device => device.Name)
                .ToList();
            // Los problemáticos se buscan en la lista completa, no solo en los primeros 160.
            var problems = all.Where(device => device.ConfigManagerErrorCode is not null and not 0 || !device.Status.Equals("OK", StringComparison.OrdinalIgnoreCase)).Take(40).ToList();
            all = all.Take(160).ToList();
            var streaming = all.Where(device => device.Category is "Streaming" or "Audio" or "Video" or "Capturadora").Take(60).ToList();

            return new DeviceReport(true, "Dispositivos PnP leídos en modo solo lectura.", all, problems, streaming);
        }
        catch (Exception ex)
        {
            _logger.Warn("Device collection failed.", ex);
            return new DeviceReport(false, "No se pudieron leer dispositivos PnP.", Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>());
        }
    }

    private static DateTimeOffset? ParseWmiDate(string value)
    {
        if (value.Length < 14)
        {
            return null;
        }

        return DateTimeOffset.TryParseExact(value[..14], "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed) ? parsed : null;
    }

    private static string MaskDumpName(string name)
    {
        return name.Length <= 8 ? "dump.dmp" : $"dump-****-{name[^8..]}";
    }

    private static string MaskDeviceId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        var parts = value.Split('\\', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? $"{parts[0]}\\{parts[1]}\\[oculto]" : "[oculto]";
    }

    private static string CategorizeDevice(string name, string className)
    {
        var text = $"{name} {className}".ToLowerInvariant();
        if (text.Contains("elgato") || text.Contains("avermedia") || text.Contains("capture") || text.Contains("captur"))
        {
            return "Capturadora";
        }

        if (text.Contains("camera") || text.Contains("webcam") || text.Contains("cam link") || text.Contains("video") || className.Equals("Camera", StringComparison.OrdinalIgnoreCase))
        {
            return "Video";
        }

        if (text.Contains("microphone") || text.Contains("micrófono") || text.Contains("headset") || text.Contains("audio") || text.Contains("sound") || text.Contains("voicemeeter") || text.Contains("sonar") || text.Contains("wave link") || text.Contains("goxlr") || className.Equals("AudioEndpoint", StringComparison.OrdinalIgnoreCase) || className.Equals("MEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return "Audio";
        }

        if (text.Contains("stream deck") || text.Contains("obs") || text.Contains("nvidia broadcast"))
        {
            return "Streaming";
        }

        if (text.Contains("xbox") || text.Contains("controller") || text.Contains("gamepad"))
        {
            return "Mandos";
        }

        if (className.Equals("Bluetooth", StringComparison.OrdinalIgnoreCase))
        {
            return "Bluetooth";
        }

        if (className.Equals("USB", StringComparison.OrdinalIgnoreCase) || text.Contains("usb"))
        {
            return "USB";
        }

        if (text.Contains("unknown") || text.Contains("desconocido"))
        {
            return "Desconocido";
        }

        return "Otro";
    }
}
