using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed class StreamingHealthEngine
{
    public StreamingHealthReport Analyze(DiagnosticSnapshot snapshot)
    {
        var encoder = BuildEncoder(snapshot);
        var software = BuildSoftware(snapshot);
        var devices = BuildDevices(snapshot);
        var strengths = new List<string>();
        var limitations = new List<string>();
        var risks = new List<string>();

        var encoderScore = ScoreEncoder(encoder);
        var uploadScore = ScoreUpload(snapshot, limitations, risks);
        var audioDeviceScore = ScoreDevices(devices, strengths, limitations, risks);
        var ramScore = ScoreRam(snapshot, strengths, limitations);
        var stabilityScore = ScoreStability(snapshot, risks);
        var cpuGpuScore = ScoreCpuGpu(snapshot, encoder, strengths, limitations, risks);
        var gamingStreamingScore = Clamp((encoderScore * 2 + uploadScore + ramScore + stabilityScore + cpuGpuScore) / 6);

        var profiles = BuildProfiles(snapshot, encoder, encoderScore, uploadScore, ramScore, stabilityScore, cpuGpuScore).ToList();
        var generalScore = Clamp((profiles.First(p => p.Name == "1080p60").Score * 2 + gamingStreamingScore + encoderScore + uploadScore + audioDeviceScore) / 6);
        var recommended = BuildRecommendation(profiles, encoder, snapshot, software, risks, limitations);
        var confidence = BuildConfidence(snapshot, encoder, devices);

        if (software.Detected.Count > 0)
        {
            strengths.Add("Software de streaming/voz detectado: " + string.Join(", ", software.Detected.Distinct()));
        }

        if (!snapshot.Network.OnlineSpeedTest.Executed)
        {
            limitations.Add("Upload real no medido: ejecuta --online o diagnóstico completo para confirmar capacidad por red.");
        }

        return new StreamingHealthReport(
            generalScore,
            State(generalScore),
            gamingStreamingScore,
            encoderScore,
            uploadScore,
            audioDeviceScore,
            confidence,
            encoder,
            profiles,
            software,
            devices,
            recommended,
            strengths.Distinct().ToList(),
            limitations.Distinct().ToList(),
            risks.Distinct().ToList());
    }

    private static EncoderAssessment BuildEncoder(DiagnosticSnapshot snapshot)
    {
        var gpuText = string.Join(" ", snapshot.System.GpuNames.Concat(snapshot.Drivers.GpuDrivers.Select(d => d.Name))).ToLowerInvariant();
        var encoders = new List<string>();
        var notes = new List<string>();
        var vendor = "CPU";
        var recommended = "x264";
        var generation = "No disponible";
        var dedicated = false;
        var av1 = false;

        if (gpuText.Contains("nvidia") || gpuText.Contains("geforce") || gpuText.Contains("rtx") || gpuText.Contains("gtx"))
        {
            vendor = "NVIDIA";
            recommended = "NVENC H.264";
            dedicated = true;
            encoders.AddRange(new[] { "NVENC H.264", "NVENC HEVC" });
            generation = DetectNvidiaGeneration(gpuText);
            if (gpuText.Contains("rtx 40") || gpuText.Contains("rtx 50"))
            {
                av1 = true;
                encoders.Add("NVENC AV1 probable");
            }
            notes.Add("NVENC moderno suele ser muy buena opción para jugar y emitir en el mismo PC.");
            notes.Add("Twitch normalmente sigue favoreciendo H.264; AV1 depende de plataforma.");
        }
        else if (gpuText.Contains("radeon") || gpuText.Contains(" amd ") || gpuText.Contains("rx "))
        {
            vendor = "AMD";
            recommended = "AMD AMF H.264";
            dedicated = true;
            encoders.AddRange(new[] { "AMF AVC/H.264", "AMF HEVC" });
            generation = DetectAmdGeneration(gpuText);
            if (gpuText.Contains("rx 7"))
            {
                av1 = true;
                encoders.Add("AMF AV1 probable");
            }
            notes.Add("AMD AMF depende bastante de generación y driver; usar rama recomendada/WHQL si hay problemas.");
        }
        else if (gpuText.Contains("intel") || gpuText.Contains("arc") || gpuText.Contains("iris") || gpuText.Contains("uhd"))
        {
            vendor = "Intel";
            recommended = "Intel Quick Sync H.264";
            dedicated = true;
            encoders.AddRange(new[] { "Quick Sync H.264", "Quick Sync HEVC" });
            generation = gpuText.Contains("arc") ? "Intel Arc" : "Intel iGPU";
            if (gpuText.Contains("arc"))
            {
                av1 = true;
                encoders.Add("Quick Sync AV1 probable");
            }
            notes.Add("Quick Sync puede ser útil como encoder secundario si está disponible.");
        }
        else
        {
            encoders.Add("x264 CPU");
            notes.Add("x264 es posible, pero no recomendable para gaming pesado si existe encoder dedicado.");
        }

        return new EncoderAssessment(recommended, vendor, generation, dedicated, av1, encoders, string.Join(" ", notes));
    }

    private static IReadOnlyList<StreamingProfileAssessment> BuildProfiles(DiagnosticSnapshot snapshot, EncoderAssessment encoder, int encoderScore, int uploadScore, int ramScore, int stabilityScore, int cpuGpuScore)
    {
        var upload = snapshot.Network.OnlineSpeedTest.UploadMbps;
        var commonPenalty = (100 - stabilityScore) / 3;
        return new[]
        {
            BuildProfile("720p60", 6, "4.500-6.000", "6.000-9.000", encoder, upload, encoderScore, uploadScore, ramScore, stabilityScore, cpuGpuScore, commonPenalty),
            BuildProfile("1080p60", 10, "6.000-8.000", "9.000-12.000", encoder, upload, encoderScore, uploadScore, ramScore, stabilityScore, cpuGpuScore, commonPenalty),
            BuildProfile("1440p60", 22, "limitado/no ideal", "18.000-24.000", encoder, upload, encoderScore - 5, uploadScore, ramScore, stabilityScore, cpuGpuScore, commonPenalty + 5),
            BuildProfile("4K60", 45, "no recomendado normalmente", "35.000-60.000+", encoder, upload, encoderScore - 15, uploadScore, ramScore - 5, stabilityScore, cpuGpuScore - 10, commonPenalty + 18)
        };
    }

    private static StreamingProfileAssessment BuildProfile(string name, double uploadRequired, string twitchBitrate, string youtubeBitrate, EncoderAssessment encoder, double? upload, int encoderScore, int uploadScore, int ramScore, int stabilityScore, int cpuGpuScore, int penalty)
    {
        var limitations = new List<string>();
        var risks = new List<string>();
        var uploadFit = upload is null ? 72 : upload.Value >= uploadRequired * 1.25 ? 100 : upload.Value >= uploadRequired ? 82 : upload.Value >= uploadRequired * 0.7 ? 55 : 25;
        if (upload is null)
        {
            limitations.Add("Upload real no medido.");
        }
        else if (upload.Value < uploadRequired)
        {
            risks.Add($"Upload medido por debajo de lo orientativo para {name}.");
        }

        if (!encoder.HasDedicatedEncoder && name is not "720p60")
        {
            risks.Add("Sin encoder dedicado probable, x264 puede competir con el juego.");
        }

        if (stabilityScore < 70)
        {
            risks.Add("Hay señales de estabilidad que conviene resolver antes de exigir gaming + streaming.");
        }

        var score = Clamp((encoderScore + uploadScore + uploadFit + ramScore + cpuGpuScore + stabilityScore) / 6 - penalty);
        return new StreamingProfileAssessment(name, score, State(score), encoder.RecommendedEncoder, twitchBitrate, youtubeBitrate, $"{uploadRequired:0.#} Mbps orientativos", limitations, risks);
    }

    private static StreamingSoftwareReport BuildSoftware(DiagnosticSnapshot snapshot)
    {
        var names = snapshot.Performance.DetectedLaunchers.Concat(snapshot.Performance.DetectedOverlaysAndAnticheats)
            .Select(app => app.DisplayName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var lower = names.Select(n => n.ToLowerInvariant()).ToList();
        var audioMixers = lower.Count(name => name.Contains("voicemeeter") || name.Contains("sonar") || name.Contains("wave link") || name.Contains("goxlr") || name.Contains("broadcast"));
        var notes = names.Count == 0
            ? "No se detectó software de streaming abierto en procesos actuales."
            : "Software de streaming/voz detectado en procesos actuales; no se lee ni modifica configuración.";
        if (audioMixers >= 2)
        {
            notes += " Hay varios mezcladores/procesadores de audio; conviene revisar rutas de entrada/salida en OBS/Discord.";
        }

        return new StreamingSoftwareReport(names, lower.Any(name => name.Contains("obs")), audioMixers >= 2, notes);
    }

    private static StreamingDeviceSummary BuildDevices(DiagnosticSnapshot snapshot)
    {
        var devices = snapshot.AuxiliaryDiagnostics.Devices.StreamingDevices;
        var video = devices.Count(d => d.Category is "Video" or "Streaming");
        var audio = devices.Count(d => d.Category == "Audio");
        var capture = devices.Count(d => d.Category == "Capturadora");
        var control = devices.Count(d => d.Name.Contains("stream deck", StringComparison.OrdinalIgnoreCase) || d.Category == "Streaming");
        var virtualAudio = devices.Count(d => d.Name.Contains("virtual", StringComparison.OrdinalIgnoreCase) || d.Name.Contains("voicemeeter", StringComparison.OrdinalIgnoreCase) || d.Name.Contains("sonar", StringComparison.OrdinalIgnoreCase) || d.Name.Contains("wave link", StringComparison.OrdinalIgnoreCase));
        var problems = snapshot.AuxiliaryDiagnostics.Devices.ProblemDevices.Count(d => d.Category is "Audio" or "Video" or "Capturadora" or "Streaming");
        var warnings = new List<string>();
        if (audio >= 3) warnings.Add("Múltiples dispositivos de audio: revisar entradas/salidas en OBS/Discord.");
        if (virtualAudio >= 2) warnings.Add("Varios dispositivos de audio virtual: posible lío de mezcla/ruteo.");
        if (problems > 0) warnings.Add("Hay dispositivos streaming/audio/video con error PnP.");
        if (capture > 0) warnings.Add("Capturadora detectada: revisar resolución/Hz soportados si hay cortes.");
        return new StreamingDeviceSummary(video, audio, capture, control, virtualAudio, problems, devices.Take(12).Select(d => $"{d.Category}: {d.Name}").ToList(), warnings);
    }

    private static int ScoreEncoder(EncoderAssessment encoder)
    {
        if (encoder.Vendor == "NVIDIA" && encoder.Av1Likely) return 96;
        if (encoder.Vendor == "NVIDIA") return 92;
        if (encoder.Av1Likely) return 90;
        if (encoder.Vendor is "AMD" or "Intel") return 82;
        return 55;
    }

    private static int ScoreUpload(DiagnosticSnapshot snapshot, List<string> limitations, List<string> risks)
    {
        var online = snapshot.Network.OnlineSpeedTest;
        if (!online.Executed || online.UploadMbps is null)
        {
            limitations.Add("No hay test de upload real; la capacidad por red no queda confirmada.");
            return 72;
        }

        if (snapshot.Network.PacketLossPercent > 0)
        {
            risks.Add("Packet loss > 0 puede causar frames perdidos o cortes.");
        }

        if (snapshot.Network.JitterMs >= 20)
        {
            risks.Add("Jitter alto puede afectar directo/Discord.");
        }

        var upload = online.UploadMbps.Value;
        return upload switch
        {
            >= 60 => 100,
            >= 35 => 92,
            >= 22 => 84,
            >= 12 => 76,
            >= 8 => 66,
            >= 5 => 52,
            _ => 28
        };
    }

    private static int ScoreDevices(StreamingDeviceSummary devices, List<string> strengths, List<string> limitations, List<string> risks)
    {
        var score = 85;
        if (devices.VideoDevices > 0) strengths.Add("Cámara/video/capturadora detectada.");
        if (devices.AudioDevices > 0) strengths.Add("Dispositivos de audio detectados.");
        if (devices.ProblemDevices > 0) { score -= 25; risks.Add("Hay dispositivos streaming/audio/video con error PnP."); }
        if (devices.VirtualAudioDevices >= 2) { score -= 10; limitations.Add("Varios dispositivos de audio virtual pueden complicar OBS/Discord."); }
        if (devices.AudioDevices >= 4) { score -= 8; limitations.Add("Muchos dispositivos de audio: revisar mezcla/ruteo."); }
        return Clamp(score);
    }

    private static int ScoreRam(DiagnosticSnapshot snapshot, List<string> strengths, List<string> limitations)
    {
        var gb = snapshot.Ram.TotalBytes / 1024d / 1024d / 1024d;
        if (gb >= 32) { strengths.Add("32 GB o más de RAM: recomendado para gaming + streaming + navegador/OBS."); return 95; }
        if (gb >= 16) { limitations.Add("16 GB de RAM es aceptable, pero puede ir justo con juego pesado + OBS + navegador."); return 76; }
        limitations.Add("Menos de 16 GB de RAM no es recomendable para gaming + streaming moderno.");
        return 42;
    }

    private static int ScoreStability(DiagnosticSnapshot snapshot, List<string> risks)
    {
        var score = 100;
        if (snapshot.Events.Summary.BugCheckCount30d > 0) { score -= Math.Min(35, snapshot.Events.Summary.BugCheckCount30d * 10); risks.Add("Hay BSOD recientes; resolver estabilidad antes de exigir streaming + gaming."); }
        if (snapshot.Events.Summary.KernelPower41Count30d > 0) { score -= Math.Min(25, snapshot.Events.Summary.KernelPower41Count30d * 5); risks.Add("Kernel-Power/apagados inesperados pueden arruinar directos."); }
        if (snapshot.Events.Summary.GpuDriverEventCount30d > 0) { score -= 18; risks.Add("Eventos GPU/driver reales: revisar antes de streaming exigente."); }
        return Clamp(score);
    }

    private static int ScoreCpuGpu(DiagnosticSnapshot snapshot, EncoderAssessment encoder, List<string> strengths, List<string> limitations, List<string> risks)
    {
        var score = 70;
        var cpu = snapshot.System.CpuName.ToLowerInvariant();
        if (cpu.Contains("ryzen 9") || cpu.Contains("i9")) score += 18;
        else if (cpu.Contains("ryzen 7") || cpu.Contains("i7")) score += 12;
        else if (cpu.Contains("ryzen 5") || cpu.Contains("i5")) score += 6;

        if (encoder.HasDedicatedEncoder) strengths.Add($"Encoder dedicado probable: {encoder.RecommendedEncoder}.");
        else { limitations.Add("Sin encoder dedicado probable: x264 puede impactar al juego."); score -= 15; }

        var gpuTemp = snapshot.Sensors.Readings
            .Where(s => s.IsGpuCoreTemperature())
            .Select(s => s.Value)
            .DefaultIfEmpty(0)
            .Max();
        if (gpuTemp >= 85) { risks.Add($"GPU caliente ({gpuTemp:0} C): puede afectar streaming/juegos."); score -= 14; }

        if (snapshot.Performance.CpuUsagePercent is > 80) { risks.Add("CPU actual con uso alto; x264 o OBS pueden ir justos."); score -= 12; }
        if (snapshot.Performance.MemoryUsedPercent is > 85) { risks.Add("Memoria actual muy usada; gaming + streaming puede sufrir."); score -= 10; }

        return Clamp(score);
    }

    private static RecommendedStreamingSetup BuildRecommendation(IReadOnlyList<StreamingProfileAssessment> profiles, EncoderAssessment encoder, DiagnosticSnapshot snapshot, StreamingSoftwareReport software, IReadOnlyList<string> risks, IReadOnlyList<string> limitations)
    {
        var viable = profiles.Where(p => p.Score >= 75).OrderByDescending(ProfileRank).FirstOrDefault()
                     ?? profiles.Where(p => p.Score >= 60).OrderByDescending(ProfileRank).FirstOrDefault()
                     ?? profiles.OrderByDescending(p => p.Score).First();
        var notes = new List<string>();
        if (snapshot.Network.Adapters.Any(a => a.NetEnabled && a.IsWireless)) notes.Add("Para streaming serio, usar cable Ethernet si es posible.");
        if (encoder.HasDedicatedEncoder) notes.Add("Evitar x264 si juegas en el mismo PC; usar encoder dedicado.");
        if (snapshot.Network.OnlineSpeedTest.UploadMbps is null) notes.Add("Confirmar upload con --online o diagnóstico completo.");
        if (!software.ObsDetected) notes.Add("No se detecta OBS abierto/instalado en procesos actuales; recomendación basada solo en hardware/red visible.");
        notes.AddRange(risks.Take(3));
        notes.AddRange(limitations.Take(3));

        var resolution = viable.Name;
        var stabilityRisk = snapshot.Events.Summary.UnexpectedShutdowns30d > 0 ||
                            snapshot.Events.Summary.BugCheckCount30d > 0 ||
                            snapshot.Events.Summary.GpuDriverEventCount30d > 0;
        var networkIncompleteOrVariable = snapshot.Network.OnlineSpeedTest.DownloadMbps is null ||
                                          snapshot.Network.PacketLossPercent > 0 ||
                                          snapshot.Network.JitterMs > 15;
        if ((viable.Name is "1440p60" or "4K60") &&
            (!software.ObsDetected || stabilityRisk || networkIncompleteOrVariable || snapshot.Network.OnlineSpeedTest.UploadMbps is < 18))
        {
            resolution = "1080p60";
            notes.Add("Recomendación segura: 1080p60. 1440p60 queda como opción ambiciosa si OBS, red y escena aguantan en prueba real.");
            notes.Add("4K60 no recomendado para uso normal sin prueba real sostenida.");
        }

        var selected = profiles.FirstOrDefault(p => p.Name == resolution) ?? viable;
        return new RecommendedStreamingSetup(resolution, selected.RecommendedEncoder, selected.TwitchBitrateKbps, selected.YouTubeBitrateKbps, Risk(selected.Score), notes.Distinct().ToList());
    }

    private static string BuildConfidence(DiagnosticSnapshot snapshot, EncoderAssessment encoder, StreamingDeviceSummary devices)
    {
        var points = 0;
        if (snapshot.System.GpuNames.Count > 0) points++;
        if (encoder.AvailableEncoders.Count > 0) points++;
        if (snapshot.Network.OnlineSpeedTest.Executed && snapshot.Network.OnlineSpeedTest.UploadMbps is not null) points++;
        if (devices.AudioDevices + devices.VideoDevices + devices.CaptureDevices > 0) points++;
        return points >= 4 ? "Alta" : points >= 2 ? "Media" : "Baja";
    }

    private static int ProfileRank(StreamingProfileAssessment profile) => profile.Name switch
    {
        "4K60" => 4,
        "1440p60" => 3,
        "1080p60" => 2,
        "720p60" => 1,
        _ => 0
    };

    private static string State(int score) => score switch
    {
        >= 90 => "Excelente",
        >= 75 => "Bueno",
        >= 60 => "Aceptable",
        >= 40 => "Justo",
        >= 20 => "Malo",
        _ => "No recomendado"
    };

    private static string Risk(int score) => score switch
    {
        >= 85 => "Bajo",
        >= 65 => "Medio",
        _ => "Alto"
    };

    private static string DetectNvidiaGeneration(string gpuText)
    {
        if (gpuText.Contains("rtx 50")) return "RTX 50";
        if (gpuText.Contains("rtx 40")) return "RTX 40";
        if (gpuText.Contains("rtx 30")) return "RTX 30";
        if (gpuText.Contains("rtx 20")) return "RTX 20";
        if (gpuText.Contains("gtx")) return "GTX";
        return "NVIDIA";
    }

    private static string DetectAmdGeneration(string gpuText)
    {
        if (gpuText.Contains("rx 7")) return "Radeon RX 7000";
        if (gpuText.Contains("rx 6")) return "Radeon RX 6000";
        if (gpuText.Contains("rx 5")) return "Radeon RX 5000/500";
        return "AMD Radeon";
    }

    private static int Clamp(int value) => Math.Clamp(value, 0, 100);
}
