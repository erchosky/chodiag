using System.Text;
using System.Text.Json;
using ChoskyDiag.App;

namespace ChoskyDiag.Reports;

public sealed class PrivacyManifestGenerator
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true
    };

    public PrivacyManifestOutput Generate(ExecutionContextInfo context, ReportPathsPreview files)
    {
        var full = context.FullPrivateData;
        var externalArtifacts = new List<string>();
        if (context.FullPrivateData && context.SupportPack)
        {
            externalArtifacts.Add("dxdiag.txt si se generó");
            externalArtifacts.Add("msinfo32.txt si se generó");
            externalArtifacts.Add("powercfg-energy.html si se generó");
            externalArtifacts.Add("battery-report.html si se generó");
        }

        var manifest = new PrivacyManifest(
            DateTimeOffset.Now,
            context.Version,
            context.Mode.ToString(),
            full,
            context.PrivacyMode,
            files.Files,
            full
                ? Array.Empty<string>()
                : new[]
                {
                    "machineName",
                    "currentUser",
                    "domainUser",
                    "userPaths",
                    "privateIpAddresses",
                    "networkRawIpAddresses",
                    "networkGateways",
                    "networkDnsServers",
                    "linkLocalIpv6Addresses",
                    "macAddresses",
                    "deviceSerials",
                    "windowTitles",
                    "emailAddresses"
                },
            new[]
            {
                "hardwareSummary",
                "windowsVersion",
                "cpuGpuRam",
                "diskUsage",
                "eventCounts",
                "driverVersions",
                "networkMetricsMasked",
                "jsonExportSanitized",
                "streamingHealthScores"
            },
            externalArtifacts,
            context.FullPrivateData && context.SupportPack,
            context.FullPrivateData && context.SupportPack,
            context.FullPrivateData && context.SupportPack,
            full,
            full,
            full,
            full,
            full,
            new[]
            {
                "Chodiag no envia datos por defecto.",
                full ? "Modo full-private-data: el JSON puede contener mas detalle tecnico. Revisar antes de compartir." : "Modo normal: HTML, TXT, ChatGPT report y JSON se generan desde datos enmascarados.",
                "Chodiag no ejecuta herramientas externas de disco.",
                "Revisa estos archivos antes de compartirlos fuera de soporte privado."
            });

        return new PrivacyManifestOutput(JsonSerializer.Serialize(manifest, Options), BuildSummary(manifest));
    }

    private static string BuildSummary(PrivacyManifest manifest)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Chodiag - resumen de privacidad");
        sb.AppendLine("===================================");
        sb.AppendLine();
        sb.AppendLine($"Versión: {manifest.Version}");
        sb.AppendLine($"Modo: {manifest.Mode}");
        sb.AppendLine($"Privacidad: {manifest.PrivacyMode}");
        sb.AppendLine($"Full private data: {(manifest.FullPrivateData ? "sí" : "no")}");
        sb.AppendLine();
        sb.AppendLine("Archivos generados:");
        foreach (var file in manifest.FilesGenerated)
        {
            sb.AppendLine($"- {file}");
        }
        sb.AppendLine();
        sb.AppendLine("Enmascarado:");
        if (manifest.FieldsRedacted.Count == 0)
        {
            sb.AppendLine("- Modo completo: puede contener datos técnicos completos. Revisar antes de compartir.");
        }
        else
        {
            foreach (var field in manifest.FieldsRedacted)
            {
                sb.AppendLine($"- {field}");
            }
        }
        sb.AppendLine();
        sb.AppendLine("Visible:");
        foreach (var field in manifest.FieldsVisible)
        {
            sb.AppendLine($"- {field}");
        }
        sb.AppendLine();
        sb.AppendLine($"DxDiag incluido: {(manifest.ContainsDxdiag ? "sí" : "no")}");
        sb.AppendLine($"Powercfg incluido: {(manifest.ContainsPowercfg ? "sí" : "no")}");
        sb.AppendLine($"Battery report incluido: {(manifest.ContainsBatteryReport ? "sí" : "no")}");
        sb.AppendLine($"Títulos de ventanas: {(manifest.ContainsWindowTitles ? "pueden aparecer" : "enmascarados/no incluidos")}");
        sb.AppendLine($"Rutas de usuario: {(manifest.ContainsUserPaths ? "pueden aparecer" : "enmascaradas/no incluidas")}");
        sb.AppendLine($"IPs: {(manifest.ContainsIpAddresses ? "pueden aparecer completas" : "enmascaradas")}");
        sb.AppendLine($"MACs: {(manifest.ContainsMacAddresses ? "pueden aparecer" : "enmascaradas")}");
        sb.AppendLine($"Seriales de dispositivos: {(manifest.ContainsDeviceSerials ? "pueden aparecer" : "enmascarados")}");
        sb.AppendLine();
        sb.AppendLine("Notas:");
        foreach (var note in manifest.Notes)
        {
            sb.AppendLine($"- {note}");
        }

        return sb.ToString();
    }
}

public sealed record PrivacyManifestOutput(string Json, string Summary);

public sealed record ReportPathsPreview(IReadOnlyList<string> Files);

public sealed record PrivacyManifest(
    DateTimeOffset GeneratedAt,
    string Version,
    string Mode,
    bool FullPrivateData,
    string PrivacyMode,
    IReadOnlyList<string> FilesGenerated,
    IReadOnlyList<string> FieldsRedacted,
    IReadOnlyList<string> FieldsVisible,
    IReadOnlyList<string> ExternalArtifactsIncluded,
    bool ContainsDxdiag,
    bool ContainsPowercfg,
    bool ContainsBatteryReport,
    bool ContainsWindowTitles,
    bool ContainsUserPaths,
    bool ContainsIpAddresses,
    bool ContainsMacAddresses,
    bool ContainsDeviceSerials,
    IReadOnlyList<string> Notes);
