using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;


namespace ChoskyDiag.Collectors;

public sealed partial class EventLogCollector
{
    private static EventSummary BuildSummary(IReadOnlyList<EventLogSummary> events, IReadOnlyList<string> warnings)
    {
        var unexpected = events.Where(IsUnexpectedShutdown).ToList();
        var lastBoot = events
            .Where(e => e.Log.Equals("System", StringComparison.OrdinalIgnoreCase) &&
                        e.Provider.Contains("Kernel-General", StringComparison.OrdinalIgnoreCase) &&
                        e.EventId == 12)
            .OrderByDescending(e => e.LastSeen)
            .FirstOrDefault()?.LastSeen;
        TimeSpan? uptime = lastBoot is null ? null : DateTimeOffset.Now - lastBoot.Value;

        return new EventSummary(
            CountSince(unexpected, _ => true, TimeSpan.FromDays(1)),
            CountSince(unexpected, _ => true, TimeSpan.FromDays(7)),
            CountSince(unexpected, _ => true, TimeSpan.FromDays(30)),
            CountSince(events, IsKernelPower41, TimeSpan.FromDays(30)),
            CountSince(events, IsEventLog6008, TimeSpan.FromDays(30)),
            CountSince(events, IsBugCheck, TimeSpan.FromDays(30)),
            CountSince(events, e => e.Category == "Hardware", TimeSpan.FromDays(30)),
            CountSince(events, e => e.Category == "Disk", TimeSpan.FromDays(30)),
            CountSince(events, e => e.Category == "GPU/Driver" || e.Category == "GPU/Driver TDR", TimeSpan.FromDays(30)),
            CountSince(events, e => e.Category == "Windows Update", TimeSpan.FromDays(30)),
            unexpected.OrderByDescending(e => e.LastSeen).FirstOrDefault()?.LastSeen,
            lastBoot,
            uptime,
            warnings.Count,
            warnings.Distinct().Take(12).ToList());
    }


    private static bool ShouldKeep(EventLogSummary item)
    {
        return item.Category != "Unknown" ||
               IsCritical(item) ||
               IsError(item);
    }


    private static bool IsUnexpectedShutdown(EventLogSummary item)
    {
        return IsKernelPower41(item) || IsEventLog6008(item);
    }


    private static bool IsKernelPower41(EventLogSummary item)
    {
        return item.Log.Equals("System", StringComparison.OrdinalIgnoreCase) &&
               item.Provider.Contains("Kernel-Power", StringComparison.OrdinalIgnoreCase) &&
               item.EventId == 41;
    }


    private static bool IsEventLog6008(EventLogSummary item)
    {
        return item.Log.Equals("System", StringComparison.OrdinalIgnoreCase) &&
               item.Provider.Contains("EventLog", StringComparison.OrdinalIgnoreCase) &&
               item.EventId == 6008;
    }


    private static bool IsBugCheck(EventLogSummary item)
    {
        return item.Log.Equals("System", StringComparison.OrdinalIgnoreCase) &&
               item.EventId == 1001 &&
               (item.Provider.Contains("BugCheck", StringComparison.OrdinalIgnoreCase) ||
                item.Provider.Contains("WER-SystemErrorReporting", StringComparison.OrdinalIgnoreCase));
    }


    private static bool IsCritical(EventLogSummary item)
    {
        return item.Level.Contains("Critical", StringComparison.OrdinalIgnoreCase) ||
               item.Level.Contains("Crítico", StringComparison.OrdinalIgnoreCase);
    }


    private static bool IsError(EventLogSummary item)
    {
        return item.Level.Contains("Error", StringComparison.OrdinalIgnoreCase);
    }


    private static int CountSince(IEnumerable<EventLogSummary> events, Func<EventLogSummary, bool> predicate, TimeSpan window)
    {
        var since = DateTimeOffset.Now - window;
        return events.Where(predicate).Where(e => (e.LastSeen ?? e.Timestamp) is { } time && time >= since).Sum(e => e.Count);
    }


