using System.Net;

namespace ChoskyDiag.Reports;

public static class HtmlComponents
{
    public static string Encode(string? value)
    {
        return WebUtility.HtmlEncode(value ?? string.Empty);
    }
}
