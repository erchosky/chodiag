using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

/// <summary>Reglas de estabilidad: eventos, BSOD, WHEA, TDR y uptime.</summary>
public sealed partial class DiagnosticEngine
{
    private static void AnalyzeEvents(EventLogReport events, List<Issue> issues)
    {
        if (!events.Available)
        {
            issues.Add(new Issue("ISSUE_EVENTLOG_NOT_AVAILABLE", Severity.Info, "Historial de eventos no disponible", events.Message, new Dictionary<string, string>()));
            return;
        }

        if (events.Summary.UnexpectedShutdowns30d > 0)
        {
            var severity = events.Summary.BugCheckCount30d >= 2 ||
                           events.Summary.UnexpectedShutdowns30d >= 3 &&
                           (events.Summary.BugCheckCount30d > 0 ||
                            events.Summary.WHEACount30d >= 3 ||
                            events.Summary.DiskEventCount30d > 0)
                ? Severity.Critical
                : Severity.Warning;
            issues.Add(new Issue("ISSUE_UNEXPECTED_SHUTDOWN", severity, "Apagados/reinicios inesperados", $"Se detectan apagados/reinicios inesperados en 30 días: {events.Summary.UnexpectedShutdowns30d}.", EventData(events)));
        }

        if (events.Summary.KernelPower41Count30d > 0)
        {
            issues.Add(new Issue("ISSUE_KERNEL_POWER_41", Severity.Warning, "Kernel-Power 41 detectado", "Kernel-Power 41 detectado: Windows se reinició sin apagado limpio.", EventData(events)));
        }

        if (events.Summary.EventLog6008Count30d > 0)
        {
            issues.Add(new Issue("ISSUE_EVENTLOG_6008", Severity.Warning, "Apagado anterior inesperado", "Windows registró un apagado anterior inesperado.", EventData(events)));
        }

        if (events.Summary.BugCheckCount30d > 0)
        {
            issues.Add(new Issue("ISSUE_BUGCHECK_RECENT", events.Summary.BugCheckCount30d >= 2 ? Severity.Critical : Severity.Warning, "Pantallazo azul registrado", $"BugChecks en 30 días: {events.Summary.BugCheckCount30d}.", EventData(events)));
        }
        else
        {
            issues.Add(new Issue("ISSUE_NO_BSOD_RECENT", Severity.Ok, "Sin BSOD recientes", "No hay BugChecks recientes en los eventos leídos.", EventData(events)));
        }

        if (events.Summary.WHEACount30d > 0)
        {
            issues.Add(new Issue("ISSUE_WHEA_RECENT", events.Summary.WHEACount30d >= 10 ? Severity.Critical : Severity.Warning, "Eventos WHEA recientes", "Eventos WHEA recientes: posible inestabilidad hardware si se repiten.", EventData(events)));
        }
        else
        {
            issues.Add(new Issue("ISSUE_NO_WHEA_RECENT", Severity.Ok, "Sin WHEA recientes", "No hay evidencia WHEA reciente en los eventos leídos.", EventData(events)));
        }

        var vanguardCrashes = events.Events
            .Where(item => item.Category == "Anticheat Crash" &&
                           item.SuspectedArea.Contains("Vanguard", StringComparison.OrdinalIgnoreCase))
            .Sum(item => item.Count);
        if (vanguardCrashes > 0)
        {
            issues.Add(new Issue(
                "ISSUE_RIOT_VANGUARD_CRASHES",
                vanguardCrashes >= 5 ? Severity.Warning : Severity.Info,
                "Riot Vanguard / vgm.exe falla",
                $"Riot Vanguard / vgm.exe está fallando repetidamente: {vanguardCrashes} crashes registrados.",
                new Dictionary<string, string>
                {
                    ["count"] = vanguardCrashes.ToString(),
                    ["process"] = "vgm.exe"
                }));
        }

        if (events.DiskEventsLast7Days > 0)
        {
            issues.Add(new Issue("ISSUE_EVENT_DISK_ERRORS", Severity.Warning, "Eventos de disco recientes", $"Eventos de disco/Ntfs/storage en 7 días: {events.DiskEventsLast7Days}.", EventData(events)));
        }

        if (events.GpuDriverEventsLast7Days > 0)
        {
            issues.Add(new Issue("ISSUE_EVENT_GPU_DRIVER", Severity.Warning, "Eventos GPU/driver recientes", $"Eventos GPU/driver en 7 días: {events.GpuDriverEventsLast7Days}.", EventData(events)));
        }

        if (events.WindowsUpdateErrorsLast7Days > 0)
        {
            issues.Add(new Issue("ISSUE_EVENT_WINDOWS_UPDATE", Severity.Info, "Eventos Windows Update", $"Eventos Windows Update relevantes en 7 días: {events.WindowsUpdateErrorsLast7Days}.", EventData(events)));
        }

        if (events.Summary.ParseWarningCount > 0)
        {
            issues.Add(new Issue("ISSUE_EVENTLOG_PARSE_WARNING", Severity.Info, "Avisos leyendo eventos", "Algunos logs no pudieron leerse o parsearse correctamente.", EventData(events)));
        }
    }

