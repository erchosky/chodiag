using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;

namespace ChoskyDiag.Reports;

/// <summary>Secciones de historial, estabilidad, gaming/streaming y limitaciones.</summary>
public sealed partial class HumanReportGenerator
{
    /// <summary>Historial de eventos, estabilidad, procesos, dispositivos y límites.</summary>
    private static void AppendHistoryAndLimits(StringBuilder sb, DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        sb.AppendLine("Historial reciente del PC");
        sb.AppendLine($"- {snapshot.Events.Message}");
        sb.AppendLine($"- Críticos 7 días: {snapshot.Events.CriticalLast7Days}");
        sb.AppendLine($"- Errores 7 días: {snapshot.Events.ErrorsLast7Days}");
        sb.AppendLine($"- Apagados inesperados 7 días: {snapshot.Events.Summary.UnexpectedShutdowns7d}");
        sb.AppendLine($"- Apagados inesperados 30 días: {snapshot.Events.Summary.UnexpectedShutdowns30d}");
        sb.AppendLine($"- Pantallazos azules 30 días: {snapshot.Events.Summary.BugCheckCount30d}");
        foreach (var item in snapshot.Events.Events.Take(5))
        {
            sb.AppendLine($"- {item.Category}: {item.Count}x {item.Provider} ID {item.EventId} ({item.Recommendation})");
        }
        sb.AppendLine("Qué parece haber pasado recientemente");
        foreach (var line in ReportInsights.RecentEventNarrative(snapshot.Events))
        {
            sb.AppendLine($"- {line}");
        }
        sb.AppendLine();

        AppendTechnicalEvidence(sb, snapshot);

        sb.AppendLine("Apagados y reinicios");
        sb.AppendLine($"- Último arranque: {FormatDate(snapshot.Events.Summary.LastBootTime)}");
        sb.AppendLine($"- Uptime: {FormatUptime(snapshot.Events.Summary.Uptime)}");
        sb.AppendLine($"- Kernel-Power 41 últimos 30 días: {snapshot.Events.Summary.KernelPower41Count30d}");
        sb.AppendLine($"- EventLog 6008 últimos 30 días: {snapshot.Events.Summary.EventLog6008Count30d}");
        sb.AppendLine($"- BugChecks últimos 30 días: {snapshot.Events.Summary.BugCheckCount30d}");
        sb.AppendLine($"- WHEA últimos 30 días: {snapshot.Events.Summary.WHEACount30d}");
        sb.AppendLine($"- Último apagado inesperado: {FormatDate(snapshot.Events.Summary.LastUnexpectedShutdownTime)}");
        sb.AppendLine($"- Lectura: {ReportInsights.ShutdownReading(snapshot.Events.Summary)}");
        if (snapshot.Events.Summary.UnexpectedShutdowns30d > 0)
        {
            sb.AppendLine("- Como ha habido apagados inesperados, conviene revisar la salud de discos manualmente con una herramienta especializada si hace falta.");
        }
        sb.AppendLine();

        sb.AppendLine("Estabilidad gaming/streaming");
        foreach (var line in ReportInsights.GamingStreamingNarrative(result))
        {
            sb.AppendLine($"- {line}");
        }
        sb.AppendLine();

        sb.AppendLine("Seguridad básica");
        sb.AppendLine($"- Antivirus: {(snapshot.Security.AntivirusProducts.Count == 0 ? "No disponible" : string.Join(", ", snapshot.Security.AntivirusProducts))}");
        sb.AppendLine($"- Firewall: {(snapshot.Security.FirewallProducts.Count == 0 ? "No disponible" : string.Join(", ", snapshot.Security.FirewallProducts))}");
        sb.AppendLine($"- TPM: {snapshot.Security.TpmAvailable?.ToString() ?? "No disponible"}");
        sb.AppendLine($"- Secure Boot: {snapshot.Security.SecureBootStatus}");
        sb.AppendLine($"- BitLocker: {snapshot.Security.BitLockerStatus}");
        sb.AppendLine($"- Defender: {snapshot.Security.DefenderStatus}");
        sb.AppendLine($"- UAC: {snapshot.Security.UacStatus}");
        sb.AppendLine();

        sb.AppendLine("Procesos/rendimiento");
        sb.AppendLine($"- CPU instantánea aproximada: {snapshot.Performance.CpuUsagePercent?.ToString("0.0") ?? "No disponible"}%");
        sb.AppendLine($"- RAM usada aproximada: {snapshot.Performance.MemoryUsedPercent?.ToString("0.0") ?? "No disponible"}%");
        foreach (var process in snapshot.Performance.TopMemoryProcesses.Take(5))
        {
            sb.AppendLine($"- RAM: {process.Name} ({process.ProcessId}) {FormatMb(process.WorkingSetBytes)} MB");
        }
        foreach (var line in ReportInsights.PerformanceNarrative(snapshot))
        {
            sb.AppendLine($"- {line}");
        }
        if (snapshot.Performance.StartupPrograms.Count > 0)
        {
            sb.AppendLine($"- Programas de inicio detectados: {snapshot.Performance.StartupPrograms.Count}");
        }
        if (snapshot.Performance.DetectedOverlaysAndAnticheats.Count > 0)
        {
            sb.AppendLine("- Overlays/anticheats/herramientas: " + string.Join(", ", snapshot.Performance.DetectedOverlaysAndAnticheats.Select(app => app.DisplayName)));
        }
        sb.AppendLine();

        sb.AppendLine("Dispositivos conectados / streaming");
        sb.AppendLine($"- Dispositivos relevantes: {snapshot.AuxiliaryDiagnostics.Devices.Devices.Count}");
        sb.AppendLine($"- Dispositivos con warning/error PnP: {snapshot.AuxiliaryDiagnostics.Devices.ProblemDevices.Count}");
        foreach (var device in snapshot.AuxiliaryDiagnostics.Devices.StreamingDevices.Take(8))
        {
            sb.AppendLine($"- {device.Category}: {device.Name} ({device.Status})");
        }
        sb.AppendLine();

        sb.AppendLine("Minidumps / confiabilidad");
        sb.AppendLine($"- Minidumps BSOD: {snapshot.AuxiliaryDiagnostics.Minidumps.Count}. Último: {FormatDate(snapshot.AuxiliaryDiagnostics.Minidumps.LastDumpTime)}");
        foreach (var dump in snapshot.AuxiliaryDiagnostics.Minidumps.Dumps.Take(8))
        {
            sb.AppendLine($"- Dump: carpeta de minidumps de Windows\\{dump.NameMasked}, fecha {dump.LastWriteTime:yyyy-MM-dd HH:mm}, tamaño {dump.SizeBytes} bytes.");
        }
        sb.AppendLine($"- Reliability Monitor: {snapshot.AuxiliaryDiagnostics.Reliability.Records.Count} registros leídos.");
        if (snapshot.AuxiliaryDiagnostics.Minidumps.Count > 0)
        {
            sb.AppendLine("- Hay minidumps de BSOD. Recomendación: analizar minidump con WinDbg/BlueScreenView/WhoCrashed. Chodiag no copia dumps ni los mete en el support-pack.");
        }
        sb.AppendLine();

        sb.AppendLine("Seguridad");
        sb.AppendLine("- Este informe se generó en modo solo lectura.");
        sb.AppendLine("- Chodiag no borra archivos, no toca el registro, no cambia servicios, no modifica firewall, no borra logs y no instala drivers.");
        sb.AppendLine();
        sb.AppendLine("Limitaciones actuales");
        foreach (var limitation in ReportInsights.BuildLimitations(result))
        {
            sb.AppendLine($"- {limitation}");
        }
    }

