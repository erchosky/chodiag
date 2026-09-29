using System.Security.Cryptography;
using ChoskyDiag.Analysis;

namespace ChoskyDiag.Common;

/// <summary>Formatos compartidos por consola, informes y análisis.</summary>
public static class DisplayFormat
{
    public static string FormatGb(long bytes) => (bytes / 1024d / 1024d / 1024d).ToString("0.0");

    public static string FormatMb(long bytes) => (bytes / 1024d / 1024d).ToString("0");

    public static string FormatLinkSpeed(long? bitsPerSecond)
    {
        if (bitsPerSecond is null || bitsPerSecond <= 0)
        {
            return "No disponible";
        }

        return bitsPerSecond >= 1_000_000_000
            ? $"{bitsPerSecond.Value / 1_000_000_000d:0.#} Gbps"
            : $"{bitsPerSecond.Value / 1_000_000d:0.#} Mbps";
    }

    public static string FormatSeverity(Severity severity) => severity switch
    {
        Severity.Critical => "Crítico",
        Severity.Warning => "Revisar",
        Severity.Info => "Info",
        Severity.Ok => "OK",
        _ => severity.ToString()
    };

    public static string FormatDate(DateTimeOffset? value) =>
        value is null ? "No disponible" : value.Value.ToString("yyyy-MM-dd HH:mm:ss zzz");

    public static string FormatShortDate(DateTimeOffset? value) =>
        value is null ? "No disponible" : value.Value.ToString("yyyy-MM-dd HH:mm");

    public static string FormatUptime(TimeSpan? uptime) =>
        uptime is null ? "No disponible" : $"{uptime.Value.Days}d {uptime.Value.Hours}h {uptime.Value.Minutes}m";

    public static string Sha256OfFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
