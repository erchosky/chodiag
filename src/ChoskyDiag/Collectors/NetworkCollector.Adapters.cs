using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

/// <summary>Lectura de adaptadores de red y detección de enlace Ethernet degradado.</summary>
public sealed partial class NetworkCollector
{
    private IReadOnlyList<NetworkAdapterInfo> CollectAdapters()
    {
        try
        {
            var configs = Wmi.Query("SELECT Description, DHCPEnabled, IPAddress, DefaultIPGateway, DNSServerSearchOrder, MACAddress FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = True", _logger);
            var adapters = Wmi.Query("SELECT Name, Description, AdapterType, MACAddress, Speed, NetEnabled FROM Win32_NetworkAdapter", _logger);
            var list = new List<NetworkAdapterInfo>();

            foreach (var config in configs)
            {
                var description = config.StringValue("Description");
                var adapter = adapters.FirstOrDefault(a => string.Equals(a.StringValue("Description"), description, StringComparison.OrdinalIgnoreCase));
                var name = adapter?.StringValue("Name") ?? description;
                var adapterType = adapter?.StringValue("AdapterType") ?? "No disponible";
                long? speed = adapter?.LongValue("Speed") is > 0 ? adapter.LongValue("Speed") : null;
                var isWireless =
                    ContainsAny(name, "wi-fi", "wifi", "wireless", "802.11", "wlan") ||
                    ContainsAny(description, "wi-fi", "wifi", "wireless", "802.11", "wlan") ||
                    ContainsAny(adapterType, "wireless", "802.11");
                var supportedSpeed = InferSupportedSpeedBitsPerSecond(name, description, adapterType);
                var linkSpeedSuspicious = IsSuspiciousEthernetLinkSpeed(name, description, adapterType, speed, supportedSpeed, isWireless);
                var linkSpeedDiagnosis = BuildLinkSpeedDiagnosis(speed, supportedSpeed, linkSpeedSuspicious, isWireless);
                list.Add(new NetworkAdapterInfo(
                    name,
                    description,
                    adapterType,
                    MaskMac(config.StringValue("MACAddress", adapter?.StringValue("MACAddress", string.Empty) ?? string.Empty)),
                    bool.TryParse(config.StringValue("DHCPEnabled", string.Empty), out var dhcp) && dhcp,
                    MaskIpArray(config["IPAddress"]),
                    MaskIpArray(config["DefaultIPGateway"]),
                    MaskIpArray(config["DNSServerSearchOrder"]),
                    RawIpArray(config["IPAddress"]),
                    RawIpArray(config["DefaultIPGateway"]),
                    RawIpArray(config["DNSServerSearchOrder"]),
                    speed,
                    bool.TryParse(adapter?.StringValue("NetEnabled", string.Empty), out var enabled) && enabled,
                    isWireless,
                    supportedSpeed,
                    linkSpeedSuspicious,
                    linkSpeedDiagnosis));
            }

            return list;
        }
        catch (Exception ex)
        {
            _logger.Warn("Network adapter collection failed.", ex);
            return Array.Empty<NetworkAdapterInfo>();
        }
    }

    private static long? InferSupportedSpeedBitsPerSecond(string name, string description, string adapterType)
    {
        var text = $"{name} {description} {adapterType}".ToLowerInvariant();
        if (ContainsAny(text, "wireless", "wi-fi", "wifi", "802.11", "wlan"))
        {
            return null;
        }

        if (ContainsAny(text, "100gbe", "100 gb", "100gbase", "100 gigabit")) return 100_000_000_000;
        if (ContainsAny(text, "40gbe", "40 gb", "40gbase", "40 gigabit")) return 40_000_000_000;
        if (ContainsAny(text, "25gbe", "25 gb", "25gbase", "25 gigabit")) return 25_000_000_000;
        if (ContainsAny(text, "10gbe", "10 gb", "10gbase", "10 gigabit", "x550", "x540", "x710", "aquantia aqtion")) return 10_000_000_000;
        if (ContainsAny(text, "5gbe", "5 gb", "5gbase", "5 gigabit")) return 5_000_000_000;
        if (ContainsAny(text, "2.5gbe", "2.5 gb", "2,5 gb", "2.5gbase", "2.5 gigabit", "2500", "i225", "i226", "rtl8125", "killer e3100", "killer e3000")) return 2_500_000_000;
        if (ContainsAny(text, "gigabit", "gbe", "1000base", "1000 mbps", "i211", "i217", "i218", "i219", "rtl8111", "rtl8168", "rtl8169", "killer e2200", "killer e2400", "killer e2500", "killer e2600")) return 1_000_000_000;

        return null;
    }