    private static void AppendTechnicalEvidence(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        sb.AppendLine("Evidencias técnicas importantes");
        sb.AppendLine("dxdiag:");
        sb.AppendLine($"- {snapshot.AuxiliaryDiagnostics.DxDiag.Summary}");
        if (!snapshot.AuxiliaryDiagnostics.DxDiag.Available)
        {
            sb.AppendLine("- dxdiag no pudo completarse o fue omitido por modo/privacidad.");
        }
        foreach (var gpu in snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus.Take(4))
        {
            sb.AppendLine($"- GPU: {gpu.Name}; driver {gpu.DriverVersion}; fecha {gpu.DriverDate}.");
        }
        foreach (var problem in snapshot.AuxiliaryDiagnostics.DxDiag.Details.Problems.Take(6))
        {
            sb.AppendLine($"- Problema dxdiag: {problem}");
        }
        if (snapshot.AuxiliaryDiagnostics.DxDiag.Available && snapshot.AuxiliaryDiagnostics.DxDiag.Details.Problems.Count == 0)
        {
            sb.AppendLine("- dxdiag no muestra problemas evidentes.");
        }

        sb.AppendLine("msinfo:");
        sb.AppendLine($"- {snapshot.AuxiliaryDiagnostics.MsInfo.Summary}");
        if (!snapshot.AuxiliaryDiagnostics.MsInfo.Available)
        {
            sb.AppendLine("- msinfo no pudo completarse o fue omitido por modo/privacidad.");
        }
        foreach (var item in snapshot.AuxiliaryDiagnostics.MsInfo.Details.ProblemDevices.Take(6))
        {
            sb.AppendLine($"- Dispositivo con problema según msinfo: {item}");
        }
        foreach (var item in snapshot.AuxiliaryDiagnostics.MsInfo.Details.Conflicts.Take(4))
        {
            sb.AppendLine($"- Conflicto según msinfo: {item}");
        }

        sb.AppendLine("Eventos que importan:");
        AppendEvidenceGroups(sb, snapshot.Events.Evidence.Important, "- No hay eventos importantes destacados.");
        sb.AppendLine("Eventos que probablemente son ruido:");
        AppendEvidenceGroups(sb, snapshot.Events.Evidence.Noise, "- No hay ruido destacado.");
        sb.AppendLine("Eventos que requieren contexto:");
        AppendEvidenceGroups(sb, snapshot.Events.Evidence.NeedsContext, "- No hay eventos contextuales destacados.");
        sb.AppendLine("Application crashes:");
        if (snapshot.Events.Evidence.ApplicationCrashes.Count == 0)
        {
            sb.AppendLine("- No hay crashes de aplicación agrupados en los eventos leídos.");
        }
        foreach (var crash in snapshot.Events.Evidence.ApplicationCrashes.Take(12))
        {
            sb.AppendLine($"- {crash.Executable}; módulo={crash.Module}; excepción={crash.ExceptionCode}; count={crash.Count}; último={FormatDate(crash.LastSeen)}.");
        }

        sb.AppendLine();
    }

