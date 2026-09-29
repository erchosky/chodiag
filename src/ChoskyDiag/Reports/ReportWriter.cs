namespace ChoskyDiag.Reports;

public sealed class ReportWriter
{
    public ReportPaths WriteAll(
        string txtPath,
        string technicalTxtPath,
        string chatGptTxtPath,
        string jsonPath,
        string htmlPath,
        string privacyManifestPath,
        string privacySummaryPath,
        string humanTxt,
        string technicalTxt,
        string chatGptTxt,
        string json,
        string html,
        string privacyManifest,
        string privacySummary)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(txtPath) ?? ".");
        Directory.CreateDirectory(Path.GetDirectoryName(technicalTxtPath) ?? ".");
        Directory.CreateDirectory(Path.GetDirectoryName(chatGptTxtPath) ?? ".");
        Directory.CreateDirectory(Path.GetDirectoryName(jsonPath) ?? ".");
        Directory.CreateDirectory(Path.GetDirectoryName(htmlPath) ?? ".");
        Directory.CreateDirectory(Path.GetDirectoryName(privacyManifestPath) ?? ".");
        Directory.CreateDirectory(Path.GetDirectoryName(privacySummaryPath) ?? ".");

        File.WriteAllText(txtPath, humanTxt);
        File.WriteAllText(technicalTxtPath, technicalTxt);
        File.WriteAllText(chatGptTxtPath, chatGptTxt);
        File.WriteAllText(jsonPath, json);
        File.WriteAllText(htmlPath, html);
        File.WriteAllText(privacyManifestPath, privacyManifest);
        File.WriteAllText(privacySummaryPath, privacySummary);

        return new ReportPaths(txtPath, technicalTxtPath, chatGptTxtPath, jsonPath, htmlPath, privacyManifestPath, privacySummaryPath);
    }
}

public sealed record ReportPaths(string Txt, string TechnicalTxt, string ChatGptTxt, string Json, string Html, string PrivacyManifestJson, string PrivacySummaryTxt);
