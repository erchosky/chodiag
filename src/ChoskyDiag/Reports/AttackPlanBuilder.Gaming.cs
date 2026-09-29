using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

/// <summary>Pasos de red, streaming, gaming y periféricos.</summary>
public sealed partial class AttackPlanBuilder
{
    private static void AddNetworkStreamingSteps(List<AttackPlanStep> steps, DiagnosticResult result)
    {
        var network = result.Snapshot.Network;
        var suspiciousLink = network.Adapters.FirstOrDefault(adapter => adapter.LinkSpeedSuspicious);
        if (suspiciousLink is not null)
        {
            steps.Add(new AttackPlanStep(
                "Descartar cable/puerto Ethernet a 100 Mbps",
                "Un enlace Ethernet negociado a 100 Mbps puede limitar descargas, streaming local, copias en red y estabilidad si el equipo debería enlazar a 1Gbps o más.",
                $"{suspiciousLink.Name}: velocidad actual {FormatLinkSpeed(suspiciousLink.SpeedBitsPerSecond)}, capacidad inferida {FormatLinkSpeed(suspiciousLink.SupportedSpeedBitsPerSecond)}. {suspiciousLink.LinkSpeedDiagnosis}",
                "Probar cable y puerto antes de sospechar de la tarjeta de red.",
                "Muy bajo; pruebas físicas reversibles y comprobaciones manuales.",
                "Alta",
                "No confirma que la tarjeta de red esté rota.",
                18,
                SignalDetected: "Ethernet negociado a 100 Mbps",
                HumanTranslation: "El PC está conectado por cable, pero Windows negoció solo 100 Mbps. Si tu router/switch y tarjeta soportan 1Gbps o más, esto suele apuntar a cable Ethernet dañado, puerto malo, switch limitado o mala negociación.",
                WhatToTry: new[]
                {
                    "Cambiar cable Ethernet.",
                    "Probar otro puerto del router/switch.",
                    "Revisar si el switch/router es Gigabit.",
                    "Reiniciar router/switch.",
                    "Revisar propiedades del adaptador solo como comprobación manual."
                },
                ExpectedIfImproves: "Si al cambiar cable/puerto negocia 1Gbps o más, el cable, puerto, switch o negociación anterior ganan prioridad.",
                IfNoChange: "Si sigue a 100 Mbps, comprobar si el router/switch es realmente Gigabit y revisar propiedades del adaptador; después mirar tarjeta/driver solo con más evidencia.",
                Hypothesis: "Cable Ethernet, puerto, switch limitado o mala negociación."));
        }

        if (network.PacketLossPercent > 0 || network.JitterMs >= 15 || network.Health.Score < 75)
        {
            steps.Add(new AttackPlanStep(
                "Probar red con cable y repetir medición",
                "Pérdida de paquetes y jitter son compatibles con desync, rubberbanding, cortes de Discord o streaming inestable.",
                $"Network Score {network.Health.Score}/100, loss {network.PacketLossPercent:0.0}%, jitter {network.JitterMs:0.0} ms.",
                "Comparar ping gateway vs 1.1.1.1/8.8.8.8 y probar Ethernet si estabas en WiFi.",
                "Bajo.",
                network.Health.Score < 50 ? "Alta" : "Media",
                "Una sola medición no confirma ISP/router malo.",
                50,
                SignalDetected: "Packet loss / jitter / Network Score bajo",
                HumanTranslation: "La red puede provocar desync, rubberbanding, cortes de Discord o streaming aunque el PC esté bien.",
                WhatToTry: new[]
                {
                    "Probar cable Ethernet si el problema es gaming/streaming.",
                    "Comparar ping al gateway con ping a 1.1.1.1/8.8.8.8.",
                    "Revisar si el ping sube mientras hay descargas o subidas.",
                    "Si DNS va lento, probar DNS solo como prueba manual; Chodiag no lo cambia."
                },
                ExpectedIfImproves: "Si por cable mejora, WiFi/router/interferencias ganan prioridad.",
                IfNoChange: "Si no cambia, mirar ISP/router/bufferbloat o descartar red y volver a GPU/RAM/streaming.",
                Hypothesis: "Problema de estabilidad de red, no necesariamente de velocidad bruta."));
        }

        if (result.StreamingHealth.GeneralScore is > 0 and < 70)
        {
            steps.Add(new AttackPlanStep(
                "Usar perfil streaming seguro antes de subir calidad",
                "Streaming Health es estimación basada en hardware/red/dispositivos; OBS real puede cambiarlo.",
                $"Streaming Score {result.StreamingHealth.GeneralScore}/100. Perfil recomendado: {result.StreamingHealth.RecommendedSetup.Resolution}.",
                "Probar perfil recomendado, revisar encoder y repetir con escena/juego real antes de 1440p/4K.",
                "Bajo.",
                "Media",
                "No confirma capacidad real sin logs de OBS ni prueba de emisión.",
                65,
                SignalDetected: "Streaming Health bajo",
                HumanTranslation: "La configuración puede ser demasiado agresiva para el conjunto hardware/red/escena actual.",
                WhatToTry: new[]
                {
                    "Probar el perfil recomendado antes de subir resolución/bitrate.",
                    "Usar encoder recomendado y repetir con escena/juego real.",
                    "Si hay cortes, separar si vienen de upload, encoder, RAM, GPU o dispositivos."
                },
                ExpectedIfImproves: "Si el perfil seguro estabiliza el directo, la calidad anterior era demasiado exigente.",
                IfNoChange: "Si no cambia, revisar logs de OBS/Streamlabs, red bajo carga, GPU/TDR y dispositivos de captura/audio.",
                Hypothesis: "Perfil de streaming demasiado exigente o cuello de botella durante juego + directo."));
        }
    }

