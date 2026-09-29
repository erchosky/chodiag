using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

/// <summary>Pruebas activas: ping, DNS, speed test y bufferbloat.</summary>
public sealed partial class NetworkCollector
{
    private IReadOnlyList<PingTarget> BuildPingTargets(IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        var targets = new List<PingTarget>();
        // Preferir el adaptador con gateway: adaptadores virtuales (Hyper-V, VPN) suelen ir primero.
        var active = adapters.FirstOrDefault(adapter => adapter.NetEnabled && adapter.GatewaysRaw.Any(IsPingableIp))
                     ?? adapters.FirstOrDefault(adapter => adapter.NetEnabled)
                     ?? adapters.FirstOrDefault();
        var gateway = active?.GatewaysRaw.FirstOrDefault(IsPingableIp);
        if (!string.IsNullOrWhiteSpace(gateway))
        {
            targets.Add(new PingTarget("Gateway", gateway, MaskIp(gateway)));
        }

        var dns = active?.DnsServersRaw.FirstOrDefault(IsPingableIp);
        if (!string.IsNullOrWhiteSpace(dns))
        {
            targets.Add(new PingTarget("DNS configurado", dns, MaskIp(dns)));
        }

        targets.Add(new PingTarget("Cloudflare", "1.1.1.1", "1.1.1.1"));
        targets.Add(new PingTarget("Google", "8.8.8.8", "8.8.8.8"));
        return targets;
    }

    private async Task<PingTargetReport> PingTargetAsync(string name, string host, string displayHost, int count, CancellationToken cancellationToken)
    {
        var times = new List<long>();
        var sent = 0;

        using var ping = new Ping();
        for (var i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            sent++;

            try
            {
                var reply = await ping.SendPingAsync(host, 1200);
                if (reply.Status == IPStatus.Success)
                {
                    times.Add(reply.RoundtripTime);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn($"Ping failed for {host}.", ex);
            }

            if (i < count - 1)
            {
                await Task.Delay(250, cancellationToken);
            }
        }

        var loss = sent == 0 ? 100 : (sent - times.Count) * 100d / sent;
        return new PingTargetReport(name, displayHost, sent, times.Count, loss, times.Count == 0 ? 0 : times.Average(), CalculateJitter(times), times);
    }

    private async Task<DnsLookupReport> ResolveDnsAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var addresses = await Dns.GetHostAddressesAsync("speed.cloudflare.com", cancellationToken).WaitAsync(TimeSpan.FromSeconds(4), cancellationToken);
            sw.Stop();
            return new DnsLookupReport(true, "speed.cloudflare.com", addresses.Length, sw.Elapsed.TotalMilliseconds, addresses.Length > 0 ? "DNS resuelve correctamente." : "DNS no devolvió direcciones.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            sw.Stop();
            _logger.Warn("DNS lookup failed.", ex);
            return new DnsLookupReport(false, "speed.cloudflare.com", 0, sw.Elapsed.TotalMilliseconds, "DNS lookup falló o tardó demasiado.");
        }
    }

