using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Personality;

namespace ChoskyDiag.Reports;

public sealed class ReportGenerationService
{
    private readonly TemplateRenderer _renderer;

    public ReportGenerationService(TemplateRenderer renderer)
    {
        _renderer = renderer;
    }

    public ReportPaths GenerateAndWrite(DiagnosticResult reportResult, PersonalityMode mode, ExecutionContextInfo context, AppPaths paths)
    {
        var human = new HumanReportGenerator(_renderer).Generate(reportResult, mode, context);
        var technical = new TechnicalReportGenerator().Generate(reportResult, context);
        var chatGpt = new ChatGptReportGenerator(_renderer).Generate(reportResult, mode, context);
        var json = new JsonExporter().Export(reportResult);
        var html = new HtmlExporter(_renderer).Export(reportResult, mode, context);

        var preview = new ReportPathsPreview(new[]
        {
            Path.GetFileName(paths.HtmlReportPath),
            Path.GetFileName(paths.TxtReportPath),
            Path.GetFileName(paths.TechnicalReportPath),
            Path.GetFileName(paths.ChatGptReportPath),
            Path.GetFileName(paths.JsonReportPath),
            Path.GetFileName(paths.PrivacyManifestPath),
            Path.GetFileName(paths.PrivacySummaryPath)
        });
        var privacy = new PrivacyManifestGenerator().Generate(context, preview);

        return new ReportWriter().WriteAll(
            paths.TxtReportPath,
            paths.TechnicalReportPath,
            paths.ChatGptReportPath,
            paths.JsonReportPath,
            paths.HtmlReportPath,
            paths.PrivacyManifestPath,
            paths.PrivacySummaryPath,
            human,
            technical,
            chatGpt,
            json,
            html,
            privacy.Json,
            privacy.Summary);
    }
}