    private static void AppendEvidenceGroups(StringBuilder sb, IReadOnlyList<EventEvidenceGroup> groups, string empty)
    {
        if (groups.Count == 0)
        {
            sb.AppendLine(empty);
            return;
        }

        foreach (var item in groups.Take(12))
        {
            sb.AppendLine($"- {item.GroupName}: {item.Count}x; importancia={item.Importance}; último={FormatDate(item.LastSeen)}; proveedor={item.Provider}; ID={item.EventId}; {item.Recommendation}");
        }
    }

    private static void AppendGamingDiagnostics(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        var gaming = snapshot.GamingDiagnostics;
        sb.AppendLine("Gaming/streaming real");
        sb.AppendLine($"- USB/periféricos: {gaming.UsbFlapping.Message}");
        foreach (var device in gaming.UsbFlapping.Devices.Take(8))
        {
            sb.AppendLine($"  - {device.DeviceName}: {device.Risk}, {device.Count1h} eventos 1h, {device.Count24h} eventos 24h, {device.Count7d} eventos 7d. Impacto: {device.PossibleImpact}");
            sb.AppendLine($"    Prueba: {device.SuggestedTest}");
        }

        sb.AppendLine($"- Overlay & Gaming Risk Radar: {gaming.OverlayRisk.Message}");
        foreach (var item in gaming.OverlayRisk.Items.Take(10))
        {
            sb.AppendLine($"  - {item.Process}: {item.Category}, {item.Risk}, {FormatMb(item.WorkingSetBytes)} MB. {item.Trigger}");
            sb.AppendLine($"    Por qué importa: {item.WhyItMatters}");
        }

        sb.AppendLine($"- Throttling: {gaming.Throttling.State}. {gaming.Throttling.Message}");
        sb.AppendLine($"  CPU temp: {FormatFloat(gaming.Throttling.CpuTemperatureCelsius)} C; CPU clock: {FormatFloat(gaming.Throttling.CpuClockMhz)} MHz; GPU temp: {FormatFloat(gaming.Throttling.GpuTemperatureCelsius)} C; GPU hotspot: {FormatFloat(gaming.Throttling.GpuHotspotCelsius)} C; GPU load: {FormatFloat(gaming.Throttling.GpuLoadPercent)}%");
        foreach (var item in gaming.Throttling.Evidence)
        {
            sb.AppendLine($"  - Evidencia: {item}");
        }
        foreach (var item in gaming.Throttling.Limitations)
        {
            sb.AppendLine($"  - Limitación: {item}");
        }

    }

