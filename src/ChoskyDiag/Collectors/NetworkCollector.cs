using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed partial class NetworkCollector
{
    private static readonly Uri CloudflareDownloadUri = new("https://speed.cloudflare.com/__down?bytes=12000000");
    private static readonly Uri CloudflareUploadUri = new("https://speed.cloudflare.com/__up");
    private static readonly TimeSpan OnlineTimeout = TimeSpan.FromSeconds(18);
    private static readonly HttpClient SharedHttpClient = CreateHttpClient();
    private readonly SimpleLogger _logger;

    public NetworkCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public async Task<NetworkReport> CollectAsync(bool includeOnlineSpeedTest, CancellationToken cancellationToken)
    {
        try
        {
            var adapters = CollectAdapters();
            var targets = BuildPingTargets(adapters);

            // Destinos en paralelo: con la red caída, 4 destinos x 6 pings secuenciales
            // agotaban el timeout del collector y se perdía todo el informe de red.
            var reports = await Task.WhenAll(targets.Select(target =>
                PingTargetAsync(target.Name, target.Host, target.DisplayHost, 6, cancellationToken)));

            var allPings = reports.SelectMany(r => r.SuccessfulPingsMs).ToList();
            var totalSent = reports.Sum(r => r.Sent);
            var totalReceived = reports.Sum(r => r.Received);
            var packetLoss = totalSent == 0 ? 100 : (totalSent - totalReceived) * 100d / totalSent;
            var average = allPings.Count == 0 ? 0 : allPings.Average();
            var min = allPings.Count == 0 ? 0 : allPings.Min();
            var max = allPings.Count == 0 ? 0 : allPings.Max();
            var jitter = AggregateJitter(reports);
            var dns = await ResolveDnsAsync(cancellationToken);
            var externalIcmpBlocked = LooksLikeExternalIcmpBlocked(reports);
            var diagnosticPacketLoss = externalIcmpBlocked ? 0 : packetLoss;
            var online = includeOnlineSpeedTest
                ? await RunOnlineSpeedTestAsync(cancellationToken)
                : new OnlineSpeedTestReport(false, false, "Cloudflare Speed Test", null, null, null, null, null, "Speed test online omitido. Usa --online o diagnóstico completo.", Array.Empty<string>());
            var bufferbloat = includeOnlineSpeedTest
                ? await RunBufferbloatTestAsync(reports, cancellationToken)
                : new BufferbloatReport(false, false, null, null, null, null, "No ejecutado", "Bufferbloat omitido. Usa --online o diagnóstico completo.", Array.Empty<string>());
            var health = BuildHealth(adapters, reports, dns, online, average, min, max, jitter, diagnosticPacketLoss);
            var scores = BuildScoreDetails(adapters, reports, dns, online, average, jitter, diagnosticPacketLoss);
            var gaming = BuildGamingAnalysis(diagnosticPacketLoss, jitter, average);
            var streaming = BuildStreamingAnalysis(online, diagnosticPacketLoss, jitter, average);
            var message = scores.HumanDiagnosis;

            return new NetworkReport(reports, adapters, dns, online, health, scores, gaming, streaming, bufferbloat, average, min, max, jitter, packetLoss, message);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Warn("Network collection failed.", ex);
            return Empty("Red no disponible por error de lectura. La app continúa sin cambios.");
        }
    }

    public static NetworkReport Empty(string message)
    {
        return new NetworkReport(
            Array.Empty<PingTargetReport>(),
            Array.Empty<NetworkAdapterInfo>(),
            new DnsLookupReport(false, "speed.cloudflare.com", 0, 0, "DNS no disponible."),
            new OnlineSpeedTestReport(false, false, "Cloudflare Speed Test", null, null, null, null, null, "Speed test no ejecutado.", Array.Empty<string>()),
            new NetworkHealthScore(0, "No disponible", new[] { message }),
            new NetworkScoreDetails(0, 0, 0, 0, null, 0, 0, "Baja", message, new[] { "Repetir diagnóstico con permisos suficientes si la red es relevante." }),
            new GamingNetworkAnalysis("No disponible", Array.Empty<string>(), Array.Empty<string>(), "No hay datos suficientes para valorar gaming."),
            new StreamingNetworkAnalysis("No disponible", "No hay datos suficientes para valorar streaming.", Array.Empty<string>()),
            new BufferbloatReport(false, false, null, null, null, null, "No disponible", message, Array.Empty<string>()),
            0,
            0,
            0,
            0,
            0,
            message);
    }
}
