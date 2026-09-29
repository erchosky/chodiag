using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

/// <summary>Puntuaciones y diagnóstico humano de la red.</summary>
public sealed partial class NetworkCollector
{
    private static NetworkHealthScore BuildHealth(
        IReadOnlyList<NetworkAdapterInfo> adapters,
        IReadOnlyList<PingTargetReport> targets,
        DnsLookupReport dns,
        OnlineSpeedTestReport online,
        double average,
        double min,
        double max,
        double jitter,
        double packetLoss)
    {
        var score = 100;
        var reasons = new List<string>();
        var externalIcmpBlocked = LooksLikeExternalIcmpBlocked(targets);
        if (externalIcmpBlocked) reasons.Add("• ICMP externo bloqueado o filtrado; gateway/DNS local responden.");
        else if (packetLoss == 0) reasons.Add("✓ Packet loss 0%");
        else if (packetLoss < 1) { score -= 8; reasons.Add($"• Packet loss bajo: {packetLoss:0.0}%"); }
        else if (packetLoss < 3) { score -= 22; reasons.Add($"! Packet loss relevante: {packetLoss:0.0}%"); }
        else { score -= 40; reasons.Add($"! Packet loss serio: {packetLoss:0.0}%"); }

        if (jitter < 5) reasons.Add("✓ Jitter bajo");
        else if (jitter < 15) { score -= 8; reasons.Add($"• Jitter moderado: {jitter:0.0} ms"); }
        else if (jitter < 30) { score -= 18; reasons.Add($"! Jitter alto: {jitter:0.0} ms"); }
        else { score -= 30; reasons.Add($"! Jitter muy alto: {jitter:0.0} ms"); }

        if (average > 0 && average < 35) reasons.Add($"✓ Latencia baja: {average:0.0} ms");
        else if (average < 80) { score -= 8; reasons.Add($"• Latencia media: {average:0.0} ms"); }
        else if (average < 120) { score -= 18; reasons.Add($"! Latencia alta: {average:0.0} ms"); }
        else { score -= 30; reasons.Add($"! Latencia crítica: {average:0.0} ms"); }

        if (dns.Available && dns.DurationMs < 80) reasons.Add($"✓ DNS rápido: {dns.DurationMs:0.0} ms");
        else if (dns.Available) { score -= 8; reasons.Add($"• DNS lento: {dns.DurationMs:0.0} ms"); }
        else { score -= 15; reasons.Add("! DNS no disponible o falló"); }

        var active = adapters.FirstOrDefault(a => a.NetEnabled) ?? adapters.FirstOrDefault();
        if (active?.SpeedBitsPerSecond is > 0)
        {
            var gbps = active.SpeedBitsPerSecond.Value / 1_000_000_000d;
            var mbps = active.SpeedBitsPerSecond.Value / 1_000_000d;
            if (active.LinkSpeedSuspicious)
            {
                score -= 22;
                reasons.Add($"! Ethernet negociado a {mbps:0}Mb aunque el adaptador parece soportar {FormatSpeed(active.SupportedSpeedBitsPerSecond)}");
            }
            else
            {
                reasons.Add(active.SpeedBitsPerSecond >= 1_000_000_000
                    ? $"✓ {(active.IsWireless ? "WiFi" : "Ethernet")} {gbps:0.#}Gb"
                    : $"• Enlace {(active.IsWireless ? "WiFi" : "Ethernet")} {mbps:0}Mb");
                if (active.SpeedBitsPerSecond < 100_000_000)
                {
                    score -= 10;
                }
            }
        }
        else
        {
            score -= 5;
            reasons.Add("• Velocidad de enlace no disponible");
        }

        if (online.Executed && online.Available)
        {
            if (online.DownloadMbps is < 25) score -= 10;
            if (online.UploadMbps is < 8) score -= 10;
            if (online.DownloadMbps is null) score -= 6;
            if (online.UploadMbps is null) score -= 6;
            reasons.Add($"✓ Speed test online: down {FormatOptional(online.DownloadMbps)} Mbps / up {FormatOptional(online.UploadMbps)} Mbps");
            if (online.DownloadMbps is null || online.UploadMbps is null)
            {
                reasons.Add("• Speedtest parcial: throughput incompleto");
            }
        }

        score = Math.Clamp(score, 0, 100);
        return new NetworkHealthScore(score, NetworkState(score), reasons);
    }

