using System.Globalization;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public interface IDriverUpdateChecker
{
    Task<DriverUpdateCheckResult> CheckAsync(IReadOnlyList<GpuDriverInfo> gpuDrivers, bool online, CancellationToken cancellationToken);
}

public sealed class OfficialLinkDriverUpdateChecker : IDriverUpdateChecker
{
    public Task<DriverUpdateCheckResult> CheckAsync(IReadOnlyList<GpuDriverInfo> gpuDrivers, bool online, CancellationToken cancellationToken)
    {
        var hasNvidia = gpuDrivers.Any(gpu => gpu.IsNvidia);
        if (!online)
        {
            return Task.FromResult(new DriverUpdateCheckResult(false, "Comprobación online desactivada. Se muestra solo versión instalada.", hasNvidia ? "https://www.nvidia.com/Download/index.aspx" : null));
        }

        if (hasNvidia)
        {
            return Task.FromResult(new DriverUpdateCheckResult(true, "Consulta online preparada. Por seguridad, esta versión enlaza a la web oficial sin descargar ni instalar drivers.", "https://www.nvidia.com/Download/index.aspx"));
        }

        return Task.FromResult(new DriverUpdateCheckResult(true, "No se detectó GPU NVIDIA para comprobación online específica.", null));
    }
}

public sealed class DriverCollector
{
    private readonly IDriverUpdateChecker _updateChecker;
    private readonly SimpleLogger _logger;

    public DriverCollector(IDriverUpdateChecker updateChecker, SimpleLogger logger)
    {
        _updateChecker = updateChecker;
        _logger = logger;
    }

    public async Task<DriverReport> CollectAsync(bool online, CancellationToken cancellationToken)
    {
        try
        {
            var gpus = Wmi.Query("SELECT Name, AdapterCompatibility, DriverVersion, DriverDate FROM Win32_VideoController", _logger)
                .Select(item =>
                {
                    var name = item.StringValue("Name");
                    var provider = item.StringValue("AdapterCompatibility");
                    return new GpuDriverInfo(
                        name,
                        provider,
                        item.StringValue("DriverVersion"),
                        ParseWmiDate(item.StringValue("DriverDate", string.Empty)),
                        name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) || provider.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase));
                })
                .ToList();

            var update = await _updateChecker.CheckAsync(gpus, online, cancellationToken);
            return new DriverReport(gpus, update);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Warn("Driver collection failed.", ex);
            return new DriverReport(
                Array.Empty<GpuDriverInfo>(),
                new DriverUpdateCheckResult(false, "Drivers no disponibles por error de lectura. La app continúa sin cambios.", null));
        }
    }

    private static DateTimeOffset? ParseWmiDate(string value)
    {
        if (value.Length < 8)
        {
            return null;
        }

        return DateTimeOffset.TryParseExact(value[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)
            ? parsed
            : null;
    }
}