    private static void AddGamingDiagnosticsSteps(List<AttackPlanStep> steps, DiagnosticSnapshot snapshot)
    {
        var usb = snapshot.GamingDiagnostics.UsbFlapping.Devices
            .Where(device => device.Risk is "Sospechoso fuerte" or "Revisar")
            .OrderByDescending(device => device.Risk == "Sospechoso fuerte")
            .ThenByDescending(device => device.Count24h)
            .FirstOrDefault();
        if (usb is not null)
        {
            steps.Add(new AttackPlanStep(
                "Descartar microcortes USB/periféricos",
                "USB flapping puede sentirse como stutter, cortes de audio, cámara/capturadora inestable o ratón/teclado desconectándose.",
                $"{usb.DeviceName}: {usb.Count1h} eventos 1h, {usb.Count24h} eventos 24h, {usb.Count7d} eventos 7d. Riesgo: {usb.Risk}.",
                "Probar otro puerto/cable, conectar directo a placa sin hub y cruzar hora del evento con el síntoma.",
                "Bajo; prueba física reversible.",
                usb.Risk == "Sospechoso fuerte" ? "Alta" : "Media",
                "No confirma que el periférico sea la causa si no coincide con el momento del fallo.",
                22,
                SignalDetected: "USB flapping / Kernel-PnP repetido",
                HumanTranslation: "Un periférico reconectándose puede sentirse como stutter, cortes de audio, cámara/capturadora inestable o ratón/teclado que falla.",
                WhatToTry: new[]
                {
                    "Cambiar cable.",
                    "Cambiar puerto.",
                    "Evitar hub intermedio.",
                    "Separar capturadora/cámara/audio USB en otro controlador si es posible.",
                    "Probar sin el dispositivo sospechoso."
                },
                ExpectedIfImproves: "Si al cambiar cable/puerto desaparecen cortes, ese dispositivo/cable/puerto gana prioridad.",
                IfNoChange: "Si no cambia, bajar prioridad USB y mirar GPU/driver, red, OBS/audio o fuente según síntomas.",
                Hypothesis: "Periférico, cable, hub o controlador USB generando microcortes."));
        }

        var overlay = snapshot.GamingDiagnostics.OverlayRisk.Items.FirstOrDefault(item => item.Risk == "Sospechoso si coincide");
        if (overlay is not null)
        {
            steps.Add(new AttackPlanStep(
                "Probar sesión limpia sin overlays/herramientas gaming",
                "Overlays, OC/monitorización, audio virtual y anticheats son sospechosos habituales solo si coinciden con crashes, stutter o eventos GPU.",
                $"{overlay.Process}: {overlay.Trigger}",
                "Hacer una prueba puntual sin overlays/RTSS/Afterburner/audio virtual extra. No desinstalar ni cerrar cosas a ciegas.",
                "Bajo si es una prueba temporal; medio si se desinstala sin necesidad.",
                "Media",
                "No significa que el overlay esté mal por existir.",
                38,
                SignalDetected: "Overlay / OC tool / audio virtual / anticheat activo",
                HumanTranslation: "Estas apps pueden engancharse al render, captura, audio o driver. Solo importan si coinciden con crashes, TDR o stutter.",
                WhatToTry: new[]
                {
                    "Probar una sesión limpia sin overlays.",
                    "Cerrar RTSS/MSI Afterburner temporalmente si hay TDR/stutter.",
                    "Desactivar overlay de Discord/GeForce/Xbox solo como descarte.",
                    "No desinstalar todo a ciegas."
                },
                ExpectedIfImproves: "Si mejora sin overlays, reactivar uno a uno para aislar el culpable.",
                IfNoChange: "Si no cambia, los overlays bajan prioridad y conviene mirar driver GPU, RAM/XMP o red.",
                Hypothesis: "Conflicto de overlay/captura/monitorización con juego o driver."));
        }

        if (snapshot.GamingDiagnostics.Throttling.State == "Revisar")
        {
            steps.Add(new AttackPlanStep(
                "Confirmar throttling bajo carga",
                "Los sensores actuales muestran indicios compatibles con limitación térmica/power.",
                string.Join("; ", snapshot.GamingDiagnostics.Throttling.Evidence),
                "Repetir con el juego/prueba donde ocurre el bajón y observar temperaturas/relojes. No cambiar hardware sin confirmar.",
                "Bajo si solo se observa/monitoriza.",
                "Media",
                "Una lectura puntual en reposo no confirma throttling real.",
                32,
                SignalDetected: "Temperatura/reloj/power compatible con throttling",
                HumanTranslation: "El rendimiento puede caer si CPU/GPU limita frecuencia por temperatura o energía, pero hace falta verlo bajo carga real.",
                WhatToTry: new[]
                {
                    "Repetir durante el juego o prueba donde ocurre el bajón.",
                    "Observar temperatura, reloj, carga y hotspot.",
                    "No cambiar hardware ni BIOS sin confirmar patrón bajo carga."
                },
                ExpectedIfImproves: "Si al mejorar ventilación/carga baja el stutter, térmica/power gana prioridad.",
                IfNoChange: "Si sensores no muestran caída bajo carga, mirar driver, RAM/XMP, storage o red.",
                Hypothesis: "Limitación térmica o energética bajo carga."));
        }
    }

