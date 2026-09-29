using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

public static class StorageRecoveryAdvisor
{
    public static IReadOnlyList<StorageRecoveryCandidate> Build(DiagnosticSnapshot snapshot)
    {
        return snapshot.Disks.FolderSizes
            .Where(folder => folder.SizeBytes >= 5L * 1024 * 1024 * 1024)
            .Select(folder =>
            {
                var classification = Classify(folder.Path, folder.Name);
                return new StorageRecoveryCandidate(
                    folder.Name,
                    folder.Path,
                    DriveFromPath(folder.Path),
                    folder.SizeBytes,
                    classification.Risk,
                    classification.Action,
                    classification.Impact,
                    folder.Incomplete);
            })
            .OrderBy(candidate => RiskOrder(candidate.Risk))
            .ThenByDescending(candidate => candidate.SizeBytes)
            .Take(20)
            .ToList();
    }

    private static (string Risk, string Action, string Impact) Classify(string path, string name)
    {
        var text = $"{path} {name}".ToLowerInvariant();
        if (text.Contains("steamapps") || text.Contains("epic games") || text.Contains("xboxgames") || text.Contains("gog galaxy") || text.Contains("ubisoft") || text.Contains("battlenet") || text.Contains("riot games"))
        {
            return ("Bajo", "Revisar/desinstalar/mover juegos desde el launcher.", "Alto si hay juegos grandes.");
        }

        if (text.Contains("downloads") || text.Contains("descargas"))
        {
            return ("Bajo", "Revisar manualmente instaladores, zips, vídeos y duplicados.", "Medio/alto según contenido.");
        }

        if (text.Contains("appdata"))
        {
            return ("Medio", "Revisar cachés concretas de launchers, navegadores, Discord, NVIDIA o temporales. No borrar AppData entera.", "Medio; útil si hay cachés visibles.");
        }

        if (text.Contains("programdata"))
        {
            return ("Medio", "Revisar solo cachés conocidas o datos de launchers. No borrar a ciegas.", "Variable.");
        }

        if (text.Contains("windows") || text.Contains("system32") || text.Contains("winsxs"))
        {
            return ("Alto", "No tocar manualmente. Usar herramientas oficiales de Windows si procede.", "No recomendado.");
        }

        if (text.Contains("videos") || text.Contains("captures") || text.Contains("recordings") || text.Contains("capturas"))
        {
            return ("Bajo", "Revisar grabaciones/capturas antiguas y mover a otro disco si interesa.", "Alto si hay vídeos pesados.");
        }

        return ("Medio", "Revisar manualmente antes de borrar o mover.", "Variable.");
    }

    private static int RiskOrder(string risk)
    {
        return risk switch
        {
            "Bajo" => 0,
            "Medio" => 1,
            _ => 2
        };
    }

    private static string DriveFromPath(string path)
    {
        return path.Length >= 2 && path[1] == ':' ? path[..2] : "No disponible";
    }
}

public sealed record StorageRecoveryCandidate(
    string Name,
    string Path,
    string Drive,
    long SizeBytes,
    string Risk,
    string Action,
    string Impact,
    bool Incomplete);
