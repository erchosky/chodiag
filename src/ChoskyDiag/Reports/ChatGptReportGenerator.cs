using System.Text;
using System.Text.RegularExpressions;
using ChoskyDiag.Analysis;
using ChoskyDiag.App;
using ChoskyDiag.Models;
using ChoskyDiag.Personality;

namespace ChoskyDiag.Reports;

public sealed class ChatGptReportGenerator
{
    private readonly TemplateRenderer _renderer;

    public ChatGptReportGenerator(TemplateRenderer renderer)
    {
        _renderer = renderer;
    }

    public string Generate(DiagnosticResult result, PersonalityMode mode, ExecutionContextInfo context)
    {
        var snapshot = result.Snapshot;
        var confidence = ReportInsights.BuildConfidence(result);
        var reasoning = ReportInsights.BuildReasoning(result);
        var shutdownReasoning = BsodShutdownReasoningAnalyzer.Analyze(snapshot);
        var sb = new StringBuilder();

        sb.AppendLine("Chodiag - Informe para ChatGPT");
        sb.AppendLine("==================================");
        sb.AppendLine("Actúa como técnico senior de PCs Windows/gaming/streaming. Analiza evidencias, separa ruido de causa probable, no afirmes causas al 100%, propone plan de diagnóstico seguro y reversible.");
        sb.AppendLine("No recomiendes borrar carpetas del sistema, tocar registro, cambiar servicios, firewall, drivers o BIOS sin evidencia y sin explicar riesgo.");
        sb.AppendLine("Pega este informe en ChatGPT para pedir ayuda. Datos personales básicos pueden estar enmascarados.");
        sb.AppendLine();

        sb.AppendLine("Resumen ejecutivo:");
        sb.AppendLine($"* Estado: {result.Score}/100 ({result.ScoreLabel}); severidad={result.OverallSeverity}; diagnóstico={ReportInsights.BuildDiagnosis(result)}");
        sb.AppendLine($"* Sospechoso principal: {(reasoning.TopSuspects.Count == 0 ? "No hay uno claro" : $"{reasoning.TopSuspects[0].Title} {reasoning.TopSuspects[0].ConfidencePercent}% ({reasoning.TopSuspects[0].Confidence})")}");
        sb.AppendLine($"* Historial estabilidad: {snapshot.Events.Summary.UnexpectedShutdowns30d} apagados inesperados, {snapshot.Events.Summary.KernelPower41Count30d} Kernel-Power 41, {snapshot.Events.Summary.EventLog6008Count30d} EventLog 6008, {snapshot.Events.Summary.BugCheckCount30d} BSOD, {snapshot.Events.Summary.WHEACount30d} WHEA.");
        sb.AppendLine($"* Red/streaming: network={snapshot.Network.Health.Score}/100 ({snapshot.Network.Health.State}), streaming={result.StreamingHealth.GeneralScore}/100 ({result.StreamingHealth.GeneralState}).");
        sb.AppendLine();

        sb.AppendLine("Plan de ataque seguro y reversible:");
        var attackPlan = ReportInsights.BuildAttackPlan(result);
        if (attackPlan.Count == 0)
        {
            sb.AppendLine("* Sin prioridad clara con las evidencias actuales.");
        }
        foreach (var step in attackPlan)
        {
            sb.AppendLine($"* {step.Title}; prioridad={step.Priority}; confianza={step.Confidence}; señal={step.SignalDetected}; traducción={step.HumanTranslation}; hipótesis={step.Hypothesis}; evidencia={step.Evidence}; porQuéImporta={step.Why}; pruebaSegura={FormatList(step.WhatToTry ?? new[] { step.Action })}; siMejora={step.ExpectedIfImproves}; siNoMejora={step.IfNoChange}; riesgo={step.Risk}; noConfirmado={step.NotConfirmed}.");
        }
        sb.AppendLine();

        sb.AppendLine("Interpretación de Reinicios y Pantallazos:");
        sb.AppendLine($"* Estado: {shutdownReasoning.State}.");
        sb.AppendLine($"* Evidencia observada: {FormatList(shutdownReasoning.Evidence)}.");
        sb.AppendLine($"* Qué significa: {FormatList(shutdownReasoning.Meaning)}.");
        sb.AppendLine($"* Qué NO significa: {FormatList(shutdownReasoning.NotMeaning)}.");
        sb.AppendLine($"* Qué probaría primero: {FormatList(shutdownReasoning.FirstActions)}.");
        sb.AppendLine();

        sb.AppendLine("Playbooks activados:");
        foreach (var step in attackPlan)
        {
            sb.AppendLine($"* {step.Title}: señal={step.SignalDetected}; noConfirmado={step.NotConfirmed}.");
        }
        if (attackPlan.Count == 0)
        {
            sb.AppendLine("* Ningún playbook prioritario activado.");
        }
        sb.AppendLine();

        sb.AppendLine("Problemas reales con evidencia:");
        var realProblems = ReportInsights.RealProblems(result);
        if (realProblems.Count == 0)
        {
            sb.AppendLine("* No hay problemas fuertes con evidencia clara.");
        }
        foreach (var issue in realProblems)
        {
            sb.AppendLine($"* [{issue.Severity}] {issue.Code}: {_renderer.Render(issue, mode)}");
        }
        sb.AppendLine();

        sb.AppendLine("Lo que parece bueno o no tocaría primero:");
        foreach (var line in ReportInsights.GoodSignals(result))
        {
            sb.AppendLine($"* {line}");
        }
        sb.AppendLine();

        sb.AppendLine("Cosas ignorables o ruido probable:");
        foreach (var line in ReportInsights.IgnorableNoise(result))
        {
            sb.AppendLine($"* {line}");
        }
        foreach (var item in snapshot.Events.Evidence.Noise.Take(10))
        {
            sb.AppendLine($"* Ruido evento: {item.GroupName}; count={item.Count}; provider={item.Provider}; id={item.EventId}; lectura={item.Recommendation}.");
        }
        foreach (var item in snapshot.Events.Evidence.NeedsContext.Take(10))
        {
            sb.AppendLine($"* Requiere contexto: {item.GroupName}; count={item.Count}; provider={item.Provider}; id={item.EventId}; lectura={item.Recommendation}.");
        }
        sb.AppendLine();

        sb.AppendLine("PC:");
        sb.AppendLine($"* Versión: {context.Version}; modo={context.Mode}; event-days={context.EventDays}; red={context.NetworkMode}; support-pack={context.SupportPack}; privacidad={context.PrivacyMode}; safe-mode={context.SafeMode}; intro Matrix={context.MatrixIntroActive}.");
        sb.AppendLine($"* Equipo: {snapshot.System.MachineName}");
        sb.AppendLine($"* Windows: {snapshot.System.WindowsVersion} build {snapshot.System.WindowsBuild}");
        sb.AppendLine($"* Placa base: {snapshot.BoardBios.BaseBoardManufacturer} {snapshot.BoardBios.BaseBoardModel}");
        sb.AppendLine($"* BIOS: {snapshot.BoardBios.BiosManufacturer} {snapshot.BoardBios.BiosVersion} {snapshot.BoardBios.BiosDate:yyyy-MM-dd}");
        sb.AppendLine($"* CPU: {snapshot.System.CpuName}");
        sb.AppendLine($"* GPU: {(snapshot.System.GpuNames.Count == 0 ? "No disponible" : string.Join(", ", snapshot.System.GpuNames))}");
        sb.AppendLine($"* RAM: {FormatGb(snapshot.Ram.TotalBytes)} GB; módulos: {FormatRam(snapshot)}");
        sb.AppendLine($"* Discos: {FormatDisks(snapshot)}");
        sb.AppendLine($"* Disco/almacenamiento: {snapshot.Disks.DiskHealth.Message}");
        sb.AppendLine($"* Network Health Score: {snapshot.Network.Health.Score}/100 ({snapshot.Network.Health.State}).");
        sb.AppendLine($"* Network sub-scores: latency={snapshot.Network.Scores.LatencyScore}/100, packetLoss={snapshot.Network.Scores.PacketLossScore}/100, jitter={snapshot.Network.Scores.JitterScore}/100, DNS={snapshot.Network.Scores.DnsScore}/100, upload={(snapshot.Network.Scores.UploadScore?.ToString() ?? "No medido")}, gaming={snapshot.Network.Scores.GamingNetworkScore}/100, streaming={snapshot.Network.Scores.StreamingNetworkScore}/100, confidence={snapshot.Network.Scores.Confidence}.");
        sb.AppendLine($"* Network diagnóstico humano: {snapshot.Network.Scores.HumanDiagnosis} Recomendaciones={FormatList(snapshot.Network.Scores.Recommendations)}.");
        sb.AppendLine($"* Red offline: loss {snapshot.Network.PacketLossPercent:0.0}%, jitter {snapshot.Network.JitterMs:0.0} ms, latencia media {snapshot.Network.AverageLatencyMs:0.0} ms, min/max {snapshot.Network.MinLatencyMs:0.0}/{snapshot.Network.MaxLatencyMs:0.0} ms, DNS {snapshot.Network.DnsLookup.DurationMs:0.0} ms ({snapshot.Network.DnsLookup.Message}).");
        sb.AppendLine($"* Red online: ejecutado={snapshot.Network.OnlineSpeedTest.Executed}, proveedor={snapshot.Network.OnlineSpeedTest.Provider}, download={FormatNullable(snapshot.Network.OnlineSpeedTest.DownloadMbps)} Mbps, upload={FormatNullable(snapshot.Network.OnlineSpeedTest.UploadMbps)} Mbps, latencia={FormatNullable(snapshot.Network.OnlineSpeedTest.LatencyMs)} ms, jitter={FormatNullable(snapshot.Network.OnlineSpeedTest.JitterMs)} ms, mensaje={snapshot.Network.OnlineSpeedTest.Message}.");
        foreach (var adapter in snapshot.Network.Adapters.Take(8))
        {
            sb.AppendLine($"* Network adapter: name={adapter.Name}; type={adapter.AdapterType}; wireless={adapter.IsWireless}; enabled={adapter.NetEnabled}; negotiated={FormatLinkSpeed(adapter.SpeedBitsPerSecond)}; inferredSupport={FormatLinkSpeed(adapter.SupportedSpeedBitsPerSecond)}; linkSpeedSuspicious={adapter.LinkSpeedSuspicious}; reading={adapter.LinkSpeedDiagnosis}.");
        }
        var suspiciousLink = snapshot.Network.Adapters.FirstOrDefault(adapter => adapter.LinkSpeedSuspicious);
        if (suspiciousLink is not null)
        {
            sb.AppendLine("* Ethernet Link Speed issue: señal exacta=Ethernet negociado a 100 Mbps en adaptador con capacidad gigabit inferida; significado=compatible con cable Ethernet dañado, puerto malo, switch limitado o mala negociación; probar=cambiar cable, probar otro puerto, revisar switch/router Gigabit, reiniciar router/switch, revisar propiedades del adaptador manualmente; si mejora=el cable/puerto/switch/negociación gana prioridad; si no mejora=seguir con router/switch/propiedades/adaptador; no confirma=tarjeta de red rota.");
        }
        sb.AppendLine($"* Gaming network: {snapshot.Network.Gaming.State}; {snapshot.Network.Gaming.Message}; compatible={FormatList(snapshot.Network.Gaming.CompatibleIssues)}; excelentePara={FormatList(snapshot.Network.Gaming.ExcellentFor)}.");
        sb.AppendLine($"* Streaming network: {snapshot.Network.Streaming.State}; {snapshot.Network.Streaming.Message}; recomendaciones={FormatList(snapshot.Network.Streaming.Recommendations)}.");
        AppendStreamingHealth(sb, result.StreamingHealth);
        sb.AppendLine($"* Monitores: {FormatDisplays(snapshot)}");
        sb.AppendLine($"* Eventos recientes: críticos 7d {snapshot.Events.CriticalLast7Days}, errores 7d {snapshot.Events.ErrorsLast7Days}, apagados inesperados 30d {snapshot.Events.Summary.UnexpectedShutdowns30d}, Kernel-Power 41 30d {snapshot.Events.Summary.KernelPower41Count30d}, EventLog 6008 30d {snapshot.Events.Summary.EventLog6008Count30d}, BSOD 30d {snapshot.Events.Summary.BugCheckCount30d}, WHEA 30d {snapshot.Events.Summary.WHEACount30d}.");
        sb.AppendLine($"* Resumen dxdiag: {snapshot.AuxiliaryDiagnostics.DxDiag.Summary}");
        sb.AppendLine($"* dxdiag DirectX: {snapshot.AuxiliaryDiagnostics.DxDiag.Details.DirectXVersion}; GPUs={FormatDxDiagGpus(snapshot)}; problemas={FormatList(snapshot.AuxiliaryDiagnostics.DxDiag.Details.Problems)}; sonido={FormatList(snapshot.AuxiliaryDiagnostics.DxDiag.Details.SoundDevices)}; captura/video={FormatList(snapshot.AuxiliaryDiagnostics.DxDiag.Details.CaptureDevices)}.");
        sb.AppendLine($"* Resumen msinfo: {snapshot.AuxiliaryDiagnostics.MsInfo.Summary}");
        sb.AppendLine($"* msinfo placa={snapshot.AuxiliaryDiagnostics.MsInfo.Details.BoardModel}; BIOS={snapshot.AuxiliaryDiagnostics.MsInfo.Details.Bios}; SecureBoot={snapshot.AuxiliaryDiagnostics.MsInfo.Details.SecureBoot}; BIOSMode={snapshot.AuxiliaryDiagnostics.MsInfo.Details.BiosMode}; dispositivosProblema={FormatList(snapshot.AuxiliaryDiagnostics.MsInfo.Details.ProblemDevices)}; conflictos={FormatList(snapshot.AuxiliaryDiagnostics.MsInfo.Details.Conflicts)}.");
        sb.AppendLine($"* Seguridad: AV={FormatList(snapshot.Security.AntivirusProducts)}, Firewall={FormatList(snapshot.Security.FirewallProducts)}, TPM={snapshot.Security.TpmAvailable?.ToString() ?? "No disponible"}, SecureBoot={snapshot.Security.SecureBootStatus}.");
        sb.AppendLine($"* Procesos pesados: {FormatTopProcesses(snapshot)}");
        sb.AppendLine();

        sb.AppendLine("Gaming/Streaming technical signals:");
        sb.AppendLine($"* USB flapping: disponible={snapshot.GamingDiagnostics.UsbFlapping.Available}; mensaje={snapshot.GamingDiagnostics.UsbFlapping.Message}.");
        foreach (var device in snapshot.GamingDiagnostics.UsbFlapping.Devices.Take(10))
        {
            sb.AppendLine($"* USB device={device.DeviceName}; tipo={device.DeviceType}; count1h={device.Count1h}; count24h={device.Count24h}; count7d={device.Count7d}; risk={device.Risk}; impacto={device.PossibleImpact}; test={device.SuggestedTest}.");
        }
        sb.AppendLine($"* Overlay & Gaming Risk Radar: {snapshot.GamingDiagnostics.OverlayRisk.Message}");
        foreach (var item in snapshot.GamingDiagnostics.OverlayRisk.Items.Take(12))
        {
            sb.AppendLine($"* Radar process={item.Process}; category={item.Category}; ramMb={FormatMb(item.WorkingSetBytes)}; risk={item.Risk}; trigger={item.Trigger}; why={item.WhyItMatters}.");
        }
        sb.AppendLine($"* Throttling: available={snapshot.GamingDiagnostics.Throttling.Available}; state={snapshot.GamingDiagnostics.Throttling.State}; message={snapshot.GamingDiagnostics.Throttling.Message}; cpuTemp={FormatNullable(snapshot.GamingDiagnostics.Throttling.CpuTemperatureCelsius)} C; cpuClock={FormatNullable(snapshot.GamingDiagnostics.Throttling.CpuClockMhz)} MHz; gpuTemp={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuTemperatureCelsius)} C; gpuHotspot={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuHotspotCelsius)} C; gpuClock={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuClockMhz)} MHz; gpuLoad={FormatNullable(snapshot.GamingDiagnostics.Throttling.GpuLoadPercent)}%; evidence={FormatList(snapshot.GamingDiagnostics.Throttling.Evidence)}; limitations={FormatList(snapshot.GamingDiagnostics.Throttling.Limitations)}.");
        sb.AppendLine();

        sb.AppendLine("Gaming/hardware intelligence:");
        sb.AppendLine($"* GPU hotspot delta: available={snapshot.GamingHardware.GpuHotspotDelta.Available}; coreC={FormatNullable(snapshot.GamingHardware.GpuHotspotDelta.CoreTemperatureCelsius)}; hotspotC={FormatNullable(snapshot.GamingHardware.GpuHotspotDelta.HotspotTemperatureCelsius)}; deltaC={FormatNullable(snapshot.GamingHardware.GpuHotspotDelta.DeltaCelsius)}; level={snapshot.GamingHardware.GpuHotspotDelta.Level}; explanation={snapshot.GamingHardware.GpuHotspotDelta.Explanation}; possibleCauses={FormatList(snapshot.GamingHardware.GpuHotspotDelta.PossibleCauses)}; actions={FormatList(snapshot.GamingHardware.GpuHotspotDelta.SuggestedActions)}; notConfirmed={snapshot.GamingHardware.GpuHotspotDelta.NotConfirmed}.");
        sb.AppendLine($"* Hardware acceleration context: state={snapshot.GamingHardware.HardwareAcceleration.State}; explanation={snapshot.GamingHardware.HardwareAcceleration.Explanation}; actions={FormatList(snapshot.GamingHardware.HardwareAcceleration.SuggestedActions)}; notConfirmed={snapshot.GamingHardware.HardwareAcceleration.NotConfirmed}.");
        foreach (var app in snapshot.GamingHardware.HardwareAcceleration.Apps.Take(12))
        {
            sb.AppendLine($"* Hardware acceleration app: process={app.Process}; category={app.Category}; count={app.ProcessCount}; ramMb={FormatMb(app.WorkingSetBytes)}; why={app.WhyItMatters}.");
        }
        sb.AppendLine($"* USB topology: available={snapshot.GamingHardware.UsbTopology.Available}; message={snapshot.GamingHardware.UsbTopology.Message}; warnings={FormatList(snapshot.GamingHardware.UsbTopology.Warnings)}.");
        foreach (var controller in snapshot.GamingHardware.UsbTopology.Controllers.Take(8))
        {
            var devices = string.Join(" | ", controller.Devices.Take(8).Select(device => $"{device.Category}:{device.Name}:{device.Status}"));
            sb.AppendLine($"* USB controller: name={controller.Controller}; devices={controller.DeviceCount}; highTraffic={controller.HighTrafficDeviceCount}; sample={devices}.");
        }
        sb.AppendLine();

        sb.AppendLine("Advanced Windows/Gaming diagnostics:");
        sb.AppendLine($"* TDR/GPU reset: count30d={snapshot.AdvancedDiagnostics.Tdr.Count30d}; state={snapshot.AdvancedDiagnostics.Tdr.State}; last={FormatDate(snapshot.AdvancedDiagnostics.Tdr.LastSeen)}; explanation={snapshot.AdvancedDiagnostics.Tdr.Explanation}; evidence={FormatList(snapshot.AdvancedDiagnostics.Tdr.Evidence)}; actions={FormatList(snapshot.AdvancedDiagnostics.Tdr.Actions)}.");
        sb.AppendLine($"* Resource Exhaustion/OOM: count30d={snapshot.AdvancedDiagnostics.ResourceExhaustion.Count30d}; state={snapshot.AdvancedDiagnostics.ResourceExhaustion.State}; last={FormatDate(snapshot.AdvancedDiagnostics.ResourceExhaustion.LastSeen)}; explanation={snapshot.AdvancedDiagnostics.ResourceExhaustion.Explanation}; evidence={FormatList(snapshot.AdvancedDiagnostics.ResourceExhaustion.Evidence)}; actions={FormatList(snapshot.AdvancedDiagnostics.ResourceExhaustion.Actions)}.");
        sb.AppendLine($"* Fast Startup/Uptime: state={snapshot.AdvancedDiagnostics.Uptime.State}; uptime={snapshot.AdvancedDiagnostics.Uptime.Uptime}; explanation={snapshot.AdvancedDiagnostics.Uptime.Explanation}; action={snapshot.AdvancedDiagnostics.Uptime.Action}.");
        sb.AppendLine($"* System file crash signals: state={snapshot.AdvancedDiagnostics.SystemFileCrashes.State}; distinctApps={snapshot.AdvancedDiagnostics.SystemFileCrashes.DistinctApps}; totalCrashes={snapshot.AdvancedDiagnostics.SystemFileCrashes.TotalCrashes}; modules={FormatList(snapshot.AdvancedDiagnostics.SystemFileCrashes.Modules)}; explanation={snapshot.AdvancedDiagnostics.SystemFileCrashes.Explanation}; actions={FormatList(snapshot.AdvancedDiagnostics.SystemFileCrashes.Actions)}.");
        sb.AppendLine($"* Kernel-Processor-Power 37: count30d={snapshot.AdvancedDiagnostics.ProcessorPowerLimits.Count30d}; state={snapshot.AdvancedDiagnostics.ProcessorPowerLimits.State}; last={FormatDate(snapshot.AdvancedDiagnostics.ProcessorPowerLimits.LastSeen)}; explanation={snapshot.AdvancedDiagnostics.ProcessorPowerLimits.Explanation}; actions={FormatList(snapshot.AdvancedDiagnostics.ProcessorPowerLimits.Actions)}.");
        sb.AppendLine($"* Bufferbloat: executed={snapshot.Network.Bufferbloat.Executed}; available={snapshot.Network.Bufferbloat.Available}; state={snapshot.Network.Bufferbloat.State}; base={FormatNullable(snapshot.Network.Bufferbloat.BaseLatencyMs)} ms; loaded={FormatNullable(snapshot.Network.Bufferbloat.LoadedLatencyMs)} ms; delta={FormatNullable(snapshot.Network.Bufferbloat.DeltaMs)} ms; loadedJitter={FormatNullable(snapshot.Network.Bufferbloat.LoadedJitterMs)} ms; message={snapshot.Network.Bufferbloat.Message}; recommendations={FormatList(snapshot.Network.Bufferbloat.Recommendations)}.");
        foreach (var finding in snapshot.AdvancedDiagnostics.MonitorRefresh.Findings)
        {
            sb.AppendLine($"* Monitor refresh: monitor={finding.Monitor}; primary={finding.IsPrimary}; currentHz={finding.CurrentRefreshHz}; maxDetectedHz={finding.MaxDetectedRefreshHz}; resolution={finding.Resolution}; state={finding.State}; diagnosis={finding.Diagnosis}; action={finding.Action}.");
        }
        foreach (var correlation in snapshot.AdvancedDiagnostics.CrashCorrelations.Items)
        {
            sb.AppendLine($"* Crash correlation: app={correlation.App}; crashTime={FormatDate(correlation.CrashTime)}; nearby={correlation.NearbyEvent}; eventTime={FormatDate(correlation.EventTime)}; deltaSec={FormatNullable(correlation.DeltaSeconds)}; window={correlation.Window}; confidence={correlation.Confidence}; explanation={correlation.Explanation}; test={correlation.SuggestedTest}.");
        }
        sb.AppendLine();

        sb.AppendLine("Extra support cases:");
        if (snapshot.SupportCases.Findings.Count == 0)
        {
            sb.AppendLine("* No extra support cases highlighted.");
        }
        foreach (var finding in snapshot.SupportCases.Findings)
        {
            sb.AppendLine($"* id={finding.Id}; title={finding.Title}; category={finding.Category}; severity={finding.Severity}; explanation={finding.Explanation}; evidence={FormatList(finding.Evidence)}; suggestedActions={FormatList(finding.SuggestedActions)}; notConfirmed={finding.NotConfirmed}.");
        }
        foreach (var item in snapshot.SupportCases.GamesOnHdd)
        {
            sb.AppendLine($"* gameOnHdd path={item.Path}; drive={item.Drive}; media={item.MediaType}; sizeGb={FormatGb(item.SizeBytes)}; recommendation={item.Recommendation}.");
        }
        sb.AppendLine();

        sb.AppendLine("Top Suspects:");
        sb.AppendLine("* Nota: los porcentajes orientan prioridad segun evidencias locales; no confirman causa raiz por si solos.");
        foreach (var suspect in reasoning.TopSuspects)
        {
            sb.AppendLine($"* {suspect.Title}: {suspect.ConfidencePercent}% ({suspect.Confidence}) [{suspect.Severity}]. Evidencia={string.Join("; ", suspect.Evidence)}. Contraevidencia={string.Join("; ", suspect.CounterEvidence)}. Por qué importa={suspect.WhyItMatters}. Prueba segura={suspect.TestToRun}. No confirmado={suspect.NotConfirmed}. Acciones={string.Join("; ", suspect.NextActions)}.");
        }
        sb.AppendLine();

        sb.AppendLine("Knowledge Base Matches:");
        foreach (var match in reasoning.KnowledgeBaseMatches)
        {
            sb.AppendLine($"* {match.RuleId} / {match.Title} [{match.Priority}]: evidencia={string.Join("; ", match.Evidence)}. Lectura={match.Explanation}. Acciones={string.Join("; ", match.Actions)}.");
        }
        if (reasoning.KnowledgeBaseMatches.Count == 0)
        {
            sb.AppendLine("* Sin reglas conocidas activadas con evidencia suficiente.");
        }
        sb.AppendLine();

        sb.AppendLine("BSOD Intelligence:");
        foreach (var insight in reasoning.BsodIntelligence)
        {
            sb.AppendLine($"* {insight.Signal}: {insight.Component}; confianza={insight.Confidence}; {insight.Explanation}; compatible con={string.Join(", ", insight.CompatibleWith)}.");
        }
        if (reasoning.BsodIntelligence.Count == 0)
        {
            sb.AppendLine("* Sin módulos BSOD reconocidos en los datos disponibles.");
        }
        sb.AppendLine();

        sb.AppendLine("Qué miraría Chosky primero:");
        for (var i = 0; i < reasoning.ActionPlan.Count; i++)
        {
            sb.AppendLine($"* {i + 1}. {reasoning.ActionPlan[i]}");
        }
        if (reasoning.ActionPlan.Count == 0)
        {
            sb.AppendLine("* Sin prioridad clara con las evidencias actuales.");
        }
        sb.AppendLine();

        var scoreBreakdown = ReportInsights.BuildScoreBreakdown(result);
        sb.AppendLine("Score breakdown:");
        sb.AppendLine($"* Score {result.Score}/100. Críticos={scoreBreakdown.Critical}, avisos={scoreBreakdown.Warnings}, limitaciones={scoreBreakdown.InfoLimitations}, penalización estimada={scoreBreakdown.Penalty}.");
        foreach (var penalty in scoreBreakdown.Penalties)
        {
            sb.AppendLine($"* -{penalty.Points}: {penalty.Label} ({penalty.Reason}).");
        }
        sb.AppendLine();

        sb.AppendLine("Confidence score:");
        sb.AppendLine($"* {confidence.Label} ({confidence.Points}/{confidence.MaxPoints}). Motivos: {string.Join("; ", confidence.Reasons)}");
        sb.AppendLine();

        sb.AppendLine("Lo que NO parece el problema:");
        foreach (var line in ReportInsights.WhatDoesNotLookLikeProblem(result))
        {
            sb.AppendLine($"* {line}");
        }
        sb.AppendLine();

        sb.AppendLine("Diagnóstico por capas:");
        foreach (var layer in ReportInsights.DiagnosticLayers(result))
        {
            sb.AppendLine($"* {layer}");
        }
        sb.AppendLine();

        AppendBugCheckDetails(sb, snapshot);

        AppendIssueSection(sb, "Problemas detectados:", ReportInsights.ReviewIssues(result), mode);
        AppendIssueSection(sb, "Qué parece estar bien:", ReportInsights.PositiveIssues(result), mode);

        sb.AppendLine("Qué revisar primero:");
        var urgent = ReportInsights.UrgentIssues(result);
        var soon = ReportInsights.SoonIssues(result);
        if (urgent.Count == 0 && soon.Count == 0)
        {
            sb.AppendLine("* No hay una prioridad clara con los datos disponibles.");
        }
        foreach (var issue in urgent.Take(8))
        {
            sb.AppendLine($"* Urgente: {_renderer.Render(issue, mode)}");
        }
        foreach (var issue in soon.Take(8))
        {
            sb.AppendLine($"* Pronto: {_renderer.Render(issue, mode)}");
        }
        sb.AppendLine();

        sb.AppendLine("Qué parece haber pasado recientemente:");
        foreach (var line in ReportInsights.RecentEventNarrative(snapshot.Events))
        {
            sb.AppendLine($"* {line}");
        }
        sb.AppendLine($"* Apagados y reinicios: {ReportInsights.ShutdownReading(snapshot.Events.Summary)}. Último apagado inesperado: {FormatDate(snapshot.Events.Summary.LastUnexpectedShutdownTime)}. Último arranque: {FormatDate(snapshot.Events.Summary.LastBootTime)}.");
        AppendEventEvidence(sb, snapshot.Events);
        foreach (var line in ReportInsights.PerformanceNarrative(snapshot))
        {
            sb.AppendLine($"* {line}");
        }
        sb.AppendLine();

        sb.AppendLine("Limitaciones del diagnóstico:");
        AppendLimitations(sb, result);
        sb.AppendLine();
        sb.AppendLine("Pregunta para análisis:");
        sb.AppendLine("Analiza estas evidencias y propón plan de diagnóstico sin afirmar causas al 100%.");

        return sb.ToString();
    }