    private static void AddGamingHardwareSteps(List<AttackPlanStep> steps, DiagnosticSnapshot snapshot)
    {
        var hardware = snapshot.GamingHardware;
        if (hardware.GpuHotspotDelta.Available &&
            hardware.GpuHotspotDelta.Level is "Sospechoso" or "Fuerte sospecha" or "Muy sospechoso")
        {
            steps.Add(new AttackPlanStep(
                "Revisar delta GPU Core/Hotspot",
                hardware.GpuHotspotDelta.Explanation,
                $"Core {hardware.GpuHotspotDelta.CoreTemperatureCelsius:0.0} C, hotspot {hardware.GpuHotspotDelta.HotspotTemperatureCelsius:0.0} C, delta {hardware.GpuHotspotDelta.DeltaCelsius:0.0} C ({hardware.GpuHotspotDelta.Level}).",
                string.Join(" ", hardware.GpuHotspotDelta.SuggestedActions),
                "Bajo si solo se observa; medio si se desmonta la GPU sin experiencia.",
                hardware.GpuHotspotDelta.Level == "Muy sospechoso" ? "Alta" : "Media",
                hardware.GpuHotspotDelta.NotConfirmed,
                hardware.GpuHotspotDelta.Level == "Muy sospechoso" ? 22 : 34,
                SignalDetected: "GPU Core / GPU Hotspot / Delta térmico",
                HumanTranslation: "Delta alto entre temperatura media de la GPU y punto caliente. Compatible con pasta térmica degradada, pump-out o contacto irregular.",
                WhatToTry: new[]
                {
                    "Validar bajo carga real, no solo en reposo.",
                    "Revisar ventilación y polvo.",
                    "Si se repite con delta alto, considerar mantenimiento térmico.",
                    "No asumir GPU rota solo por esta lectura."
                },
                ExpectedIfImproves: "Si el delta baja tras mejorar ventilación o mantenimiento, la vía térmica gana prioridad.",
                IfNoChange: "Si el delta sigue alto bajo carga, seguir investigando contacto térmico; si no hay síntomas, mantener como vigilancia.",
                Hypothesis: "Hotspot localizado o contacto térmico irregular."));
        }

        if (hardware.HardwareAcceleration.State == "Contexto relevante" && hardware.HardwareAcceleration.Apps.Count > 0)
        {
            steps.Add(new AttackPlanStep(
                "Descartar aceleración hardware/overlays",
                hardware.HardwareAcceleration.Explanation,
                string.Join(", ", hardware.HardwareAcceleration.Apps.Take(6).Select(app => $"{app.Process} ({app.Category})")),
                string.Join(" ", hardware.HardwareAcceleration.SuggestedActions),
                "Bajo si es una prueba temporal y reversible.",
                "Media",
                hardware.HardwareAcceleration.NotConfirmed,
                36,
                SignalDetected: "Discord/Chrome/Edge/Opera/Brave/OBS/Streamlabs + contexto GPU/TDR/multi-monitor",
                HumanTranslation: "Apps con aceleración gráfica pueden coincidir con stutter, captura o pantallazos negros si además hay eventos GPU/TDR.",
                WhatToTry: new[]
                {
                    "Probar sin Discord/navegador reproduciendo vídeo o stream en segundo plano.",
                    "Desactivar aceleración hardware temporalmente para descartar.",
                    "Cerrar overlays innecesarios durante una sesión de prueba.",
                    "No afirmar que Chrome/Discord sean culpables solo por estar abiertos."
                },
                ExpectedIfImproves: "Si mejora sin esas apps/aceleración, reactivar una a una para aislar.",
                IfNoChange: "Si no cambia, bajar prioridad de aceleración hardware y mirar driver GPU, RAM/XMP, red o storage.",
                Hypothesis: "Conflicto de aceleración/captura/overlay en contexto gráfico."));
        }

        if (hardware.UsbTopology.Warnings.Count > 0)
        {
            steps.Add(new AttackPlanStep(
                "Probar USB en otro puerto/controlador si hay cortes",
                "Varios dispositivos de alto tráfico comparten controlador USB.",
                string.Join("; ", hardware.UsbTopology.Warnings.Take(4)),
                "Si hay cortes de audio, vídeo, capturadora o ratón, probar diferentes puertos/controladores y evitar hubs para esos dispositivos.",
                "Bajo; solo cambia conexión física si el usuario decide probar.",
                "Baja",
                "No marca fallo crítico ni confirma problema USB sin síntomas.",
                70,
                SignalDetected: "USB topology / dispositivos de alto tráfico compartiendo controlador",
                HumanTranslation: "Varios dispositivos de alto tráfico comparten controlador USB. No es crítico; solo importa si hay cortes de audio, vídeo, capturadora o ratón.",
                WhatToTry: new[]
                {
                    "Repartir capturadora, cámara, audio USB y ratón en otros puertos si es posible.",
                    "Evitar hubs para dispositivos sensibles.",
                    "Probar solo si hay síntoma real; no cambiar por cambiar."
                },
                ExpectedIfImproves: "Si al repartir puertos desaparecen cortes, la topología USB era contexto relevante.",
                IfNoChange: "Si no cambia, dejar USB como contexto y mirar driver, red, OBS/audio o dispositivo concreto.",
                Hypothesis: "Saturación o convivencia incómoda de periféricos USB sensibles."));
        }
    }
}
