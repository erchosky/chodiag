using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class ReasoningEngine
{
    private static IReadOnlyList<KnowledgeBaseMatch> BuildKnowledgeBase(ReasoningContext c)
    {
        var matches = new List<KnowledgeBaseMatch>();
        var gpuAccelerationContext = c.GamingHardware.HardwareAcceleration.Apps.Count > 0 &&
                                     (c.Advanced.Tdr.Count30d > 0 ||
                                      c.GpuEventCount > 0 ||
                                      c.HasText("nvlddmkm", "amdkmdag", "atikmdag", "display 4101"));
        AddIf(matches, c.KernelPowerCount > 0 && c.EventLog6008Count > 0,
            "KB_POWER_UNEXPECTED", "Kernel-Power + EventLog 6008", "Alta",
            EvidenceList($"{c.KernelPowerCount} Kernel-Power 41", $"{c.EventLog6008Count} EventLog 6008"),
            "Compatible con apagado inesperado, corte de energía, bloqueo duro, protección térmica, botón físico o reinicio forzado.",
            new[] { "Cruzar hora con uso/carga", "Revisar fuente/cable/regleta si no hay BugCheck" });

        AddIf(matches, c.KernelPowerCount > 0 && c.BsodCount > 0,
            "KB_POWER_BSOD", "Kernel-Power + BugCheck", "Alta",
            EvidenceList($"{c.KernelPowerCount} Kernel-Power 41", $"{c.BsodCount} BugCheck"),
            "Compatible con BSOD seguido de reinicio inesperado.",
            new[] { "Analizar minidumps", "Revisar driver/memoria/anticheat según módulo" });

        AddIf(matches, c.HasText("memory_corruption") && c.BsodCount > 0,
            "KB_MEMORY_BSOD", "memory_corruption + BSOD", "Alta",
            EvidenceList("memory_corruption", $"{c.BsodCount} BSOD"),
            "Compatible con RAM/XMP inestable o driver escribiendo mal memoria.",
            new[] { "Probar XMP/EXPO off", "Analizar minidumps", "Revisar drivers recientes" });

        AddIf(matches, c.HasText("nvlddmkm") || c.GpuEventCount > 0,
            "KB_NVIDIA_GPU", "nvlddmkm / eventos GPU", "Media",
            EvidenceList(c.HasText("nvlddmkm") ? "nvlddmkm detectado" : null, c.GpuEventCount > 0 ? $"{c.GpuEventCount} eventos GPU/driver" : null),
            "Compatible con driver NVIDIA, GPU, overlay, undervolt/OC o temperatura.",
            new[] { "Revisar driver NVIDIA", "Probar instalación limpia/rollback si procede" });

        AddIf(matches, c.CountEvents("vgm.exe", "riot vanguard", "vanguard") >= 3 || c.HasText("vgk.sys"),
            "KB_VANGUARD", "vgm.exe/Vanguard repetido", "Media",
            EvidenceList($"{c.CountEvents("vgm.exe", "riot vanguard", "vanguard")} eventos Vanguard", c.HasText("vgk.sys") ? "vgk.sys detectado" : null),
            "Compatible con Riot Vanguard/anticheat causando crashes o conflictos de juego.",
            new[] { "Reparar/reinstalar Vanguard", "Probar sin Valorant/Vanguard si el caso lo permite" });


        AddIf(matches, c.Network.PacketLossPercent > 0 && c.Network.JitterMs >= 15,
            "KB_NETWORK_GAMING", "packet loss + jitter alto", "Media",
            EvidenceList($"Packet loss {c.Network.PacketLossPercent:0.0}%", $"Jitter {c.Network.JitterMs:0.0} ms"),
            "Compatible con problemas de gaming/streaming como desync, rubberbanding, cortes de Discord o frames perdidos.",
            new[] { "Comparar gateway vs Internet", "Probar cable/Ethernet", "Revisar router/ISP si persiste" });

        AddIf(matches, c.Streaming.GeneralScore is > 0 and < 60,
            "KB_STREAMING_HEALTH_LOW", "Streaming Health bajo", "Media",
            EvidenceList($"Streaming Score {c.Streaming.GeneralScore}/100", $"Perfil recomendado: {c.Streaming.RecommendedSetup.Resolution}", $"Riesgo: {c.Streaming.RecommendedSetup.Risk}"),
            "Compatible con limitaciones para jugar y emitir a la vez. Puede venir de upload, encoder, RAM, estabilidad, GPU/driver o dispositivos.",
            new[] { "Usar resolución recomendada", "Revisar riesgos Streaming Health", "Confirmar upload real si no se midió" });

        AddIf(matches, c.HasText("ntoskrnl"),
            "KB_NTOSKRNL_NOT_ROOT", "ntoskrnl como falso culpable común", "Contexto",
            EvidenceList("ntoskrnl aparece en datos BSOD/eventos"),
            "ntoskrnl es núcleo de Windows y suele aparecer como víctima o punto de caída, no como causa raíz directa.",
            new[] { "No culpar Windows sin minidump", "Buscar driver tercero, RAM/XMP, GPU o anticheat" });

        AddIf(matches, c.Events.Evidence.Noise.Any(e => e.GroupName.Contains("DistributedCOM", StringComparison.OrdinalIgnoreCase)),
            "KB_DCOM_NOISE", "DistributedCOM aislado", "Baja",
            EvidenceList("DistributedCOM aparece como ruido probable"),
            "DistributedCOM aislado suele ser ruido de permisos/componentes COM y no explica por sí solo apagones, BSOD o stutter.",
            new[] { "Ignorar salvo que coincida con síntoma y hora concreta" });

        AddIf(matches, c.Events.Evidence.Noise.Any(e => e.GroupName.Contains("TPM", StringComparison.OrdinalIgnoreCase)),
            "KB_TPM_CONTEXT", "TPM aislado", "Baja",
            EvidenceList("TPM aparece en eventos contextuales/ruido"),
            "TPM aislado suele ser informativo salvo que coincida con BitLocker, arranque seguro o problemas de login.",
            new[] { "No priorizar TPM sin síntoma relacionado" });

        AddIf(matches, c.Events.Evidence.Noise.Any(e => e.GroupName.Contains("Kernel-Boot", StringComparison.OrdinalIgnoreCase) || e.GroupName.Contains("VBS", StringComparison.OrdinalIgnoreCase)),
            "KB_KERNEL_BOOT_VBS_INFO", "Kernel-Boot/VBS informativo", "Baja",
            EvidenceList("Kernel-Boot/VBS aparece como informativo"),
            "Kernel-Boot/VBS puede indicar estado de seguridad/virtualización. No es evento de disco ni fallo de GPU.",
            new[] { "Ignorar por ahora salvo requisito específico de seguridad/virtualización" });

        AddIf(matches, c.HasText("rtss", "rivatuner", "msi afterburner") && (c.GpuEventCount > 0 || c.BsodCount > 0),
            "KB_OVERLAY_GPU", "Overlay/Afterburner + GPU/crashes", "Media",
            EvidenceList("overlay/RTSS/Afterburner detectado", c.GpuEventCount > 0 ? $"{c.GpuEventCount} eventos GPU/driver" : null, c.BsodCount > 0 ? $"{c.BsodCount} BSOD" : null),
            "Overlays y herramientas de OC pueden coincidir con stutter, TDR, crashes o inestabilidad gráfica.",
            new[] { "Probar sin overlays/RTSS/Afterburner", "Volver GPU a stock temporalmente" });

        AddIf(matches, c.HasText("easyanticheat", "easy anti cheat"),
            "KB_EAC", "Easy Anti Cheat", "Media",
            EvidenceList("Easy Anti Cheat aparece en eventos/procesos/datos"),
            "Easy Anti Cheat es anticheat de juegos y puede participar en crashes o conflictos de driver kernel.",
            new[] { "Reparar EAC del juego afectado", "Probar sin overlays", "Cruzar horas con crashes" });

        AddIf(matches, c.HasText("bedaisy", "battleye"),
            "KB_BATTLEYE", "BattlEye / BEDaisy", "Media",
            EvidenceList("BattlEye/BEDaisy aparece en eventos/procesos/datos"),
            "BattlEye usa componentes a bajo nivel y puede coincidir con crashes de juegos o conflictos.",
            new[] { "Reparar BattlEye", "Probar sin overlays", "Cruzar con juego afectado" });

        AddIf(matches, c.Network.Adapters.Any(a => a.IsWireless) && c.Streaming.GeneralScore < 75,
            "KB_WIFI_STREAMING", "WiFi con streaming/gaming", "Media",
            EvidenceList("adaptador WiFi detectado", $"Streaming Score {c.Streaming.GeneralScore}/100"),
            "WiFi puede ser suficiente, pero para gaming+streaming el cable reduce jitter, pérdida y variación.",
            new[] { "Probar Ethernet si hay cortes/stutter", "Comparar jitter gateway/Internet" });

        var suspiciousEthernet = c.Network.Adapters.FirstOrDefault(a => a.LinkSpeedSuspicious);
        AddIf(matches, suspiciousEthernet is not null,
            "KB_ETHERNET_100", "Ethernet a 100 Mbps", "Media",
            EvidenceList(
                suspiciousEthernet is null ? null : $"{suspiciousEthernet.Name}: {FormatLinkSpeed(suspiciousEthernet.SpeedBitsPerSecond)}",
                suspiciousEthernet is null ? null : $"capacidad inferida {FormatLinkSpeed(suspiciousEthernet.SupportedSpeedBitsPerSecond)}"),
            "El PC está conectado por cable, pero Windows negoció solo 100 Mbps. Si tu router/switch y tarjeta soportan 1Gbps o más, esto suele apuntar a cable Ethernet dañado, puerto malo, switch limitado o mala negociación. No confirma que la tarjeta de red esté rota.",
            new[] { "Cambiar cable Ethernet", "Probar otro puerto del router/switch", "Revisar si el switch/router es Gigabit", "Reiniciar router/switch", "Revisar propiedades del adaptador solo como comprobación manual" });

        AddIf(matches, c.Gaming.UsbFlapping.Devices.Any(d => d.Risk == "Sospechoso fuerte"),
            "KB_USB_FLAPPING", "USB flapping repetido", "Media",
            EvidenceList($"{c.Gaming.UsbFlapping.Devices.Count(d => d.Risk == "Sospechoso fuerte")} periféricos sospechosos fuertes"),
            "Compatible con microcortes, stutter, cortes de audio, capturadoras/cámaras inestables o HID desconectándose.",
            new[] { "Probar otro puerto/cable", "Evitar hubs", "Cruzar hora con síntomas" });

        AddIf(matches, c.Gaming.OverlayRisk.Items.Any(i => i.Risk == "Sospechoso si coincide"),
            "KB_OVERLAY_RISK_RADAR", "Overlay & Gaming Risk Radar", "Contexto",
            EvidenceList(string.Join(", ", c.Gaming.OverlayRisk.Items.Where(i => i.Risk == "Sospechoso si coincide").Take(5).Select(i => i.Process))),
            "No penaliza por existir; solo marca overlays/anticheats/herramientas como contexto si coinciden con crashes, stutter, audio o eventos GPU.",
            new[] { "Probar sin overlays solo si coincide con síntoma", "No hacer debloat ni cierre masivo" });

        AddIf(matches, c.Gaming.Throttling.State == "Revisar",
            "KB_THROTTLING_PRUDENT", "Throttling posible", "Media",
            c.Gaming.Throttling.Evidence,
            "Compatible con limitación térmica/power, pero requiere prueba bajo carga para confirmarlo.",
            new[] { "Monitorizar sensores bajo carga", "No cambiar hardware sin confirmar" });

        AddIf(matches, c.Advanced.Tdr.Count30d > 0,
            "KB_TDR_GPU", "TDR GPU / driver reset", "Media",
            EvidenceList($"{c.Advanced.Tdr.Count30d} eventos TDR"),
            "Compatible con pantallazo negro breve por reinicio de driver gráfico.",
            new[] { "Driver GPU", "Overlays/RTSS/Afterburner", "OC/undervolt", "temperaturas/hotspot" });

        AddIf(matches, c.GamingHardware.GpuHotspotDelta.Available && c.GamingHardware.GpuHotspotDelta.DeltaCelsius is >= 20 and < 30,
            "GPU_HOTSPOT_DELTA_HIGH", "Delta GPU Core/Hotspot alto", "Media",
            EvidenceList($"Core {c.GamingHardware.GpuHotspotDelta.CoreTemperatureCelsius:0.0} C", $"Hotspot {c.GamingHardware.GpuHotspotDelta.HotspotTemperatureCelsius:0.0} C", $"Delta {c.GamingHardware.GpuHotspotDelta.DeltaCelsius:0.0} C"),
            "Compatible con pasta térmica degradada, pump-out, contacto irregular o hotspot localizado. No confirma daño físico.",
            c.GamingHardware.GpuHotspotDelta.SuggestedActions);

        AddIf(matches, c.GamingHardware.GpuHotspotDelta.Available && c.GamingHardware.GpuHotspotDelta.DeltaCelsius is >= 30,
            "GPU_HOTSPOT_DELTA_EXTREME", "Delta GPU Core/Hotspot extremo", "Alta",
            EvidenceList($"Core {c.GamingHardware.GpuHotspotDelta.CoreTemperatureCelsius:0.0} C", $"Hotspot {c.GamingHardware.GpuHotspotDelta.HotspotTemperatureCelsius:0.0} C", $"Delta {c.GamingHardware.GpuHotspotDelta.DeltaCelsius:0.0} C"),
            "Diferencia muy alta entre temperatura media de GPU y punto caliente. Compatible con contacto térmico irregular o envejecimiento térmico.",
            c.GamingHardware.GpuHotspotDelta.SuggestedActions);

        AddIf(matches, c.GamingHardware.HardwareAcceleration.Apps.Any(a => a.Process.Contains("Discord", StringComparison.OrdinalIgnoreCase)) && gpuAccelerationContext,
            "DISCORD_HARDWARE_ACCELERATION_CONTEXT", "Discord + contexto GPU/TDR", "Contexto",
            EvidenceList("Discord detectado", c.Advanced.Tdr.Count30d > 0 ? $"{c.Advanced.Tdr.Count30d} TDR" : null, c.GpuEventCount > 0 ? $"{c.GpuEventCount} eventos GPU" : null),
            "Discord puede usar aceleración gráfica y overlay. Solo importa si coincide con stutter, captura, pantallazo negro o eventos GPU.",
            new[] { "Probar sin overlay", "Desactivar aceleración hardware temporalmente para descartar" });

        AddIf(matches, c.GamingHardware.HardwareAcceleration.Apps.Any(a => a.Process.Contains("Chrome", StringComparison.OrdinalIgnoreCase) || a.Process.Contains("Edge", StringComparison.OrdinalIgnoreCase) || a.Process.Contains("Opera", StringComparison.OrdinalIgnoreCase) || a.Process.Contains("Brave", StringComparison.OrdinalIgnoreCase)) && gpuAccelerationContext,
            "CHROME_HARDWARE_ACCELERATION_CONTEXT", "Navegador + aceleración hardware", "Contexto",
            EvidenceList("navegador con aceleración detectado", c.Advanced.ResourceExhaustion.Count30d > 0 ? $"{c.Advanced.ResourceExhaustion.Count30d} eventos OOM" : null, c.GpuEventCount > 0 ? $"{c.GpuEventCount} eventos GPU" : null),
            "Navegadores con vídeo/aceleración pueden sumar carga GPU/VRAM/RAM y coincidir con stutter o captura, pero no son culpables por estar abiertos.",
            new[] { "Probar sin navegador abierto durante juego", "Desactivar aceleración hardware temporalmente para comparar" });

        AddIf(matches, c.Advanced.MonitorRefresh.Findings.Count > 1 && c.GamingHardware.HardwareAcceleration.Apps.Count > 0 && gpuAccelerationContext,
            "MULTI_MONITOR_ACCELERATION_CONTEXT", "Multi-monitor + apps aceleradas", "Contexto",
            EvidenceList($"{c.Advanced.MonitorRefresh.Findings.Count} pantallas", string.Join(", ", c.GamingHardware.HardwareAcceleration.Apps.Take(4).Select(a => a.Process))),
            "Multi-monitor con navegador/Discord/OBS acelerados puede ser contexto útil para microstutters o captura si hay eventos GPU.",
            new[] { "Probar juego sin vídeos/Discord/OBS en segundo monitor", "Cruzar con TDR/stutter" });

        AddIf(matches, c.GamingHardware.UsbTopology.Warnings.Count > 0,
            "USB_HIGH_TRAFFIC_SHARED_CONTROLLER", "USB de alto tráfico compartiendo controlador", "Contexto",
            c.GamingHardware.UsbTopology.Warnings,
            "No es un fallo por sí solo, pero si hay cortes de audio, vídeo, capturadora o ratón conviene probar otro puerto/controlador.",
            new[] { "Probar diferentes puertos", "Evitar hubs para capturadora/audio/cámara/ratón si hay cortes" });

        AddIf(matches, c.Advanced.ResourceExhaustion.Count30d > 0,
            "KB_RESOURCE_EXHAUSTION", "Resource Exhaustion / OOM", "Media",
            EvidenceList($"{c.Advanced.ResourceExhaustion.Count30d} eventos OOM"),
            "Windows cerró/limitó programas por falta de RAM o paginación.",
            new[] { "RAM usada", "Chrome/launchers", "archivo de paginación", "C: lleno" });

        AddIf(matches, c.Advanced.MonitorRefresh.Findings.Any(f => f.State == "Revisar"),
            "KB_MONITOR_60HZ_FAST", "Monitor rápido a 60 Hz", "Media",
            EvidenceList("monitor principal a 60 Hz con modo >=120 Hz detectado"),
            "Puede explicar sensación de gaming peor sin que haya fallo de hardware.",
            new[] { "Pantalla avanzada > Frecuencia de actualización" });

        var uptime = c.Advanced.Uptime.Uptime;
        AddIf(matches, uptime is { TotalDays: > 14 },
            "KB_LONG_UPTIME_FAST_STARTUP", "Uptime largo / Inicio rápido", "Baja",
            EvidenceList($"uptime {uptime?.TotalDays:0} días"),
            "Apagar con Inicio rápido no siempre reinicia kernel; reiniciar sí.",
            new[] { "Reinicio real manual" });

        AddIf(matches, c.Advanced.SystemFileCrashes.State == "Revisar",
            "KB_SYSTEM_MODULE_CRASHES", "ntdll/kernelbase repetido", "Media",
            EvidenceList($"{c.Advanced.SystemFileCrashes.DistinctApps} apps", $"{c.Advanced.SystemFileCrashes.TotalCrashes} crashes"),
            "Compatible con corrupción Windows/runtime roto/update problemática/RAM.",
            new[] { "SFC/DISM manual", "Windows Update", "RAM si hay BSOD" });

        AddIf(matches, c.Advanced.ProcessorPowerLimits.Count30d > 0,
            "KB_KERNEL_PROCESSOR_POWER_37", "Kernel-Processor-Power 37", "Media",
            EvidenceList($"{c.Advanced.ProcessorPowerLimits.Count30d} eventos"),
            "CPU limitada por firmware/energía/temperatura; compatible con bajones de FPS bajo carga.",
            new[] { "temperaturas CPU", "plan energía", "alimentación/cargador", "BIOS solo avanzado" });

        AddIf(matches, c.Network.Bufferbloat.DeltaMs is > 20,
            "KB_BUFFERBLOAT", "Bufferbloat / ping bajo carga", "Media",
            EvidenceList($"+{c.Network.Bufferbloat.DeltaMs:0.0} ms bajo carga"),
            "Compatible con saltos de ping cuando hay tráfico aunque los Mbps sean altos.",
            new[] { "Ethernet", "evitar saturar subida", "QoS/SQM si sabes", "router/operador" });

        foreach (var finding in c.Support.Findings.Take(12))
        {
            AddIf(matches, true,
                "KB_" + finding.Id.Replace("SUPPORT_", string.Empty),
                finding.Title,
                finding.Severity,
                finding.Evidence,
                finding.Explanation,
                finding.SuggestedActions);
        }

        return matches;
    }
}