    private static NetworkScoreDetails BuildScoreDetails(
        IReadOnlyList<NetworkAdapterInfo> adapters,
        IReadOnlyList<PingTargetReport> targets,
        DnsLookupReport dns,
        OnlineSpeedTestReport online,
        double average,
        double jitter,
        double packetLoss)
    {
        var latencyScore = ScoreLatency(average);
        var packetLossScore = ScorePacketLoss(packetLoss);
        var jitterScore = ScoreJitter(jitter);
        var dnsScore = ScoreDns(dns);
        var uploadScore = online.Executed && online.UploadMbps is not null ? ScoreUpload(online.UploadMbps.Value) : (int?)null;
        var gamingScore = Math.Clamp((latencyScore + packetLossScore * 2 + jitterScore * 2) / 5, 0, 100);
        var streamingScore = Math.Clamp((packetLossScore * 2 + jitterScore + latencyScore + (uploadScore ?? 65) * 2) / 6, 0, 100);
        var recommendations = new List<string>();
        var active = adapters.FirstOrDefault(a => a.NetEnabled) ?? adapters.FirstOrDefault();
        var gateway = targets.FirstOrDefault(t => t.Name.Equals("Gateway", StringComparison.OrdinalIgnoreCase));
        var internetTargets = targets.Where(t => t.Name is "Cloudflare" or "Google").ToList();
        var internetAverage = internetTargets.SelectMany(t => t.SuccessfulPingsMs).DefaultIfEmpty(0).Average();
        var externalIcmpBlocked = LooksLikeExternalIcmpBlocked(targets);

        if (externalIcmpBlocked)
        {
            recommendations.Add("ICMP externo bloqueado o filtrado: si gateway/DNS local responden, puede ser red corporativa/router/ISP filtrando ping y no confirma red rota.");
        }
        else if (packetLoss > 0)
        {
            recommendations.Add(packetLoss >= 2
                ? "Hay pérdida de paquetes relevante: puede afectar juegos online, Discord y streaming."
                : "Hay algo de packet loss: repetir test y comparar con cable si el problema se nota jugando.");
        }

        if (jitter > 15)
        {
            recommendations.Add("Jitter alto: compatible con microcortes, desync o cortes de voz.");
        }

        if (gateway is not null && gateway.AverageLatencyMs >= 10)
        {
            recommendations.Add("Ping alto al gateway: posible problema LAN, WiFi, router, cable o puerto.");
        }
        else if (gateway is not null && gateway.AverageLatencyMs < 5 && internetAverage >= 80)
        {
            recommendations.Add("Gateway correcto pero internet alto: apunta más a ISP/ruta externa que a LAN.");
        }

        if (dns.Available && dns.DurationMs > 150)
        {
            recommendations.Add("DNS lento: podría afectar apertura de webs o servicios, aunque no confirma fallo de red.");
        }

        if (active?.LinkSpeedSuspicious == true)
        {
            recommendations.Add("El PC está conectado por cable, pero Windows negoció solo 100 Mbps. Si tu router/switch y tarjeta soportan 1Gbps o más, esto suele apuntar a cable Ethernet dañado, puerto malo, switch limitado o mala negociación.");
            recommendations.Add("Cambiar cable Ethernet.");
            recommendations.Add("Probar otro puerto del router/switch.");
            recommendations.Add("Revisar si el switch/router es Gigabit.");
            recommendations.Add("Reiniciar router/switch.");
            recommendations.Add("Revisar propiedades del adaptador solo como comprobación manual.");
            recommendations.Add("No confirma que la tarjeta de red esté rota.");
        }
        else if (active?.SpeedBitsPerSecond is > 0 and <= 100_000_000)
        {
            recommendations.Add("Enlace a 100 Mbps o menos: revisar cable, puerto o negociación si esperabas 1 Gb/2.5 Gb.");
        }

        if (active?.IsWireless == true)
        {
            recommendations.Add(packetLoss > 0 || jitter > 15
                ? "WiFi con señales de variabilidad: para gaming/streaming serio conviene probar Ethernet."
                : "WiFi detectado: si aparecen cortes en juegos/streaming, probar cable Ethernet como comparación.");
        }

        if (online.Executed && online.UploadMbps is < 8)
        {
            recommendations.Add("Upload bajo para streaming de calidad alta.");
        }

        var confidencePoints = 0;
        if (targets.Count >= 3) confidencePoints++;
        if (dns.Available) confidencePoints++;
        if (online.Executed && online.Available && online.DownloadMbps is not null && online.UploadMbps is not null) confidencePoints++;
        if (active is not null) confidencePoints++;
        var confidence = confidencePoints >= 4 ? "Alta" : confidencePoints >= 2 ? "Media" : "Baja";
        if (online.Executed && online.Available && (online.DownloadMbps is null || online.UploadMbps is null))
        {
            confidence = confidence == "Baja" ? "Media parcial" : $"{confidence} parcial";
            recommendations.Add(online.DownloadMbps is null
                ? "Speedtest parcial: no se pudo medir descarga."
                : "Speedtest parcial: no se pudo medir subida.");
        }

        var humanDiagnosis = externalIcmpBlocked
            ? "Gateway/DNS local responden, pero los pings ICMP externos no contestan. Esto es compatible con ICMP externo bloqueado o red corporativa; no confirma red rota por sí solo."
            : BuildHumanNetworkDiagnosis(packetLoss, jitter, average, gateway, internetAverage, dns, online);
        if (active?.LinkSpeedSuspicious == true)
        {
            humanDiagnosis = "El enlace Ethernet negoció solo 100 Mbps aunque el adaptador parece soportar 1Gbps o más. Compatible con cable Ethernet dañado, puerto malo, switch limitado o mala negociación. No confirma que la tarjeta de red esté rota. " + humanDiagnosis;
        }
        if (recommendations.Count == 0)
        {
            recommendations.Add("La red parece estable en esta lectura. Si el fallo es intermitente, repetir durante el problema.");
        }

        return new NetworkScoreDetails(latencyScore, packetLossScore, jitterScore, dnsScore, uploadScore, gamingScore, streamingScore, confidence, humanDiagnosis, recommendations.Distinct().ToList());
    }