    private static bool IsSuspiciousEthernetLinkSpeed(
        string name,
        string description,
        string adapterType,
        long? speedBitsPerSecond,
        long? supportedSpeedBitsPerSecond,
        bool isWireless)
    {
        if (isWireless || speedBitsPerSecond is null || supportedSpeedBitsPerSecond is null)
        {
            return false;
        }

        return LooksLikeEthernet(name, description, adapterType) &&
               speedBitsPerSecond.Value is > 0 and <= 100_000_000 &&
               supportedSpeedBitsPerSecond.Value >= 1_000_000_000;
    }

    private static string BuildLinkSpeedDiagnosis(long? speedBitsPerSecond, long? supportedSpeedBitsPerSecond, bool suspicious, bool isWireless)
    {
        if (speedBitsPerSecond is null)
        {
            return "Windows no expuso velocidad de enlace para este adaptador.";
        }

        if (isWireless)
        {
            return $"WiFi negociado a {FormatSpeed(speedBitsPerSecond)}; no se interpreta como problema de cable Ethernet.";
        }

        if (suspicious)
        {
            return $"Ethernet negociado a {FormatSpeed(speedBitsPerSecond)} con capacidad inferida {FormatSpeed(supportedSpeedBitsPerSecond)}. Compatible con cable Ethernet dañado, puerto malo, switch limitado o mala negociación.";
        }

        if (speedBitsPerSecond <= 100_000_000)
        {
            return $"Ethernet negociado a {FormatSpeed(speedBitsPerSecond)}. Si esperabas 1Gbps o más, revisar cable, puerto o switch; no confirma tarjeta de red rota.";
        }

        return $"Enlace negociado a {FormatSpeed(speedBitsPerSecond)}.";
    }

    private static bool LooksLikeEthernet(string name, string description, string adapterType)
    {
        var text = $"{name} {description} {adapterType}";
        return ContainsAny(text, "ethernet", "802.3", "gigabit", "gbe", "lan", "pcie", "pci-e", "realtek", "intel", "killer");
    }

    private static bool ContainsAny(string value, params string[] tokens) =>
        tokens.Any(token => value.Contains(token, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<string> MaskIpArray(object? value)
    {
        if (value is not string[] items)
        {
            return Array.Empty<string>();
        }

        return items.Select(MaskIp).ToList();
    }

    private static IReadOnlyList<string> RawIpArray(object? value)
    {
        return value is string[] items ? items.Where(item => !string.IsNullOrWhiteSpace(item)).ToList() : Array.Empty<string>();
    }

    private static string MaskIp(string value)
    {
        if (value.Contains(':'))
        {
            var parts = value.Split(':');
            return parts.Length <= 2 ? "****" : $"{parts[0]}:{parts[1]}:****";
        }

        var octets = value.Split('.');
        return octets.Length == 4 ? $"{octets[0]}.{octets[1]}.x.x" : "x.x.x.x";
    }

    private static string MaskMac(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "No disponible";
        }

        var parts = value.Split(':', '-');
        return parts.Length >= 2 ? $"**:**:**:**:{parts[^2]}:{parts[^1]}" : "****";
    }
}
