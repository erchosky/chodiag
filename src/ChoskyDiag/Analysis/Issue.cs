namespace ChoskyDiag.Analysis;

public sealed record Issue(
    string Code,
    Severity Severity,
    string Title,
    string Message,
    IReadOnlyDictionary<string, string> Data);