    private static void AppendEventEvidence(StringBuilder sb, EventLogReport events)
    {
        sb.AppendLine("Eventos importantes:");
        AppendEvidenceGroup(sb, events.Evidence.Important);
        sb.AppendLine("Eventos ignorables/probable ruido:");
        AppendEvidenceGroup(sb, events.Evidence.Noise);
        sb.AppendLine("Eventos que requieren contexto:");
        AppendEvidenceGroup(sb, events.Evidence.NeedsContext);
        sb.AppendLine("Application crashes agrupados:");
        if (events.Evidence.ApplicationCrashes.Count == 0)
        {
            sb.AppendLine("* No hay application crashes agrupados.");
        }
        foreach (var crash in events.Evidence.ApplicationCrashes.Take(16))
        {
            sb.AppendLine($"* exe={crash.Executable}; module={crash.Module}; exception={crash.ExceptionCode}; count={crash.Count}; first={FormatDate(crash.FirstSeen)}; last={FormatDate(crash.LastSeen)}; provider={crash.Provider}; eventId={crash.EventId}; msg={crash.ShortMessage}");
        }
    }

    private static void AppendEvidenceGroup(StringBuilder sb, IReadOnlyList<EventEvidenceGroup> groups)
    {
        if (groups.Count == 0)
        {
            sb.AppendLine("* Sin elementos destacados.");
            return;
        }

        foreach (var item in groups.Take(16))
        {
            sb.AppendLine($"* group={item.GroupName}; importance={item.Importance}; count={item.Count}; first={FormatDate(item.FirstSeen)}; last={FormatDate(item.LastSeen)}; provider={item.Provider}; eventId={item.EventId}; msg={item.ShortMessage}; recommendation={item.Recommendation}");
        }
    }

