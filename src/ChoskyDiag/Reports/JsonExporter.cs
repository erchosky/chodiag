using System.Text.Json;
using System.Text.Json.Serialization;
using ChoskyDiag.Analysis;

namespace ChoskyDiag.Reports;

public sealed class JsonExporter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string Export(DiagnosticResult result)
    {
        return JsonSerializer.Serialize(result, Options);
    }
}
