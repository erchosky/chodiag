using System.Text;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;


namespace ChoskyDiag.Reports;

public sealed partial class HtmlExporter
{
    private static void AppendGamingDiagnosticsPremium(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        var gaming = snapshot.GamingDiagnostics;
        sb.AppendLine("<section><h2>USB / Periféricos inestables</h2>");
        sb.AppendLine($"<p class=\"section-note\">{H(gaming.UsbFlapping.Message)}</p>");
        sb.AppendLine("<table><tr><th>Dispositivo</th><th>Tipo</th><th>1h</th><th>24h</th><th>7d</th><th>Riesgo</th><th>Impacto posible</th><th>Qué probar</th></tr>");
        if (gaming.UsbFlapping.Devices.Count == 0)
        {
            EmptyRow(sb, 8, "No hay reconexiones USB/PnP repetidas con las fuentes disponibles.");
        }
        foreach (var device in gaming.UsbFlapping.Devices.Take(12))
        {
            sb.AppendLine($"<tr><td>{H(device.DeviceName)}</td><td>{H(device.DeviceType)}</td><td>{device.Count1h}</td><td>{device.Count24h}</td><td>{device.Count7d}</td><td>{H(device.Risk)}</td><td>{H(device.PossibleImpact)}</td><td>{H(device.SuggestedTest)}</td></tr>");
        }
        sb.AppendLine("</table></section>");

        sb.AppendLine("<section><h2>Overlay & Gaming Risk Radar</h2>");
        sb.AppendLine($"<p class=\"section-note\">{H(gaming.OverlayRisk.Message)}</p>");
        sb.AppendLine("<table><tr><th>Proceso</th><th>Categoría</th><th>RAM</th><th>Riesgo</th><th>Por qué importa</th><th>Disparador</th></tr>");
        if (gaming.OverlayRisk.Items.Count == 0)
        {
            EmptyRow(sb, 6, "No hay overlays/anticheats/herramientas gaming destacadas en procesos actuales.");
        }
        foreach (var item in gaming.OverlayRisk.Items.Take(16))
        {
            sb.AppendLine($"<tr><td>{H(item.Process)}</td><td>{H(item.Category)}</td><td>{FormatMb(item.WorkingSetBytes)} MB</td><td>{H(item.Risk)}</td><td>{H(item.WhyItMatters)}</td><td>{H(item.Trigger)}</td></tr>");
        }
        sb.AppendLine("</table><div class=\"card\"><p>Esto no significa que esté mal. Son sospechosos habituales si el juego se cierra, hay stutter o Discord/OBS se corta.</p></div></section>");

        sb.AppendLine("<section><h2>Throttling / Rendimiento bajo carga</h2><section class=\"grid\">");
        Card(sb, "Estado", gaming.Throttling.State);
        Card(sb, "CPU temp", FormatSensor(gaming.Throttling.CpuTemperatureCelsius, "C"));
        Card(sb, "CPU clock", FormatSensor(gaming.Throttling.CpuClockMhz, "MHz"));
        Card(sb, "GPU temp", FormatSensor(gaming.Throttling.GpuTemperatureCelsius, "C"));
        Card(sb, "GPU hotspot", FormatSensor(gaming.Throttling.GpuHotspotCelsius, "C"));
        Card(sb, "GPU load", FormatSensor(gaming.Throttling.GpuLoadPercent, "%"));
        sb.AppendLine("</section>");
        sb.AppendLine($"<div class=\"card\"><p>{H(gaming.Throttling.Message)}</p>");
        if (gaming.Throttling.Evidence.Count > 0)
        {
            sb.AppendLine("<strong>Evidencia</strong><ul>");
            foreach (var item in gaming.Throttling.Evidence)
            {
                sb.AppendLine($"<li>{H(item)}</li>");
            }
            sb.AppendLine("</ul>");
        }
        if (gaming.Throttling.Limitations.Count > 0)
        {
            sb.AppendLine("<strong>Limitaciones</strong><ul>");
            foreach (var item in gaming.Throttling.Limitations)
            {
                sb.AppendLine($"<li>{H(item)}</li>");
            }
            sb.AppendLine("</ul>");
        }
        sb.AppendLine("</div>");
    }

