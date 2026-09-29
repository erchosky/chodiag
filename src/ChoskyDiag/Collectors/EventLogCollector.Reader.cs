using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Xml.Linq;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;


namespace ChoskyDiag.Collectors;

public sealed partial class EventLogCollector
{
    private IReadOnlyList<EventLogSummary> ReadWithEventLogReader(string logName, string xPath, int maxEvents, List<string> warnings, CancellationToken cancellationToken)
    {
        var list = new List<EventLogSummary>();
        try
        {
            var query = new EventLogQuery(logName, PathType.LogName, xPath)
            {
                ReverseDirection = true
            };
            using var reader = new EventLogReader(query);
            for (var i = 0; i < maxEvents; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var record = reader.ReadEvent();
                if (record is null)
                {
                    break;
                }

                var item = ConvertRecord(record, logName);
                if (ShouldKeep(item))
                {
                    list.Add(item);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var warning = $"EventLogReader falló para {logName}.";
            warnings.Add(warning);
            _logger.Warn(warning, ex);
        }

        return list;
    }


    private static EventLogSummary ConvertRecord(EventRecord record, string fallbackLog)
    {
        var log = string.IsNullOrWhiteSpace(record.LogName) ? fallbackLog : record.LogName;
        var provider = record.ProviderName ?? "No disponible";
        var message = SafeDescription(record);
        var classification = Classify(log, provider, record.Id, message);
        DateTimeOffset? timestamp = record.TimeCreated is null ? null : new DateTimeOffset(DateTime.SpecifyKind(record.TimeCreated.Value, DateTimeKind.Local));

        return new EventLogSummary(
            timestamp,
            log,
            provider,
            record.Id,
            record.LevelDisplayName ?? LevelName(record.Level),
            Truncate(message, 700),
            classification.Category,
            classification.SuspectedArea,
            classification.Recommendation,
            1,
            timestamp,
            timestamp);
    }


    private async Task<IReadOnlyList<EventLogSummary>> ReadWithWevtutilXmlAsync(string logName, string xPath, int maxEvents, List<string> warnings, CancellationToken cancellationToken)
    {
        try
        {
            var output = await RunWevtutilAsync($"qe \"{logName}\" /q:\"{xPath}\" /f:xml /rd:true /c:{maxEvents}", cancellationToken);
            return ParseWevtutilXml(logName, output, warnings);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var warning = $"wevtutil XML falló para {logName}.";
            warnings.Add(warning);
            _logger.Warn(warning, ex);
            return Array.Empty<EventLogSummary>();
        }
    }


    private static IReadOnlyList<EventLogSummary> ParseWevtutilXml(string fallbackLog, string output, List<string> warnings)
    {
        var items = new List<EventLogSummary>();
        if (string.IsNullOrWhiteSpace(output))
        {
            return items;
        }

        try
        {
            var wrapped = "<Events>" + output + "</Events>";
            var document = XDocument.Parse(wrapped, LoadOptions.PreserveWhitespace);
            XNamespace ns = "http://schemas.microsoft.com/win/2004/08/events/event";

            foreach (var ev in document.Root?.Elements(ns + "Event") ?? Enumerable.Empty<XElement>())
            {
                var system = ev.Element(ns + "System");
                if (system is null)
                {
                    continue;
                }

                var provider = system.Element(ns + "Provider")?.Attribute("Name")?.Value ?? "No disponible";
                var eventId = TryInt(system.Element(ns + "EventID")?.Value);
                var levelValue = TryInt(system.Element(ns + "Level")?.Value);
                var log = system.Element(ns + "Channel")?.Value ?? fallbackLog;
                var time = ParseSystemTime(system.Element(ns + "TimeCreated")?.Attribute("SystemTime")?.Value);
                var message = ExtractXmlMessage(ev, ns);
                var classification = Classify(log, provider, eventId, message);
                var item = new EventLogSummary(
                    time,
                    log,
                    provider,
                    eventId,
                    LevelName(levelValue),
                    Truncate(message, 700),
                    classification.Category,
                    classification.SuspectedArea,
                    classification.Recommendation,
                    1,
                    time,
                    time);

                if (ShouldKeep(item))
                {
                    items.Add(item);
                }
            }
        }
        catch (Exception ex)
        {
            warnings.Add($"No se pudo parsear XML de {fallbackLog}.");
            warnings.Add(ex.GetType().Name);
        }

        return items;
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


    private static async Task<string> RunWevtutilAsync(string arguments, CancellationToken cancellationToken)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = "wevtutil.exe",
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        process.Start();
        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            await process.WaitForExitAsync(cancellationToken).WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        }
        catch
        {
            TryKill(process);
            throw;
        }

        _ = await errorTask;
        return await outputTask;
    }


    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // The process may already have exited or be inaccessible.
        }
    }


    private static string ExtractXmlMessage(XElement ev, XNamespace ns)
    {
        var eventData = ev.Element(ns + "EventData") ?? ev.Element(ns + "UserData");
        if (eventData is null)
        {
            return string.Empty;
        }

        return string.Join(" ", eventData.Descendants().Select(element => element.Value.Trim()).Where(value => value.Length > 0));
    }


    private static DateTimeOffset? ParseSystemTime(string? value)
    {
        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out var parsed) ? parsed : null;
    }


    private static int? TryInt(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
    }


    private static string LevelName(int? level)
    {
        return level switch
        {
            1 => "Critical",
            2 => "Error",
            3 => "Warning",
            4 => "Information",
            5 => "Verbose",
            _ => "No disponible"
        };
    }


    private static string Truncate(string value, int maxLength)
    {
        value = value.ReplaceLineEndings(" ").Trim();
        return value.Length <= maxLength ? value : value[..maxLength] + "...";
    }


}
