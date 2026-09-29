namespace ChoskyDiag.App;

/// <param name="BaseDirectory">Carpeta del ejecutable (assets).</param>
/// <param name="BaseOutputDirectory">Carpeta donde se escriben reports/ y logs/.</param>
/// <param name="UsingFallbackLocation">True si la carpeta del ejecutable no era escribible.</param>
public sealed record AppPaths(
    string BaseDirectory,
    string BaseOutputDirectory,
    bool UsingFallbackLocation,
    string ReportsDirectory,
    string LogsDirectory,
    string TxtReportPath,
    string TechnicalReportPath,
    string ChatGptReportPath,
    string JsonReportPath,
    string HtmlReportPath,
    string PrivacyManifestPath,
    string PrivacySummaryPath,
    string LogPath)
{
    public static AppPaths Create(string? reportsDirectory = null) =>
        Create(reportsDirectory, AppContext.BaseDirectory, FallbackOutputDirectory());

    /// <summary>
    /// Chodiag es portable y escribe junto al EXE. Si esa carpeta es de solo lectura
    /// (Program Files, unidad protegida, ZIP abierto sin extraer...), usa
    /// %LOCALAPPDATA%\Chodiag en lugar de fallar.
    /// </summary>
    internal static AppPaths Create(string? reportsDirectory, string baseDirectory, string fallbackOutputDirectory)
    {
        var outputBase = baseDirectory;
        var usingFallback = false;
        if (!IsWritable(Path.Combine(baseDirectory, "logs")))
        {
            outputBase = fallbackOutputDirectory;
            usingFallback = true;
        }

        var resolvedReportsDirectory = string.IsNullOrWhiteSpace(reportsDirectory)
            ? Path.Combine(outputBase, "reports")
            : Path.GetFullPath(reportsDirectory);
        var logsDirectory = Path.Combine(outputBase, "logs");

        Directory.CreateDirectory(resolvedReportsDirectory);
        Directory.CreateDirectory(logsDirectory);

        return new AppPaths(
            baseDirectory,
            outputBase,
            usingFallback,
            resolvedReportsDirectory,
            logsDirectory,
            Path.Combine(resolvedReportsDirectory, $"{AppInfo.ProductName}-report.txt"),
            Path.Combine(resolvedReportsDirectory, $"{AppInfo.ProductName}-technical.txt"),
            Path.Combine(resolvedReportsDirectory, $"{AppInfo.ProductName}-for-ChatGPT.txt"),
            Path.Combine(resolvedReportsDirectory, $"{AppInfo.ProductName}-report.json"),
            Path.Combine(resolvedReportsDirectory, $"{AppInfo.ProductName}-report.html"),
            Path.Combine(resolvedReportsDirectory, $"{AppInfo.ProductName}-privacy-manifest.json"),
            Path.Combine(resolvedReportsDirectory, $"{AppInfo.ProductName}-privacy-summary.txt"),
            Path.Combine(logsDirectory, $"{AppInfo.ProductName}.log"));
    }

    private static string FallbackOutputDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.ProductName);

    private static bool IsWritable(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probe = Path.Combine(directory, $".write-test-{Guid.NewGuid():N}");
            File.WriteAllText(probe, string.Empty);
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}