    private static void AnalyzeAdvancedDiagnostics(DiagnosticSnapshot snapshot, List<Issue> issues)
    {
        var advanced = snapshot.AdvancedDiagnostics;
        if (advanced.Tdr.Count30d > 0)
        {
            issues.Add(new Issue(
                "ISSUE_GPU_TDR",
                advanced.Tdr.Count30d >= 3 ? Severity.Warning : Severity.Info,
                "Driver GPU reset / TDR",
                $"{advanced.Tdr.Count30d} eventos TDR/driver reset. {advanced.Tdr.Explanation}",
                new Dictionary<string, string>
                {
                    ["count30d"] = advanced.Tdr.Count30d.ToString(),
                    ["lastSeen"] = advanced.Tdr.LastSeen?.ToString("O") ?? "No disponible"
                }));
        }

        if (advanced.ResourceExhaustion.Count30d > 0)
        {
            issues.Add(new Issue(
                "ISSUE_RESOURCE_EXHAUSTION",
                advanced.ResourceExhaustion.Count30d >= 2 ? Severity.Warning : Severity.Info,
                "Resource Exhaustion / memoria virtual",
                $"{advanced.ResourceExhaustion.Count30d} eventos de falta de recursos. {advanced.ResourceExhaustion.Explanation}",
                new Dictionary<string, string>
                {
                    ["count30d"] = advanced.ResourceExhaustion.Count30d.ToString(),
                    ["lastSeen"] = advanced.ResourceExhaustion.LastSeen?.ToString("O") ?? "No disponible"
                }));
        }

        if (advanced.Uptime.Uptime is { TotalDays: > 14 })
        {
            issues.Add(new Issue(
                "ISSUE_LONG_UPTIME",
                advanced.Uptime.Uptime.Value.TotalDays > 60 ? Severity.Warning : Severity.Info,
                "Uptime largo / Fast Startup",
                advanced.Uptime.Explanation,
                new Dictionary<string, string>
                {
                    ["uptimeDays"] = advanced.Uptime.Uptime.Value.TotalDays.ToString("0"),
                    ["state"] = advanced.Uptime.State
                }));
        }

        if (advanced.SystemFileCrashes.State == "Revisar")
        {
            issues.Add(new Issue(
                "ISSUE_SYSTEM_MODULE_CRASH_PATTERN",
                Severity.Warning,
                "Crashes en módulos base de Windows",
                advanced.SystemFileCrashes.Explanation,
                new Dictionary<string, string>
                {
                    ["distinctApps"] = advanced.SystemFileCrashes.DistinctApps.ToString(),
                    ["totalCrashes"] = advanced.SystemFileCrashes.TotalCrashes.ToString(),
                    ["modules"] = string.Join(", ", advanced.SystemFileCrashes.Modules)
                }));
        }

        if (advanced.ProcessorPowerLimits.Count30d > 0)
        {
            issues.Add(new Issue(
                "ISSUE_CPU_POWER_LIMIT_EVENT",
                Severity.Warning,
                "CPU limitada por firmware/energía",
                advanced.ProcessorPowerLimits.Explanation,
                new Dictionary<string, string>
                {
                    ["count30d"] = advanced.ProcessorPowerLimits.Count30d.ToString(),
                    ["lastSeen"] = advanced.ProcessorPowerLimits.LastSeen?.ToString("O") ?? "No disponible"
                }));
        }

        if (snapshot.Network.Bufferbloat.Executed && snapshot.Network.Bufferbloat.DeltaMs is > 20)
        {
            issues.Add(new Issue(
                "ISSUE_BUFFERBLOAT",
                snapshot.Network.Bufferbloat.DeltaMs > 60 ? Severity.Warning : Severity.Info,
                "Bufferbloat / ping bajo carga",
                snapshot.Network.Bufferbloat.Message,
                new Dictionary<string, string>
                {
                    ["baseLatencyMs"] = snapshot.Network.Bufferbloat.BaseLatencyMs?.ToString("0.0") ?? "No disponible",
                    ["loadedLatencyMs"] = snapshot.Network.Bufferbloat.LoadedLatencyMs?.ToString("0.0") ?? "No disponible",
                    ["deltaMs"] = snapshot.Network.Bufferbloat.DeltaMs?.ToString("0.0") ?? "No disponible"
                }));
        }
    }

    private static IReadOnlyDictionary<string, string> EventData(EventLogReport events)
    {
        return new Dictionary<string, string>
        {
            ["critical"] = events.CriticalLast7Days.ToString(),
            ["errors"] = events.ErrorsLast7Days.ToString(),
            ["unexpectedShutdowns"] = events.UnexpectedShutdownsLast7Days.ToString(),
            ["unexpectedShutdowns30d"] = events.Summary.UnexpectedShutdowns30d.ToString(),
            ["kernelPower41_30d"] = events.Summary.KernelPower41Count30d.ToString(),
            ["eventLog6008_30d"] = events.Summary.EventLog6008Count30d.ToString(),
            ["bugChecks"] = events.BugChecksLast7Days.ToString(),
            ["bugChecks30d"] = events.Summary.BugCheckCount30d.ToString(),
            ["diskEvents"] = events.DiskEventsLast7Days.ToString(),
            ["gpuEvents"] = events.GpuDriverEventsLast7Days.ToString(),
            ["whea30d"] = events.Summary.WHEACount30d.ToString()
        };
    }
}
