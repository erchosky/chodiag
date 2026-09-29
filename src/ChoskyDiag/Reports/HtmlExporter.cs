using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;


namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private readonly TemplateRenderer _renderer;

    public HtmlExporter(TemplateRenderer renderer)
    {
        _renderer = renderer;
    }

    public string Export(DiagnosticResult result, PersonalityMode mode, ExecutionContextInfo context)
    {
        return ExportPremium(result, mode, context);
    }
}
