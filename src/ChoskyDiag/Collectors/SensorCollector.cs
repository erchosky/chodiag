using ChoskyDiag.Logging;
using ChoskyDiag.Models;
using LibreHardwareMonitor.Hardware;

namespace ChoskyDiag.Collectors;

public sealed class SensorCollector
{
    private readonly SimpleLogger _logger;

    public SensorCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public SensorSummary Collect()
    {
        var readings = new List<SensorReading>();
        Computer? computer = null;

        try
        {
            computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsStorageEnabled = true,
                IsMotherboardEnabled = true,
                IsControllerEnabled = true,
                IsMemoryEnabled = true
            };

            computer.Open();

            foreach (var hardware in computer.Hardware)
            {
                ReadHardware(hardware, readings);
                foreach (var subHardware in hardware.SubHardware)
                {
                    ReadHardware(subHardware, readings);
                }
            }

            return readings.Count == 0
                ? new SensorSummary(false, "No se encontraron sensores accesibles. Puede ser normal sin permisos o según la placa.", readings)
                : new SensorSummary(true, "Sensores leídos correctamente cuando estaban disponibles.", readings);
        }
        catch (Exception ex)
        {
            _logger.Warn("Sensor collection failed.", ex);
            return new SensorSummary(false, "Sensores no disponibles. La app continúa sin romperse.", Array.Empty<SensorReading>());
        }
        finally
        {
            try
            {
                computer?.Close();
            }
            catch (Exception ex)
            {
                _logger.Warn("Sensor close failed.", ex);
            }
        }
    }

    private static void ReadHardware(IHardware hardware, List<SensorReading> readings)
    {
        hardware.Update();

        foreach (var sensor in hardware.Sensors)
        {
            if (sensor.Value is null)
            {
                continue;
            }

            var unit = sensor.SensorType switch
            {
                SensorType.Temperature => "C",
                SensorType.Load => "%",
                SensorType.Fan => "RPM",
                SensorType.Voltage => "V",
                SensorType.Clock => "MHz",
                SensorType.Power => "W",
                _ => string.Empty
            };

            if (unit.Length == 0)
            {
                continue;
            }

            readings.Add(new SensorReading(hardware.Name, sensor.SensorType.ToString(), sensor.Name, sensor.Value.Value, unit, hardware.HardwareType.ToString()));
        }
    }
}
