using ChoskyDiag.App;
using ChoskyDiag.Logging;
using ChoskyDiag.Reports;

namespace ChoskyDiag.Packaging;

public static class OutputValidationService
{
    public static bool ValidateRequiredReports(ReportPaths reportPaths, AppPaths paths, SimpleLogger logger)
    {
        var required = new[]
        {
            ("Informe TXT", reportPaths.Txt),
            ("Informe técnico TXT", reportPaths.TechnicalTxt),
            ("Informe ChatGPT", reportPaths.ChatGptTxt),
            ("Informe JSON", reportPaths.Json),
            ("Informe HTML", reportPaths.Html),
            ("Privacy manifest", reportPaths.PrivacyManifestJson),
            ("Privacy summary", reportPaths.PrivacySummaryTxt),
            ("Log", paths.LogPath)
        };

        var ok = true;
        foreach (var (label, path) in required)
        {
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
            {
                ok = false;
                logger.Error($"Required report missing or empty: {label} -> {path}");
            }
        }

        if (ok)
        {
            logger.Info("All required reports generated successfully.");
        }

        return ok;
    }
}
