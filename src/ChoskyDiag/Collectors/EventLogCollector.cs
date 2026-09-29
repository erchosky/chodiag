using System.Diagnostics.Eventing.Reader;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;


namespace ChoskyDiag.Collectors;

public sealed partial class EventLogCollector
{
    private readonly SimpleLogger _logger;
    private readonly int _days;

    public EventLogCollector(SimpleLogger logger, int days = 30)
    {
        _logger = logger;
        _days = Math.Clamp(days, 1, 365);
    }


    public async Task<EventLogReport> CollectAsync(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Empty("Visor de eventos solo disponible en Windows.");
        }

        try
        {
            var rawEvents = new List<EventLogSummary>();
            var warnings = new List<string>();

            foreach (var query in BuildQueries(_days))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var read = ReadWithEventLogReader(query.LogName, query.XPath, query.MaxEvents, warnings, cancellationToken);
                if (read.Count == 0 && query.UseFallback)
                {
                    read = await ReadWithWevtutilXmlAsync(query.LogName, query.XPath, query.MaxEvents, warnings, cancellationToken);
                }

                rawEvents.AddRange(read);
            }

            var grouped = rawEvents
                .GroupBy(e => new { e.Log, e.Provider, e.EventId, e.Category, e.SuspectedArea })
                .Select(group =>
                {
                    DateTimeOffset? first = null;
                    DateTimeOffset? last = null;
                    EventLogSummary? sample = null;
                    var count = 0;
                    foreach (var item in group)
                    {
                        count++;
                        sample ??= item;
                        if (item.Timestamp is null)
                        {
                            continue;
                        }

                        if (first is null || item.Timestamp.Value < first.Value)
                        {
                            first = item.Timestamp;
                        }

                        if (last is null || item.Timestamp.Value >= last.Value)
                        {
                            last = item.Timestamp;
                            sample = item;
                        }
                    }

                    sample ??= group.First();
                    return sample with
                    {
                        Count = count,
                        FirstSeen = first,
                        LastSeen = last
                    };
                })
                .OrderByDescending(e => e.LastSeen)
                .Take(80)
                .ToList();

            var summary = BuildSummary(rawEvents, warnings);
            var evidence = BuildEvidenceSummary(grouped);
            return new EventLogReport(
                true,
                grouped.Count == 0 ? $"No se encontraron eventos relevantes en los últimos {_days} días." : $"Eventos relevantes leídos en modo solo lectura durante {_days} días.",
                summary,
                CountSince(rawEvents, e => IsCritical(e), TimeSpan.FromDays(7)),
                CountSince(rawEvents, e => IsError(e), TimeSpan.FromDays(7)),
                summary.UnexpectedShutdowns7d,
                CountSince(rawEvents, IsBugCheck, TimeSpan.FromDays(7)),
                CountSince(rawEvents, e => e.Category == "Disk", TimeSpan.FromDays(7)),
                CountSince(rawEvents, e => e.Category == "GPU/Driver" || e.Category == "GPU/Driver TDR", TimeSpan.FromDays(7)),
                CountSince(rawEvents, e => e.Category == "Windows Update", TimeSpan.FromDays(7)),
                evidence,
                grouped);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Warn("Event log collection failed.", ex);
            return Empty("No se pudo leer el Visor de eventos. La app continúa sin cambios.");
        }
    }

}