    private static EventLogReport Empty(string message)
    {
        return new EventLogReport(false, message, EmptySummary(), 0, 0, 0, 0, 0, 0, 0, EmptyEvidence(), Array.Empty<EventLogSummary>());
    }


    private static EventSummary EmptySummary()
    {
        return new EventSummary(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, null, null, null, 0, Array.Empty<string>());
    }


    private static EventEvidenceSummary BuildEvidenceSummary(IReadOnlyList<EventLogSummary> grouped)
    {
        var groups = grouped
            .Select(item => new EventEvidenceGroup(
                GroupName(item),
                ImportanceOf(item),
                item.Count,
                item.FirstSeen,
                item.LastSeen,
                item.Provider,
                item.EventId,
                Truncate(item.Message, 220),
                item.Recommendation))
            .ToList();

        return new EventEvidenceSummary(
            groups.Where(group => group.Importance == "crítico" || group.Importance == "revisar").Take(24).ToList(),
            groups.Where(group => group.Importance == "ignorar por ahora").Take(24).ToList(),
            groups.Where(group => group.Importance == "requiere contexto" || group.Importance == "informativo").Take(24).ToList(),
            BuildApplicationCrashes(grouped));
    }


    private static string GroupName(EventLogSummary item)
    {
        return item.Category switch
        {
            "Power" when item.SuspectedArea.Contains("Kernel-Power", StringComparison.OrdinalIgnoreCase) => "Kernel-Power 41",
            "Power" when item.SuspectedArea.Contains("EventLog 6008", StringComparison.OrdinalIgnoreCase) => "EventLog 6008",
            "BSOD" => "BugCheck 1001",
            "Hardware" => "WHEA",
            "Disk" => "Disk/Ntfs/storage",
            "GPU/Driver TDR" => "Display 4101 / TDR",
            "GPU/Driver" => "Display/nvlddmkm",
            "Memory/OOM" => "Resource Exhaustion / OOM",
            "CPU Throttling" => "Kernel-Processor-Power 37",
            "Application Crash" or "Anticheat Crash" => item.SuspectedArea,
            "Windows Error Reporting" => "Windows Error Reporting",
            "Windows Update" => "Windows Update",
            "Defender/Security" => "Defender",
            "DistributedCOM" => "DistributedCOM",
            "TPM" => "TPM",
            "Security/Virtualization" => "Kernel-Boot / VBS",
            "Shutdown" when item.SuspectedArea.Contains("User32", StringComparison.OrdinalIgnoreCase) => "User32 shutdown",
            "Service" => "Service Control Manager",
            _ => item.SuspectedArea
        };
    }


    internal static string ImportanceOf(EventLogSummary item)
    {
        return item.Category switch
        {
            "BSOD" or "Hardware" or "Disk" or "GPU/Driver TDR" or "CPU Throttling" => "crítico",
            "Memory/OOM" => item.Count >= 2 ? "revisar" : "requiere contexto",
            "GPU/Driver" => "crítico",
            "Power" when item.Count >= 2 => "crítico",
            "Power" => "revisar",
            "Anticheat Crash" => item.Count >= 3 ? "revisar" : "requiere contexto",
            "Application Crash" => item.Count >= 5 ? "revisar" : "requiere contexto",
            "Windows Error Reporting" => item.Count >= 5 ? "revisar" : "requiere contexto",
            "Windows Update" or "Defender/Security" or "Service" => "requiere contexto",
            "Shutdown" => "informativo",
            "DistributedCOM" or "TPM" or "Security/Virtualization" or "Display/HDR" or "Boot" => "ignorar por ahora",
            _ => IsError(item) ? "requiere contexto" : "informativo"
        };
    }


    private static EventEvidenceSummary EmptyEvidence()
    {
        return new EventEvidenceSummary(
            Array.Empty<EventEvidenceGroup>(),
            Array.Empty<EventEvidenceGroup>(),
            Array.Empty<EventEvidenceGroup>(),
            Array.Empty<AppCrashEvidence>());
    }


}