    private static void AppendAdvancedDiagnostics(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        var advanced = snapshot.AdvancedDiagnostics;
        sb.AppendLine("Diagnóstico avanzado Windows/gaming");
        sb.AppendLine($"- TDR / pantallazos negros: {advanced.Tdr.State}. {advanced.Tdr.Explanation}");
        foreach (var item in advanced.Tdr.Evidence.Take(5)) sb.AppendLine($"  - {item}");
        sb.AppendLine($"- Resource Exhaustion / OOM: {advanced.ResourceExhaustion.State}. {advanced.ResourceExhaustion.Explanation}");
        foreach (var item in advanced.ResourceExhaustion.Evidence.Take(5)) sb.AppendLine($"  - {item}");
        sb.AppendLine($"- Uptime / Inicio rápido: {advanced.Uptime.State}. {advanced.Uptime.Explanation}");
        sb.AppendLine($"- Módulos base de Windows: {advanced.SystemFileCrashes.State}. {advanced.SystemFileCrashes.Explanation}");
        if (advanced.SystemFileCrashes.Actions.Count > 0)
        {
            sb.AppendLine("  - Acciones manuales: " + string.Join("; ", advanced.SystemFileCrashes.Actions));
        }
        sb.AppendLine($"- Kernel-Processor-Power 37: {advanced.ProcessorPowerLimits.State}. {advanced.ProcessorPowerLimits.Explanation}");
        sb.AppendLine($"- Bufferbloat: {snapshot.Network.Bufferbloat.State}. {snapshot.Network.Bufferbloat.Message}");

        if (advanced.MonitorRefresh.Findings.Count > 0)
        {
            sb.AppendLine("- Pantallas:");
            foreach (var monitor in advanced.MonitorRefresh.Findings)
            {
                sb.AppendLine($"  - {(monitor.IsPrimary ? "Principal" : "Secundario")}: {monitor.Monitor}; actual {monitor.CurrentRefreshHz?.ToString() ?? "N/D"} Hz; máximo {monitor.MaxDetectedRefreshHz?.ToString() ?? "N/D"} Hz; {monitor.Diagnosis}");
            }
        }

        if (advanced.CrashCorrelations.Items.Count > 0)
        {
            sb.AppendLine("- Correlaciones de crashes:");
            foreach (var item in advanced.CrashCorrelations.Items.Take(8))
            {
                sb.AppendLine($"  - {item.App}: {item.Explanation} Diferencia {FormatFloat(item.DeltaSeconds)} s; confianza {item.Confidence}. Prueba: {item.SuggestedTest}");
            }
        }
    }

    private static void AppendGamingHardware(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        var hardware = snapshot.GamingHardware;
        sb.AppendLine("Inteligencia gaming/hardware");
        sb.AppendLine($"- GPU Core/Hotspot: {hardware.GpuHotspotDelta.Level}. Core={FormatFloat(hardware.GpuHotspotDelta.CoreTemperatureCelsius)} C; hotspot={FormatFloat(hardware.GpuHotspotDelta.HotspotTemperatureCelsius)} C; delta={FormatFloat(hardware.GpuHotspotDelta.DeltaCelsius)} C.");
        sb.AppendLine($"  Lectura: {hardware.GpuHotspotDelta.Explanation}");
        if (hardware.GpuHotspotDelta.PossibleCauses.Count > 0)
        {
            sb.AppendLine($"  Compatible con: {string.Join(", ", hardware.GpuHotspotDelta.PossibleCauses)}");
        }
        sb.AppendLine($"  No confirma: {hardware.GpuHotspotDelta.NotConfirmed}");

        sb.AppendLine($"- Aceleración gráfica: {hardware.HardwareAcceleration.State}. {hardware.HardwareAcceleration.Explanation}");
        foreach (var app in hardware.HardwareAcceleration.Apps.Take(8))
        {
            sb.AppendLine($"  - {app.Process}: {app.Category}, {app.ProcessCount} procesos, {FormatMb(app.WorkingSetBytes)} MB. {app.WhyItMatters}");
        }
        foreach (var action in hardware.HardwareAcceleration.SuggestedActions.Take(4))
        {
            sb.AppendLine($"  Acción reversible: {action}");
        }

        sb.AppendLine($"- USB topology: {hardware.UsbTopology.Message}");
        foreach (var warning in hardware.UsbTopology.Warnings.Take(4))
        {
            sb.AppendLine($"  - Contexto: {warning}");
        }
        foreach (var controller in hardware.UsbTopology.Controllers.Take(4))
        {
            var devices = string.Join(", ", controller.Devices.Take(5).Select(device => $"{device.Category}: {device.Name}"));
            sb.AppendLine($"  - {controller.Controller}: {controller.DeviceCount} dispositivos, alto tráfico {controller.HighTrafficDeviceCount}. {devices}");
        }
    }

