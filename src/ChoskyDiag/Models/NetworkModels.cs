namespace ChoskyDiag.Models;

public sealed record NetworkReport(
    IReadOnlyList<PingTargetReport> Targets,
    IReadOnlyList<NetworkAdapterInfo> Adapters,
    DnsLookupReport DnsLookup,
    OnlineSpeedTestReport OnlineSpeedTest,
    NetworkHealthScore Health,
    NetworkScoreDetails Scores,
    GamingNetworkAnalysis Gaming,
    StreamingNetworkAnalysis Streaming,
    BufferbloatReport Bufferbloat,
    double AverageLatencyMs,
    double MinLatencyMs,
    double MaxLatencyMs,
    double JitterMs,
    double PacketLossPercent,
    string Message);

public sealed record PingTargetReport(
    string Name,
    string Host,
    int Sent,
    int Received,
    double PacketLossPercent,
    double AverageLatencyMs,
    double JitterMs,
    IReadOnlyList<long> SuccessfulPingsMs);

public sealed record NetworkAdapterInfo(
    string Name,
    string Description,
    string AdapterType,
    string MacMasked,
    bool DhcpEnabled,
    IReadOnlyList<string> IpAddressesMasked,
    IReadOnlyList<string> GatewaysMasked,
    IReadOnlyList<string> DnsServersMasked,
    IReadOnlyList<string> IpAddressesRaw,
    IReadOnlyList<string> GatewaysRaw,
    IReadOnlyList<string> DnsServersRaw,
    long? SpeedBitsPerSecond,
    bool NetEnabled,
    bool IsWireless,
    long? SupportedSpeedBitsPerSecond,
    bool LinkSpeedSuspicious,
    string LinkSpeedDiagnosis);

public sealed record DnsLookupReport(
    bool Available,
    string Hostname,
    int ResolvedCount,
    double DurationMs,
    string Message);

public sealed record OnlineSpeedTestReport(
    bool Executed,
    bool Available,
    string Provider,
    double? DownloadMbps,
    double? UploadMbps,
    double? LatencyMs,
    double? JitterMs,
    double? PacketLossPercent,
    string Message,
    IReadOnlyList<string> Endpoints);

public sealed record NetworkHealthScore(
    int Score,
    string State,
    IReadOnlyList<string> Reasons);

public sealed record NetworkScoreDetails(
    int LatencyScore,
    int PacketLossScore,
    int JitterScore,
    int DnsScore,
    int? UploadScore,
    int GamingNetworkScore,
    int StreamingNetworkScore,
    string Confidence,
    string HumanDiagnosis,
    IReadOnlyList<string> Recommendations);

public sealed record GamingNetworkAnalysis(
    string State,
    IReadOnlyList<string> ExcellentFor,
    IReadOnlyList<string> CompatibleIssues,
    string Message);

public sealed record StreamingNetworkAnalysis(
    string State,
    string Message,
    IReadOnlyList<string> Recommendations);

public sealed record BufferbloatReport(
    bool Executed,
    bool Available,
    double? BaseLatencyMs,
    double? LoadedLatencyMs,
    double? DeltaMs,
    double? LoadedJitterMs,
    string State,
    string Message,
    IReadOnlyList<string> Recommendations);
