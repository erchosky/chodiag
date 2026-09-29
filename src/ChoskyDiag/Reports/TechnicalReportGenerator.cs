using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;

namespace ChoskyDiag.Reports;

public sealed class TechnicalReportGenerator
{
    public string Generate(DiagnosticResult result, ExecutionContextInfo context)
    {
        var snapshot = result.Snapshot;
        var reasoning = ReportInsights.BuildReasoning(result);
        var sb = new StringBuilder();

        sb.AppendLine("Chodiag - Informe técnico");
        sb.AppendLine("=============================");
        sb.AppendLine($"VERSION={context.Version}");
        sb.AppendLine($"EXECUTION_MODE={context.Mode};EVENT_DAYS={context.EventDays};SUPPORT_PACK={context.SupportPack};FULL_PRIVATE_DATA={context.FullPrivateData};NETWORK_MODE={context.NetworkMode};SAFE_MODE={context.SafeMode};AUXILIARY_EXECUTED={context.AuxiliaryDiagnosticsExecuted};MATRIX_INTRO={context.MatrixIntroActive}");
        sb.AppendLine($"COLLECTED_AT={snapshot.CollectedAt:O}");
        sb.AppendLine($"OVERALL={result.OverallSeverity}");
        sb.AppendLine($"SCORE={result.Score}");
        sb.AppendLine($"SCORE_LABEL={result.ScoreLabel}");
        var scoreBreakdown = ReportInsights.BuildScoreBreakdown(result);
        sb.AppendLine($"SCORE_BREAKDOWN=CRITICAL:{scoreBreakdown.Critical};WARNINGS:{scoreBreakdown.Warnings};INFO_LIMITATIONS:{scoreBreakdown.InfoLimitations};PENALTY:{scoreBreakdown.Penalty}");
        foreach (var penalty in scoreBreakdown.Penalties)
        {
            sb.AppendLine($"SCORE_PENALTY={penalty.Label};POINTS={penalty.Points};REASON={penalty.Reason}");
        }
        sb.AppendLine("PRIVACY=Datos personales básicos enmascarados: equipo, usuario, rutas de perfil, seriales brutos, IP privadas y títulos de ventanas.");
        sb.AppendLine();

        sb.AppendLine("Sistema");
        sb.AppendLine($"MACHINE={snapshot.System.MachineName}");
        sb.AppendLine($"OS={snapshot.System.WindowsVersion}");
        sb.AppendLine($"OS_BUILD={snapshot.System.WindowsBuild}");
        sb.AppendLine($"ARCH={snapshot.System.Architecture}");
        sb.AppendLine($"ADMIN={snapshot.System.IsAdministrator}");
        sb.AppendLine();

        sb.AppendLine("Placa base y BIOS");
        sb.AppendLine($"BASEBOARD={snapshot.BoardBios.BaseBoardManufacturer};MODEL={snapshot.BoardBios.BaseBoardModel};SERIAL={snapshot.BoardBios.BaseBoardSerialMasked}");
        sb.AppendLine($"BIOS={snapshot.BoardBios.BiosManufacturer};VERSION={snapshot.BoardBios.BiosVersion};DATE={snapshot.BoardBios.BiosDate:yyyy-MM-dd}");
        sb.AppendLine($"COMPUTER={snapshot.BoardBios.ComputerManufacturer};MODEL={snapshot.BoardBios.ComputerModel};DOMAIN={snapshot.BoardBios.DomainOrWorkgroup};USER={snapshot.BoardBios.CurrentUser}");
        sb.AppendLine($"LAST_BOOT={snapshot.BoardBios.LastBootTime:O};UPTIME={snapshot.BoardBios.Uptime};VIRTUALIZATION={snapshot.BoardBios.VirtualizationEnabled};TPM={snapshot.BoardBios.TpmAvailable};SECURE_BOOT={snapshot.BoardBios.SecureBootStatus};FIRMWARE={snapshot.BoardBios.FirmwareMode}");
        sb.AppendLine();

        sb.AppendLine("CPU");
        sb.AppendLine($"CPU={snapshot.System.CpuName}");
        var cpuSensors = ReportInsights.ImportantSensors(snapshot).Where(sensor => sensor.Category == "CPU").ToList();
        if (!cpuSensors.Any(sensor => sensor.SensorType.Equals("Temperature", StringComparison.OrdinalIgnoreCase)))
        {
            sb.AppendLine("CPU_TEMP=No disponible. No se recibió temperatura CPU desde LibreHardwareMonitor.");
        }
        foreach (var sensor in cpuSensors)
        {
            sb.AppendLine($"CPU_SENSOR={sensor.Hardware};{sensor.Name};{sensor.Value:0.0}{sensor.Unit}");
        }
        sb.AppendLine();

        sb.AppendLine("GPU");
        foreach (var gpu in snapshot.System.GpuNames)
        {
            sb.AppendLine($"GPU={gpu}");
        }
        foreach (var sensor in ReportInsights.ImportantSensors(snapshot).Where(sensor => sensor.Category == "GPU"))
        {
            sb.AppendLine($"GPU_SENSOR={sensor.Hardware};{sensor.Name};{sensor.Value:0.0}{sensor.Unit}");
        }
        sb.AppendLine();

        sb.AppendLine("RAM");
        sb.AppendLine($"RAM_TOTAL_GB={FormatGb(snapshot.Ram.TotalBytes)}");
        foreach (var module in snapshot.Ram.Modules)
        {
            sb.AppendLine($"RAM_MODULE={module.BankLabel};MANUFACTURER={module.Manufacturer};PART={module.PartNumber};CAPACITY_GB={FormatGb(module.CapacityBytes)};SPEED={module.SpeedMhz};CONFIGURED={module.ConfiguredClockSpeedMhz};TYPE={module.MemoryType}");
        }
        var ramOk = result.Issues.FirstOrDefault(issue => issue.Code == "ISSUE_RAM_OK");
        sb.AppendLine(ramOk is null ? "RAM_DIAG=Sin OK explícito de XMP/EXPO." : $"RAM_DIAG=OK;{ramOk.Message}");
        sb.AppendLine();

        sb.AppendLine("Discos");
        foreach (var drive in snapshot.Disks.Drives)
        {
            sb.AppendLine(drive.IsReady
                ? $"DRIVE={drive.Name};LABEL={drive.Label};FORMAT={drive.DriveFormat};TYPE={drive.DriveType};MEDIA={drive.MediaType};USED={drive.UsedPercent:0.0}%;FREE_GB={FormatGb(drive.FreeBytes)};TOTAL_GB={FormatGb(drive.TotalBytes)}"
                : $"DRIVE={drive.Name};READY=false");
        }
        sb.AppendLine();

        sb.AppendLine("Carpetas pesadas");
        foreach (var folder in snapshot.Disks.FolderSizes.Where(folder => folder.SizeBytes >= 10L * 1024 * 1024 * 1024).Take(30))
        {
            sb.AppendLine($"FOLDER={folder.Name};SIZE_GB={FormatGb(folder.SizeBytes)};INCOMPLETE={folder.Incomplete};PATH={folder.Path}");
        }
        sb.AppendLine();

        sb.AppendLine("Sensores importantes");
        var importantSensors = ReportInsights.ImportantSensors(snapshot);
        if (importantSensors.Count == 0)
        {
            sb.AppendLine("IMPORTANT_SENSORS=No disponible");
        }
        else
        {
            foreach (var sensor in importantSensors)
            {
                sb.AppendLine($"SENSOR={sensor.Category};TYPE={sensor.SensorType};HARDWARE={sensor.Hardware};NAME={sensor.Name};VALUE={sensor.Value:0.0}{sensor.Unit}");
            }
        }
        sb.AppendLine("SENSORS_FULL=El JSON contiene el listado completo de sensores disponibles.");
        sb.AppendLine();

        sb.AppendLine("Drivers GPU");
        foreach (var driver in snapshot.Drivers.GpuDrivers)
        {
            var ageDays = driver.DriverDate is null ? "No disponible" : (DateTimeOffset.Now - driver.DriverDate.Value).TotalDays.ToString("0");
            sb.AppendLine($"GPU_DRIVER={driver.Name};PROVIDER={driver.Provider};VERSION={driver.DriverVersion};DATE={driver.DriverDate:yyyy-MM-dd};AGE_DAYS={ageDays};NVIDIA={driver.IsNvidia}");
        }
        sb.AppendLine($"DRIVER_UPDATE_CHECK={snapshot.Drivers.UpdateCheck.CheckedOnline};MESSAGE={snapshot.Drivers.UpdateCheck.Message};URL={snapshot.Drivers.UpdateCheck.OfficialUrl}");
        sb.AppendLine();

        sb.AppendLine("Red");
        sb.AppendLine($"NETWORK_HEALTH_SCORE={snapshot.Network.Health.Score}");
        sb.AppendLine($"NETWORK_HEALTH_STATE={snapshot.Network.Health.State}");
        sb.AppendLine($"NETWORK_CONFIDENCE={snapshot.Network.Scores.Confidence}");
        sb.AppendLine($"NETWORK_HUMAN_DIAGNOSIS={snapshot.Network.Scores.HumanDiagnosis}");
        sb.AppendLine($"NETWORK_LATENCY_SCORE={snapshot.Network.Scores.LatencyScore}");
        sb.AppendLine($"NETWORK_PACKET_LOSS_SCORE={snapshot.Network.Scores.PacketLossScore}");
        sb.AppendLine($"NETWORK_JITTER_SCORE={snapshot.Network.Scores.JitterScore}");
        sb.AppendLine($"NETWORK_DNS_SCORE={snapshot.Network.Scores.DnsScore}");
        sb.AppendLine($"NETWORK_UPLOAD_SCORE={snapshot.Network.Scores.UploadScore?.ToString() ?? "NO_MEDIDO"}");
        sb.AppendLine($"NETWORK_GAMING_SCORE={snapshot.Network.Scores.GamingNetworkScore}");
        sb.AppendLine($"NETWORK_STREAMING_SCORE={snapshot.Network.Scores.StreamingNetworkScore}");
        foreach (var recommendation in snapshot.Network.Scores.Recommendations)
        {
            sb.AppendLine($"NETWORK_RECOMMENDATION={recommendation}");
        }
        foreach (var reason in snapshot.Network.Health.Reasons)
        {
            sb.AppendLine($"NETWORK_HEALTH_REASON={reason}");
        }
        sb.AppendLine($"NETWORK_AVG_LATENCY_MS={snapshot.Network.AverageLatencyMs:0.0}");
        sb.AppendLine($"NETWORK_MIN_LATENCY_MS={snapshot.Network.MinLatencyMs:0.0}");
        sb.AppendLine($"NETWORK_MAX_LATENCY_MS={snapshot.Network.MaxLatencyMs:0.0}");
        sb.AppendLine($"NETWORK_JITTER_MS={snapshot.Network.JitterMs:0.0}");
        sb.AppendLine($"NETWORK_PACKET_LOSS={snapshot.Network.PacketLossPercent:0.0}%");
        sb.AppendLine($"NETWORK_DNS_AVAILABLE={snapshot.Network.DnsLookup.Available};HOST={snapshot.Network.DnsLookup.Hostname};COUNT={snapshot.Network.DnsLookup.ResolvedCount};DURATION_MS={snapshot.Network.DnsLookup.DurationMs:0.0};MESSAGE={snapshot.Network.DnsLookup.Message}");
        sb.AppendLine($"NETWORK_SPEED_EXECUTED={snapshot.Network.OnlineSpeedTest.Executed};AVAILABLE={snapshot.Network.OnlineSpeedTest.Available};PROVIDER={snapshot.Network.OnlineSpeedTest.Provider};DOWNLOAD_MBPS={FormatNullable(snapshot.Network.OnlineSpeedTest.DownloadMbps)};UPLOAD_MBPS={FormatNullable(snapshot.Network.OnlineSpeedTest.UploadMbps)};LATENCY_MS={FormatNullable(snapshot.Network.OnlineSpeedTest.LatencyMs)};JITTER_MS={FormatNullable(snapshot.Network.OnlineSpeedTest.JitterMs)};MESSAGE={snapshot.Network.OnlineSpeedTest.Message}");
        sb.AppendLine($"NETWORK_GAMING_STATE={snapshot.Network.Gaming.State};MESSAGE={snapshot.Network.Gaming.Message};EXCELLENT_FOR={string.Join(",", snapshot.Network.Gaming.ExcellentFor)};COMPATIBLE={string.Join(",", snapshot.Network.Gaming.CompatibleIssues)}");
        sb.AppendLine($"NETWORK_STREAMING_STATE={snapshot.Network.Streaming.State};MESSAGE={snapshot.Network.Streaming.Message};RECOMMENDATIONS={string.Join(" | ", snapshot.Network.Streaming.Recommendations)}");
        foreach (var target in snapshot.Network.Targets)
        {
            sb.AppendLine($"PING_TARGET={target.Name};HOST={target.Host};SENT={target.Sent};RECEIVED={target.Received};LOSS={target.PacketLossPercent:0.0}%;AVG={target.AverageLatencyMs:0.0};JITTER={target.JitterMs:0.0};SAMPLES={string.Join(",", target.SuccessfulPingsMs)}");
        }
        if (snapshot.Network.Adapters.Count == 0)
        {
            sb.AppendLine("NETWORK_ADAPTERS=No disponible");
        }
        foreach (var adapter in snapshot.Network.Adapters)
        {
            sb.AppendLine($"NETWORK_ADAPTER={adapter.Name};DESCRIPTION={adapter.Description};TYPE={adapter.AdapterType};MAC={adapter.MacMasked};DHCP={adapter.DhcpEnabled};IP={string.Join(",", adapter.IpAddressesMasked)};GATEWAY={string.Join(",", adapter.GatewaysMasked)};DNS={string.Join(",", adapter.DnsServersMasked)};SPEED_BPS={adapter.SpeedBitsPerSecond};SUPPORTED_SPEED_BPS={adapter.SupportedSpeedBitsPerSecond};LINK_SPEED_SUSPICIOUS={adapter.LinkSpeedSuspicious};LINK_SPEED_DIAGNOSIS={adapter.LinkSpeedDiagnosis};ENABLED={adapter.NetEnabled};WIRELESS={adapter.IsWireless}");
        }
        sb.AppendLine();

        sb.AppendLine("Gaming / Streaming real");
        sb.AppendLine($"USB_FLAPPING_AVAILABLE={snapshot.GamingDiagnostics.UsbFlapping.Available};MESSAGE={snapshot.GamingDiagnostics.UsbFlapping.Message}");
        foreach (var device in snapshot.GamingDiagnostics.UsbFlapping.Devices)
        {
            sb.AppendLine($"USB_FLAPPING_DEVICE={device.DeviceName};TYPE={device.DeviceType};COUNT_1H={device.Count1h};COUNT_24H={device.Count24h};COUNT_7D={device.Count7d};COUNT_TOTAL={device.CountTotal};LAST={device.LastSeen:O};RISK={device.Risk};IMPACT={device.PossibleImpact};TEST={device.SuggestedTest}");
        }
        sb.AppendLine($"OVERLAY_RISK_MESSAGE={snapshot.GamingDiagnostics.OverlayRisk.Message}");
        foreach (var item in snapshot.GamingDiagnostics.OverlayRisk.Items)
        {
            sb.AppendLine($"OVERLAY_RISK={item.Process};CATEGORY={item.Category};COUNT={item.ProcessCount};RAM_MB={FormatMb(item.WorkingSetBytes)};RISK={item.Risk};TRIGGER={item.Trigger};WHY={item.WhyItMatters}");
        }
        sb.AppendLine($"THROTTLING_AVAILABLE={snapshot.GamingDiagnostics.Throttling.Available};STATE={snapshot.GamingDiagnostics.Throttling.State};MESSAGE={snapshot.GamingDiagnostics.Throttling.Message};CPU_TEMP={FormatNullable(snapshot.GamingDiagnostics.Throttling.CpuTemperatureCelsius)};CPU_CLOCK={FormatNullable(snapshot.GamingDiagnostics.Throttling.CpuClockMhz)};CPU_LOAD={FormatNullable(snapshot.GamingDiagnostics.Throttling.CpuLoadPercent)};GPU_TEMP={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuTemperatureCelsius)};GPU_HOTSPOT={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuHotspotCelsius)};GPU_CLOCK={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuClockMhz)};GPU_LOAD={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuLoadPercent)};GPU_POWER={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuPowerWatts)}");
        foreach (var item in snapshot.GamingDiagnostics.Throttling.Evidence)
        {
            sb.AppendLine($"THROTTLING_EVIDENCE={item}");
        }
        foreach (var item in snapshot.GamingDiagnostics.Throttling.Limitations)
        {
            sb.AppendLine($"THROTTLING_LIMITATION={item}");
        }
        sb.AppendLine();

        sb.AppendLine("Inteligencia gaming/hardware");
        sb.AppendLine($"GPU_HOTSPOT_DELTA_AVAILABLE={snapshot.GamingHardware.GpuHotspotDelta.Available};CORE_C={FormatNullable(snapshot.GamingHardware.GpuHotspotDelta.CoreTemperatureCelsius)};HOTSPOT_C={FormatNullable(snapshot.GamingHardware.GpuHotspotDelta.HotspotTemperatureCelsius)};DELTA_C={FormatNullable(snapshot.GamingHardware.GpuHotspotDelta.DeltaCelsius)};LEVEL={snapshot.GamingHardware.GpuHotspotDelta.Level};EXPLANATION={snapshot.GamingHardware.GpuHotspotDelta.Explanation};CAUSES={string.Join(" | ", snapshot.GamingHardware.GpuHotspotDelta.PossibleCauses)};ACTIONS={string.Join(" | ", snapshot.GamingHardware.GpuHotspotDelta.SuggestedActions)};NOT_CONFIRMED={snapshot.GamingHardware.GpuHotspotDelta.NotConfirmed}");
        sb.AppendLine($"HARDWARE_ACCELERATION_STATE={snapshot.GamingHardware.HardwareAcceleration.State};EXPLANATION={snapshot.GamingHardware.HardwareAcceleration.Explanation};ACTIONS={string.Join(" | ", snapshot.GamingHardware.HardwareAcceleration.SuggestedActions)};NOT_CONFIRMED={snapshot.GamingHardware.HardwareAcceleration.NotConfirmed}");
        foreach (var app in snapshot.GamingHardware.HardwareAcceleration.Apps)
        {
            sb.AppendLine($"HARDWARE_ACCELERATION_APP={app.Process};CATEGORY={app.Category};COUNT={app.ProcessCount};RAM_MB={FormatMb(app.WorkingSetBytes)};WHY={app.WhyItMatters}");
        }
        sb.AppendLine($"USB_TOPOLOGY_AVAILABLE={snapshot.GamingHardware.UsbTopology.Available};MESSAGE={snapshot.GamingHardware.UsbTopology.Message};WARNINGS={string.Join(" | ", snapshot.GamingHardware.UsbTopology.Warnings)}");
        foreach (var controller in snapshot.GamingHardware.UsbTopology.Controllers)
        {
            sb.AppendLine($"USB_CONTROLLER={controller.Controller};DEVICES={controller.DeviceCount};HIGH_TRAFFIC={controller.HighTrafficDeviceCount}");
            foreach (var device in controller.Devices.Take(12))
            {
                sb.AppendLine($"USB_CONTROLLER_DEVICE={controller.Controller};NAME={device.Name};CATEGORY={device.Category};STATUS={device.Status}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("Diagnostico avanzado Windows/gaming");
        sb.AppendLine($"TDR_COUNT_30D={snapshot.AdvancedDiagnostics.Tdr.Count30d};STATE={snapshot.AdvancedDiagnostics.Tdr.State};LAST={snapshot.AdvancedDiagnostics.Tdr.LastSeen:O};EXPLANATION={snapshot.AdvancedDiagnostics.Tdr.Explanation}");
        foreach (var item in snapshot.AdvancedDiagnostics.Tdr.Evidence) sb.AppendLine($"TDR_EVIDENCE={item}");
        sb.AppendLine($"RESOURCE_EXHAUSTION_COUNT_30D={snapshot.AdvancedDiagnostics.ResourceExhaustion.Count30d};STATE={snapshot.AdvancedDiagnostics.ResourceExhaustion.State};LAST={snapshot.AdvancedDiagnostics.ResourceExhaustion.LastSeen:O};EXPLANATION={snapshot.AdvancedDiagnostics.ResourceExhaustion.Explanation}");
        foreach (var item in snapshot.AdvancedDiagnostics.ResourceExhaustion.Evidence) sb.AppendLine($"RESOURCE_EXHAUSTION_EVIDENCE={item}");
        sb.AppendLine($"UPTIME_STATE={snapshot.AdvancedDiagnostics.Uptime.State};UPTIME={snapshot.AdvancedDiagnostics.Uptime.Uptime};EXPLANATION={snapshot.AdvancedDiagnostics.Uptime.Explanation};ACTION={snapshot.AdvancedDiagnostics.Uptime.Action}");
        sb.AppendLine($"SYSTEM_FILE_CRASH_STATE={snapshot.AdvancedDiagnostics.SystemFileCrashes.State};DISTINCT_APPS={snapshot.AdvancedDiagnostics.SystemFileCrashes.DistinctApps};TOTAL_CRASHES={snapshot.AdvancedDiagnostics.SystemFileCrashes.TotalCrashes};MODULES={string.Join(",", snapshot.AdvancedDiagnostics.SystemFileCrashes.Modules)};EXPLANATION={snapshot.AdvancedDiagnostics.SystemFileCrashes.Explanation}");
        foreach (var item in snapshot.AdvancedDiagnostics.SystemFileCrashes.Actions) sb.AppendLine($"SYSTEM_FILE_CRASH_ACTION={item}");
        sb.AppendLine($"PROCESSOR_POWER_LIMIT_COUNT_30D={snapshot.AdvancedDiagnostics.ProcessorPowerLimits.Count30d};STATE={snapshot.AdvancedDiagnostics.ProcessorPowerLimits.State};LAST={snapshot.AdvancedDiagnostics.ProcessorPowerLimits.LastSeen:O};EXPLANATION={snapshot.AdvancedDiagnostics.ProcessorPowerLimits.Explanation}");
        sb.AppendLine($"BUFFERBLOAT_EXECUTED={snapshot.Network.Bufferbloat.Executed};AVAILABLE={snapshot.Network.Bufferbloat.Available};STATE={snapshot.Network.Bufferbloat.State};BASE_MS={FormatNullable(snapshot.Network.Bufferbloat.BaseLatencyMs)};LOADED_MS={FormatNullable(snapshot.Network.Bufferbloat.LoadedLatencyMs)};DELTA_MS={FormatNullable(snapshot.Network.Bufferbloat.DeltaMs)};JITTER_LOADED_MS={FormatNullable(snapshot.Network.Bufferbloat.LoadedJitterMs)};MESSAGE={snapshot.Network.Bufferbloat.Message}");
        foreach (var item in snapshot.Network.Bufferbloat.Recommendations) sb.AppendLine($"BUFFERBLOAT_RECOMMENDATION={item}");
        foreach (var monitor in snapshot.AdvancedDiagnostics.MonitorRefresh.Findings)
        {
            sb.AppendLine($"MONITOR_REFRESH={monitor.Monitor};PRIMARY={monitor.IsPrimary};CURRENT_HZ={monitor.CurrentRefreshHz};MAX_DETECTED_HZ={monitor.MaxDetectedRefreshHz};RES={monitor.Resolution};STATE={monitor.State};DIAG={monitor.Diagnosis};ACTION={monitor.Action}");
        }
        foreach (var correlation in snapshot.AdvancedDiagnostics.CrashCorrelations.Items)
        {
            sb.AppendLine($"CRASH_CORRELATION=APP={correlation.App};CRASH={correlation.CrashTime:O};EVENT={correlation.NearbyEvent};EVENT_TIME={correlation.EventTime:O};DELTA_SECONDS={FormatNullable(correlation.DeltaSeconds)};WINDOW={correlation.Window};CONFIDENCE={correlation.Confidence};EXPLANATION={correlation.Explanation};TEST={correlation.SuggestedTest}");
        }
        sb.AppendLine();

        sb.AppendLine("Casos reales extra de soporte");
        foreach (var finding in snapshot.SupportCases.Findings)
        {
            sb.AppendLine($"SUPPORT_CASE=ID={finding.Id};TITLE={finding.Title};CATEGORY={finding.Category};SEVERITY={finding.Severity};EXPLANATION={finding.Explanation};EVIDENCE={string.Join(" | ", finding.Evidence)};ACTIONS={string.Join(" | ", finding.SuggestedActions)};NOT_CONFIRMED={finding.NotConfirmed}");
        }
        foreach (var item in snapshot.SupportCases.GamesOnHdd)
        {
            sb.AppendLine($"GAME_ON_HDD=PATH={item.Path};DRIVE={item.Drive};MEDIA={item.MediaType};SIZE_GB={FormatGb(item.SizeBytes)};RECOMMENDATION={item.Recommendation}");
        }
        sb.AppendLine();

        sb.AppendLine("Pantallas / Monitor");
        sb.AppendLine($"DISPLAY_AVAILABLE={snapshot.Display.Available};COUNT={snapshot.Display.DisplayCount};MESSAGE={snapshot.Display.Message}");
        foreach (var display in snapshot.Display.Displays)
        {
            sb.AppendLine($"DISPLAY=PRIMARY={display.IsPrimary};NAME={display.Name};MANUFACTURER={display.Manufacturer};MODEL={display.Model};SERIAL={display.SerialMasked};EDID={display.EdidAvailable};PNP={display.PnpName};DEVICE_ID={display.DeviceIdMasked};RES={display.ResolutionWidth}x{display.ResolutionHeight};HZ={display.RefreshRateHz};BPP={display.BitsPerPixel};ACTIVE={display.IsActive};HDR={display.HdrStatus};GPU={display.GpuName};DIAG={display.Diagnosis}");
        }
        sb.AppendLine();

        sb.AppendLine("DISK_HEALTH");
        sb.AppendLine("DISK_DEEP_HEALTH_EXTERNAL=NOT_INCLUDED");
        sb.AppendLine("DISK_EXTERNAL_TOOLS_EXECUTED=FALSE");
        sb.AppendLine("DISK_HEALTH_NOTE=Chodiag revisa espacio, tipo de disco, eventos de almacenamiento y señales visibles de disco. No realiza lectura profunda de salud interna del disco.");
        sb.AppendLine($"DISK_HEALTH_MESSAGE={snapshot.Disks.DiskHealth.Message}");
        sb.AppendLine();

        sb.AppendLine("Seguridad básica");
        sb.AppendLine($"ANTIVIRUS={string.Join(" | ", snapshot.Security.AntivirusProducts)}");
        sb.AppendLine($"FIREWALL={string.Join(" | ", snapshot.Security.FirewallProducts)}");
        sb.AppendLine($"TPM={snapshot.Security.TpmAvailable}");
        sb.AppendLine($"SECURE_BOOT={snapshot.Security.SecureBootStatus}");
        sb.AppendLine($"BITLOCKER={snapshot.Security.BitLockerStatus}");
        sb.AppendLine($"DEFENDER={snapshot.Security.DefenderStatus}");
        sb.AppendLine($"UAC={snapshot.Security.UacStatus}");
        sb.AppendLine();

        sb.AppendLine("Procesos/rendimiento");
        sb.AppendLine($"CPU_USAGE={snapshot.Performance.CpuUsagePercent:0.0}%");
        sb.AppendLine($"MEMORY_USED={snapshot.Performance.MemoryUsedPercent:0.0}%");
        foreach (var process in snapshot.Performance.TopMemoryProcesses)
        {
            sb.AppendLine($"TOP_RAM_PROCESS={process.Name};PID={process.ProcessId};CPU={process.CpuPercent:0.0};RAM_MB={FormatMb(process.WorkingSetBytes)};WINDOW={process.MainWindowTitle}");
        }
        foreach (var process in snapshot.Performance.TopCpuProcesses)
        {
            sb.AppendLine($"TOP_CPU_PROCESS={process.Name};PID={process.ProcessId};CPU={process.CpuPercent:0.0};RAM_MB={FormatMb(process.WorkingSetBytes)};WINDOW={process.MainWindowTitle}");
        }
        foreach (var app in snapshot.Performance.DetectedLaunchers)
        {
            sb.AppendLine($"DETECTED_APP={app.DisplayName};COUNT={app.ProcessCount};RAM_MB={FormatMb(app.WorkingSetBytes)}");
        }
        foreach (var app in snapshot.Performance.DetectedOverlaysAndAnticheats)
        {
            sb.AppendLine($"OVERLAY_OR_ANTICHEAT={app.DisplayName};COUNT={app.ProcessCount};RAM_MB={FormatMb(app.WorkingSetBytes)}");
        }
        foreach (var startup in snapshot.Performance.StartupPrograms)
        {
            sb.AppendLine($"STARTUP={startup.Name};LOCATION={startup.Location};USER={startup.UserMasked};COMMAND={startup.CommandMasked}");
        }
        sb.AppendLine($"DEFENDER_SCANNING={snapshot.Performance.DefenderScanningDetected};WINDOWS_UPDATE_ACTIVE={snapshot.Performance.WindowsUpdateActiveDetected}");
        sb.AppendLine();

        sb.AppendLine("Streaming Health");
        sb.AppendLine($"STREAMING_GENERAL_SCORE={result.StreamingHealth.GeneralScore};STATE={result.StreamingHealth.GeneralState};CONFIDENCE={result.StreamingHealth.Confidence}");
        sb.AppendLine($"STREAMING_GAMING_SCORE={result.StreamingHealth.GamingStreamingScore};ENCODER_SCORE={result.StreamingHealth.EncoderScore};UPLOAD_SCORE={result.StreamingHealth.UploadScore};AUDIO_DEVICE_SCORE={result.StreamingHealth.AudioDeviceScore}");
        sb.AppendLine($"STREAMING_ENCODER={result.StreamingHealth.Encoder.RecommendedEncoder};VENDOR={result.StreamingHealth.Encoder.Vendor};GENERATION={result.StreamingHealth.Encoder.GenerationHint};DEDICATED={result.StreamingHealth.Encoder.HasDedicatedEncoder};AV1_LIKELY={result.StreamingHealth.Encoder.Av1Likely};AVAILABLE={string.Join(",", result.StreamingHealth.Encoder.AvailableEncoders)};NOTES={result.StreamingHealth.Encoder.Notes}");
        foreach (var profile in result.StreamingHealth.Profiles)
        {
            sb.AppendLine($"STREAMING_PROFILE={profile.Name};SCORE={profile.Score};VIABILITY={profile.Viability};ENCODER={profile.RecommendedEncoder};TWITCH_KBPS={profile.TwitchBitrateKbps};YOUTUBE_KBPS={profile.YouTubeBitrateKbps};UPLOAD_REQUIRED={profile.RequiredUploadMbps};LIMITATIONS={string.Join(" | ", profile.Limitations)};RISKS={string.Join(" | ", profile.Risks)}");
        }
        sb.AppendLine($"STREAMING_SOFTWARE={string.Join(",", result.StreamingHealth.Software.Detected)};OBS={result.StreamingHealth.Software.ObsDetected};MULTIPLE_AUDIO_MIXERS={result.StreamingHealth.Software.MultipleAudioMixers};NOTES={result.StreamingHealth.Software.Notes}");
        sb.AppendLine($"STREAMING_DEVICES=VIDEO:{result.StreamingHealth.Devices.VideoDevices};AUDIO:{result.StreamingHealth.Devices.AudioDevices};CAPTURE:{result.StreamingHealth.Devices.CaptureDevices};CONTROL:{result.StreamingHealth.Devices.ControlDevices};VIRTUAL_AUDIO:{result.StreamingHealth.Devices.VirtualAudioDevices};PROBLEM:{result.StreamingHealth.Devices.ProblemDevices}");
        sb.AppendLine($"STREAMING_RECOMMENDED=RESOLUTION:{result.StreamingHealth.RecommendedSetup.Resolution};ENCODER:{result.StreamingHealth.RecommendedSetup.Encoder};TWITCH:{result.StreamingHealth.RecommendedSetup.TwitchBitrateKbps};YOUTUBE:{result.StreamingHealth.RecommendedSetup.YouTubeBitrateKbps};RISK:{result.StreamingHealth.RecommendedSetup.Risk};NOTES={string.Join(" | ", result.StreamingHealth.RecommendedSetup.Notes)}");
        foreach (var risk in result.StreamingHealth.Risks)
        {
            sb.AppendLine($"STREAMING_RISK={risk}");
        }
        foreach (var limitation in result.StreamingHealth.Limitations)
        {
            sb.AppendLine($"STREAMING_LIMITATION={limitation}");
        }
        sb.AppendLine();

        sb.AppendLine("Diagnósticos auxiliares");
        sb.AppendLine($"DXDIAG_AVAILABLE={snapshot.AuxiliaryDiagnostics.DxDiag.Available};PATH={snapshot.AuxiliaryDiagnostics.DxDiag.OutputPath};TIMEOUT={snapshot.AuxiliaryDiagnostics.DxDiag.TimedOut};SUMMARY={snapshot.AuxiliaryDiagnostics.DxDiag.Summary}");
        sb.AppendLine($"DXDIAG_DIRECTX={snapshot.AuxiliaryDiagnostics.DxDiag.Details.DirectXVersion};PROBLEMS={string.Join(" | ", snapshot.AuxiliaryDiagnostics.DxDiag.Details.Problems)};SOUND_DEVICES={string.Join(" | ", snapshot.AuxiliaryDiagnostics.DxDiag.Details.SoundDevices)};CAPTURE_DEVICES={string.Join(" | ", snapshot.AuxiliaryDiagnostics.DxDiag.Details.CaptureDevices)}");
        foreach (var gpu in snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus)
        {
            sb.AppendLine($"DXDIAG_GPU={gpu.Name};DRIVER_VERSION={gpu.DriverVersion};DRIVER_DATE={gpu.DriverDate}");
        }
        sb.AppendLine($"MSINFO_AVAILABLE={snapshot.AuxiliaryDiagnostics.MsInfo.Available};PATH={snapshot.AuxiliaryDiagnostics.MsInfo.OutputPath};TIMEOUT={snapshot.AuxiliaryDiagnostics.MsInfo.TimedOut};SUMMARY={snapshot.AuxiliaryDiagnostics.MsInfo.Summary}");
        sb.AppendLine($"MSINFO_BOARD={snapshot.AuxiliaryDiagnostics.MsInfo.Details.BoardModel};BIOS={snapshot.AuxiliaryDiagnostics.MsInfo.Details.Bios};SECURE_BOOT={snapshot.AuxiliaryDiagnostics.MsInfo.Details.SecureBoot};BIOS_MODE={snapshot.AuxiliaryDiagnostics.MsInfo.Details.BiosMode}");
        foreach (var item in snapshot.AuxiliaryDiagnostics.MsInfo.Details.ProblemDevices)
        {
            sb.AppendLine($"MSINFO_PROBLEM_DEVICE={item}");
        }
        foreach (var item in snapshot.AuxiliaryDiagnostics.MsInfo.Details.Conflicts)
        {
            sb.AppendLine($"MSINFO_CONFLICT={item}");
        }
        sb.AppendLine($"POWERCFG_ENERGY_AVAILABLE={snapshot.AuxiliaryDiagnostics.PowerCfg.Available};PATH={snapshot.AuxiliaryDiagnostics.PowerCfg.EnergyReportPath};TIMEOUT={snapshot.AuxiliaryDiagnostics.PowerCfg.EnergyTimedOut};MESSAGE={snapshot.AuxiliaryDiagnostics.PowerCfg.Message}");
        sb.AppendLine($"BATTERY_AVAILABLE={snapshot.AuxiliaryDiagnostics.Battery.Available};DETECTED={snapshot.AuxiliaryDiagnostics.Battery.BatteryDetected};PATH={snapshot.AuxiliaryDiagnostics.Battery.ReportPath};MESSAGE={snapshot.AuxiliaryDiagnostics.Battery.Message}");
        sb.AppendLine($"MINIDUMPS_COUNT={snapshot.AuxiliaryDiagnostics.Minidumps.Count};LAST={snapshot.AuxiliaryDiagnostics.Minidumps.LastDumpTime:O};MESSAGE={snapshot.AuxiliaryDiagnostics.Minidumps.Message}");
        foreach (var dump in snapshot.AuxiliaryDiagnostics.Minidumps.Dumps)
        {
            sb.AppendLine($"MINIDUMP={dump.NameMasked};TIME={dump.LastWriteTime:O};SIZE={dump.SizeBytes}");
        }
        sb.AppendLine($"RELIABILITY_AVAILABLE={snapshot.AuxiliaryDiagnostics.Reliability.Available};COUNT={snapshot.AuxiliaryDiagnostics.Reliability.Records.Count};MESSAGE={snapshot.AuxiliaryDiagnostics.Reliability.Message}");
        foreach (var record in snapshot.AuxiliaryDiagnostics.Reliability.Records.Take(12))
        {
            sb.AppendLine($"RELIABILITY={record.TimeGenerated:O};SOURCE={record.SourceName};PRODUCT={record.ProductName};MESSAGE={record.Message}");
        }
        sb.AppendLine($"DEVICES_AVAILABLE={snapshot.AuxiliaryDiagnostics.Devices.Available};COUNT={snapshot.AuxiliaryDiagnostics.Devices.Devices.Count};PROBLEMS={snapshot.AuxiliaryDiagnostics.Devices.ProblemDevices.Count};STREAMING={snapshot.AuxiliaryDiagnostics.Devices.StreamingDevices.Count}");
        foreach (var device in snapshot.AuxiliaryDiagnostics.Devices.ProblemDevices.Take(20))
        {
            sb.AppendLine($"DEVICE_PROBLEM={device.Category};NAME={device.Name};CLASS={device.ClassName};STATUS={device.Status};ERROR={device.ConfigManagerErrorCode};ID={device.DeviceIdMasked}");
        }
        sb.AppendLine();

        sb.AppendLine("Historial reciente del PC");
        sb.AppendLine($"EVENTLOG_AVAILABLE={snapshot.Events.Available};MESSAGE={snapshot.Events.Message}");
        sb.AppendLine($"EVENTS_CRITICAL_7D={snapshot.Events.CriticalLast7Days};ERRORS_7D={snapshot.Events.ErrorsLast7Days};POWER_7D={snapshot.Events.UnexpectedShutdownsLast7Days};BSOD_7D={snapshot.Events.BugChecksLast7Days};DISK_7D={snapshot.Events.DiskEventsLast7Days};GPU_7D={snapshot.Events.GpuDriverEventsLast7Days};WU_7D={snapshot.Events.WindowsUpdateErrorsLast7Days}");
        sb.AppendLine($"EVENT_SUMMARY=UNEXPECTED_24H={snapshot.Events.Summary.UnexpectedShutdowns24h};UNEXPECTED_7D={snapshot.Events.Summary.UnexpectedShutdowns7d};UNEXPECTED_30D={snapshot.Events.Summary.UnexpectedShutdowns30d};KERNEL_POWER_41_30D={snapshot.Events.Summary.KernelPower41Count30d};EVENTLOG_6008_30D={snapshot.Events.Summary.EventLog6008Count30d};BUGCHECK_30D={snapshot.Events.Summary.BugCheckCount30d};WHEA_30D={snapshot.Events.Summary.WHEACount30d};DISK_30D={snapshot.Events.Summary.DiskEventCount30d};GPU_30D={snapshot.Events.Summary.GpuDriverEventCount30d};WU_30D={snapshot.Events.Summary.WindowsUpdateErrorCount30d};LAST_UNEXPECTED={snapshot.Events.Summary.LastUnexpectedShutdownTime:O};LAST_BOOT={snapshot.Events.Summary.LastBootTime:O};UPTIME={snapshot.Events.Summary.Uptime};READING={ReportInsights.ShutdownReading(snapshot.Events.Summary)};PARSE_WARNINGS={snapshot.Events.Summary.ParseWarningCount}");
        foreach (var item in snapshot.Events.Evidence.Important)
        {
            sb.AppendLine($"EVENT_IMPORTANT={item.GroupName};IMPORTANCE={item.Importance};COUNT={item.Count};FIRST={item.FirstSeen:O};LAST={item.LastSeen:O};PROVIDER={item.Provider};ID={item.EventId};MESSAGE={item.ShortMessage};REC={item.Recommendation}");
        }
        foreach (var item in snapshot.Events.Evidence.Noise)
        {
            sb.AppendLine($"EVENT_NOISE={item.GroupName};IMPORTANCE={item.Importance};COUNT={item.Count};FIRST={item.FirstSeen:O};LAST={item.LastSeen:O};PROVIDER={item.Provider};ID={item.EventId};MESSAGE={item.ShortMessage};REC={item.Recommendation}");
        }
        foreach (var item in snapshot.Events.Evidence.NeedsContext)
        {
            sb.AppendLine($"EVENT_CONTEXT={item.GroupName};IMPORTANCE={item.Importance};COUNT={item.Count};FIRST={item.FirstSeen:O};LAST={item.LastSeen:O};PROVIDER={item.Provider};ID={item.EventId};MESSAGE={item.ShortMessage};REC={item.Recommendation}");
        }
        foreach (var crash in snapshot.Events.Evidence.ApplicationCrashes)
        {
            sb.AppendLine($"APP_CRASH=EXE={crash.Executable};MODULE={crash.Module};EXCEPTION={crash.ExceptionCode};COUNT={crash.Count};FIRST={crash.FirstSeen:O};LAST={crash.LastSeen:O};PROVIDER={crash.Provider};ID={crash.EventId};MESSAGE={crash.ShortMessage}");
        }
        foreach (var suspect in ReportInsights.BuildPrimarySuspects(result))
        {
            sb.AppendLine($"TOP_SUSPECT={suspect.Title};CONFIDENCE_PERCENT={suspect.ConfidencePercent};CONFIDENCE={suspect.Confidence};SEVERITY={suspect.Severity};EVIDENCE={string.Join(" | ", suspect.Evidence)};WHY={suspect.WhyItMatters};ACTIONS={string.Join(" | ", suspect.NextActions)}");
        }
        foreach (var match in reasoning.KnowledgeBaseMatches)
        {
            sb.AppendLine($"KB_MATCH={match.RuleId};TITLE={match.Title};PRIORITY={match.Priority};EVIDENCE={string.Join(" | ", match.Evidence)};EXPLANATION={match.Explanation};ACTIONS={string.Join(" | ", match.Actions)}");
        }
        foreach (var insight in reasoning.BsodIntelligence)
        {
            sb.AppendLine($"BSOD_INTELLIGENCE={insight.Signal};COMPONENT={insight.Component};CONFIDENCE={insight.Confidence};EXPLANATION={insight.Explanation};COMPATIBLE_WITH={string.Join(" | ", insight.CompatibleWith)}");
        }
        foreach (var item in reasoning.NotLikelyProblems)
        {
            sb.AppendLine($"NOT_LIKELY={item}");
        }
        for (var i = 0; i < reasoning.ActionPlan.Count; i++)
        {
            sb.AppendLine($"CHOSKY_FIRST_{i + 1}={reasoning.ActionPlan[i]}");
        }
        foreach (var warning in snapshot.Events.Summary.ParseWarnings)
        {
            sb.AppendLine($"EVENT_PARSE_WARNING={warning}");
        }
        foreach (var line in ReportInsights.RecentEventNarrative(snapshot.Events))
        {
            sb.AppendLine($"EVENT_NARRATIVE={line}");
        }
        foreach (var item in snapshot.Events.Events.Take(60))
        {
            sb.AppendLine($"EVENT=TIME={item.LastSeen:O};LOG={item.Log};PROVIDER={item.Provider};ID={item.EventId};LEVEL={item.Level};CATEGORY={item.Category};COUNT={item.Count};AREA={item.SuspectedArea};SHORT_MESSAGE={item.Message};REC={item.Recommendation}");
        }
        sb.AppendLine();

        sb.AppendLine("Issues");
        foreach (var issue in result.Issues)
        {
            sb.AppendLine($"ISSUE={issue.Severity};CODE={issue.Code};TITLE={issue.Title};MESSAGE={issue.Message}");
        }
        sb.AppendLine();

        sb.AppendLine("Recomendaciones");
        var index = 1;
        foreach (var recommendation in ReportInsights.Recommendations(result))
        {
            sb.AppendLine($"REC_{index}={recommendation}");
            index++;
        }

        return sb.ToString();
    }

    private static string FormatNullable(double? value)
    {
        return value is null ? "N/D" : value.Value.ToString("0.0");
    }

    private static string FormatNullable(float? value)
    {
        return value is null ? "N/D" : value.Value.ToString("0.0");
    }

}