    private async Task<OnlineSpeedTestReport> RunOnlineSpeedTestAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(OnlineTimeout);
        try
        {
            var latencySamples = new List<double>();
            for (var i = 0; i < 3; i++)
            {
                var latency = await MeasureHeadLatencyAsync(SharedHttpClient, timeout.Token);
                if (latency is not null)
                {
                    latencySamples.Add(latency.Value);
                }
            }

            var download = await MeasureDownloadMbpsAsync(SharedHttpClient, timeout.Token);
            var upload = await MeasureUploadMbpsAsync(SharedHttpClient, timeout.Token);
            double? latencyAverage = latencySamples.Count == 0 ? null : latencySamples.Average();
            double? jitter = latencySamples.Count <= 1 ? null : CalculateJitter(latencySamples.Select(v => (long)Math.Round(v)).ToList());

            return new OnlineSpeedTestReport(
                true,
                download is not null || upload is not null,
                "Cloudflare Speed Test",
                download,
                upload,
                latencyAverage,
                jitter,
                null,
                download is null && upload is not null ? "Speedtest parcial: no se pudo medir descarga, pero sí subida." :
                upload is null && download is not null ? "Speedtest parcial: no se pudo medir subida, pero sí descarga." :
                download is null && upload is null ? "Cloudflare speed test no devolvió datos útiles." : "Cloudflare speed test completado en modo read-only.",
                new[] { CloudflareDownloadUri.ToString(), CloudflareUploadUri.ToString() });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn("Online speed test failed.", ex);
            return new OnlineSpeedTestReport(true, false, "Cloudflare Speed Test", null, null, null, null, null, "Speed test online falló o agotó timeout; el diagnóstico continúa.", new[] { CloudflareDownloadUri.ToString(), CloudflareUploadUri.ToString() });
        }
    }

    private async Task<BufferbloatReport> RunBufferbloatTestAsync(IReadOnlyList<PingTargetReport> baseReports, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            var baseCloudflare = baseReports.FirstOrDefault(report => report.Name.Equals("Cloudflare", StringComparison.OrdinalIgnoreCase));
            var baseLatency = baseCloudflare?.AverageLatencyMs > 0
                ? baseCloudflare.AverageLatencyMs
                : baseReports.SelectMany(report => report.SuccessfulPingsMs).DefaultIfEmpty(0).Average();

            var downloadTask = DrainDownloadForBufferbloatAsync(SharedHttpClient, timeout.Token);
            await Task.Delay(300, timeout.Token);
            var loadedPing = await PingTargetAsync("Cloudflare bajo carga", "1.1.1.1", "1.1.1.1", 8, timeout.Token);
            try
            {
                await downloadTask;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.Warn("Bufferbloat download probe failed.", ex);
            }

            if (loadedPing.Received == 0 || baseLatency <= 0)
            {
                return new BufferbloatReport(true, false, baseLatency > 0 ? baseLatency : null, null, null, null, "No disponible", "No se pudo medir ping bajo carga con datos suficientes.", Array.Empty<string>());
            }

            var loaded = loadedPing.AverageLatencyMs;
            var delta = loaded - baseLatency;
            var state = delta switch
            {
                <= 20 => "Bien",
                <= 60 => "Revisar",
                _ => "Bufferbloat probable"
            };
            var recommendations = new List<string>();
            if (delta > 20)
            {
                recommendations.Add("Probar cable Ethernet y repetir medición.");
                recommendations.Add("Evitar saturar subida/descarga mientras juegas o emites.");
                recommendations.Add("Si sabes configurarlo, revisar QoS/SQM en router.");
                recommendations.Add("Revisar router/operador si se repite con cable.");
            }

            var message = delta <= 20
                ? $"Ping bajo carga correcto: +{delta:0.0} ms."
                : $"Compatible con bufferbloat: ping base {baseLatency:0.0} ms, bajo carga {loaded:0.0} ms, subida +{delta:0.0} ms.";

            return new BufferbloatReport(true, true, baseLatency, loaded, delta, loadedPing.JitterMs, state, message, recommendations);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn("Bufferbloat test failed.", ex);
            return new BufferbloatReport(true, false, null, null, null, null, "No disponible", "Bufferbloat no pudo completarse; el diagnóstico continúa.", Array.Empty<string>());
        }
    }

    private static async Task DrainDownloadForBufferbloatAsync(HttpClient http, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(CloudflareDownloadUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[64 * 1024];
        var deadline = DateTimeOffset.UtcNow.AddSeconds(7);
        var maxBytes = 10 * 1024 * 1024;
        var bytes = 0;
        while (DateTimeOffset.UtcNow < deadline && bytes < maxBytes)
        {
            var read = await stream.ReadAsync(buffer, cancellationToken);
            if (read <= 0)
            {
                break;
            }

            bytes += read;
        }
    }

    private static async Task<double?> MeasureHeadLatencyAsync(HttpClient http, CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        using var request = new HttpRequestMessage(HttpMethod.Head, CloudflareDownloadUri);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        sw.Stop();
        return response.IsSuccessStatusCode ? sw.Elapsed.TotalMilliseconds : null;
    }

    private static async Task<double?> MeasureDownloadMbpsAsync(HttpClient http, CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        using var response = await http.GetAsync(CloudflareDownloadUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[64 * 1024];
        long bytes = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            bytes += read;
        }

        sw.Stop();
        return ToMbps(bytes, sw.Elapsed.TotalSeconds);
    }

    private static async Task<double?> MeasureUploadMbpsAsync(HttpClient http, CancellationToken cancellationToken)
    {
        var payload = new byte[3 * 1024 * 1024];
        using var content = new ByteArrayContent(payload);
        var sw = Stopwatch.StartNew();
        using var response = await http.PostAsync(CloudflareUploadUri, content, cancellationToken);
        sw.Stop();
        return response.IsSuccessStatusCode ? ToMbps(payload.Length, sw.Elapsed.TotalSeconds) : null;
    }

    private static double ToMbps(long bytes, double seconds)
    {
        return seconds <= 0 ? 0 : bytes * 8d / seconds / 1_000_000d;
    }

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Chodiag/0.8.17-private");
        return http;
    }

    private static bool LooksLikeExternalIcmpBlocked(IReadOnlyList<PingTargetReport> targets)
    {
        var localResponds = targets.Any(target =>
            (target.Name.Equals("Gateway", StringComparison.OrdinalIgnoreCase) ||
             target.Name.Equals("DNS configurado", StringComparison.OrdinalIgnoreCase)) &&
            target.Received > 0);
        var externalTargets = targets
            .Where(target => target.Name.Equals("Cloudflare", StringComparison.OrdinalIgnoreCase) ||
                             target.Name.Equals("Google", StringComparison.OrdinalIgnoreCase))
            .ToList();

        return localResponds && externalTargets.Count > 0 && externalTargets.All(target => target.Received == 0);
    }

    /// <summary>
    /// Media del jitter de cada destino. Mezclar en una sola serie los pings del gateway
    /// (1 ms) y los de Internet (20 ms) inflaba el jitter con los saltos entre destinos.
    /// </summary>
    internal static double AggregateJitter(IEnumerable<PingTargetReport> reports)
    {
        return reports.Where(r => r.Received >= 2).Select(r => r.JitterMs).DefaultIfEmpty(0).Average();
    }

    internal static double CalculateJitter(IReadOnlyList<long> samples)
    {
        if (samples.Count <= 1)
        {
            return 0;
        }

        var diffs = new List<long>();
        for (var i = 1; i < samples.Count; i++)
        {
            diffs.Add(Math.Abs(samples[i] - samples[i - 1]));
        }

        return diffs.Average();
    }

    private static bool IsPingableIp(string value)
    {
        return IPAddress.TryParse(value, out var ip) &&
               ip.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6 &&
               !IPAddress.IsLoopback(ip);
    }

    private sealed record PingTarget(string Name, string Host, string DisplayHost);
}
