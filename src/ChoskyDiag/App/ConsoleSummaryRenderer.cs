using ChoskyDiag.Reports;

namespace ChoskyDiag.App;

public static class ConsoleSummaryRenderer
{
    public static void PrintFinalSummary(ReportPaths reportPaths, AppPaths paths)
    {
        Console.WriteLine("====================================");
        Console.WriteLine("Chodiag terminado");
        Console.WriteLine("====================================");
        Console.WriteLine();
        Console.WriteLine("Informe TXT:");
        Console.WriteLine(reportPaths.Txt);
        Console.WriteLine();
        Console.WriteLine("Informe técnico TXT:");
        Console.WriteLine(reportPaths.TechnicalTxt);
        Console.WriteLine();
        Console.WriteLine("Informe para ChatGPT:");
        Console.WriteLine(reportPaths.ChatGptTxt);
        Console.WriteLine();
        Console.WriteLine("Informe JSON:");
        Console.WriteLine(reportPaths.Json);
        Console.WriteLine();
        Console.WriteLine("Informe HTML:");
        Console.WriteLine(reportPaths.Html);
        Console.WriteLine();
        Console.WriteLine("Privacy manifest:");
        Console.WriteLine(reportPaths.PrivacyManifestJson);
        Console.WriteLine();
        Console.WriteLine("Privacy summary:");
        Console.WriteLine(reportPaths.PrivacySummaryTxt);
        Console.WriteLine();
        Console.WriteLine("Log:");
        Console.WriteLine(paths.LogPath);
        Console.WriteLine();
    }
}
