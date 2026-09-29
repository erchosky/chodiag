using System.IO.Compression;
using System.Text.Json;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Reports;

namespace ChoskyDiag.Packaging;

public static class SupportPackService
{
    public static string Create(ReportPaths reportPaths, AppPaths paths, ExecutionContextInfo context, AuxiliaryDiagnosticsReport auxiliary)
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var zipPath = Path.Combine(paths.ReportsDirectory, $"Chodiag-Support-Pack-{timestamp}.zip");
        var readmePath = Path.Combine(paths.ReportsDirectory, "README-support-pack.txt");
        File.WriteAllText(readmePath, "Chodiag Support Pack\n========================\n\nDiagnostico portable y read-only. No instala nada, no borra archivos, no modifica registro, servicios, firewall ni drivers.\n\nContiene informes generados localmente para revision de soporte.\n\nPrivacidad: por defecto los informes principales y el log van enmascarados. Los artefactos externos brutos de dxdiag/msinfo/powercfg/batteryreport y el log sin enmascarar solo se incluyen si se ejecuta con --full-private-data.\n");

        var suffix = 1;
        while (File.Exists(zipPath))
        {
            zipPath = Path.Combine(paths.ReportsDirectory, $"Chodiag-Support-Pack-{timestamp}-{suffix}.zip");
            suffix++;
        }

        var included = new List<SupportPackFile>();
        var manifestPath = Path.Combine(paths.ReportsDirectory, "support-pack-manifest.json");
        var plannedFiles = new List<string>
        {
            reportPaths.Html,
            reportPaths.Txt,
            reportPaths.TechnicalTxt,
            reportPaths.ChatGptTxt,
            reportPaths.Json,
            reportPaths.PrivacyManifestJson,
            reportPaths.PrivacySummaryTxt,
            context.FullPrivateData ? paths.LogPath : WriteRedactedLog(paths),
            readmePath
        };

        if (context.FullPrivateData)
        {
            plannedFiles.AddRange(new[]
            {
                Path.Combine(paths.ReportsDirectory, "dxdiag.txt"),
                Path.Combine(paths.ReportsDirectory, "msinfo32.txt"),
                Path.Combine(paths.ReportsDirectory, "powercfg-energy.html"),
                Path.Combine(paths.ReportsDirectory, "battery-report.html")
            });
        }

        foreach (var file in plannedFiles.Where(File.Exists))
        {
            included.Add(new SupportPackFile(Path.GetFileName(file), PackPath(file, paths), Sha256OfFile(file)));
        }

        var manifest = new SupportPackManifest(
            DateTimeOffset.Now,
            context.Version,
            context.Mode.ToString(),
            context.FullPrivateData,
            context.PrivacyMode,
            context.EventDays,
            context.NetworkMode,
            context.SafeMode,
            context.MatrixIntroActive,
            new[]
            {
                $"dxdiag: {auxiliary.DxDiag.Message}",
                $"msinfo: {auxiliary.MsInfo.Message}",
                $"powercfg /energy: {auxiliary.PowerCfg.Message}",
                $"batteryreport: {auxiliary.Battery.Message}",
                "Disco: Chodiag revisa espacio, tipo de disco, eventos de almacenamiento y señales visibles. No realiza lectura profunda de salud interna del disco."
            },
            included);

        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
        included.Add(new SupportPackFile(Path.GetFileName(manifestPath), PackPath(manifestPath, paths), Sha256OfFile(manifestPath)));

        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var file in included)
        {
            AddIfExists(archive, SourcePath(file.PackPath, paths), file.PackPath);
        }

        return zipPath;
    }

    /// <summary>
    /// El log contiene rutas absolutas (con el usuario de Windows) y nombre del equipo.
    /// En modo enmascarado el support-pack lleva una copia redactada línea a línea.
    /// </summary>
    private static string WriteRedactedLog(AppPaths paths)
    {
        var redactedPath = Path.Combine(paths.LogsDirectory, $"{AppInfo.ProductName}-redacted.log");
        var lines = File.Exists(paths.LogPath)
            ? File.ReadLines(paths.LogPath).Select(PrivacyRedactor.RedactText).ToList()
            : new List<string>();
        File.WriteAllLines(redactedPath, lines);
        return redactedPath;
    }

    private static void AddIfExists(ZipArchive archive, string path, string entryName)
    {
        if (File.Exists(path))
        {
            archive.CreateEntryFromFile(path, entryName.Replace('\\', '/'), CompressionLevel.Optimal);
        }
    }

    private static string PackPath(string path, AppPaths paths)
    {
        var fullPath = Path.GetFullPath(path);
        var reportsDirectory = Path.GetFullPath(paths.ReportsDirectory);
        var logsDirectory = Path.GetFullPath(paths.LogsDirectory);

        if (fullPath.StartsWith(reportsDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return "reports/" + Path.GetRelativePath(reportsDirectory, fullPath).Replace('\\', '/');
        }

        if (fullPath.StartsWith(logsDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return "logs/" + Path.GetRelativePath(logsDirectory, fullPath).Replace('\\', '/');
        }

        return Path.GetFileName(fullPath);
    }

    private static string SourcePath(string packPath, AppPaths paths)
    {
        var normalized = packPath.Replace('/', Path.DirectorySeparatorChar);
        if (normalized.StartsWith("reports" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(paths.ReportsDirectory, normalized["reports/".Length..]);
        }

        if (normalized.StartsWith("logs" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(paths.LogsDirectory, normalized["logs/".Length..]);
        }

        return Path.Combine(paths.ReportsDirectory, normalized);
    }
}

public sealed record SupportPackManifest(
    DateTimeOffset GeneratedAt,
    string Version,
    string Mode,
    bool FullPrivateData,
    string PrivacyMode,
    int EventDays,
    string NetworkMode,
    bool SafeMode,
    bool MatrixIntroActive,
    IReadOnlyList<string> ToolExecutions,
    IReadOnlyList<SupportPackFile> Files);

public sealed record SupportPackFile(
    string Name,
    string PackPath,
    string Sha256);
