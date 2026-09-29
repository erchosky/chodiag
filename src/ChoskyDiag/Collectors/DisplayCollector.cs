using System.Runtime.InteropServices;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class DisplayCollector
{
    private readonly SimpleLogger _logger;

    public DisplayCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    public DisplayReport Collect()
    {
        if (!OperatingSystem.IsWindows())
        {
            return Empty("Pantallas/monitor solo disponible en Windows.");
        }

        try
        {
            var apiDisplays = CollectFromDisplaySettings();
            if (apiDisplays.Count > 0)
            {
                return new DisplayReport(true, "Pantallas leídas con API de Windows en modo solo lectura.", apiDisplays.Count, apiDisplays);
            }

            var desktopMonitors = Wmi.Query("SELECT Name, MonitorManufacturer, MonitorType, PNPDeviceID, Status FROM Win32_DesktopMonitor", _logger);
            var pnpMonitors = Wmi.Query("SELECT Name, Manufacturer, DeviceID, PNPDeviceID, Status, HardwareID FROM Win32_PnPEntity WHERE PNPClass = 'Monitor'", _logger);
            var videoControllers = Wmi.Query("SELECT Name, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate, CurrentBitsPerPixel FROM Win32_VideoController", _logger);
            var activeVideo = videoControllers.FirstOrDefault(v => v.NullableIntValue("CurrentHorizontalResolution") is > 0);

            var displays = new List<DisplayInfo>();
            var sources = pnpMonitors.Count > 0 ? pnpMonitors : desktopMonitors;
            var index = 0;

            foreach (var source in sources)
            {
                index++;
                var name = BestValue(
                    source.StringValue("Name", string.Empty),
                    source.StringValue("MonitorType", string.Empty),
                    "No disponible");
                var manufacturer = BestValue(
                    source.StringValue("Manufacturer", string.Empty),
                    source.StringValue("MonitorManufacturer", string.Empty),
                    "No disponible");
                var pnp = BestValue(
                    source.StringValue("PNPDeviceID", string.Empty),
                    source.StringValue("DeviceID", string.Empty),
                    "No disponible");
                var hardwareIds = StringArrayValue(source, "HardwareID");
                var model = ExtractMonitorModel(pnp, name);
                var serial = ExtractSerial(pnp);
                var edidAvailable = hardwareIds.Count > 0 || pnp.StartsWith("DISPLAY\\", StringComparison.OrdinalIgnoreCase);
                var width = activeVideo?.NullableIntValue("CurrentHorizontalResolution");
                var height = activeVideo?.NullableIntValue("CurrentVerticalResolution");
                var hz = activeVideo?.NullableIntValue("CurrentRefreshRate");
                var bits = activeVideo?.NullableIntValue("CurrentBitsPerPixel");
                var gpu = activeVideo?.StringValue("Name") ?? "No disponible";
                var isPrimary = index == 1;
                var isActive = source.StringValue("Status", string.Empty).Equals("OK", StringComparison.OrdinalIgnoreCase) ||
                               source.StringValue("Status", string.Empty).Equals("No disponible", StringComparison.OrdinalIgnoreCase);
                var diagnosis = BuildDiagnosis(name, manufacturer, edidAvailable, hz, gpu, isPrimary);

                displays.Add(new DisplayInfo(
                    name,
                    manufacturer,
                    model,
                    MaskSerial(serial),
                    edidAvailable,
                    name,
                    MaskDeviceId(pnp),
                    isPrimary ? width : null,
                    isPrimary ? height : null,
                    isPrimary ? hz : null,
                    null,
                    isPrimary ? bits : null,
                    isPrimary,
                    isPrimary ? "Principal / posición no disponible por WMI" : $"Secundario #{index}",
                    isActive,
                    "No disponible por WMI",
                    gpu,
                    diagnosis));
            }

            if (displays.Count == 0 && activeVideo is not null)
            {
                displays.Add(new DisplayInfo(
                    "Pantalla activa",
                    "No disponible",
                    "No disponible",
                    "No disponible",
                    false,
                    "No disponible",
                    "No disponible",
                    activeVideo.NullableIntValue("CurrentHorizontalResolution"),
                    activeVideo.NullableIntValue("CurrentVerticalResolution"),
                    activeVideo.NullableIntValue("CurrentRefreshRate"),
                    null,
                    activeVideo.NullableIntValue("CurrentBitsPerPixel"),
                    true,
                    "Principal",
                    true,
                    "No disponible por WMI",
                    activeVideo.StringValue("Name"),
                    "No se pudo leer EDID/nombre real del monitor."));
            }

            return new DisplayReport(
                displays.Count > 0,
                displays.Count > 0 ? "Pantallas leídas en modo solo lectura." : "No se detectaron pantallas por WMI.",
                displays.Count,
                displays);
        }
        catch (Exception ex)
        {
            _logger.Warn("Display collection failed.", ex);
            return Empty("Pantallas/monitor no disponible. La app continúa sin cambios.");
        }
    }

    private static DisplayReport Empty(string message)
    {
        return new DisplayReport(false, message, 0, Array.Empty<DisplayInfo>());
    }

    private static IReadOnlyList<DisplayInfo> CollectFromDisplaySettings()
    {
        var displays = new List<DisplayInfo>();
        for (uint i = 0; i < 16; i++)
        {
            var device = DisplayDevice.Create();
            if (!EnumDisplayDevices(null, i, ref device, 0))
            {
                break;
            }

            var active = (device.StateFlags & DisplayDeviceStateFlags.AttachedToDesktop) != 0;
            if (!active)
            {
                continue;
            }

            var mode = DevMode.Create();
            var hasMode = EnumDisplaySettings(device.DeviceName, -1, ref mode);
            var isPrimary = (device.StateFlags & DisplayDeviceStateFlags.PrimaryDevice) != 0;
            var name = string.IsNullOrWhiteSpace(device.DeviceString) ? device.DeviceName : device.DeviceString;
            var hz = hasMode && mode.DisplayFrequency > 0 ? mode.DisplayFrequency : (int?)null;
            var width = hasMode && mode.PelsWidth > 0 ? mode.PelsWidth : (int?)null;
            var height = hasMode && mode.PelsHeight > 0 ? mode.PelsHeight : (int?)null;
            var maxHz = FindMaxRefreshRate(device.DeviceName, width, height);
            var bits = hasMode && mode.BitsPerPel > 0 ? mode.BitsPerPel : (int?)null;
            var diagnosis = BuildDisplaySettingsDiagnosis(hz, maxHz, isPrimary);

            displays.Add(new DisplayInfo(
                name,
                "No disponible",
                device.DeviceName,
                "No disponible",
                false,
                device.DeviceName,
                MaskDeviceId(device.DeviceID),
                width,
                height,
                hz,
                maxHz,
                bits,
                isPrimary,
                isPrimary ? "Principal" : $"Secundario #{displays.Count + 1}",
                true,
                "No disponible",
                name,
                diagnosis));
        }

        var highRefresh = displays.Any(d => d.RefreshRateHz is >= 120);
        if (highRefresh)
        {
            displays = displays.Select(display =>
                display.RefreshRateHz == 60 && !display.IsPrimary
                    ? display with { Diagnosis = "Monitor secundario a 60 Hz. No se penaliza porque hay otra pantalla de alta frecuencia detectada." }
                    : display).ToList();
        }

        return displays;
    }

    private static string BuildDiagnosis(string name, string manufacturer, bool edidAvailable, int? hz, string gpu, bool isPrimary)
    {
        if (IsGeneric(name) || IsGeneric(manufacturer))
        {
            return "El monitor aparece como genérico. Puede faltar el driver/perfil/EDID del monitor o Windows no está leyendo su identificación real.";
        }

        if (!edidAvailable)
        {
            return "No se pudo leer EDID/nombre real del monitor.";
        }

        if (hz == 60 && LooksGamingGpu(gpu) && isPrimary)
        {
            return "La pantalla principal está a 60 Hz. Si tu monitor principal es 144/165/240 Hz, revisa Configuración > Pantalla avanzada.";
        }

        if (hz == 60 && !isPrimary)
        {
            return "Monitor secundario a 60 Hz. No es problema por sí solo.";
        }

        if (hz is > 60)
        {
            return $"Monitor detectado con {hz} Hz configurados.";
        }

        return "Monitor detectado sin señales claras de problema.";
    }

    private static string BuildDisplaySettingsDiagnosis(int? hz, int? maxHz, bool isPrimary)
    {
        if (hz is null)
        {
            return "No se pudo leer Hz real desde API disponible.";
        }

        if (isPrimary && hz <= 60 && maxHz is >= 120)
        {
            return $"Te puedes haber comprado un {maxHz} Hz y estar jugando a 60 Hz como un señor de 2009. Revisa Pantalla avanzada.";
        }

        if (hz >= 120)
        {
            return maxHz is not null ? $"Monitor detectado a {hz} Hz. Máximo detectado: {maxHz} Hz." : $"Monitor detectado a {hz} Hz.";
        }

        return hz == 60 && !isPrimary
            ? "Monitor secundario a 60 Hz. No es problema por sí solo."
            : "Monitor detectado sin señales claras de problema.";
    }

    private static int? FindMaxRefreshRate(string deviceName, int? width, int? height)
    {
        var max = 0;
        for (var modeIndex = 0; modeIndex < 256; modeIndex++)
        {
            var candidate = DevMode.Create();
            if (!EnumDisplaySettings(deviceName, modeIndex, ref candidate))
            {
                break;
            }

            if (candidate.DisplayFrequency <= 0)
            {
                continue;
            }

            if (width is not null && height is not null &&
                (candidate.PelsWidth != width.Value || candidate.PelsHeight != height.Value))
            {
                continue;
            }

            max = Math.Max(max, candidate.DisplayFrequency);
        }

        return max > 0 ? max : null;
    }

    private static bool IsGeneric(string value)
    {
        return value.Contains("generic pnp", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("monitor pnp gen", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("pnp genérico", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("generic monitor", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksGamingGpu(string gpu)
    {
        return gpu.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("Radeon", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("RTX", StringComparison.OrdinalIgnoreCase) ||
               gpu.Contains("GTX", StringComparison.OrdinalIgnoreCase);
    }

    private static string ExtractMonitorModel(string pnp, string fallback)
    {
        if (pnp.StartsWith("DISPLAY\\", StringComparison.OrdinalIgnoreCase))
        {
            var parts = pnp.Split('\\', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return parts[1];
            }
        }

        return string.IsNullOrWhiteSpace(fallback) ? "No disponible" : fallback;
    }

    private static string ExtractSerial(string pnp)
    {
        var parts = pnp.Split('\\', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 3 ? parts[2] : "No disponible";
    }

    private static string MaskSerial(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        return value.Length <= 4 ? "****" : $"****{value[^4..]}";
    }

    private static string MaskDeviceId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        var parts = value.Split('\\', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? $"{parts[0]}\\{parts[1]}\\[oculto]" : "[oculto]";
    }

    private static string BestValue(string first, string second, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(first) && !first.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return first;
        }

        return !string.IsNullOrWhiteSpace(second) && !second.Equals("No disponible", StringComparison.OrdinalIgnoreCase)
            ? second
            : fallback;
    }

    private static IReadOnlyList<string> StringArrayValue(WmiRow item, string propertyName)
    {
        try
        {
            return item[propertyName] is string[] values ? values.Where(v => !string.IsNullOrWhiteSpace(v)).ToList() : Array.Empty<string>();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DisplayDevice lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DevMode devMode);

    [Flags]
    private enum DisplayDeviceStateFlags : int
    {
        AttachedToDesktop = 0x1,
        PrimaryDevice = 0x4
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int Cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;
        public DisplayDeviceStateFlags StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;

        public static DisplayDevice Create() => new()
        {
            Cb = Marshal.SizeOf<DisplayDevice>(),
            DeviceName = string.Empty,
            DeviceString = string.Empty,
            DeviceID = string.Empty,
            DeviceKey = string.Empty
        };
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
        public short SpecVersion;
        public short DriverVersion;
        public short Size;
        public short DriverExtra;
        public int Fields;
        public int PositionX;
        public int PositionY;
        public int DisplayOrientation;
        public int DisplayFixedOutput;
        public short Color;
        public short Duplex;
        public short YResolution;
        public short TTOption;
        public short Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string FormName;
        public short LogPixels;
        public int BitsPerPel;
        public int PelsWidth;
        public int PelsHeight;
        public int DisplayFlags;
        public int DisplayFrequency;

        public static DevMode Create() => new()
        {
            Size = (short)Marshal.SizeOf<DevMode>(),
            DeviceName = string.Empty,
            FormName = string.Empty
        };
    }
}