    private static void AppendBugCheckDetails(StringBuilder sb, DiagnosticSnapshot snapshot)
    {
        var bugChecks = snapshot.Events.Events
            .Where(item => item.Category == "BSOD" ||
                           item.Provider.Contains("BugCheck", StringComparison.OrdinalIgnoreCase) ||
                           item.Provider.Contains("WER-SystemErrorReporting", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.LastSeen)
            .Take(6)
            .ToList();

        sb.AppendLine("BugChecks visibles:");
        if (bugChecks.Count == 0)
        {
            sb.AppendLine("* No hay códigos de bugcheck visibles en los eventos leídos.");
        }
        else
        {
            foreach (var item in bugChecks)
            {
                var parsed = ParseBugCheck(item.Message);
                sb.AppendLine($"* {item.LastSeen:yyyy-MM-dd HH:mm}: código {parsed.Code}; parámetros {parsed.Parameters}; dump {parsed.DumpPath}; evento {item.Provider} ID {item.EventId}; repeticiones {item.Count}.");
            }
        }

        if (snapshot.AuxiliaryDiagnostics.Minidumps.Dumps.Count > 0)
        {
            sb.AppendLine("* Minidumps listados sin copiar:");
            foreach (var dump in snapshot.AuxiliaryDiagnostics.Minidumps.Dumps.Take(8))
            {
                sb.AppendLine($"  - carpeta de minidumps de Windows\\{dump.NameMasked}; fecha {dump.LastWriteTime:yyyy-MM-dd HH:mm}; tamaño {dump.SizeBytes} bytes.");
            }
        }

        sb.AppendLine();
    }

    private static void AppendStreamingHealth(StringBuilder sb, StreamingHealthReport streaming)
    {
        sb.AppendLine($"* Streaming Health: general={streaming.GeneralScore}/100 ({streaming.GeneralState}), gaming+streaming={streaming.GamingStreamingScore}/100, encoder={streaming.EncoderScore}/100, upload={streaming.UploadScore}/100, audio/dispositivos={streaming.AudioDeviceScore}/100, confianza={streaming.Confidence}.");
        sb.AppendLine($"* Encoder streaming: recomendado={streaming.Encoder.RecommendedEncoder}; vendor={streaming.Encoder.Vendor}; generación={streaming.Encoder.GenerationHint}; encoder dedicado={streaming.Encoder.HasDedicatedEncoder}; AV1 probable={streaming.Encoder.Av1Likely}; encoders={FormatList(streaming.Encoder.AvailableEncoders)}; notas={streaming.Encoder.Notes}.");
        foreach (var profile in streaming.Profiles)
        {
            sb.AppendLine($"* Perfil {profile.Name}: score={profile.Score}/100, viabilidad={profile.Viability}, encoder={profile.RecommendedEncoder}, Twitch={profile.TwitchBitrateKbps} Kbps, YouTube={profile.YouTubeBitrateKbps} Kbps, upload requerido={profile.RequiredUploadMbps}, limitaciones={FormatList(profile.Limitations)}, riesgos={FormatList(profile.Risks)}.");
        }

        sb.AppendLine($"* Software streaming detectado: {FormatList(streaming.Software.Detected)}; OBS={streaming.Software.ObsDetected}; varios mezcladores audio={streaming.Software.MultipleAudioMixers}; notas={streaming.Software.Notes}.");
        sb.AppendLine($"* Dispositivos streaming: capturadoras={streaming.Devices.CaptureDevices}; cámaras/video={streaming.Devices.VideoDevices}; audio={streaming.Devices.AudioDevices}; controles={streaming.Devices.ControlDevices}; audio virtual={streaming.Devices.VirtualAudioDevices}; problemas={streaming.Devices.ProblemDevices}; destacables={FormatList(streaming.Devices.NotableDevices)}; avisos={FormatList(streaming.Devices.Warnings)}.");
        sb.AppendLine($"* Setup recomendado: {streaming.RecommendedSetup.Resolution}, encoder={streaming.RecommendedSetup.Encoder}, Twitch={streaming.RecommendedSetup.TwitchBitrateKbps} Kbps, YouTube={streaming.RecommendedSetup.YouTubeBitrateKbps} Kbps, riesgo={streaming.RecommendedSetup.Risk}, notas={FormatList(streaming.RecommendedSetup.Notes)}.");
        sb.AppendLine($"* Riesgos streaming: {FormatList(streaming.Risks)}. Limitaciones: {FormatList(streaming.Limitations)}. Fortalezas: {FormatList(streaming.Strengths)}.");
    }

    private static (string Code, string Parameters, string DumpPath) ParseBugCheck(string message)
    {
        var timeout = TimeSpan.FromMilliseconds(200);
        try
        {
            var codeMatch = Regex.Match(message, @"(?i)\b0x[0-9a-f]{8,16}\b(?:\s*\((?<params>[^)]*)\))?", RegexOptions.None, timeout);
            var dumpMatch = Regex.Match(message, @"(?i)(?:dump (?:was )?saved in:|dump file:)\s*(?<path>[^\r\n]+?\.dmp)", RegexOptions.None, timeout);
            var code = codeMatch.Success ? codeMatch.Value.Split(' ', 2)[0] : "No visible";
            var parameters = codeMatch.Success && codeMatch.Groups["params"].Success ? codeMatch.Groups["params"].Value : "No visibles";
            var dump = dumpMatch.Success ? PrivacyRedactor.RedactPath(dumpMatch.Groups["path"].Value.Trim()) : "No visible";
            return (code, parameters, dump);
        }
        catch (RegexMatchTimeoutException)
        {
            return ("No visible", "No visibles", "No visible");
        }
    }

    private void AppendIssueSection(StringBuilder sb, string title, IReadOnlyList<Issue> issues, PersonalityMode mode)
    {
        sb.AppendLine(title);
        if (issues.Count == 0)
        {
            sb.AppendLine("* Nada destacable con los datos disponibles.");
        }
        else
        {
            foreach (var issue in issues.Take(16))
            {
                sb.AppendLine($"* [{issue.Severity}] {_renderer.Render(issue, mode)}");
            }
        }
        sb.AppendLine();
    }

    private static void AppendLimitations(StringBuilder sb, DiagnosticResult result)
    {
        var codes = result.Issues.Select(issue => issue.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var wrote = false;

        if (codes.Contains("ISSUE_DISK_HEALTH_NOT_AVAILABLE"))
        {
            sb.AppendLine("* Lectura profunda de salud interna del disco no incluida. Chodiag revisa espacio, tipo de disco, eventos de almacenamiento y señales visibles de disco.");
            wrote = true;
        }

        if (codes.Contains("ISSUE_CPU_TEMP_MISSING"))
        {
            sb.AppendLine("* Temperatura CPU no disponible desde LibreHardwareMonitor.");
            wrote = true;
        }

        if (!result.Snapshot.Events.Available)
        {
            sb.AppendLine($"* Visor de eventos: {result.Snapshot.Events.Message}");
            wrote = true;
        }

        if (!result.Snapshot.Display.Available)
        {
            sb.AppendLine($"* Pantallas/monitor: {result.Snapshot.Display.Message}");
            wrote = true;
        }

        if (!wrote)
        {
            sb.AppendLine("* Diagnóstico read-only: informa y recomienda, pero no prueba estabilidad bajo carga ni cambia configuración.");
        }
    }

    private static string FormatRam(DiagnosticSnapshot snapshot)
    {
        return snapshot.Ram.Modules.Count == 0
            ? "No disponible"
            : string.Join("; ", snapshot.Ram.Modules.Select(module => $"{FormatGb(module.CapacityBytes)} GB {module.MemoryType} {module.ConfiguredClockSpeedMhz?.ToString() ?? module.SpeedMhz?.ToString() ?? "N/D"} MHz"));
    }

    private static string FormatDisks(DiagnosticSnapshot snapshot)
    {
        return snapshot.Disks.Drives.Count == 0
            ? "No disponible"
            : string.Join("; ", snapshot.Disks.Drives.Select(drive => drive.IsReady
                ? $"{drive.Name} {drive.UsedPercent:0}% usado, {FormatGb(drive.FreeBytes)} GB libres de {FormatGb(drive.TotalBytes)} GB, medio={drive.MediaType}"
                : $"{drive.Name} no disponible"));
    }


    private static string FormatDisplays(DiagnosticSnapshot snapshot)
    {
        if (snapshot.Display.Displays.Count == 0)
        {
            return snapshot.Display.Message;
        }

        return string.Join("; ", snapshot.Display.Displays.Select(display =>
            $"{(display.IsPrimary ? "Principal" : "Secundaria")} {display.Name}, {display.ResolutionWidth?.ToString() ?? "N/D"}x{display.ResolutionHeight?.ToString() ?? "N/D"} @ {display.RefreshRateHz?.ToString() ?? "N/D"} Hz, EDID={(display.EdidAvailable ? "sí" : "no")}, {display.Diagnosis}"));
    }

    private static string FormatDxDiagGpus(DiagnosticSnapshot snapshot)
    {
        return snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus.Count == 0
            ? "No disponible"
            : string.Join("; ", snapshot.AuxiliaryDiagnostics.DxDiag.Details.Gpus.Select(gpu => $"{gpu.Name} driver={gpu.DriverVersion} fecha={gpu.DriverDate}"));
    }

    private static string FormatTopProcesses(DiagnosticSnapshot snapshot)
    {
        return snapshot.Performance.TopMemoryProcesses.Count == 0
            ? snapshot.Performance.Message
            : string.Join("; ", snapshot.Performance.TopMemoryProcesses.Take(6).Select(process => $"{process.Name} {FormatMb(process.WorkingSetBytes)} MB"));
    }

    private static string FormatList(IReadOnlyList<string> values)
    {
        return values.Count == 0 ? "No disponible" : string.Join(", ", values);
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
