using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class ReasoningEngine
{
    private static IReadOnlyList<ReasonedSuspect> BuildTopSuspects(ReasoningContext c)
    {
        var suspects = new List<ReasonedSuspect>();

        var vanguardCrashes = c.CountEvents("vgm.exe", "riot vanguard", "vanguard");
        if (vanguardCrashes > 0 || c.HasText("vgk.sys", "vgm.exe"))
        {
            var points = 25 + Math.Min(45, vanguardCrashes * 2) + (c.BsodCount > 0 ? 12 : 0) + (c.HasText("vgk.sys") ? 12 : 0);
            suspects.Add(new ReasonedSuspect(
                "Riot Vanguard",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                EvidenceList(
                    vanguardCrashes > 0 ? $"{vanguardCrashes} eventos/crashes relacionados con vgm.exe/Vanguard" : null,
                    c.BsodCount > 0 ? $"{c.BsodCount} BSOD recientes" : null,
                    c.HasText("vgk.sys") ? "Referencia a vgk.sys en eventos/datos disponibles" : null),
                "Riot Vanguard aparece en fallos registrados. Es compatible con crashes de juegos, anticheat o reinicios relacionados, pero no confirma causa por sí solo.",
                new[] { "Revisar/reinstalar Vanguard", "Probar temporalmente sin juegos que usen Vanguard", "Cruzar hora de crashes con BSOD/apagados" },
                CounterEvidenceList(vanguardCrashes == 0 ? "sin crashes vgm.exe agrupados" : null, !c.HasText("vgk.sys") ? "sin referencia vgk.sys visible" : null),
                "Reparar/reinstalar Vanguard y probar sin overlays si hay crashes de Valorant/Riot.",
                "No se puede confirmar que Valorant/Vanguard sea culpable sin crash/evento concreto correlacionado con el síntoma."));
        }

        var nvidiaEvidence = c.GpuEventCount > 0 || c.HasText("nvlddmkm");
        if (nvidiaEvidence)
        {
            var points = 30 + Math.Min(30, c.GpuEventCount * 8) + (c.BsodCount > 0 ? 15 : 0);
            suspects.Add(new ReasonedSuspect(
                "Driver NVIDIA / GPU",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                EvidenceList(
                    c.GpuEventCount > 0 ? $"{c.GpuEventCount} eventos GPU/driver reales en 30 días" : null,
                    c.HasText("nvlddmkm") ? "Referencia a nvlddmkm.sys/nvlddmkm" : null,
                    c.BsodCount > 0 ? $"{c.BsodCount} BSOD recientes" : null),
                "nvlddmkm pertenece al driver NVIDIA. Esto es compatible con driver defectuoso, GPU inestable, overlay, OC/undervolt o temperatura.",
                new[] { "Revisar versión del driver NVIDIA", "Considerar instalación limpia o rollback si empezó tras actualizar", "Revisar OC/undervolt/overlays/temperaturas" },
                CounterEvidenceList(c.GpuTempLooksOk ? "temperatura GPU actual correcta" : null, c.GpuEventCount == 0 ? "sin eventos GPU/driver agrupados" : null),
                "Si los fallos empezaron tras actualizar driver, probar rollback/instalación limpia; si hay OC/undervolt/overlay, probar stock temporalmente.",
                "No se puede confirmar driver/GPU mala por una referencia aislada; hace falta patrón, minidump o reproducción."));
        }

        if (c.HasText("amdkmdag", "atikmdag"))
        {
            suspects.Add(new ReasonedSuspect(
                "Driver AMD / GPU",
                Clamp(55 + (c.BsodCount > 0 ? 10 : 0)),
                Confidence(55),
                Severity.Warning,
                EvidenceList("Referencia a amdkmdag.sys/atikmdag.sys", c.BsodCount > 0 ? $"{c.BsodCount} BSOD recientes" : null),
                "amdkmdag/atikmdag pertenecen al driver AMD. Es compatible con driver Radeon, Adrenalin, overlay, OC/undervolt o temperatura.",
                new[] { "Revisar driver AMD recomendado/WHQL", "Considerar rollback si empezó tras actualizar", "Revisar OC/undervolt/overlays" },
                CounterEvidenceList(c.GpuTempLooksOk ? "temperatura GPU actual correcta" : null),
                "Probar driver AMD recomendado/WHQL o rollback si coincide con el inicio de los fallos.",
                "No se puede confirmar GPU/driver AMD sin patrón repetido o dump."));
        }

        if (c.HasText("igdkmd64"))
        {
            suspects.Add(new ReasonedSuspect(
                "Driver Intel Graphics",
                Clamp(50 + (c.BsodCount > 0 ? 10 : 0)),
                Confidence(50),
                Severity.Warning,
                EvidenceList("Referencia a igdkmd64.sys", c.BsodCount > 0 ? $"{c.BsodCount} BSOD recientes" : null),
                "igdkmd64 pertenece al driver Intel Graphics. Es compatible con driver iGPU/Arc/OEM inestable.",
                new[] { "Revisar driver Intel/OEM", "Cruzar con eventos de pantalla o cambios de monitor" },
                CounterEvidenceList(c.GpuEventCount == 0 ? "sin eventos gráficos agrupados" : null),
                "Revisar driver Intel/OEM si hay pantallazos, salidas de vídeo raras o uso de Quick Sync/Arc.",
                "No se puede confirmar como causa raíz solo por aparecer en un log."));
        }

        if (c.HasText("memory_corruption"))
        {
            var points = 55 + (c.BsodCount > 0 ? 18 : 0) + (c.WheaCount > 0 ? 8 : 0);
            suspects.Add(new ReasonedSuspect(
                "RAM/XMP o driver escribiendo mal memoria",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                EvidenceList("Referencia a memory_corruption", c.BsodCount > 0 ? $"{c.BsodCount} BSOD recientes" : null, c.WheaCount > 0 ? $"{c.WheaCount} WHEA recientes" : null),
                "memory_corruption es compatible con RAM/XMP inestable o con un driver escribiendo memoria de forma incorrecta.",
                new[] { "Probar XMP/EXPO off temporalmente", "Analizar minidumps", "Revisar drivers recientes/anticheats" },
                CounterEvidenceList(c.WheaCount == 0 ? "0 WHEA recientes" : null, c.Codes.Contains("ISSUE_RAM_OK") ? "RAM detectada sin alerta clara" : null),
                "Probar XMP/EXPO off 24-48h solo como descarte si siguen reinicios/BSOD.",
                "No se puede confirmar RAM mala sin MemTest/OCCT/minidumps o reproducción estable."));
        }
        else if (c.BsodCount >= 2)
        {
            var points = 35 + Math.Min(25, c.BsodCount * 6);
            suspects.Add(new ReasonedSuspect(
                "RAM/XMP o driver kernel",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                EvidenceList($"{c.BsodCount} BSOD recientes", c.MinidumpCount > 0 ? $"{c.MinidumpCount} minidumps detectados" : null),
                "Varios BSOD son compatibles con RAM/XMP inestable, drivers kernel, anticheats o GPU. Hace falta minidump para priorizar mejor.",
                new[] { "Analizar minidumps", "Probar XMP/EXPO off temporalmente", "Revisar drivers/anticheats recientes" },
                CounterEvidenceList(c.WheaCount == 0 ? "0 WHEA recientes" : null),
                "Analizar minidumps primero; XMP off es prueba reversible, no solución mágica.",
                "No se puede confirmar RAM/driver concreto solo por contar BSOD."));
        }

        if (c.UnexpectedShutdowns > 0 && c.KernelPowerCount > 0 && c.EventLog6008Count > 0)
        {
            var withoutBugcheckBonus = c.BsodCount == 0 ? 25 : 5;
            var points = 20 + Math.Min(30, c.UnexpectedShutdowns * 4) + withoutBugcheckBonus;
            suspects.Add(new ReasonedSuspect(
                "Fuente eléctrica / corte seco / bloqueo duro",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                EvidenceList(
                    $"{c.UnexpectedShutdowns} apagados inesperados en 30 días",
                    $"{c.KernelPowerCount} Kernel-Power 41",
                    $"{c.EventLog6008Count} EventLog 6008",
                    c.BsodCount == 0 ? "sin BugCheck asociado en los datos leídos" : $"{c.BsodCount} BugChecks también presentes"),
                "Kernel-Power 41 + EventLog 6008 es compatible con apagado inesperado. Sin BugCheck sube la sospecha de corte, fuente, bloqueo duro, térmica, botón físico o reinicio forzado.",
                new[] { "Revisar cable/regleta/fuente", "Cruzar hora con carga/juegos", "Revisar temperaturas y WHEA" },
                CounterEvidenceList(c.BsodCount > 0 ? "hay BugCheck asociado, no parece solo corte seco" : "sin BugCheck visible", c.WheaCount == 0 ? "0 WHEA recientes" : null, c.GpuTempLooksOk ? "temperaturas GPU actuales correctas" : null),
                "Cruzar horas con juegos/carga eléctrica; revisar cable, regleta, enchufe, fuente/SAI si son apagones secos.",
                "No se puede confirmar fuente mala solo con Kernel-Power/EventLog."));
        }

        // Chodiag no lee salud SMART/NVMe: solo hay eventos de storage como evidencia.
        if (c.DiskEventCount > 0)
        {
            var points = 30 + Math.Min(20, c.DiskEventCount * 6);
            suspects.Add(new ReasonedSuspect(
                "Disco / almacenamiento",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                EvidenceList($"{c.DiskEventCount} eventos Disk/Ntfs/storage reales en 30 días", "lectura profunda de salud interna no incluida"),
                "Hay señales reales de storage, compatibles con problemas de disco, cable, controladora o unidad degradándose. Chodiag no ejecuta herramientas externas de disco, así que conviene revisar la salud del disco manualmente antes de culparlo o descartarlo.",
                new[] { "Mantener copia de seguridad si los eventos continúan", "Revisar salud de discos con herramienta especializada", "Revisar cable/puerto SATA si es un disco SATA" },
                CounterEvidenceList("lectura profunda de salud interna no incluida"),
                "Revisar salud profunda manualmente si los eventos se repiten; mantener backup si hay riesgo de datos.",
                "No se puede confirmar ni descartar disco/controladora solo con eventos y sin datos de salud profundos."));
        }

        var suspiciousEthernet = c.Network.Adapters.FirstOrDefault(adapter => adapter.LinkSpeedSuspicious);
        if (suspiciousEthernet is not null)
        {
            suspects.Add(new ReasonedSuspect(
                "Cable/puerto Ethernet negociando a 100 Mbps",
                72,
                "Alta",
                Severity.Warning,
                EvidenceList(
                    $"{suspiciousEthernet.Name}: velocidad actual {FormatLinkSpeed(suspiciousEthernet.SpeedBitsPerSecond)}",
                    $"capacidad inferida {FormatLinkSpeed(suspiciousEthernet.SupportedSpeedBitsPerSecond)}",
                    suspiciousEthernet.LinkSpeedDiagnosis),
                "El PC está conectado por cable, pero Windows negoció solo 100 Mbps. Si tu router/switch y tarjeta soportan 1Gbps o más, esto suele apuntar a cable Ethernet dañado, puerto malo, switch limitado o mala negociación.",
                new[]
                {
                    "Cambiar cable Ethernet",
                    "Probar otro puerto del router/switch",
                    "Revisar si el switch/router es Gigabit",
                    "Reiniciar router/switch",
                    "Revisar propiedades del adaptador solo como comprobación manual"
                },
                CounterEvidenceList(c.Network.PacketLossPercent == 0 ? "0% packet loss en esta prueba" : null, "no demuestra tarjeta de red rota"),
                "Cambiar cable/puerto y comprobar si Windows pasa a negociar 1Gbps o más.",
                "No confirma que la tarjeta de red esté rota."));
        }

        if (c.Network.PacketLossPercent > 0 || c.Network.JitterMs >= 15 || c.Network.Health.Score is > 0 and < 75)
        {
            var points = 20 + (int)Math.Min(35, c.Network.PacketLossPercent * 10) + (c.Network.JitterMs >= 15 ? 20 : 0) + (c.Network.Health.Score < 50 ? 15 : 0);
            suspects.Add(new ReasonedSuspect(
                "Red gaming/streaming",
                Clamp(points),
                Confidence(points),
                points >= 60 ? Severity.Warning : Severity.Info,
                EvidenceList(
                    $"Network Score {c.Network.Health.Score}/100 ({c.Network.Health.State})",
                    $"Packet loss {c.Network.PacketLossPercent:0.0}%",
                    $"Jitter {c.Network.JitterMs:0.0} ms"),
                "Packet loss o jitter son compatibles con desync, rubberbanding, cortes de Discord o problemas de streaming.",
                new[] { "Probar cable/Ethernet", "Revisar router/ISP si se repite", "Comparar gateway vs Cloudflare/Google" },
                CounterEvidenceList(c.Network.PacketLossPercent == 0 ? "0% packet loss en esta prueba" : null),
                "Probar cable Ethernet, comparar gateway vs Internet y repetir en hora problemática.",
                "No se puede confirmar ISP/router malo con una sola medición."));
        }

        if (c.Streaming.GeneralScore is > 0 and < 60)
        {
            var evidence = new List<string>
            {
                $"Streaming Score {c.Streaming.GeneralScore}/100 ({c.Streaming.GeneralState})",
                $"Gaming + Streaming {c.Streaming.GamingStreamingScore}/100",
                $"Encoder {c.Streaming.EncoderScore}/100",
                $"Upload {c.Streaming.UploadScore}/100"
            };
            evidence.AddRange(c.Streaming.Risks.Take(3));
            suspects.Add(new ReasonedSuspect(
                "Streaming Health",
                Clamp(100 - c.Streaming.GeneralScore),
                c.Streaming.GeneralScore < 40 ? "Alta" : "Media",
                c.Streaming.GeneralScore < 40 ? Severity.Warning : Severity.Info,
                evidence,
                "El perfil streaming + gaming muestra limitaciones observadas en encoder, upload, RAM, estabilidad o dispositivos. Es compatible con cortes, frames perdidos o stutter al emitir, pero no confirma causa por sí solo.",
                new[] { "Usar perfil recomendado", "Evitar x264 si juegas", "Confirmar upload con --online", "Resolver estabilidad antes de exigir streaming" },
                CounterEvidenceList(c.Network.Health.Score >= 75 ? "red suficiente en este test" : null, c.Streaming.EncoderScore >= 75 ? "encoder parece viable" : null),
                "Usar el perfil seguro recomendado y probar OBS con escena/juego real antes de subir resolución.",
                "No se puede confirmar rendimiento de streaming real sin OBS/logs de emisión."));
        }

        var usbRisk = c.Gaming.UsbFlapping.Devices.Where(d => d.Risk is "Sospechoso fuerte" or "Revisar").ToList();
        if (usbRisk.Count > 0)
        {
            var strong = usbRisk.Count(d => d.Risk == "Sospechoso fuerte");
            var points = 25 + Math.Min(35, usbRisk.Sum(d => d.Count24h)) + strong * 15;
            suspects.Add(new ReasonedSuspect(
                "Periférico/cable/hub USB",
                Clamp(points),
                Confidence(points),
                points >= 60 ? Severity.Warning : Severity.Info,
                EvidenceList(
                    $"{usbRisk.Count} dispositivos USB/PnP con eventos repetidos",
                    strong > 0 ? $"{strong} sospechosos fuertes" : null,
                    usbRisk.FirstOrDefault()?.DeviceName),
                "USB flapping es compatible con microcortes, stutter percibido, cortes de audio, capturadora/cámara inestable o desconexiones de ratón/teclado.",
                new[] { "Probar otro puerto/cable", "Evitar hub intermedio", "Cruzar hora de eventos con stutter/audio/captura" },
                CounterEvidenceList(usbRisk.All(d => d.Count1h == 0) ? "sin ráfaga en la última hora" : null),
                "Probar el periférico sospechoso directo a placa, otro cable/puerto y repetir si el síntoma aparece.",
                "No confirma que el periférico sea culpable si los eventos no coinciden en hora con el síntoma."));
        }

        var overlayRisk = c.Gaming.OverlayRisk.Items.Where(i => i.Risk == "Sospechoso si coincide").ToList();
        if (overlayRisk.Count > 0)
        {
            var points = 30 + Math.Min(30, overlayRisk.Count * 8) + (c.GpuEventCount > 0 ? 12 : 0) + (c.BsodCount > 0 ? 8 : 0);
            suspects.Add(new ReasonedSuspect(
                "Overlay / herramienta gaming",
                Clamp(points),
                Confidence(points),
                points >= 60 ? Severity.Warning : Severity.Info,
                EvidenceList(
                    string.Join(", ", overlayRisk.Take(4).Select(i => i.Process)),
                    c.GpuEventCount > 0 ? $"{c.GpuEventCount} eventos GPU/driver" : null,
                    c.BsodCount > 0 ? $"{c.BsodCount} BSOD recientes" : null),
                "Overlays, herramientas de OC/monitorización, audio virtual y software gaming pueden coincidir con stutter, cierres o TDR si aparecen junto a eventos.",
                new[] { "Probar sin overlays", "Volver OC/undervolt a stock temporal", "Cruzar con hora del crash/stutter" },
                CounterEvidenceList(c.GpuEventCount == 0 ? "sin eventos GPU/driver agrupados" : null),
                "Probar sesión limpia sin overlays/RTSS/Afterburner/audio virtual extra si coincide con cierres o stutter.",
                "No significa que el overlay esté mal por existir; solo sube prioridad si coincide con el síntoma."));
        }

        var anticheats = c.Gaming.OverlayRisk.Items.Where(i => i.Category == "Anticheat").ToList();
        if (anticheats.Count >= 2)
        {
            var points = 35 + Math.Min(25, anticheats.Count * 8) + (c.BsodCount > 0 ? 10 : 0);
            suspects.Add(new ReasonedSuspect(
                "Conflicto/contexto anticheat",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                EvidenceList($"{anticheats.Count} anticheats detectados: {string.Join(", ", anticheats.Select(a => a.Process))}", c.BsodCount > 0 ? $"{c.BsodCount} BSOD recientes" : null),
                "Varios anticheats a bajo nivel pueden ser contexto útil para crashes raros de juegos, aunque no son malos por estar instalados/abiertos.",
                new[] { "Cruzar anticheat activo con juego afectado", "Reparar solo el anticheat del juego que falla", "Evitar cambios masivos" },
                CounterEvidenceList(c.BsodCount == 0 ? "sin BSOD recientes" : null),
                "Revisar el anticheat del juego afectado, no desinstalar cosas a ciegas.",
                "No confirma conflicto entre anticheats sin evento/crash correlacionado."));
        }

        if (c.Gaming.Throttling.State == "Revisar")
        {
            var points = 55 + (c.HasText("thermal", "power limit", "throttle") ? 10 : 0);
            suspects.Add(new ReasonedSuspect(
                "Throttling térmico/power",
                Clamp(points),
                Confidence(points),
                Severity.Warning,
                c.Gaming.Throttling.Evidence.Count == 0 ? EvidenceList(c.Gaming.Throttling.Message) : c.Gaming.Throttling.Evidence,
                "Las señales de temperatura/reloj/power son compatibles con bajadas de rendimiento bajo carga, pero una lectura en reposo no confirma throttling.",
                new[] { "Probar bajo carga controlada", "Revisar temperaturas durante juego", "Revisar perfil de energía solo si hay evidencia" },
                CounterEvidenceList(c.Gaming.Throttling.Limitations.Count > 0 ? string.Join("; ", c.Gaming.Throttling.Limitations) : null),
                "Registrar sensores jugando o con benchmark seguro para confirmar si baja frecuencia por temperatura/power.",
                "No se confirma throttling real sin sensor/flag bajo carga o reproducción del problema."));
        }

        if (c.GamingHardware.GpuHotspotDelta.Available &&
            c.GamingHardware.GpuHotspotDelta.Level is "Sospechoso" or "Fuerte sospecha" or "Muy sospechoso")
        {
            var delta = c.GamingHardware.GpuHotspotDelta.DeltaCelsius ?? 0;
            var points = c.GamingHardware.GpuHotspotDelta.Level switch
            {
                "Muy sospechoso" => 72,
                "Fuerte sospecha" => 62,
                _ => 48
            };
            suspects.Add(new ReasonedSuspect(
                "Delta GPU Core/Hotspot alto",
                Clamp(points),
                Confidence(points),
                points >= 60 ? Severity.Warning : Severity.Info,
                EvidenceList(
                    $"GPU Core {c.GamingHardware.GpuHotspotDelta.CoreTemperatureCelsius:0.0} C",
                    $"GPU Hotspot {c.GamingHardware.GpuHotspotDelta.HotspotTemperatureCelsius:0.0} C",
                    $"Delta {delta:0.0} C ({c.GamingHardware.GpuHotspotDelta.Level})"),
                c.GamingHardware.GpuHotspotDelta.Explanation,
                c.GamingHardware.GpuHotspotDelta.SuggestedActions,
                CounterEvidenceList(c.GpuTempLooksOk ? "temperatura media GPU actual correcta" : null),
                "Revisar temperaturas bajo carga y ventilación; si la gráfica es antigua, valorar mantenimiento térmico.",
                c.GamingHardware.GpuHotspotDelta.NotConfirmed));
        }

        var acceleratedApps = c.GamingHardware.HardwareAcceleration.Apps;
        var gpuAccelerationContext = acceleratedApps.Count > 0 &&
                                     (c.Advanced.Tdr.Count30d > 0 ||
                                      c.GpuEventCount > 0 ||
                                      c.HasText("nvlddmkm", "amdkmdag", "atikmdag", "display 4101"));
        if (gpuAccelerationContext)
        {
            var appNames = string.Join(", ", acceleratedApps.Take(5).Select(app => app.Process));
            var points = 38 + Math.Min(20, acceleratedApps.Count * 4) + (c.Advanced.Tdr.Count30d > 0 ? 12 : 0) + (c.GpuEventCount > 0 ? 10 : 0);
            suspects.Add(new ReasonedSuspect(
                "Conflicto GPU/overlay/aceleración hardware",
                Clamp(points),
                Confidence(points),
                points >= 60 ? Severity.Warning : Severity.Info,
                EvidenceList(
                    $"apps detectadas: {appNames}",
                    c.Advanced.Tdr.Count30d > 0 ? $"{c.Advanced.Tdr.Count30d} eventos TDR" : null,
                    c.GpuEventCount > 0 ? $"{c.GpuEventCount} eventos GPU/driver" : null),
                "Apps con aceleración gráfica pueden coincidir con microstutters, conflictos multi-monitor o captura si además hay eventos GPU/TDR.",
                c.GamingHardware.HardwareAcceleration.SuggestedActions,
                CounterEvidenceList(c.GpuEventCount == 0 ? "sin eventos GPU/driver agrupados" : null, c.Advanced.Tdr.Count30d == 0 ? "sin TDR agrupados" : null),
                "Probar una sesión sin overlays y desactivar aceleración hardware en Discord/navegador solo como descarte temporal.",
                c.GamingHardware.HardwareAcceleration.NotConfirmed));
        }

        if (c.Advanced.Tdr.Count30d > 0)
        {
            var points = 45 + Math.Min(25, c.Advanced.Tdr.Count30d * 8) + (c.Gaming.OverlayRisk.Items.Any(i => i.Risk != "Info") ? 10 : 0);
            suspects.Add(new ReasonedSuspect(
                "TDR / driver GPU reset",
                Clamp(points),
                Confidence(points),
                points >= 65 ? Severity.Warning : Severity.Info,
                EvidenceList($"{c.Advanced.Tdr.Count30d} eventos TDR/driver reset", c.Advanced.Tdr.LastSeen is not null ? $"último {c.Advanced.Tdr.LastSeen:yyyy-MM-dd HH:mm}" : null),
                "La pantalla negra de 1-2 segundos suele ser Windows reiniciando el driver gráfico porque la GPU/driver tardó demasiado en responder.",
                c.Advanced.Tdr.Actions,
                CounterEvidenceList(c.GpuTempLooksOk ? "temperatura GPU actual correcta" : null),
                "Revisar driver GPU, overlays/RTSS/Afterburner, OC/undervolt y temperaturas; rollback si empezó tras actualizar.",
                "No afirma GPU rota; puede ser driver, overlay, OC/undervolt, temperatura o carga puntual."));
        }

        if (c.Advanced.ResourceExhaustion.Count30d > 0)
        {
            var points = 35 + Math.Min(30, c.Advanced.ResourceExhaustion.Count30d * 10) + (c.Network.Health.Score < 75 ? 0 : 0);
            suspects.Add(new ReasonedSuspect(
                "Resource Exhaustion / memoria virtual",
                Clamp(points),
                Confidence(points),
                SeverityFor(points),
                c.Advanced.ResourceExhaustion.Evidence.Count == 0 ? EvidenceList($"{c.Advanced.ResourceExhaustion.Count30d} eventos OOM") : c.Advanced.ResourceExhaustion.Evidence,
                "Windows ha cerrado o limitado programas porque se quedó sin RAM o archivo de paginación suficiente.",
                c.Advanced.ResourceExhaustion.Actions,
                CounterEvidenceList(c.Codes.Contains("ISSUE_RAM_OK") ? "RAM configurada sin alerta clara" : null),
                "Revisar RAM usada, Chrome/launchers/OBS/Discord, paginación y espacio libre en C:.",
                "No confirma RAM defectuosa; puede ser falta de memoria, paginación o apps pesadas."));
        }

        if (c.Advanced.SystemFileCrashes.State == "Revisar")
        {
            var points = 50 + Math.Min(20, c.Advanced.SystemFileCrashes.TotalCrashes * 3);
            suspects.Add(new ReasonedSuspect(
                "Windows/runtime degradado o corrupción",
                Clamp(points),
                Confidence(points),
                Severity.Warning,
                EvidenceList($"{c.Advanced.SystemFileCrashes.DistinctApps} apps distintas", $"{c.Advanced.SystemFileCrashes.TotalCrashes} crashes", string.Join(", ", c.Advanced.SystemFileCrashes.Modules)),
                "Muchas apps distintas fallando en ntdll/kernelbase/kernel32/ucrtbase es compatible con runtime roto, update problemática, corrupción o RAM inestable.",
                c.Advanced.SystemFileCrashes.Actions,
                CounterEvidenceList(c.BsodCount == 0 ? "sin BSOD recientes" : null),
                "Ejecutar manualmente SFC/DISM y revisar Windows Update; Chodiag no lo ejecuta automáticamente.",
                "No confirma corrupción del sistema sin ejecutar herramientas manuales y descartar RAM/drivers."));
        }

        if (c.Advanced.ProcessorPowerLimits.Count30d > 0)
        {
            var points = 50 + Math.Min(25, c.Advanced.ProcessorPowerLimits.Count30d * 8);
            suspects.Add(new ReasonedSuspect(
                "CPU limitada por firmware/energía",
                Clamp(points),
                Confidence(points),
                Severity.Warning,
                EvidenceList($"{c.Advanced.ProcessorPowerLimits.Count30d} eventos Kernel-Processor-Power 37"),
                "El procesador ha sido limitado por firmware/energía/temperatura. Compatible con bajones de FPS tras un rato jugando.",
                c.Advanced.ProcessorPowerLimits.Actions,
                CounterEvidenceList(c.Codes.Contains("ISSUE_CPU_TEMP_MISSING") ? "temperatura CPU no disponible" : null),
                "Revisar temperaturas CPU, plan de energía y alimentación; portátil con cargador original/modo rendimiento.",
                "No confirma causa sin temperaturas y contexto de carga."));
        }

        var refreshIssue = c.Advanced.MonitorRefresh.Findings.FirstOrDefault(f => f.State == "Revisar");
        if (refreshIssue is not null)
        {
            suspects.Add(new ReasonedSuspect(
                "Monitor rápido configurado a 60 Hz",
                58,
                "Media",
                Severity.Warning,
                EvidenceList($"{refreshIssue.Monitor}: actual {refreshIssue.CurrentRefreshHz} Hz, máximo detectado {refreshIssue.MaxDetectedRefreshHz} Hz"),
                "Si el monitor principal soporta 120/144/165/240 Hz y Windows está a 60 Hz, la experiencia gaming se nota peor aunque el PC vaya bien.",
                new[] { refreshIssue.Action },
                CounterEvidenceList("no explica BSOD ni apagones"),
                refreshIssue.Action,
                "No confirma stutter técnico; puede ser simplemente configuración de pantalla."));
        }

        if (c.Network.Bufferbloat.Executed && c.Network.Bufferbloat.DeltaMs is > 20)
        {
            var points = c.Network.Bufferbloat.DeltaMs > 60 ? 65 : 45;
            suspects.Add(new ReasonedSuspect(
                "Bufferbloat / ping bajo carga",
                Clamp(points),
                Confidence(points),
                points >= 60 ? Severity.Warning : Severity.Info,
                EvidenceList($"base {c.Network.Bufferbloat.BaseLatencyMs:0.0} ms", $"bajo carga {c.Network.Bufferbloat.LoadedLatencyMs:0.0} ms", $"+{c.Network.Bufferbloat.DeltaMs:0.0} ms"),
                "Puedes tener muchos Mbps y aun así pegar saltos si el router acumula cola cuando hay tráfico.",
                c.Network.Bufferbloat.Recommendations,
                CounterEvidenceList(c.Network.PacketLossPercent == 0 ? "0% packet loss en esta prueba" : null),
                "Probar cable, evitar saturar subida y revisar QoS/SQM si sabes configurarlo.",
                "No confirma router/ISP malo con una sola medición."));
        }

        foreach (var finding in c.Support.Findings.Where(f => f.Severity is "Urgente" or "Revisar").Take(5))
        {
            var points = finding.Severity == "Urgente" ? 70 : 52;
            suspects.Add(new ReasonedSuspect(
                finding.Title,
                Clamp(points),
                Confidence(points),
                finding.Severity == "Urgente" ? Severity.Warning : Severity.Info,
                finding.Evidence.Count == 0 ? EvidenceList(finding.Category) : finding.Evidence,
                finding.Explanation,
                finding.SuggestedActions,
                CounterEvidenceList(finding.NotConfirmed),
                finding.SuggestedActions.FirstOrDefault() ?? "Revisar manualmente con cuidado.",
                finding.NotConfirmed));
        }

        return suspects
            .GroupBy(s => s.Title, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(s => s.ConfidencePercent).First())
            .OrderByDescending(s => s.ConfidencePercent)
            .ThenByDescending(s => s.Severity)
            .Take(8)
            .ToList();
    }
}
