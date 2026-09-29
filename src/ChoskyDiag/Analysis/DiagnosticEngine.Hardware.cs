using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

/// <summary>Reglas de sistema, discos, RAM, drivers, sensores y monitores.</summary>
public sealed partial class DiagnosticEngine
{
    private static void AnalyzeSystem(SystemInfo system, List<Issue> issues)
    {
        if (system.IsAdministrator)
        {
            issues.Add(new Issue(
                "ISSUE_ADMIN_MODE",
                Severity.Ok,
                "Ejecutado como administrador",
                "La app se ejecutó como administrador, así que algunos sensores pueden estar más completos.",
                new Dictionary<string, string>()));
        }
    }

    private static void AnalyzeDisks(DiskReport disks, List<Issue> issues)
    {
        foreach (var drive in disks.Drives.Where(d => d.IsReady))
        {
            var data = new Dictionary<string, string>
            {
                ["drive"] = drive.Name,
                ["usage"] = drive.UsedPercent.ToString("0"),
                ["freeGb"] = FormatGb(drive.FreeBytes),
                ["totalGb"] = FormatGb(drive.TotalBytes)
            };

            if (drive.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase) && drive.UsedPercent >= 95)
            {
                issues.Add(new Issue("ISSUE_SYSTEM_DISK_CRITICAL_SPACE", Severity.Critical, "Disco del sistema sin espacio", $"La unidad {drive.Name} está al {drive.UsedPercent:0}%. Windows, pagefile, updates, cachés y juegos tienen muy poco margen.", data));
            }
            else if (drive.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase) && drive.UsedPercent >= 90)
            {
                issues.Add(new Issue("ISSUE_DISK_CRITICAL_FULL", Severity.Warning, "Disco principal casi lleno", $"La unidad {drive.Name} está al {drive.UsedPercent:0}%. Conviene liberar espacio pronto, pero esto no confirma que el PC esté roto.", data));
            }
            else if (drive.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase) && drive.UsedPercent >= 80)
            {
                issues.Add(new Issue("ISSUE_DISK_ALMOST_FULL", Severity.Warning, "Disco principal bastante lleno", $"La unidad {drive.Name} está al {drive.UsedPercent:0}%.", data));
            }
            else if (drive.UsedPercent >= 95)
            {
                issues.Add(new Issue("ISSUE_SECONDARY_DISK_FULL", Severity.Warning, "Unidad secundaria casi llena", $"La unidad {drive.Name} está al {drive.UsedPercent:0}%.", data));
            }

            if (drive.MediaType.Contains("SSD", StringComparison.OrdinalIgnoreCase) && drive.UsedPercent >= 90)
            {
                issues.Add(new Issue(
                    "ISSUE_SSD_CHOKED",
                    drive.UsedPercent >= 95 ? Severity.Warning : Severity.Info,
                    "SSD muy lleno",
                    $"El SSD {drive.Name} está al {drive.UsedPercent:0}%. Un SSD muy lleno puede perder rendimiento y dejar poco margen a Windows/juegos.",
                    data));
            }
        }

        foreach (var folder in disks.FolderSizes.Where(f => f.SizeBytes >= 20L * 1024 * 1024 * 1024))
        {
            var data = new Dictionary<string, string>
            {
                ["folder"] = folder.Name,
                ["path"] = folder.Path,
                ["sizeGb"] = FormatGb(folder.SizeBytes)
            };

            if (folder.Path.Contains("steamapps", StringComparison.OrdinalIgnoreCase) &&
                folder.Path.Contains("common", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new Issue(
                    "ISSUE_STEAM_LIBRARY_HEAVY",
                    Severity.Info,
                    "Biblioteca de Steam pesada",
                    $"{folder.Path} ocupa {FormatGb(folder.SizeBytes)} GB.",
                    data));
                continue;
            }

            if (folder.Path.Contains($"{Path.DirectorySeparatorChar}AppData{Path.DirectorySeparatorChar}Local", StringComparison.OrdinalIgnoreCase) ||
                folder.Path.Contains(@"\AppData\Local", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new Issue(
                    "ISSUE_APPDATA_LOCAL_HEAVY",
                    Severity.Info,
                    "AppData Local pesado",
                    $"AppData Local ocupa {FormatGb(folder.SizeBytes)} GB. Revisar con cuidado.",
                    data));
                continue;
            }

            if (folder.SizeBytes < 30L * 1024 * 1024 * 1024)
            {
                continue;
            }

            issues.Add(new Issue(
                "ISSUE_HEAVY_FOLDER",
                Severity.Info,
                "Carpeta pesada detectada",
                $"{folder.Name} ocupa {FormatGb(folder.SizeBytes)} GB.",
                data));
        }
    }

    private static void AnalyzeRam(RamInfo ram, List<Issue> issues)
    {
        var ddr5Modules = ram.Modules.Where(m => m.MemoryType.Equals("DDR5", StringComparison.OrdinalIgnoreCase)).ToList();
        if (ddr5Modules.Count == 0)
        {
            return;
        }

        var speeds = ddr5Modules.Select(m => m.ConfiguredClockSpeedMhz ?? m.SpeedMhz).Where(s => s.HasValue).Select(s => s!.Value).ToList();
        var configuredSpeeds = ddr5Modules.Select(m => m.ConfiguredClockSpeedMhz).Where(s => s.HasValue).Select(s => s!.Value).ToList();
        var ratedSpeeds = ddr5Modules.Select(m => m.SpeedMhz).Where(s => s.HasValue).Select(s => s!.Value).ToList();

        if (configuredSpeeds.Count > 0 && configuredSpeeds.Min() >= 5600 &&
            (ratedSpeeds.Count == 0 || Math.Abs(configuredSpeeds.Min() - ratedSpeeds.Min()) <= 200))
        {
            issues.Add(new Issue(
                "ISSUE_RAM_OK",
                Severity.Ok,
                "RAM configurada correctamente",
                $"RAM DDR5 configurada a {configuredSpeeds.Min()} MHz.",
                new Dictionary<string, string>
                {
                    ["speed"] = configuredSpeeds.Min().ToString(),
                    ["memoryType"] = "DDR5"
                }));
        }
        else if (speeds.Count > 0 && speeds.Max() <= 5200)
        {
            issues.Add(new Issue(
                "ISSUE_RAM_POSSIBLE_XMP_DISABLED",
                Severity.Warning,
                "Posible XMP/EXPO desactivado",
                $"La RAM DDR5 está funcionando a {speeds.Max()} MHz. Puede ser velocidad base.",
                new Dictionary<string, string>
                {
                    ["speed"] = speeds.Max().ToString(),
                    ["memoryType"] = "DDR5"
                }));
        }
    }

    private static void AnalyzeDrivers(DriverReport drivers, List<Issue> issues)
    {
        foreach (var driver in drivers.GpuDrivers)
        {
            if (driver.DriverDate is null)
            {
                continue;
            }

            var ageDays = (DateTimeOffset.Now - driver.DriverDate.Value).TotalDays;
            if (driver.IsNvidia && ageDays < 90)
            {
                issues.Add(new Issue(
                    "ISSUE_GPU_DRIVER_RECENT",
                    Severity.Ok,
                    "Driver NVIDIA reciente",
                    $"El driver NVIDIA de {driver.Name} tiene unos {ageDays:0} días.",
                    new Dictionary<string, string>
                    {
                        ["gpu"] = driver.Name,
                        ["version"] = driver.DriverVersion,
                        ["ageDays"] = ageDays.ToString("0"),
                        ["date"] = driver.DriverDate.Value.ToString("yyyy-MM-dd")
                    }));
            }
            else if (ageDays >= 730)
            {
                issues.Add(CreateDriverIssue(driver, Severity.Critical, "ISSUE_GPU_DRIVER_VERY_OLD", ageDays));
            }
            else if (ageDays >= 365)
            {
                issues.Add(CreateDriverIssue(driver, Severity.Warning, "ISSUE_GPU_DRIVER_OLD", ageDays));
            }
        }
    }

    private static Issue CreateDriverIssue(GpuDriverInfo driver, Severity severity, string code, double ageDays)
    {
        return new Issue(
            code,
            severity,
            "Driver GPU antiguo",
            $"El driver de {driver.Name} parece tener unos {ageDays / 30:0} meses.",
            new Dictionary<string, string>
            {
                ["gpu"] = driver.Name,
                ["version"] = driver.DriverVersion,
                ["ageMonths"] = (ageDays / 30).ToString("0")
            });
    }

    private static void AnalyzeSensors(SensorSummary sensors, List<Issue> issues)
    {
        var gpuCore = FindGpuCoreTemperature(sensors);
        if (gpuCore is not null && gpuCore.Value < 70)
        {
            issues.Add(new Issue(
                "ISSUE_GPU_TEMP_OK",
                Severity.Ok,
                "GPU con temperatura normal",
                $"GPU Core a {gpuCore.Value:0} {gpuCore.Unit}.",
                new Dictionary<string, string>
                {
                    ["sensor"] = $"{gpuCore.Hardware} {gpuCore.Name}",
                    ["value"] = gpuCore.Value.ToString("0"),
                    ["unit"] = gpuCore.Unit
                }));
        }

        if (!HasCpuTemperature(sensors))
        {
            issues.Add(new Issue(
                "ISSUE_CPU_TEMP_MISSING",
                Severity.Info,
                "Temperatura CPU no disponible",
                "No se recibió temperatura CPU desde LibreHardwareMonitor.",
                new Dictionary<string, string>()));
        }

        var ssdTemps = sensors.Readings
            .Where(sensor => sensor.IsTemperature() &&
                             sensor.Name.Contains("Composite Temperature", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (ssdTemps.Count > 0 && ssdTemps.All(sensor => sensor.Value < 65))
        {
            issues.Add(new Issue(
                "ISSUE_SSD_TEMP_OK",
                Severity.Ok,
                "Temperaturas SSD normales",
                "Los SSD con Composite Temperature disponible están por debajo de 65 C.",
                new Dictionary<string, string>
                {
                    ["maxTemp"] = ssdTemps.Max(sensor => sensor.Value).ToString("0"),
                    ["unit"] = "C"
                }));
        }

        // Un único aviso por componente, con el sensor más caliente: ocho núcleos a 90 C
        // son un problema de CPU, no ocho problemas distintos.
        AddHottest(issues, sensors, sensor => sensor.IsCpuTemperature(), 95, 85,
            ("ISSUE_CPU_TEMP_CRITICAL", "CPU con temperatura crítica"), ("ISSUE_CPU_TEMP_HIGH", "CPU caliente"));
        AddHottest(issues, sensors, sensor => sensor.IsGpuCoreTemperature(), 95, 85,
            ("ISSUE_GPU_TEMP_CRITICAL", "GPU con temperatura crítica"), ("ISSUE_GPU_TEMP_HIGH", "GPU caliente"));
        // El hotspot trabaja legítimamente 10-20 C por encima del núcleo.
        AddHottest(issues, sensors, sensor => sensor.IsTemperature() && sensor.IsGpuHotspot(), 110, 105,
            ("ISSUE_GPU_HOTSPOT_CRITICAL", "Hotspot GPU crítico"), ("ISSUE_GPU_HOTSPOT_HIGH", "Hotspot GPU elevado"));
        AddHottest(issues, sensors, sensor => sensor.IsTemperature() && sensor.IsStorage(), null, 60,
            (string.Empty, string.Empty), ("ISSUE_DISK_TEMP_HIGH", "Disco caliente"));
    }

    private static void AddHottest(
        List<Issue> issues,
        SensorSummary sensors,
        Func<SensorReading, bool> predicate,
        float? criticalAt,
        float warningAt,
        (string Code, string Title) critical,
        (string Code, string Title) warning)
    {
        var hottest = sensors.Readings.Where(predicate).MaxBy(sensor => sensor.Value);
        if (hottest is null)
        {
            return;
        }

        if (criticalAt is not null && hottest.Value >= criticalAt)
        {
            AddTemperatureIssue(issues, critical.Code, Severity.Critical, critical.Title, hottest);
        }
        else if (hottest.Value >= warningAt)
        {
            AddTemperatureIssue(issues, warning.Code, Severity.Warning, warning.Title, hottest);
        }
    }

    private static void AddTemperatureIssue(List<Issue> issues, string code, Severity severity, string title, SensorReading sensor)
    {
        issues.Add(new Issue(
            code,
            severity,
            title,
            $"{sensor.Hardware} {sensor.Name}: {sensor.Value:0} {sensor.Unit}.",
            new Dictionary<string, string>
            {
                ["sensor"] = $"{sensor.Hardware} {sensor.Name}",
                ["value"] = sensor.Value.ToString("0"),
                ["unit"] = sensor.Unit
            }));
    }

    private static SensorReading? FindGpuCoreTemperature(SensorSummary sensors)
    {
        return sensors.Readings
            .Where(sensor => sensor.IsGpuCoreTemperature() && sensor.Name.Contains("Core", StringComparison.OrdinalIgnoreCase))
            .MaxBy(sensor => sensor.Value);
    }

    private static bool HasCpuTemperature(SensorSummary sensors)
    {
        return sensors.Readings.Any(sensor => sensor.IsCpuTemperature());
    }

    private static void AnalyzeDisplay(DisplayReport display, List<Issue> issues)
    {
        if (!display.Available)
        {
            issues.Add(new Issue("ISSUE_DISPLAY_NOT_AVAILABLE", Severity.Info, "Pantallas no disponibles", display.Message, new Dictionary<string, string>()));
            return;
        }

        foreach (var monitor in display.Displays)
        {
            var data = new Dictionary<string, string>
            {
                ["name"] = monitor.Name,
                ["model"] = monitor.Model,
                ["hz"] = monitor.RefreshRateHz?.ToString() ?? "No disponible",
                ["resolution"] = monitor.ResolutionWidth is null || monitor.ResolutionHeight is null ? "No disponible" : $"{monitor.ResolutionWidth}x{monitor.ResolutionHeight}",
                ["diagnosis"] = monitor.Diagnosis
            };

            if (monitor.IsPrimary &&
                (monitor.Name.Contains("Generic PnP", StringComparison.OrdinalIgnoreCase) ||
                 monitor.Name.Contains("Monitor PnP gen", StringComparison.OrdinalIgnoreCase) ||
                 monitor.Name.Contains("PnP genérico", StringComparison.OrdinalIgnoreCase) ||
                 monitor.Diagnosis.Contains("genérico", StringComparison.OrdinalIgnoreCase)))
            {
                issues.Add(new Issue(
                    "ISSUE_MONITOR_GENERIC",
                    Severity.Warning,
                    "Monitor principal genérico",
                    "El monitor principal aparece como genérico. Puede faltar el driver/perfil/EDID del monitor o Windows no está leyendo su identificación real.",
                    data));
            }
            else if (monitor.IsPrimary && monitor.RefreshRateHz == 60 && LooksGamingGpu(monitor.GpuName))
            {
                var message = monitor.MaxDetectedRefreshRateHz is >= 120
                    ? $"La pantalla principal está a 60 Hz, pero Windows expone modos de hasta {monitor.MaxDetectedRefreshRateHz} Hz. Te puedes haber comprado un monitor rápido y estar jugando a 60 Hz."
                    : "La pantalla está a 60 Hz. Si tu monitor es 144/165/240 Hz, revisa Configuración > Pantalla avanzada.";
                issues.Add(new Issue(
                    "ISSUE_MONITOR_60HZ_GAMING",
                    monitor.MaxDetectedRefreshRateHz is >= 120 ? Severity.Warning : Severity.Info,
                    "Pantalla a 60 Hz",
                    message,
                    data));
            }
            else if (monitor.IsPrimary && monitor.RefreshRateHz is > 60)
            {
                issues.Add(new Issue(
                    "ISSUE_MONITOR_OK",
                    Severity.Ok,
                    "Monitor con Hz elevados",
                    $"Monitor detectado correctamente a {monitor.RefreshRateHz} Hz.",
                    data));
            }
        }
    }

    private static bool LooksGamingGpu(string gpu)
    {
        return gpu.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("Radeon", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("RTX", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("GTX", StringComparison.OrdinalIgnoreCase);
    }
}