    private static void AppendSupportCases(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        sb.AppendLine("Casos reales extra de soporte");
        if (snapshot.SupportCases.Findings.Count == 0)
        {
            sb.AppendLine("- No hay casos extra destacados con las reglas actuales.");
        }
        foreach (var finding in snapshot.SupportCases.Findings.Take(12))
        {
            sb.AppendLine($"- [{finding.Severity}] {finding.Title} ({finding.Category})");
            sb.AppendLine($"  Lectura: {finding.Explanation}");
            if (finding.Evidence.Count > 0) sb.AppendLine($"  Evidencia: {string.Join("; ", finding.Evidence.Take(4))}");
            sb.AppendLine($"  Acción: {string.Join("; ", finding.SuggestedActions.Take(4))}");
            sb.AppendLine($"  No confirma: {finding.NotConfirmed}");
        }

        if (snapshot.SupportCases.GamesOnHdd.Count > 0)
        {
            sb.AppendLine("- Juegos en HDD detectados:");
            foreach (var item in snapshot.SupportCases.GamesOnHdd.Take(8))
            {
                sb.AppendLine($"  - {item.Path}: {FormatGb(item.SizeBytes)} GB en {item.Drive} ({item.MediaType}). {item.Recommendation}");
            }
        }
    }

    private static void AppendStreamingHealth(StringBuilder sb, StreamingHealthReport streaming)
    {
        sb.AppendLine("Streaming Health");
        sb.AppendLine("- Lectura: estimación orientativa; depende de OBS/escena, juego, bitrate, encoder, plataforma y red en ese momento.");
        sb.AppendLine($"- Score general: {streaming.GeneralScore}/100 ({streaming.GeneralState})");
        sb.AppendLine($"- Gaming + Streaming: {streaming.GamingStreamingScore}/100");
        sb.AppendLine($"- Encoder: {streaming.EncoderScore}/100 - {streaming.Encoder.RecommendedEncoder}");
        sb.AppendLine($"- Upload: {streaming.UploadScore}/100");
        sb.AppendLine($"- Audio/dispositivos: {streaming.AudioDeviceScore}/100");
        sb.AppendLine($"- Confianza: {streaming.Confidence}");
        sb.AppendLine($"- Setup recomendado orientativo: {streaming.RecommendedSetup.Resolution}, encoder {streaming.RecommendedSetup.Encoder}, Twitch {streaming.RecommendedSetup.TwitchBitrateKbps} kbps, YouTube {streaming.RecommendedSetup.YouTubeBitrateKbps} kbps, riesgo {streaming.RecommendedSetup.Risk}.");
        sb.AppendLine($"- Encoders probables: {string.Join(", ", streaming.Encoder.AvailableEncoders)}");
        sb.AppendLine($"- Software detectado: {(streaming.Software.Detected.Count == 0 ? "no detectado en procesos actuales" : string.Join(", ", streaming.Software.Detected))}");
        sb.AppendLine($"- Dispositivos: vídeo={streaming.Devices.VideoDevices}, audio={streaming.Devices.AudioDevices}, capturadoras={streaming.Devices.CaptureDevices}, controles={streaming.Devices.ControlDevices}, audio virtual={streaming.Devices.VirtualAudioDevices}, problemas={streaming.Devices.ProblemDevices}");
        foreach (var profile in streaming.Profiles)
        {
            sb.AppendLine($"- {profile.Name}: {profile.Score}/100 ({profile.Viability}), encoder {profile.RecommendedEncoder}, Twitch {profile.TwitchBitrateKbps} kbps, YouTube {profile.YouTubeBitrateKbps} kbps, upload {profile.RequiredUploadMbps}.");
        }
        foreach (var risk in streaming.Risks)
        {
            sb.AppendLine($"- Riesgo: {risk}");
        }
        foreach (var limitation in streaming.Limitations)
        {
            sb.AppendLine($"- Limitación: {limitation}");
        }
        foreach (var note in streaming.RecommendedSetup.Notes)
        {
            sb.AppendLine($"- Nota: {note}");
        }
        sb.AppendLine();
    }
}