    private static void AppendGamingHardwareIntelligencePremium(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        var hardware = snapshot.GamingHardware;
        sb.AppendLine("<section><h2>Inteligencia gaming/hardware</h2>");
        sb.AppendLine("<section class=\"grid\">");
        Card(sb, "GPU Core", hardware.GpuHotspotDelta.CoreTemperatureCelsius is null ? "N/D" : $"{hardware.GpuHotspotDelta.CoreTemperatureCelsius:0.0} C");
        Card(sb, "GPU Hotspot", hardware.GpuHotspotDelta.HotspotTemperatureCelsius is null ? "N/D" : $"{hardware.GpuHotspotDelta.HotspotTemperatureCelsius:0.0} C");
        Card(sb, "Delta", hardware.GpuHotspotDelta.DeltaCelsius is null ? "N/D" : $"{hardware.GpuHotspotDelta.DeltaCelsius:0.0} C");
        Card(sb, "Nivel", hardware.GpuHotspotDelta.Level);
        Card(sb, "Apps aceleradas", hardware.HardwareAcceleration.Apps.Count.ToString());
        Card(sb, "Controladores USB", hardware.UsbTopology.Controllers.Count.ToString());
        sb.AppendLine("</section>");

        sb.AppendLine($"<div class=\"card\"><strong>GPU Core vs Hotspot</strong><p>{H(hardware.GpuHotspotDelta.Explanation)}</p>");
        if (hardware.GpuHotspotDelta.PossibleCauses.Count > 0)
        {
            sb.AppendLine($"<p class=\"small\"><b>Compatible con:</b> {H(string.Join(", ", hardware.GpuHotspotDelta.PossibleCauses))}</p>");
        }
        sb.AppendLine($"<p class=\"small\"><b>No confirma:</b> {H(hardware.GpuHotspotDelta.NotConfirmed)}</p></div>");

        sb.AppendLine("<h3>Aceleración gráfica y aplicaciones en segundo plano</h3>");
        sb.AppendLine($"<p class=\"section-note\">{H(hardware.HardwareAcceleration.Explanation)}</p>");
        sb.AppendLine("<table><tr><th>Proceso</th><th>Categoría</th><th>Instancias</th><th>RAM</th><th>Por qué importa</th></tr>");
        if (hardware.HardwareAcceleration.Apps.Count == 0)
        {
            EmptyRow(sb, 5, "No hay apps típicas de aceleración gráfica en los procesos destacados.");
        }
        foreach (var app in hardware.HardwareAcceleration.Apps.Take(8))
        {
            sb.AppendLine($"<tr><td>{H(app.Process)}</td><td>{H(app.Category)}</td><td>{app.ProcessCount}</td><td>{FormatMb(app.WorkingSetBytes)} MB</td><td>{H(app.WhyItMatters)}</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Topología USB simplificada</h3>");
        sb.AppendLine($"<p class=\"section-note\">{H(hardware.UsbTopology.Message)}</p>");
        if (hardware.UsbTopology.Warnings.Count > 0)
        {
            sb.AppendLine("<div class=\"card\"><strong>Contexto USB</strong><ul>");
            foreach (var warning in hardware.UsbTopology.Warnings.Take(4))
            {
                sb.AppendLine($"<li>{H(warning)}</li>");
            }
            sb.AppendLine("</ul><p class=\"small\">No modifica el score. Solo ayuda si hay cortes de audio, vídeo, capturadora o ratón.</p></div>");
        }
        sb.AppendLine("<table><tr><th>Controlador</th><th>Dispositivos</th><th>Alto tráfico</th><th>Resumen</th></tr>");
        if (hardware.UsbTopology.Controllers.Count == 0)
        {
            EmptyRow(sb, 4, "Topología USB no disponible con las fuentes actuales.");
        }
        foreach (var controller in hardware.UsbTopology.Controllers.Take(8))
        {
            var devices = string.Join("<br>", controller.Devices.Take(8).Select(device => $"{H(device.Category)}: {H(device.Name)}"));
            sb.AppendLine($"<tr><td>{H(controller.Controller)}</td><td>{controller.DeviceCount}</td><td>{controller.HighTrafficDeviceCount}</td><td>{devices}</td></tr>");
        }
        sb.AppendLine("</table></section>");
    }

    private static void AppendAdvancedDiagnosticsPremium(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        var advanced = snapshot.AdvancedDiagnostics;
        sb.AppendLine("<section><h2>Diagnóstico avanzado Windows/gaming</h2><section class=\"grid\">");
        Card(sb, "TDR / GPU reset", $"{advanced.Tdr.Count30d} eventos");
        Card(sb, "Resource Exhaustion", $"{advanced.ResourceExhaustion.Count30d} eventos");
        Card(sb, "Correlaciones", advanced.CrashCorrelations.Items.Count.ToString());
        Card(sb, "Uptime", advanced.Uptime.Uptime is null ? "N/D" : $"{advanced.Uptime.Uptime.Value.Days} días");
        Card(sb, "CPU power limit", $"{advanced.ProcessorPowerLimits.Count30d} eventos");
        Card(sb, "Bufferbloat", snapshot.Network.Bufferbloat.Executed ? snapshot.Network.Bufferbloat.State : "No ejecutado");
        sb.AppendLine("</section>");

        sb.AppendLine("<section class=\"twocol\">");
        sb.AppendLine($"<div class=\"card\"><strong>TDR / Pantallazos negros</strong><p>{H(advanced.Tdr.Explanation)}</p>");
        foreach (var item in advanced.Tdr.Evidence.Take(6)) sb.AppendLine($"<span class=\"pill\">{H(item)}</span>");
        sb.AppendLine("</div>");

        sb.AppendLine($"<div class=\"card\"><strong>Resource Exhaustion / OOM</strong><p>{H(advanced.ResourceExhaustion.Explanation)}</p>");
        foreach (var item in advanced.ResourceExhaustion.Evidence.Take(6)) sb.AppendLine($"<span class=\"pill\">{H(item)}</span>");
        sb.AppendLine("</div>");

        sb.AppendLine($"<div class=\"card\"><strong>Fast Startup / Uptime fantasma</strong><p>{H(advanced.Uptime.Explanation)}</p><p class=\"small\">{H(advanced.Uptime.Action)}</p></div>");
        sb.AppendLine($"<div class=\"card\"><strong>Kernel-Processor-Power 37</strong><p>{H(advanced.ProcessorPowerLimits.Explanation)}</p></div>");
        sb.AppendLine($"<div class=\"card\"><strong>Módulos base Windows</strong><p>{H(advanced.SystemFileCrashes.Explanation)}</p><p class=\"small\">Apps: {advanced.SystemFileCrashes.DistinctApps}; crashes: {advanced.SystemFileCrashes.TotalCrashes}; módulos: {H(string.Join(", ", advanced.SystemFileCrashes.Modules))}</p></div>");
        sb.AppendLine($"<div class=\"card\"><strong>Bufferbloat / ping bajo carga</strong><p>{H(snapshot.Network.Bufferbloat.Message)}</p><p class=\"small\">Base: {FormatNullable(snapshot.Network.Bufferbloat.BaseLatencyMs)} ms · Carga: {FormatNullable(snapshot.Network.Bufferbloat.LoadedLatencyMs)} ms · Delta: {FormatNullable(snapshot.Network.Bufferbloat.DeltaMs)} ms · Jitter carga: {FormatNullable(snapshot.Network.Bufferbloat.LoadedJitterMs)} ms</p></div>");
        sb.AppendLine("</section>");

        sb.AppendLine("<h3>Correlaciones de crashes</h3>");
        sb.AppendLine("<table><tr><th>App</th><th>Crash</th><th>Evento cercano</th><th>Diferencia</th><th>Ventana</th><th>Confianza</th><th>Lectura</th><th>Qué probar</th></tr>");
        if (advanced.CrashCorrelations.Items.Count == 0)
        {
            EmptyRow(sb, 8, "No hay correlaciones temporales claras entre crashes y eventos cercanos.");
        }
        foreach (var item in advanced.CrashCorrelations.Items.Take(12))
        {
            sb.AppendLine($"<tr><td>{H(item.App)}</td><td>{FormatDate(item.CrashTime)}</td><td>{H(item.NearbyEvent)}<br>{FormatDate(item.EventTime)}</td><td>{FormatNullable(item.DeltaSeconds)} s</td><td>{H(item.Window)}</td><td>{H(item.Confidence)}</td><td>{H(item.Explanation)}</td><td>{H(item.SuggestedTest)}</td></tr>");
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>Casos reales extra de soporte</h3>");
        sb.AppendLine("<table><tr><th>Caso</th><th>Categoría</th><th>Prioridad</th><th>Lectura</th><th>Evidencia</th><th>Acción sugerida</th><th>No confirma</th></tr>");
        if (snapshot.SupportCases.Findings.Count == 0)
        {
            EmptyRow(sb, 7, "No hay casos extra destacados con las reglas actuales.");
        }
        foreach (var finding in snapshot.SupportCases.Findings.Take(12))
        {
            sb.AppendLine($"<tr><td>{H(finding.Title)}</td><td>{H(finding.Category)}</td><td>{H(finding.Severity)}</td><td>{H(finding.Explanation)}</td><td>{H(string.Join("; ", finding.Evidence.Take(4)))}</td><td>{H(string.Join("; ", finding.SuggestedActions.Take(3)))}</td><td>{H(finding.NotConfirmed)}</td></tr>");
        }
        sb.AppendLine("</table>");

        if (snapshot.SupportCases.GamesOnHdd.Count > 0)
        {
            sb.AppendLine("<h3>Juegos en HDD detectados</h3>");
            sb.AppendLine("<table><tr><th>Ruta</th><th>Disco</th><th>Medio</th><th>Tamaño</th><th>Recomendación</th></tr>");
            foreach (var item in snapshot.SupportCases.GamesOnHdd.Take(12))
            {
                sb.AppendLine($"<tr><td><code>{H(item.Path)}</code></td><td>{H(item.Drive)}</td><td>{H(item.MediaType)}</td><td>{FormatGb(item.SizeBytes)} GB</td><td>{H(item.Recommendation)}</td></tr>");
            }
            sb.AppendLine("</table>");
        }

        sb.AppendLine("<h3>Pantallas</h3>");
        sb.AppendLine("<table><tr><th>Monitor</th><th>Rol</th><th>Resolución</th><th>Hz actual</th><th>Máximo detectado</th><th>Estado</th><th>Diagnóstico</th><th>Acción</th></tr>");
        if (advanced.MonitorRefresh.Findings.Count == 0) EmptyRow(sb, 8, "No hay pantallas disponibles.");
        foreach (var item in advanced.MonitorRefresh.Findings)
        {
            sb.AppendLine($"<tr><td>{H(item.Monitor)}</td><td>{(item.IsPrimary ? "Principal" : "Secundario")}</td><td>{H(item.Resolution)}</td><td>{item.CurrentRefreshHz?.ToString() ?? "N/D"}</td><td>{item.MaxDetectedRefreshHz?.ToString() ?? "N/D"}</td><td>{H(item.State)}</td><td>{H(item.Diagnosis)}</td><td>{H(item.Action)}</td></tr>");
        }
        sb.AppendLine("</table></section>");
    }

    private static void AppendStreamingHealth(StringBuilder sb, StreamingHealthReport streaming)
    {
        sb.AppendLine("<h2>STREAMING HEALTH</h2>");
        sb.AppendLine("<section class=\"hero\">");
        sb.AppendLine($"<div class=\"gauge\" style=\"--score:{streaming.GeneralScore}\" data-score=\"{streaming.GeneralScore}/100\"></div>");
        sb.AppendLine("<div>");
        sb.AppendLine($"<h2 style=\"margin-top:0;border:0;padding:0\">{H(streaming.GeneralState)}</h2>");
        sb.AppendLine($"<p>Setup recomendado: <b>{H(streaming.RecommendedSetup.Resolution)}</b> con <b>{H(streaming.RecommendedSetup.Encoder)}</b>. Riesgo: {H(streaming.RecommendedSetup.Risk)}.</p>");
        sb.AppendLine("<div class=\"grid\">");
        Card(sb, "Gaming + Streaming", $"{streaming.GamingStreamingScore}/100");
        Card(sb, "Encoder", $"{streaming.EncoderScore}/100");
        Card(sb, "Upload", $"{streaming.UploadScore}/100");
        Card(sb, "Audio/Device", $"{streaming.AudioDeviceScore}/100");
        Card(sb, "Confianza", streaming.Confidence);
        Card(sb, "Encoder recomendado", streaming.Encoder.RecommendedEncoder);
        sb.AppendLine("</div></div></section>");

        sb.AppendLine("<section class=\"grid\">");
        foreach (var profile in streaming.Profiles)
        {
            sb.AppendLine($"<div class=\"card\"><strong>{H(profile.Name)}</strong><span>{profile.Score}/100</span><p>{H(profile.Viability)}</p><p>Encoder: {H(profile.RecommendedEncoder)}<br>Twitch: {H(profile.TwitchBitrateKbps)} kbps<br>YouTube: {H(profile.YouTubeBitrateKbps)} kbps<br>Upload: {H(profile.RequiredUploadMbps)}</p>");
            if (profile.Risks.Count > 0)
            {
                sb.AppendLine($"<p class=\"small\">Riesgos: {H(string.Join("; ", profile.Risks))}</p>");
            }
            if (profile.Limitations.Count > 0)
            {
                sb.AppendLine($"<p class=\"small\">Limitaciones: {H(string.Join("; ", profile.Limitations))}</p>");
            }
            sb.AppendLine("</div>");
        }
        sb.AppendLine("</section>");

        sb.AppendLine("<section class=\"twocol\">");
        sb.AppendLine("<div class=\"card\"><strong>Software streaming detectado</strong>");
        sb.AppendLine(streaming.Software.Detected.Count == 0
            ? "<p>No se detectó software streaming abierto en procesos actuales.</p>"
            : $"<p>{H(string.Join(", ", streaming.Software.Detected))}</p>");
        sb.AppendLine($"<p class=\"small\">{H(streaming.Software.Notes)}</p></div>");

        sb.AppendLine("<div class=\"card\"><strong>Dispositivos streaming</strong>");
        sb.AppendLine($"<p>Vídeo: {streaming.Devices.VideoDevices}<br>Audio: {streaming.Devices.AudioDevices}<br>Capturadoras: {streaming.Devices.CaptureDevices}<br>Controles: {streaming.Devices.ControlDevices}<br>Audio virtual: {streaming.Devices.VirtualAudioDevices}<br>Problemas PnP: {streaming.Devices.ProblemDevices}</p>");
        foreach (var warning in streaming.Devices.Warnings)
        {
            sb.AppendLine($"<span class=\"pill\">{H(warning)}</span>");
        }
        sb.AppendLine("</div></section>");

        sb.AppendLine("<div class=\"card cta\"><strong>Recommended Streaming Setup</strong>");
        sb.AppendLine($"<p>Resolución: {H(streaming.RecommendedSetup.Resolution)}<br>Encoder: {H(streaming.RecommendedSetup.Encoder)}<br>Bitrate Twitch: {H(streaming.RecommendedSetup.TwitchBitrateKbps)} kbps<br>Bitrate YouTube: {H(streaming.RecommendedSetup.YouTubeBitrateKbps)} kbps<br>Riesgo: {H(streaming.RecommendedSetup.Risk)}</p><ul>");
        foreach (var note in streaming.RecommendedSetup.Notes)
        {
            sb.AppendLine($"<li>{H(note)}</li>");
        }
        sb.AppendLine("</ul></div>");
    }

}
