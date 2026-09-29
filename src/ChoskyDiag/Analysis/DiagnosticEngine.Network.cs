using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

/// <summary>Reglas de red.</summary>
public sealed partial class DiagnosticEngine
{
    private static void AnalyzeNetwork(NetworkReport network, List<Issue> issues)
    {
        var suspiciousLink = network.Adapters.FirstOrDefault(adapter => adapter.LinkSpeedSuspicious);
        if (suspiciousLink is not null)
        {
            issues.Add(new Issue(
                "ISSUE_ETHERNET_LINK_100MBPS",
                Severity.Warning,
                "Ethernet negociado a 100 Mbps",
                "El PC está conectado por cable, pero Windows negoció solo 100 Mbps. Si tu router/switch y tarjeta soportan 1Gbps o más, esto suele apuntar a cable Ethernet dañado, puerto malo, switch limitado o mala negociación. No confirma que la tarjeta de red esté rota.",
                new Dictionary<string, string>
                {
                    ["adapter"] = suspiciousLink.Name,
                    ["speed"] = FormatLinkSpeed(suspiciousLink.SpeedBitsPerSecond),
                    ["supported"] = FormatLinkSpeed(suspiciousLink.SupportedSpeedBitsPerSecond),
                    ["diagnosis"] = suspiciousLink.LinkSpeedDiagnosis
                }));
        }

        if (network.Health.Score >= 90)
        {
            issues.Add(new Issue(
                "ISSUE_NETWORK_HEALTH_EXCELLENT",
                Severity.Ok,
                "Network Health excelente",
                $"Network Score: {network.Health.Score}/100 ({network.Health.State}).",
                NetworkData(network)));
        }
        else if (network.Health.Score is > 0 and < 50)
        {
            issues.Add(new Issue(
                "ISSUE_NETWORK_HEALTH_BAD",
                network.Health.Score < 25 ? Severity.Critical : Severity.Warning,
                "Network Health bajo",
                $"Network Score: {network.Health.Score}/100 ({network.Health.State}).",
                NetworkData(network)));
        }

        if (network.Targets.Count > 0 && network.PacketLossPercent == 0 && network.JitterMs < 10)
        {
            issues.Add(new Issue(
                "ISSUE_NETWORK_OK",
                Severity.Ok,
                "Red correcta",
                $"Red estable: {network.PacketLossPercent:0.0}% packet loss y {network.JitterMs:0.0} ms de jitter.",
                NetworkData(network)));
        }
        else if (network.PacketLossPercent >= 2)
        {
            issues.Add(new Issue(
                "ISSUE_NETWORK_PACKET_LOSS_SERIOUS",
                Severity.Critical,
                "Pérdida de paquetes seria",
                $"Pérdida de paquetes aproximada: {network.PacketLossPercent:0.0}%.",
                NetworkData(network)));
        }
        else if (network.PacketLossPercent > 0)
        {
            issues.Add(new Issue(
                "ISSUE_NETWORK_PACKET_LOSS",
                Severity.Warning,
                "Pérdida de paquetes",
                $"Pérdida de paquetes aproximada: {network.PacketLossPercent:0.0}%.",
                NetworkData(network)));
        }

        if (network.JitterMs >= 30)
        {
            issues.Add(new Issue("ISSUE_NETWORK_JITTER_HIGH", Severity.Warning, "Jitter alto", $"Jitter aproximado: {network.JitterMs:0.0} ms.", NetworkData(network)));
        }

        if (network.AverageLatencyMs >= 120)
        {
            issues.Add(new Issue("ISSUE_NETWORK_LATENCY_HIGH", Severity.Critical, "Latencia alta", $"Latencia media: {network.AverageLatencyMs:0.0} ms.", NetworkData(network)));
        }
        else if (network.AverageLatencyMs >= 80)
        {
            issues.Add(new Issue("ISSUE_NETWORK_LATENCY_WARNING", Severity.Warning, "Latencia elevada", $"Latencia media: {network.AverageLatencyMs:0.0} ms.", NetworkData(network)));
        }
    }

    private static IReadOnlyDictionary<string, string> NetworkData(NetworkReport network)
    {
        var active = network.Adapters.FirstOrDefault(adapter => adapter.NetEnabled) ?? network.Adapters.FirstOrDefault();
        return new Dictionary<string, string>
        {
            ["packetLoss"] = network.PacketLossPercent.ToString("0.0"),
            ["jitter"] = network.JitterMs.ToString("0.0"),
            ["latency"] = network.AverageLatencyMs.ToString("0.0"),
            ["adapter"] = active?.Name ?? "No disponible",
            ["linkSpeed"] = FormatLinkSpeed(active?.SpeedBitsPerSecond),
            ["supportedLinkSpeed"] = FormatLinkSpeed(active?.SupportedSpeedBitsPerSecond),
            ["linkSpeedSuspicious"] = active?.LinkSpeedSuspicious.ToString() ?? "False"
        };
    }
}
