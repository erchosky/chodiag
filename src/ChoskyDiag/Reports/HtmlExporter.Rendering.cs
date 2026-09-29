using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;

namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private static string SeverityClass(Severity severity)
    {
        return severity switch
        {
            Severity.Critical => "sev-critical",
            Severity.Warning => "sev-warning",
            Severity.Ok => "sev-ok",
            _ => "sev-info"
        };
    }

    private static void Card(StringBuilder sb, string label, string value)
    {
        sb.AppendLine($"<div class=\"card\"><strong>{H(label)} {CopyButton(value)}</strong><span>{H(value)}</span></div>");
    }

    private static void Row(StringBuilder sb, string key, string value)
    {
        sb.AppendLine($"<tr><td>{H(key)}</td><td>{H(value)} {CopyButton(value)}</td></tr>");
    }

    private static void Row(StringBuilder sb, string key, string value, string detail)
    {
        sb.AppendLine($"<tr><td>{H(key)}</td><td>{H(value)} {CopyButton(value)}</td><td>{H(detail)} {CopyButton(detail)}</td></tr>");
    }

    private static string CopyButton(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return $"<button class=\"copy-btn\" type=\"button\" data-copy=\"{H(value)}\" title=\"Copiar\">Copiar</button>";
    }

    private static void AppendCopyScript(StringBuilder sb)
    {
        sb.AppendLine("""
<script>
(() => {
  try {
    document.querySelectorAll('[data-copy]').forEach((button) => {
      button.addEventListener('click', async () => {
        try {
          await navigator.clipboard.writeText(button.getAttribute('data-copy') || '');
          const old = button.textContent;
          button.textContent = 'Copiado';
          setTimeout(() => button.textContent = old, 900);
        } catch {
          button.textContent = 'No copiado';
        }
      });
    });
  } catch {}
})();
</script>
""");
    }

    private static void EmptyRow(StringBuilder sb, int colSpan, string value = "No disponible")
    {
        sb.AppendLine($"<tr><td colspan=\"{colSpan}\">{H(value)}</td></tr>");
    }

    private static string H(string? value)
    {
        return HtmlComponents.Encode(value);
    }

    private static string FormatSensor(float? value, string unit)
    {
        return value is null ? "N/D" : $"{value.Value:0} {unit}";
    }

    private static double ClampPercent(double value)
    {
        return Math.Clamp(value, 0, 100);
    }

    private static string BarClass(double usedPercent)
    {
        return usedPercent >= 90 ? "crit" : usedPercent >= 80 ? "warn" : string.Empty;
    }



    private static string Short(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Sin mensaje disponible";
        }

        value = value.ReplaceLineEndings(" ").Trim();
        return value.Length <= max ? value : value[..max] + "...";
    }

    private static string FormatNullable(double? value)
    {
        return value is null ? "N/D" : value.Value.ToString("0.0");
    }

}
