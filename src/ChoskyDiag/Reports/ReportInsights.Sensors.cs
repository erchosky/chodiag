using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

/// <summary>Selección y clasificación de sensores para informes.</summary>
public static partial class ReportInsights
{
    public static IReadOnlyList<ImportantSensor> ImportantSensors(DiagnosticSnapshot snapshot)
    {
        return snapshot.Sensors.Readings
            .Where(IsImportantSensor)
            .Select(sensor => new ImportantSensor(CategoryFor(sensor), sensor.Hardware, sensor.Name, sensor.SensorType, sensor.Value, sensor.Unit))
            .OrderBy(sensor => sensor.Category)
            .ThenBy(sensor => sensor.Hardware)
            .ThenBy(sensor => sensor.Name)
            .Take(60)
            .ToList();
    }

    public static SensorReading? FindGpuCoreTemperature(DiagnosticSnapshot snapshot)
    {
        return snapshot.Sensors.Readings.FirstOrDefault(sensor =>
            sensor.IsGpuCoreTemperature() &&
            sensor.Name.Contains("Core", StringComparison.OrdinalIgnoreCase));
    }

    public static bool HasCpuTemperature(DiagnosticSnapshot snapshot)
    {
        return snapshot.Sensors.Readings.Any(sensor => sensor.IsCpuTemperature());
    }

    private static bool IsImportantSensor(SensorReading sensor)
    {
        var name = sensor.Name.ToLowerInvariant();
        var hardware = sensor.Hardware.ToLowerInvariant();
        var type = sensor.SensorType.ToLowerInvariant();

        if (type == "temperature")
        {
            return name.Contains("gpu core") ||
                   name.Contains("hot spot") ||
                   name.Contains("memory junction") ||
                   name.Contains("composite temperature") ||
                   name.Contains("cpu package") ||
                   name.Contains("core max") ||
                   (sensor.IsStorage() && name.Contains("temperature"));
        }

        if (type == "load")
        {
            return name.Contains("cpu total") ||
                   name.Contains("gpu core") ||
                   name.Contains("used space");
        }

        if (type == "power")
        {
            if (sensor.Value <= 0.01f && sensor.IsCpu())
            {
                return false;
            }

            return name.Contains("gpu package") || name.Contains("cpu package");
        }

        if (type == "fan")
        {
            return sensor.IsGpu() || name.Contains("fan");
        }

        return false;
    }

    private static string CategoryFor(SensorReading sensor)
    {
        if (sensor.IsGpu())
        {
            return "GPU";
        }

        if (sensor.IsCpu())
        {
            return "CPU";
        }

        if (sensor.IsStorage() ||
            sensor.Name.Contains("used space", StringComparison.OrdinalIgnoreCase))
        {
            return "SSD/Disco";
        }

        return "Otros";
    }
}
