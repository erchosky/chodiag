namespace ChoskyDiag.Models;

public sealed record SensorSummary(
    bool Available,
    string Message,
    IReadOnlyList<SensorReading> Readings);

/// <param name="HardwareType">Tipo de hardware de LibreHardwareMonitor (Cpu, GpuNvidia, GpuAmd, Storage...). Vacío si no se conoce.</param>
public sealed record SensorReading(
    string Hardware,
    string SensorType,
    string Name,
    float Value,
    string Unit,
    string HardwareType = "");
