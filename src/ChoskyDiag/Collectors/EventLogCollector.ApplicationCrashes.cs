using System.Diagnostics.Eventing.Reader;
using System.Text.RegularExpressions;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;


namespace ChoskyDiag.Collectors;

public sealed partial class EventLogCollector
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);

    private static IReadOnlyList<AppCrashEvidence> BuildApplicationCrashes(IReadOnlyList<EventLogSummary> grouped)
    {
        return grouped
            .Where(item => item.Category.Contains("Crash", StringComparison.OrdinalIgnoreCase) ||
                           item.Category.Contains("Error Reporting", StringComparison.OrdinalIgnoreCase) ||
                           item.Provider.Contains("Application Error", StringComparison.OrdinalIgnoreCase))
            .Select(item =>
            {
                var parsed = ParseApplicationCrash(item.Message);
                return new AppCrashEvidence(
                    parsed.Executable,
                    parsed.Module,
                    parsed.ExceptionCode,
                    item.Count,
                    item.FirstSeen,
                    item.LastSeen,
                    item.Provider,
                    item.EventId,
                    Truncate(item.Message, 220));
            })
            .GroupBy(item => new { item.Executable, item.Module, item.ExceptionCode, item.Provider, item.EventId })
            .Select(group =>
            {
                var ordered = group.OrderBy(item => item.FirstSeen).ToList();
                var last = ordered.OrderByDescending(item => item.LastSeen).First();
                return last with
                {
                    Count = group.Sum(item => item.Count),
                    FirstSeen = ordered.First().FirstSeen,
                    LastSeen = last.LastSeen
                };
            })
            .OrderByDescending(item => item.Count)
            .ThenByDescending(item => item.LastSeen)
            .Take(20)
            .ToList();
    }


    internal static (string Executable, string Module, string ExceptionCode) ParseApplicationCrash(string message)
    {
        var executable = MatchValue(message,
            @"(?im)(?:Faulting application name|Nombre de la aplicación con errores):\s*(?<value>[^,\r\n]+)",
            @"(?im)\b(?<value>[\w.-]+\.exe)\b");
        var module = MatchValue(message,
            @"(?im)(?:Faulting module name|Nombre del módulo con errores):\s*(?<value>[^,\r\n]+)",
            @"(?im)(?:module|módulo)[^\r\n]*\b(?<value>[\w.-]+\.(?:dll|exe|sys))\b");
        var exceptionCode = MatchValue(message,
            @"(?im)(?:Exception code|Código de excepción):\s*(?<value>0x[0-9a-f]+)",
            @"(?im)\b(?<value>0x[0-9a-f]{4,16})\b");

        return (
            string.IsNullOrWhiteSpace(executable) ? "No visible" : executable,
            string.IsNullOrWhiteSpace(module) ? "No visible" : module,
            string.IsNullOrWhiteSpace(exceptionCode) ? "No visible" : exceptionCode);
    }


    private static string MatchValue(string text, params string[] patterns)
    {
        foreach (var pattern in patterns)
        {
            try
            {
                var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
                if (match.Success)
                {
                    return match.Groups["value"].Value.Trim();
                }
            }
            catch (RegexMatchTimeoutException)
            {
                return string.Empty;
            }
        }

        return string.Empty;
    }


}