    private static string BuildHumanNetworkDiagnosis(double packetLoss, double jitter, double latency, PingTargetReport? gateway, double internetAverage, DnsLookupReport dns, OnlineSpeedTestReport online)
    {
        if (packetLoss >= 2)
        {
            return "Hay pérdida de paquetes relevante. Esto puede afectar a juegos online, Discord y streaming; conviene comparar gateway, cable/router e ISP.";
        }

        if (packetLoss > 0)
        {
            return "Se detecta algo de pérdida de paquetes. Es compatible con microcortes o cortes de voz, aunque conviene repetir el test para confirmar.";
        }

        if (jitter > 15)
        {
            return "Se detecta jitter o latencia variable. Es compatible con microcortes, desync o cortes de voz.";
        }

        if (gateway is not null && gateway.AverageLatencyMs >= 10)
        {
            return "El gateway responde más lento de lo normal. Esto apunta más a LAN/router/WiFi/cable que a Windows.";
        }

        if (gateway is not null && gateway.AverageLatencyMs < 5 && internetAverage >= 80)
        {
            return "La red local parece bien, pero la latencia hacia internet es alta. Podría depender del ISP, ruta externa o saturación.";
        }

        if (dns.Available && dns.DurationMs > 150)
        {
            return "La conectividad básica parece correcta, pero el DNS va lento en esta lectura.";
        }

        if (online.Executed && online.UploadMbps is < 8)
        {
            return "La red parece usable, pero el upload medido puede limitar streaming de calidad alta.";
        }

        if (latency > 0 && latency < 50)
        {
            return "La red parece estable. No se observan señales claras de packet loss, jitter alto o DNS lento.";
        }

        return "La red no muestra pérdida de paquetes, pero la lectura es limitada o la latencia media no es especialmente baja.";
    }

