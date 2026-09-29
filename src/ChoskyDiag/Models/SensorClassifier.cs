namespace ChoskyDiag.Models;

/// <summary>
/// Clasificación única de sensores. Usa el tipo de hardware de LibreHardwareMonitor
/// cuando está disponible; si no, recurre al nombre sin confundir marcas
/// (una GPU "AMD Radeon" o un SSD "Intel" no son la CPU).
/// </summary>
public static class SensorClassifier
{
    public static bool IsTemperature(this SensorReading sensor) =>
        sensor.SensorType.Equals("Temperature", StringComparison.OrdinalIgnoreCase);

    public static bool IsCpu(this SensorReading sensor)
    {
        if (HasType(sensor))
        {
            return sensor.HardwareType.Equals("Cpu", StringComparison.OrdinalIgnoreCase);
        }

        return !IsGpu(sensor) && !IsStorage(sensor) &&
               (sensor.Name.Contains("cpu", StringComparison.OrdinalIgnoreCase) ||
                sensor.Hardware.Contains("cpu", StringComparison.OrdinalIgnoreCase) ||
                sensor.Hardware.Contains("ryzen", StringComparison.OrdinalIgnoreCase) ||
                sensor.Hardware.Contains("intel core", StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsGpu(this SensorReading sensor)
    {
        if (HasType(sensor))
        {
            return sensor.HardwareType.StartsWith("Gpu", StringComparison.OrdinalIgnoreCase);
        }

        return sensor.Hardware.Contains("gpu", StringComparison.OrdinalIgnoreCase) ||
               sensor.Hardware.Contains("nvidia", StringComparison.OrdinalIgnoreCase) ||
               sensor.Hardware.Contains("geforce", StringComparison.OrdinalIgnoreCase) ||
               sensor.Hardware.Contains("radeon", StringComparison.OrdinalIgnoreCase) ||
               sensor.Name.Contains("gpu", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsStorage(this SensorReading sensor)
    {
        if (HasType(sensor))
        {
            return sensor.HardwareType.Equals("Storage", StringComparison.OrdinalIgnoreCase);
        }

        return sensor.Hardware.Contains("storage", StringComparison.OrdinalIgnoreCase) ||
               sensor.Name.Contains("composite temperature", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Hotspot/junction del chip gráfico (no la memoria VRAM).</summary>
    public static bool IsGpuHotspot(this SensorReading sensor) =>
        sensor.IsGpu() &&
        !sensor.Name.Contains("memory", StringComparison.OrdinalIgnoreCase) &&
        (sensor.Name.Contains("hot spot", StringComparison.OrdinalIgnoreCase) ||
         sensor.Name.Contains("hotspot", StringComparison.OrdinalIgnoreCase) ||
         sensor.Name.Contains("junction", StringComparison.OrdinalIgnoreCase));

    public static bool IsGpuMemory(this SensorReading sensor) =>
        sensor.IsGpu() && sensor.Name.Contains("memory", StringComparison.OrdinalIgnoreCase);

    /// <summary>Temperatura del núcleo GPU (excluye hotspot y memoria, que tienen otros márgenes).</summary>
    public static bool IsGpuCoreTemperature(this SensorReading sensor) =>
        sensor.IsTemperature() && sensor.IsGpu() && !sensor.IsGpuHotspot() && !sensor.IsGpuMemory();

    /// <summary>
    /// Temperatura CPU real. Los sensores "Distance to TjMax" de Intel son de tipo
    /// Temperature pero miden margen restante: un valor alto significa CPU fría.
    /// </summary>
    public static bool IsCpuTemperature(this SensorReading sensor) =>
        sensor.IsTemperature() && sensor.IsCpu() &&
        !sensor.Name.Contains("distance", StringComparison.OrdinalIgnoreCase) &&
        !sensor.Name.Contains("tjmax", StringComparison.OrdinalIgnoreCase);

    private static bool HasType(SensorReading sensor) => !string.IsNullOrWhiteSpace(sensor.HardwareType);
}
