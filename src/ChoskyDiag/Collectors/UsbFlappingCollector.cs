using System.Diagnostics.Eventing.Reader;
using System.Text.RegularExpressions;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class UsbFlappingCollector
{
    private readonly SimpleLogger _logger;

    public UsbFlappingCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public Task<UsbFlappingReport> CollectAsync(int days, DeviceReport currentDevices, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Task.FromResult(new UsbFlappingReport(false, "USB flapping solo disponible en Windows.", Array.Empty<UsbFlappingDevice>()));
        }

        try
        {
            var raw = new List<UsbEvent>();
            var safeDays = Math.Clamp(days, 1, 30);
            foreach (var spec in BuildQueries(safeDays))
            {
                cancellationToken.ThrowIfCancellationRequested();
                raw.AddRange(ReadEvents(spec.LogName, spec.XPath, spec.MaxEvents));
            }

            var currentNames = currentDevices.Devices
                .Where(device => LooksUsbRelevant(device.Name, device.ClassName, device.Category))
                .Select(device => NormalizeDeviceName(device.Name))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var now = DateTimeOffset.Now;
            var devices = raw
                .Where(item => LooksUsbRelevant(item.DeviceName, item.Provider, item.Message))
                .GroupBy(item => NormalizeDeviceName(item.DeviceName), StringComparer.OrdinalIgnoreCase)
                .Where(group => !string.IsNullOrWhiteSpace(group.Key))
                .Select(group =>
                {
                    var events = group.ToList();
                    var count1h = events.Count(e => e.Timestamp is not null && now - e.Timestamp <= TimeSpan.FromHours(1));
                    var count24h = events.Count(e => e.Timestamp is not null && now - e.Timestamp <= TimeSpan.FromHours(24));
                    var count7d = events.Count(e => e.Timestamp is not null && now - e.Timestamp <= TimeSpan.FromDays(7));
                    var total = events.Count;
                    var last = events.OrderByDescending(e => e.Timestamp).FirstOrDefault()?.Timestamp;
                    var type = DeviceTypeFor(group.Key, events);
                    return new UsbFlappingDevice(
                        currentNames.Contains(group.Key) ? group.Key + " (conectado ahora)" : group.Key,
                        type,
                        count1h,
                        count24h,
                        count7d,
                        total,
                        last,
                        RiskFor(count1h, count24h, count7d, total),
                        ImpactFor(type),
                        "Probar otro puerto/cable, evitar hubs intermedios y cruzar la hora con stutter, cortes de audio, cámara/capturadora o ratón/teclado.");
                })
                .Where(item => item.CountTotal >= 2 || item.Risk != "Info")
                .OrderByDescending(item => RiskOrder(item.Risk))
                .ThenByDescending(item => item.Count24h)
                .ThenByDescending(item => item.CountTotal)
                .Take(20)
                .ToList();

            var message = devices.Count == 0
                ? "No se detectan reconexiones USB repetidas con las fuentes disponibles."
                : $"Se detectan {devices.Count} dispositivos/periféricos con eventos USB/PnP repetidos.";

            return Task.FromResult(new UsbFlappingReport(true, message, devices));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Warn("USB flapping collection failed.", ex);
            return Task.FromResult(new UsbFlappingReport(false, "USB flapping no disponible. La app continúa sin romperse.", Array.Empty<UsbFlappingDevice>()));
        }
    }

    private static IReadOnlyList<UsbQuerySpec> BuildQueries(int days)
    {
        var ms = days * 24L * 60L * 60L * 1000L;
        var time = $"TimeCreated[timediff(@SystemTime) <= {ms}]";
        return new[]
        {
            new UsbQuerySpec("System", "*[System[" + time + " and (" +
                                      "Provider[@Name='Microsoft-Windows-Kernel-PnP'] or " +
                                      "Provider[@Name='Microsoft-Windows-USB-USBHUB3'] or " +
                                      "Provider[@Name='USBHUB3'] or Provider[@Name='USBHUB'] or " +
                                      "Provider[@Name='Microsoft-Windows-DriverFrameworks-UserMode'] or " +
                                      "Provider[@Name='DriverFrameworks-UserMode']" +
                                      ")]]", 350),
            new UsbQuerySpec("Microsoft-Windows-DriverFrameworks-UserMode/Operational", $"*[System[{time}]]", 250)
        };
    }

    private IReadOnlyList<UsbEvent> ReadEvents(string logName, string xPath, int maxEvents)
    {
        var list = new List<UsbEvent>();
        try
        {
            var query = new EventLogQuery(logName, PathType.LogName, xPath)
            {
                ReverseDirection = true
            };
            using var reader = new EventLogReader(query);
            for (var i = 0; i < maxEvents; i++)
            {
                using var record = reader.ReadEvent();
                if (record is null)
                {
                    break;
                }

                var message = SafeDescription(record);
                if (!LooksUsbRelevant(record.ProviderName ?? string.Empty, logName, message))
                {
                    continue;
                }

                list.Add(new UsbEvent(
                    record.TimeCreated is null ? null : new DateTimeOffset(DateTime.SpecifyKind(record.TimeCreated.Value, DateTimeKind.Local)),
                    record.ProviderName ?? "No disponible",
                    record.Id,
                    message,
                    ExtractDeviceName(message)));
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"USB event query failed for {logName}.", ex);
        }

        return list;
    }

    private static string SafeDescription(EventRecord record)
    {
        try
        {
            return record.FormatDescription() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string ExtractDeviceName(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "Dispositivo USB/PnP sin nombre";
        }

        var compact = message.ReplaceLineEndings(" ").Trim();
        try
        {
            var instance = Regex.Match(compact, @"(?i)\b(?:USB|HID|SWD|BTHENUM|DISPLAY|AUDIO|VID)_?[\\#][A-Z0-9&_\-\\#]+", RegexOptions.None, TimeSpan.FromMilliseconds(200));
            if (instance.Success)
            {
                return MaskInstance(instance.Value);
            }

            var quoted = Regex.Match(compact, "\"(?<name>[^\"]{4,90})\"", RegexOptions.None, TimeSpan.FromMilliseconds(200));
            if (quoted.Success)
            {
                return quoted.Groups["name"].Value.Trim();
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return "Dispositivo USB/PnP sin nombre";
        }

        return compact.Length <= 90 ? compact : compact[..90];
    }

    private static string MaskInstance(string value)
    {
        var masked = value.Replace('#', '\\');
        var parts = masked.Split('\\', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length <= 3)
        {
            return masked;
        }

        return string.Join("\\", parts.Take(3)) + "\\[id]";
    }

    private static string NormalizeDeviceName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        try
        {
            return Regex.Replace(value.ReplaceLineEndings(" ").Trim(), @"\s+", " ", RegexOptions.None, TimeSpan.FromMilliseconds(200));
        }
        catch (RegexMatchTimeoutException)
        {
            return value.Length <= 90 ? value : value[..90];
        }
    }

    private static bool LooksUsbRelevant(string a, string b, string c)
    {
        var text = $"{a} {b} {c}".ToLowerInvariant();
        return text.Contains("usb") ||
               text.Contains("hid") ||
               text.Contains("driverframework") ||
               text.Contains("kernel-pnp") ||
               text.Contains("device not migrated") ||
               text.Contains("device configured") ||
               text.Contains("device started") ||
               text.Contains("device deleted") ||
               text.Contains("device install") ||
               text.Contains("camera") ||
               text.Contains("webcam") ||
               text.Contains("capture") ||
               text.Contains("audio") ||
               text.Contains("microphone") ||
               text.Contains("keyboard") ||
               text.Contains("mouse") ||
               text.Contains("hub");
    }

    private static string DeviceTypeFor(string name, IReadOnlyList<UsbEvent> events)
    {
        var text = (name + " " + string.Join(" ", events.Select(e => e.Message))).ToLowerInvariant();
        if (text.Contains("capture") || text.Contains("elgato") || text.Contains("cam link")) return "Capturadora";
        if (text.Contains("camera") || text.Contains("webcam") || text.Contains("video")) return "Cámara/video";
        if (text.Contains("audio") || text.Contains("microphone") || text.Contains("headset")) return "Audio USB";
        if (text.Contains("keyboard") || text.Contains("mouse") || text.Contains("hid")) return "HID/controles";
        if (text.Contains("hub")) return "Hub USB";
        return "USB/PnP";
    }

    private static string RiskFor(int count1h, int count24h, int count7d, int total)
    {
        if (count1h >= 5 || count24h >= 5)
        {
            return "Sospechoso fuerte";
        }

        if (count24h >= 3 || count7d >= 3 || total >= 5)
        {
            return "Revisar";
        }

        return "Info";
    }

    private static int RiskOrder(string risk)
    {
        return risk switch
        {
            "Sospechoso fuerte" => 2,
            "Revisar" => 1,
            _ => 0
        };
    }

    private static string ImpactFor(string type)
    {
        return type switch
        {
            "Capturadora" => "Compatible con cortes de captura, pantallazos negros, audio desincronizado o stutter al grabar/emitir.",
            "Cámara/video" => "Compatible con cortes de cámara, congelones de vídeo o problemas en OBS/Discord.",
            "Audio USB" => "Compatible con cortes de audio, micro desconectándose o Discord/OBS inestable.",
            "HID/controles" => "Compatible con microcortes de ratón/teclado/mando y stutters percibidos.",
            "Hub USB" => "Compatible con varios periféricos inestables si comparten hub/cable/alimentación.",
            _ => "Compatible con reconexiones de periféricos, stutter o cortes si coincide con el síntoma."
        };
    }

    private sealed record UsbQuerySpec(string LogName, string XPath, int MaxEvents);
    private sealed record UsbEvent(DateTimeOffset? Timestamp, string Provider, int? EventId, string Message, string DeviceName);
}
