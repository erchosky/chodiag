using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

/// <summary>Lectura de los informes de dxdiag y msinfo32.</summary>
public sealed partial class AuxiliaryDiagnosticsCollector
{
    private static DxDiagSummary ParseDxDiag(string path)
    {
        try
        {
            var lines = File.ReadLines(path).Select(line => line.Trim()).ToList();
            var directX = ValueAfter(lines.FirstOrDefault(line => line.StartsWith("DirectX Version:", StringComparison.OrdinalIgnoreCase)), ':');
            var gpus = new List<DxDiagGpuInfo>();
            var sounds = new List<string>();
            var captures = new List<string>();
            var problems = new List<string>();
            var displayIssues = new List<string>();
            var soundIssues = new List<string>();
            var inputIssues = new List<string>();

            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (line.StartsWith("Card name:", StringComparison.OrdinalIgnoreCase))
                {
                    var name = ValueAfter(line, ':');
                    var driverVersion = FindNextValue(lines, i, "Driver Version:", 30);
                    var driverDate = FindNextValue(lines, i, "Driver Date/Size:", 30);
                    gpus.Add(new DxDiagGpuInfo(name, driverVersion, driverDate));
                }
                else if (line.StartsWith("Description:", StringComparison.OrdinalIgnoreCase))
                {
                    var section = PreviousSection(lines, i);
                    var value = ValueAfter(line, ':');
                    if (section.Contains("Sound", StringComparison.OrdinalIgnoreCase))
                    {
                        AddDistinct(sounds, value, 12);
                    }
                    else if (section.Contains("Capture", StringComparison.OrdinalIgnoreCase) ||
                             section.Contains("Input", StringComparison.OrdinalIgnoreCase))
                    {
                        AddDistinct(captures, value, 12);
                    }
                }
                else if (LooksLikeDxDiagIssue(line))
                {
                    var section = PreviousSection(lines, i);
                    var text = $"{section}: {line}";
                    AddDistinct(problems, text, 20);
                    if (section.Contains("Display", StringComparison.OrdinalIgnoreCase))
                    {
                        AddDistinct(displayIssues, line, 10);
                    }
                    else if (section.Contains("Sound", StringComparison.OrdinalIgnoreCase))
                    {
                        AddDistinct(soundIssues, line, 10);
                    }
                    else if (section.Contains("Input", StringComparison.OrdinalIgnoreCase))
                    {
                        AddDistinct(inputIssues, line, 10);
                    }
                }
            }

            return new DxDiagSummary(
                string.IsNullOrWhiteSpace(directX) ? "No disponible" : directX,
                gpus.Take(8).ToList(),
                sounds,
                captures,
                problems,
                displayIssues,
                soundIssues,
                inputIssues);
        }
        catch
        {
            return EmptyDxDiagSummary("Informe generado; resumen dxdiag no disponible.");
        }
    }

    private static MsInfoSummary ParseMsInfo(string path)
    {
        try
        {
            var lines = File.ReadLines(path).Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
            var boardManufacturer = FindMsInfoValue(lines, "BaseBoard Manufacturer");
            var boardProduct = FindMsInfoValue(lines, "BaseBoard Product");
            var boardModel = string.Join(" ", new[] { boardManufacturer, boardProduct }.Where(value => !string.IsNullOrWhiteSpace(value))).Trim();
            var bios = FindMsInfoValue(lines, "BIOS Version/Date");
            var secureBoot = FindMsInfoValue(lines, "Secure Boot State");
            var biosMode = FindMsInfoValue(lines, "BIOS Mode");
            var problemDevices = ExtractMsInfoSection(lines, "Problem Devices", 12);
            var conflicts = ExtractMsInfoSection(lines, "Conflicts/Sharing", 12);
            var loadedDrivers = ExtractMsInfoSection(lines, "System Drivers", 12);
            var services = ExtractMsInfoSection(lines, "Services", 12);
            var windowsErrors = lines
                .Where(line => line.Contains("Windows Error Reporting", StringComparison.OrdinalIgnoreCase) ||
                               line.Contains("fault", StringComparison.OrdinalIgnoreCase) ||
                               line.Contains("error", StringComparison.OrdinalIgnoreCase))
                .Where(line => !line.Contains("No disponible", StringComparison.OrdinalIgnoreCase))
                .Take(12)
                .ToList();

            return new MsInfoSummary(
                string.IsNullOrWhiteSpace(boardModel) ? "No disponible" : boardModel,
                string.IsNullOrWhiteSpace(bios) ? "No disponible" : bios,
                string.IsNullOrWhiteSpace(secureBoot) ? "No disponible" : secureBoot,
                string.IsNullOrWhiteSpace(biosMode) ? "No disponible" : biosMode,
                problemDevices,
                conflicts,
                loadedDrivers,
                services,
                windowsErrors);
        }
        catch
        {
            return EmptyMsInfoSummary("Informe generado; resumen msinfo no disponible.");
        }
    }

    private static string BuildDxDiagSummary(DxDiagSummary details)
    {
        var gpu = details.Gpus.Count == 0
            ? "GPU no disponible"
            : string.Join("; ", details.Gpus.Select(g => $"{g.Name} driver {g.DriverVersion} {g.DriverDate}".Trim()));
        var problems = details.Problems.Count == 0
            ? "dxdiag no muestra problemas evidentes."
            : "Problemas dxdiag: " + string.Join(" | ", details.Problems.Take(6));
        return $"DirectX: {details.DirectXVersion}. GPU: {gpu}. Sonido: {details.SoundDevices.Count}. Captura/video: {details.CaptureDevices.Count}. {problems}";
    }

    private static string BuildMsInfoSummary(MsInfoSummary details)
    {
        var issues = details.ProblemDevices.Count == 0 && details.Conflicts.Count == 0 && details.WindowsErrors.Count == 0
            ? "msinfo no muestra dispositivos problemáticos o conflictos destacados en el resumen."
            : $"msinfo detecta {details.ProblemDevices.Count} dispositivos con problema, {details.Conflicts.Count} conflictos y {details.WindowsErrors.Count} errores/reportes destacados.";
        return $"Placa: {details.BoardModel}. BIOS: {details.Bios}. Secure Boot: {details.SecureBoot}. BIOS mode: {details.BiosMode}. {issues}";
    }

    private static DxDiagSummary EmptyDxDiagSummary(string problem = "")
    {
        return new DxDiagSummary(
            "No disponible",
            Array.Empty<DxDiagGpuInfo>(),
            Array.Empty<string>(),
            Array.Empty<string>(),
            string.IsNullOrWhiteSpace(problem) ? Array.Empty<string>() : new[] { problem },
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
    }

    private static MsInfoSummary EmptyMsInfoSummary(string problem = "")
    {
        return new MsInfoSummary(
            "No disponible",
            "No disponible",
            "No disponible",
            "No disponible",
            string.IsNullOrWhiteSpace(problem) ? Array.Empty<string>() : new[] { problem },
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
    }

    private static string FindNextValue(IReadOnlyList<string> lines, int startIndex, string key, int maxDistance)
    {
        for (var i = startIndex + 1; i < Math.Min(lines.Count, startIndex + maxDistance); i++)
        {
            if (lines[i].StartsWith(key, StringComparison.OrdinalIgnoreCase))
            {
                return ValueAfter(lines[i], ':');
            }
        }

        return "No disponible";
    }

    private static string PreviousSection(IReadOnlyList<string> lines, int index)
    {
        for (var i = index; i >= 0; i--)
        {
            var line = lines[i];
            if (line.Length >= 5 && line.All(ch => ch == '-') && i > 0)
            {
                return lines[i - 1];
            }
        }

        return "Sección desconocida";
    }

    private static bool LooksLikeDxDiagIssue(string line)
    {
        if (line.Contains("No problems found.", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("No problem found.", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return line.Contains("Problem", StringComparison.OrdinalIgnoreCase) ||
               line.Contains("Error", StringComparison.OrdinalIgnoreCase) ||
               line.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
               line.Contains("not available", StringComparison.OrdinalIgnoreCase) ||
               line.Contains("disabled", StringComparison.OrdinalIgnoreCase);
    }

    private static string FindMsInfoValue(IReadOnlyList<string> lines, string key)
    {
        var line = lines.FirstOrDefault(item => item.StartsWith(key, StringComparison.OrdinalIgnoreCase));
        if (line is null)
        {
            return "No disponible";
        }

        var value = ValueAfter(line, '\t');
        return value == line ? ValueAfter(line, ':') : value;
    }

    private static List<string> ExtractMsInfoSection(IReadOnlyList<string> lines, string sectionName, int maxItems)
    {
        var start = lines.ToList().FindIndex(line => line.Equals(sectionName, StringComparison.OrdinalIgnoreCase));
        if (start < 0)
        {
            return new List<string>();
        }

        var items = new List<string>();
        for (var i = start + 1; i < lines.Count && items.Count < maxItems; i++)
        {
            var line = lines[i];
            if (line.Length > 0 && !line.Contains('\t') && i > start + 1)
            {
                break;
            }

            if (line.Contains('\t') || line.Contains("Error", StringComparison.OrdinalIgnoreCase) || line.Contains("Problem", StringComparison.OrdinalIgnoreCase))
            {
                AddDistinct(items, line, maxItems);
            }
        }

        return items;
    }

    private static string ValueAfter(string? line, char separator)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return "No disponible";
        }

        var index = line.IndexOf(separator);
        return index < 0 ? line.Trim() : line[(index + 1)..].Trim();
    }

    private static void AddDistinct(List<string> list, string value, int maxItems)
    {
        if (string.IsNullOrWhiteSpace(value) || list.Count >= maxItems)
        {
            return;
        }

        if (!list.Any(item => item.Equals(value, StringComparison.OrdinalIgnoreCase)))
        {
            list.Add(value);
        }
    }
}