    private static GamingNetworkAnalysis BuildGamingAnalysis(double packetLoss, double jitter, double latency)
    {
        if (packetLoss == 0 && jitter <= 8 && latency <= 50)
        {
            return new GamingNetworkAnalysis("Excelente", new[] { "Tarkov", "COD", "Apex", "CS2", "Valorant" }, Array.Empty<string>(), "Parece muy adecuada para shooters online en los tests ejecutados.");
        }

        var issues = new List<string>();
        if (packetLoss > 0) issues.Add("desync/rubberbanding");
        if (jitter >= 15) issues.Add("cortes de Discord o tirones");
        if (latency >= 80) issues.Add("sensación de retraso en shooters online");
        return new GamingNetworkAnalysis(issues.Count == 0 ? "Buena" : "Revisar", Array.Empty<string>(), issues, issues.Count == 0 ? "Parece adecuada para gaming según los tests ejecutados." : "Compatible con problemas de gaming online; no confirma causa por sí solo.");
    }

    private static StreamingNetworkAnalysis BuildStreamingAnalysis(OnlineSpeedTestReport online, double packetLoss, double jitter, double latency)
    {
        var recs = new List<string>();
        if (!online.Executed)
        {
            return new StreamingNetworkAnalysis("No medido", "Upload no medido en modo normal. Usa --online o diagnóstico completo para valorar streaming.", recs);
        }

        if (packetLoss > 0) recs.Add("La pérdida de paquetes podría causar frames perdidos o cortes.");
        if (jitter >= 20) recs.Add("El jitter podría afectar directo/Discord.");
        if (online.UploadMbps is null) return new StreamingNetworkAnalysis("No disponible", online.Message, recs);
        if (online.UploadMbps >= 25 && packetLoss == 0 && jitter < 15) return new StreamingNetworkAnalysis("Excelente", "Upload medido muy favorable para streaming, condicionado a OBS, encoder, plataforma, juego y escena.", recs);
        if (online.UploadMbps >= 10) return new StreamingNetworkAnalysis("Buena", "Parece suficiente para 1080p60 si la plataforma, escena y encoder acompañan.", recs);
        if (online.UploadMbps >= 6) return new StreamingNetworkAnalysis("Regular", "Puede ser justo para streams de alta calidad.", recs);
        return new StreamingNetworkAnalysis("Mala", "Puede ser insuficiente para streaming estable de alta calidad.", recs);
    }

    private static int ScoreLatency(double ms) => ms switch
    {
        <= 0 => 40,
        < 35 => 100,
        < 60 => 86,
        < 90 => 68,
        < 130 => 45,
        _ => 20
    };

    private static int ScorePacketLoss(double percent) => percent switch
    {
        <= 0 => 100,
        < 1 => 82,
        < 2 => 62,
        < 5 => 35,
        _ => 12
    };

    private static int ScoreJitter(double ms) => ms switch
    {
        < 5 => 100,
        < 10 => 86,
        <= 15 => 72,
        < 30 => 45,
        _ => 18
    };

    private static int ScoreDns(DnsLookupReport dns)
    {
        if (!dns.Available)
        {
            return 25;
        }

        return dns.DurationMs switch
        {
            < 80 => 100,
            < 150 => 80,
            < 300 => 55,
            _ => 30
        };
    }

    private static int ScoreUpload(double mbps) => mbps switch
    {
        >= 60 => 100,
        >= 25 => 90,
        >= 12 => 76,
        >= 8 => 64,
        >= 5 => 48,
        _ => 25
    };

    private static string NetworkState(int score) => score switch
    {
        >= 90 => "Excelente",
        >= 75 => "Buena",
        >= 50 => "Regular",
        >= 25 => "Mala",
        _ => "Crítica"
    };

    private static string FormatOptional(double? value)
    {
        return value is null ? "N/D" : value.Value.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static string FormatSpeed(long? bitsPerSecond)
    {
        if (bitsPerSecond is null || bitsPerSecond <= 0)
        {
            return "No disponible";
        }

        return bitsPerSecond >= 1_000_000_000
            ? $"{bitsPerSecond.Value / 1_000_000_000d:0.#} Gbps"
            : $"{bitsPerSecond.Value / 1_000_000d:0.#} Mbps";
    }
}
