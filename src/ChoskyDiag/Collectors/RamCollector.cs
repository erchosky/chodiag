using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class RamCollector
{
    private readonly SimpleLogger _logger;

    public RamCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public RamInfo Collect(long fallbackTotalBytes)
    {
        try
        {
            var modules = Wmi.Query("SELECT BankLabel, Manufacturer, PartNumber, Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType FROM Win32_PhysicalMemory", _logger)
                .Select(item => new RamModuleInfo(
                    item.StringValue("BankLabel"),
                    item.StringValue("Manufacturer"),
                    item.StringValue("PartNumber"),
                    item.LongValue("Capacity"),
                    item.NullableIntValue("Speed"),
                    item.NullableIntValue("ConfiguredClockSpeed"),
                    MapMemoryType(item.NullableIntValue("SMBIOSMemoryType"))))
                .ToList();

            var total = modules.Sum(m => m.CapacityBytes);
            return new RamInfo(total > 0 ? total : fallbackTotalBytes, modules);
        }
        catch (Exception ex)
        {
            _logger.Warn("RAM collection failed.", ex);
            return new RamInfo(fallbackTotalBytes, Array.Empty<RamModuleInfo>());
        }
    }

    private static string MapMemoryType(int? smbiosType)
    {
        return smbiosType switch
        {
            20 => "DDR",
            21 => "DDR2",
            24 => "DDR3",
            26 => "DDR4",
            34 => "DDR5",
            _ => "No disponible"
        };
    }
}
