using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;


namespace ChoskyDiag.Collectors;

public sealed partial class EventLogCollector
{
    private static readonly string[] GeneralLogs =
    [
        "System",
        "Application",
        "Microsoft-Windows-WindowsUpdateClient/Operational",
        "Microsoft-Windows-Defender/Operational",
        "Microsoft-Windows-DiskDiagnostic/Operational"
    ];


    private static IReadOnlyList<EventQuerySpec> BuildQueries(int days)
    {
        var ms = days * 24L * 60L * 60L * 1000L;
        var time = $"TimeCreated[timediff(@SystemTime) <= {ms}]";
        var systemPower = "*[System[" + time + " and (" +
                          "(Provider[@Name='Microsoft-Windows-Kernel-Power'] and EventID=41) or " +
                          "(EventID=6008) or " +
                          "(Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] and EventID=1001) or " +
                          "(Provider[@Name='Microsoft-Windows-WHEA-Logger'] and (EventID=17 or EventID=18 or EventID=19)) or " +
                          "(Provider[@Name='Microsoft-Windows-Kernel-Processor-Power'] and EventID=37) or " +
                          "(Provider[@Name='Microsoft-Windows-Resource-Exhaustion-Detector'] and EventID=2004) or " +
                          "(Provider[@Name='Microsoft-Windows-Kernel-General'] and (EventID=12 or EventID=13)) or " +
                          "(Provider[@Name='Microsoft-Windows-Kernel-Boot'] and EventID=153) or " +
                          "(Provider[@Name='User32'] and EventID=1074) or " +
                          "Provider[@Name='Microsoft-Windows-TPM-WMI'] or Provider[@Name='TPM'] or " +
                          "Provider[@Name='Service Control Manager'] or " +
                          "(EventID=7 or EventID=11 or EventID=51 or EventID=153 or EventID=157) or " +
                          "Provider[@Name='disk'] or Provider[@Name='Disk'] or Provider[@Name='Ntfs'] or Provider[@Name='storahci'] or Provider[@Name='stornvme'] or Provider[@Name='nvme'] or Provider[@Name='volmgr'] or " +
                          "Provider[@Name='Display'] or Provider[@Name='nvlddmkm']" +
                          ")]]";
        var systemCriticalErrors = $"*[System[{time} and (Level=1 or Level=2)]]";
        var generalRelevant = $"*[System[{time} and (Level=1 or Level=2 or Level=3)]]";

        var specs = new List<EventQuerySpec>
        {
            new("System", systemPower, 300, true),
            new("System", systemCriticalErrors, 80, true)
        };

        foreach (var log in GeneralLogs.Where(log => log != "System"))
        {
            specs.Add(new EventQuerySpec(log, generalRelevant, 80, true));
        }

        return specs;
    }


    private sealed record EventQuerySpec(string LogName, string XPath, int MaxEvents, bool UseFallback);


}
