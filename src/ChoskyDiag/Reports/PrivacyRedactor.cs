using System.Text.RegularExpressions;
using System.Globalization;
using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace ChoskyDiag.Reports;

public static class PrivacyRedactor
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);
    private static readonly Regex EmailRegex = new(@"(?i)\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex WindowsUserPathRegex = new(@"(?i)([A-Z]:[\\/]+Users[\\/]+)([^\\/;\s]+)", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex UnixUserPathRegex = new(@"(?i)(/Users/)([^/;\s]+)", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex DomainUserRegex = new(@"(?i)\b([A-Z0-9._-]+)\\([A-Z0-9._$-]+)\b", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex Ipv4Regex = new(@"\b(?:\d{1,3}\.){3}\d{1,3}\b", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex LinkLocalIpv6Regex = new(@"(?i)\bfe80:(?::|[0-9a-f]{1,4}){1,7}(?:%[0-9a-z_.-]+)?\b", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex Ipv6CandidateRegex = new(@"(?i)(?<![0-9a-f:])(?:[0-9a-f]{1,4}:){2,7}(?::|[0-9a-f]{1,4})(?:%[0-9a-z_.-]+)?(?![0-9a-f:])", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex MacRegex = new(@"(?i)\b[0-9A-F]{2}([:-])[0-9A-F]{2}(?:\1[0-9A-F]{2}){4}\b", RegexOptions.Compiled, RegexTimeout);
    private static readonly Regex SensitiveLineRegex = new(@"(?im)^(\s*(?:Machine name|Computer name|User name|Registered owner|Serial number|System serial number|SSID)\s*:\s*).+$", RegexOptions.Compiled, RegexTimeout);

    public static DiagnosticResult Sanitize(DiagnosticResult result)
    {
        var snapshot = result.Snapshot;
        var sanitizedSnapshot = snapshot with
        {
            System = snapshot.System with
            {
                MachineName = RedactMachineName(snapshot.System.MachineName)
            },
            BoardBios = snapshot.BoardBios with
            {
                DomainOrWorkgroup = RedactIdentity(snapshot.BoardBios.DomainOrWorkgroup),
                CurrentUser = RedactIdentity(snapshot.BoardBios.CurrentUser)
            },
            Disks = SanitizeDisks(snapshot.Disks),
            Network = SanitizeNetwork(snapshot.Network),
            Events = SanitizeEvents(snapshot.Events),
            Display = SanitizeDisplay(snapshot.Display),
            Performance = SanitizePerformance(snapshot.Performance),
            AuxiliaryDiagnostics = SanitizeAuxiliary(snapshot.AuxiliaryDiagnostics),
            GamingDiagnostics = SanitizeGamingDiagnostics(snapshot.GamingDiagnostics),
            AdvancedDiagnostics = SanitizeAdvancedDiagnostics(snapshot.AdvancedDiagnostics),
            SupportCases = SanitizeSupportCases(snapshot.SupportCases),
            GamingHardware = SanitizeGamingHardware(snapshot.GamingHardware)
        };

        return result with
        {
            Snapshot = sanitizedSnapshot,
            Issues = result.Issues.Select(SanitizeIssue).ToList(),
            StreamingHealth = SanitizeStreamingHealth(result.StreamingHealth)
        };
    }

    public static string RedactText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        try
        {
            var redacted = EmailRegex.Replace(value, "[email oculto]");
            redacted = WindowsUserPathRegex.Replace(redacted, "$1[usuario]");
            redacted = UnixUserPathRegex.Replace(redacted, "$1[usuario]");
            redacted = DomainUserRegex.Replace(redacted, "$1\\[usuario]");
            redacted = Ipv4Regex.Replace(redacted, match => IsPrivateIpv4(match.Value) ? MaskIpv4(match.Value) : match.Value);
            redacted = LinkLocalIpv6Regex.Replace(redacted, "fe80::[oculto]");
            // Una IPv6 global identifica la conexión igual que una IPv4 pública.
            redacted = Ipv6CandidateRegex.Replace(redacted, match => MaskIpv6(match.Value));
            redacted = MacRegex.Replace(redacted, "[mac oculta]");
            redacted = SensitiveLineRegex.Replace(redacted, "$1[oculto]");
            return RedactLocalIdentity(redacted);
        }
        catch (RegexMatchTimeoutException)
        {
            return "[texto omitido por privacidad]";
        }
    }

    /// <summary>
    /// Oculta el nombre de este equipo y del usuario actual allí donde aparezcan
    /// (mensajes de eventos, logs...), no solo en los campos dedicados.
    /// </summary>
    public static string RedactLocalIdentity(string value)
    {
        foreach (var (token, replacement) in LocalIdentityTokens.Value)
        {
            value = token.Replace(value, replacement);
        }

        return value;
    }

    private static readonly Lazy<IReadOnlyList<(Regex Token, string Replacement)>> LocalIdentityTokens = new(() =>
    {
        var tokens = new List<(Regex, string)>();
        AddIdentityToken(tokens, Environment.MachineName, "[equipo local]");
        AddIdentityToken(tokens, Environment.UserName, "[usuario]");
        return tokens;
    });

    private static void AddIdentityToken(List<(Regex, string)> tokens, string? value, string replacement)
    {
        // Nombres muy cortos o genéricos darían falsos positivos en texto normal.
        if (string.IsNullOrWhiteSpace(value) || value.Length < 3 ||
            value.Equals("user", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        tokens.Add((new Regex($@"(?i)(?<![\w-]){Regex.Escape(value)}(?![\w-])", RegexOptions.Compiled, RegexTimeout), replacement));
    }

    public static string RedactPath(string? value)
    {
        return RedactText(value);
    }

    public static string RedactIdentity(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        if (value.Contains('\\'))
        {
            var parts = value.Split('\\', 2);
            return $"{parts[0]}\\[usuario]";
        }

        return "[oculto]";
    }

    public static string RedactMachineName(string? value)
    {
        return string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase)
            ? "No disponible"
            : "[equipo local]";
    }

    public static string RedactWindowTitle(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : "[título oculto por privacidad]";
    }

    private static Issue SanitizeIssue(Issue issue)
    {
        return issue with
        {
            Message = RedactText(issue.Message),
            Data = issue.Data.ToDictionary(pair => pair.Key, pair => RedactText(pair.Value))
        };
    }

    private static DiskReport SanitizeDisks(DiskReport disks)
    {
        return disks with
        {
            Drives = disks.Drives.Select(drive => drive with
            {
                Label = RedactText(drive.Label)
            }).ToList(),
            FolderSizes = disks.FolderSizes.Select(folder => folder with
            {
                Name = RedactText(folder.Name),
                Path = RedactPath(folder.Path),
                Note = folder.Note is null ? null : RedactText(folder.Note)
            }).ToList(),
            DiskHealth = new DiskHealthReport(RedactText(disks.DiskHealth.Message))
        };
    }

    private static EventLogReport SanitizeEvents(EventLogReport events)
    {
        return events with
        {
            Message = RedactText(events.Message),
            Evidence = new EventEvidenceSummary(
                events.Evidence.Important.Select(SanitizeEvidenceGroup).ToList(),
                events.Evidence.Noise.Select(SanitizeEvidenceGroup).ToList(),
                events.Evidence.NeedsContext.Select(SanitizeEvidenceGroup).ToList(),
                events.Evidence.ApplicationCrashes.Select(item => item with
                {
                    Executable = RedactText(item.Executable),
                    Module = RedactText(item.Module),
                    ShortMessage = RedactText(item.ShortMessage)
                }).ToList()),
            Events = events.Events.Select(item => item with
            {
                Message = RedactText(item.Message),
                Provider = RedactText(item.Provider),
                Recommendation = RedactText(item.Recommendation)
            }).ToList()
        };
    }

    private static NetworkReport SanitizeNetwork(NetworkReport network)
    {
        return network with
        {
            Targets = network.Targets.Select(target => target with
            {
                Host = RedactNetworkAddress(target.Host),
                Name = RedactText(target.Name)
            }).ToList(),
            Adapters = network.Adapters.Select(adapter => adapter with
            {
                Name = RedactText(adapter.Name),
                Description = RedactText(adapter.Description),
                AdapterType = RedactText(adapter.AdapterType),
                MacMasked = RedactText(adapter.MacMasked),
                IpAddressesMasked = adapter.IpAddressesMasked.Select(RedactNetworkAddress).ToList(),
                GatewaysMasked = adapter.GatewaysMasked.Select(RedactNetworkAddress).ToList(),
                DnsServersMasked = adapter.DnsServersMasked.Select(RedactNetworkAddress).ToList(),
                // Las listas "raw" solo tienen sentido en --full-private-data.
                IpAddressesRaw = adapter.IpAddressesMasked.Select(RedactNetworkAddress).ToList(),
                GatewaysRaw = adapter.GatewaysMasked.Select(RedactNetworkAddress).ToList(),
                DnsServersRaw = adapter.DnsServersMasked.Select(RedactNetworkAddress).ToList(),
                LinkSpeedDiagnosis = RedactText(adapter.LinkSpeedDiagnosis)
            }).ToList(),
            DnsLookup = network.DnsLookup with
            {
                Hostname = RedactText(network.DnsLookup.Hostname),
                Message = RedactText(network.DnsLookup.Message)
            },
            OnlineSpeedTest = network.OnlineSpeedTest with
            {
                Provider = RedactText(network.OnlineSpeedTest.Provider),
                Message = RedactText(network.OnlineSpeedTest.Message),
                Endpoints = network.OnlineSpeedTest.Endpoints.Select(RedactText).ToList()
            },
            Health = network.Health with
            {
                Reasons = network.Health.Reasons.Select(RedactText).ToList()
            },
            Scores = network.Scores with
            {
                HumanDiagnosis = RedactText(network.Scores.HumanDiagnosis),
                Recommendations = network.Scores.Recommendations.Select(RedactText).ToList()
            },
            Gaming = network.Gaming with
            {
                ExcellentFor = network.Gaming.ExcellentFor.Select(RedactText).ToList(),
                CompatibleIssues = network.Gaming.CompatibleIssues.Select(RedactText).ToList(),
                Message = RedactText(network.Gaming.Message)
            },
            Streaming = network.Streaming with
            {
                Message = RedactText(network.Streaming.Message),
                Recommendations = network.Streaming.Recommendations.Select(RedactText).ToList()
            },
            Bufferbloat = network.Bufferbloat with
            {
                State = RedactText(network.Bufferbloat.State),
                Message = RedactText(network.Bufferbloat.Message),
                Recommendations = network.Bufferbloat.Recommendations.Select(RedactText).ToList()
            },
            Message = RedactText(network.Message)
        };
    }

    private static PerformanceReport SanitizePerformance(PerformanceReport performance)
    {
        return performance with
        {
            Message = RedactText(performance.Message),
            TopMemoryProcesses = performance.TopMemoryProcesses.Select(SanitizeProcess).ToList(),
            TopCpuProcesses = performance.TopCpuProcesses.Select(SanitizeProcess).ToList(),
            DetectedOverlaysAndAnticheats = performance.DetectedOverlaysAndAnticheats.Select(app => app with
            {
                DisplayName = RedactText(app.DisplayName)
            }).ToList(),
            StartupPrograms = performance.StartupPrograms.Select(item => item with
            {
                CommandMasked = RedactText(item.CommandMasked),
                UserMasked = RedactIdentity(item.UserMasked)
            }).ToList()
        };
    }

    private static AuxiliaryDiagnosticsReport SanitizeAuxiliary(AuxiliaryDiagnosticsReport report)
    {
        return report with
        {
            DxDiag = report.DxDiag with
            {
                OutputPath = RedactPath(report.DxDiag.OutputPath),
                Summary = RedactText(report.DxDiag.Summary),
                Details = report.DxDiag.Details with
                {
                    Gpus = report.DxDiag.Details.Gpus.Select(gpu => gpu with
                    {
                        Name = RedactText(gpu.Name)
                    }).ToList(),
                    SoundDevices = report.DxDiag.Details.SoundDevices.Select(RedactText).ToList(),
                    CaptureDevices = report.DxDiag.Details.CaptureDevices.Select(RedactText).ToList(),
                    Problems = report.DxDiag.Details.Problems.Select(RedactText).ToList(),
                    DisplayIssues = report.DxDiag.Details.DisplayIssues.Select(RedactText).ToList(),
                    SoundIssues = report.DxDiag.Details.SoundIssues.Select(RedactText).ToList(),
                    InputIssues = report.DxDiag.Details.InputIssues.Select(RedactText).ToList()
                }
            },
            MsInfo = report.MsInfo with
            {
                OutputPath = RedactPath(report.MsInfo.OutputPath),
                Summary = RedactText(report.MsInfo.Summary),
                Details = report.MsInfo.Details with
                {
                    BoardModel = RedactText(report.MsInfo.Details.BoardModel),
                    Bios = RedactText(report.MsInfo.Details.Bios),
                    ProblemDevices = report.MsInfo.Details.ProblemDevices.Select(RedactText).ToList(),
                    Conflicts = report.MsInfo.Details.Conflicts.Select(RedactText).ToList(),
                    LoadedDrivers = report.MsInfo.Details.LoadedDrivers.Select(RedactText).ToList(),
                    Services = report.MsInfo.Details.Services.Select(RedactText).ToList(),
                    WindowsErrors = report.MsInfo.Details.WindowsErrors.Select(RedactText).ToList()
                }
            },
            PowerCfg = report.PowerCfg with
            {
                EnergyReportPath = RedactPath(report.PowerCfg.EnergyReportPath)
            },
            Battery = report.Battery with
            {
                ReportPath = RedactPath(report.Battery.ReportPath)
            },
            Reliability = report.Reliability with
            {
                Records = report.Reliability.Records.Select(item => item with
                {
                    SourceName = RedactText(item.SourceName),
                    ProductName = RedactText(item.ProductName),
                    Message = RedactText(item.Message)
                }).ToList()
            },
            Devices = report.Devices with
            {
                Devices = report.Devices.Devices.Select(SanitizeDevice).ToList(),
                ProblemDevices = report.Devices.ProblemDevices.Select(SanitizeDevice).ToList(),
                StreamingDevices = report.Devices.StreamingDevices.Select(SanitizeDevice).ToList()
            }
        };
    }

    private static GamingDiagnosticsReport SanitizeGamingDiagnostics(GamingDiagnosticsReport report)
    {
        return report with
        {
            UsbFlapping = report.UsbFlapping with
            {
                Message = RedactText(report.UsbFlapping.Message),
                Devices = report.UsbFlapping.Devices.Select(device => device with
                {
                    DeviceName = RedactText(device.DeviceName),
                    PossibleImpact = RedactText(device.PossibleImpact),
                    SuggestedTest = RedactText(device.SuggestedTest)
                }).ToList()
            },
            OverlayRisk = report.OverlayRisk with
            {
                Message = RedactText(report.OverlayRisk.Message),
                Items = report.OverlayRisk.Items.Select(item => item with
                {
                    Process = RedactText(item.Process),
                    WhyItMatters = RedactText(item.WhyItMatters),
                    Trigger = RedactText(item.Trigger)
                }).ToList()
            },
            Throttling = report.Throttling with
            {
                Message = RedactText(report.Throttling.Message),
                Evidence = report.Throttling.Evidence.Select(RedactText).ToList(),
                Limitations = report.Throttling.Limitations.Select(RedactText).ToList()
            }
        };
    }

    private static AdvancedDiagnosticsReport SanitizeAdvancedDiagnostics(AdvancedDiagnosticsReport report)
    {
        return report with
        {
            Tdr = report.Tdr with
            {
                Evidence = report.Tdr.Evidence.Select(RedactText).ToList(),
                Actions = report.Tdr.Actions.Select(RedactText).ToList()
            },
            ResourceExhaustion = report.ResourceExhaustion with
            {
                Evidence = report.ResourceExhaustion.Evidence.Select(RedactText).ToList(),
                Actions = report.ResourceExhaustion.Actions.Select(RedactText).ToList()
            },
            CrashCorrelations = report.CrashCorrelations with
            {
                Items = report.CrashCorrelations.Items.Select(item => item with
                {
                    App = RedactText(item.App),
                    NearbyEvent = RedactText(item.NearbyEvent),
                    Explanation = RedactText(item.Explanation),
                    SuggestedTest = RedactText(item.SuggestedTest)
                }).ToList()
            },
            MonitorRefresh = report.MonitorRefresh with
            {
                Findings = report.MonitorRefresh.Findings.Select(item => item with
                {
                    Monitor = RedactText(item.Monitor),
                    Diagnosis = RedactText(item.Diagnosis),
                    Action = RedactText(item.Action)
                }).ToList()
            },
            SystemFileCrashes = report.SystemFileCrashes with
            {
                Modules = report.SystemFileCrashes.Modules.Select(RedactText).ToList(),
                Actions = report.SystemFileCrashes.Actions.Select(RedactText).ToList()
            },
            ProcessorPowerLimits = report.ProcessorPowerLimits with
            {
                Actions = report.ProcessorPowerLimits.Actions.Select(RedactText).ToList()
            }
        };
    }

    private static GamingHardwareIntelligenceReport SanitizeGamingHardware(GamingHardwareIntelligenceReport report)
    {
        return report with
        {
            GpuHotspotDelta = report.GpuHotspotDelta with
            {
                Explanation = RedactText(report.GpuHotspotDelta.Explanation),
                PossibleCauses = report.GpuHotspotDelta.PossibleCauses.Select(RedactText).ToList(),
                SuggestedActions = report.GpuHotspotDelta.SuggestedActions.Select(RedactText).ToList(),
                NotConfirmed = RedactText(report.GpuHotspotDelta.NotConfirmed)
            },
            HardwareAcceleration = report.HardwareAcceleration with
            {
                Explanation = RedactText(report.HardwareAcceleration.Explanation),
                Apps = report.HardwareAcceleration.Apps.Select(app => app with
                {
                    Process = RedactText(app.Process),
                    WhyItMatters = RedactText(app.WhyItMatters)
                }).ToList(),
                SuggestedActions = report.HardwareAcceleration.SuggestedActions.Select(RedactText).ToList(),
                NotConfirmed = RedactText(report.HardwareAcceleration.NotConfirmed)
            },
            UsbTopology = report.UsbTopology with
            {
                Message = RedactText(report.UsbTopology.Message),
                Warnings = report.UsbTopology.Warnings.Select(RedactText).ToList(),
                Controllers = report.UsbTopology.Controllers.Select(controller => controller with
                {
                    Controller = RedactText(controller.Controller),
                    Devices = controller.Devices.Select(device => device with
                    {
                        Name = RedactText(device.Name),
                        Status = RedactText(device.Status)
                    }).ToList()
                }).ToList()
            }
        };
    }

    private static SupportCasesReport SanitizeSupportCases(SupportCasesReport report)
    {
        return report with
        {
            Findings = report.Findings.Select(item => item with
            {
                Explanation = RedactText(item.Explanation),
                Evidence = item.Evidence.Select(RedactText).ToList(),
                SuggestedActions = item.SuggestedActions.Select(RedactText).ToList(),
                NotConfirmed = RedactText(item.NotConfirmed)
            }).ToList(),
            GamesOnHdd = report.GamesOnHdd.Select(item => item with
            {
                Path = RedactPath(item.Path),
                Recommendation = RedactText(item.Recommendation)
            }).ToList()
        };
    }

    private static EventEvidenceGroup SanitizeEvidenceGroup(EventEvidenceGroup group)
    {
        return group with
        {
            GroupName = RedactText(group.GroupName),
            Provider = RedactText(group.Provider),
            ShortMessage = RedactText(group.ShortMessage),
            Recommendation = RedactText(group.Recommendation)
        };
    }

    private static DeviceInfo SanitizeDevice(DeviceInfo device)
    {
        return device with
        {
            Name = RedactText(device.Name),
            DeviceIdMasked = RedactDeviceId(device.DeviceIdMasked)
        };
    }

    private static StreamingHealthReport SanitizeStreamingHealth(StreamingHealthReport report)
    {
        return report with
        {
            Software = report.Software with
            {
                Detected = report.Software.Detected.Select(RedactText).ToList(),
                Notes = RedactText(report.Software.Notes)
            },
            Devices = report.Devices with
            {
                NotableDevices = report.Devices.NotableDevices.Select(RedactText).ToList(),
                Warnings = report.Devices.Warnings.Select(RedactText).ToList()
            },
            Strengths = report.Strengths.Select(RedactText).ToList(),
            Limitations = report.Limitations.Select(RedactText).ToList(),
            Risks = report.Risks.Select(RedactText).ToList(),
            RecommendedSetup = report.RecommendedSetup with
            {
                Notes = report.RecommendedSetup.Notes.Select(RedactText).ToList()
            }
        };
    }

    private static DisplayReport SanitizeDisplay(DisplayReport display)
    {
        return display with
        {
            Message = RedactText(display.Message),
            Displays = display.Displays.Select(item => item with
            {
                SerialMasked = RedactSerial(item.SerialMasked),
                DeviceIdMasked = RedactDeviceId(item.DeviceIdMasked)
            }).ToList()
        };
    }

    private static ProcessUsageInfo SanitizeProcess(ProcessUsageInfo process)
    {
        return process with
        {
            MainWindowTitle = RedactWindowTitle(process.MainWindowTitle)
        };
    }

    private static bool IsPrivateIpv4(string value)
    {
        var parts = value.Split('.');
        if (parts.Length != 4 ||
            !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var first) ||
            !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var second))
        {
            return false;
        }

        return first == 10 ||
               first == 192 && second == 168 ||
               first == 172 && second is >= 16 and <= 31;
    }

    private static string MaskIpv4(string value)
    {
        var parts = value.Split('.');
        return parts.Length == 4 ? $"{parts[0]}.{parts[1]}.x.x" : "x.x.x.x";
    }

    private static string MaskIpv6(string value)
    {
        var address = value.Split('%')[0];
        if (!System.Net.IPAddress.TryParse(address, out var ip) ||
            ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6 ||
            System.Net.IPAddress.IsLoopback(ip))
        {
            return value;
        }

        var groups = address.Split(':');
        return $"{groups[0]}:{groups[1]}:[oculto]";
    }

    private static string RedactNetworkAddress(string value)
    {
        return RedactText(value);
    }

    private static string RedactSerial(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        return value.Length <= 4 ? "****" : $"****{value[^4..]}";
    }

    private static string RedactDeviceId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Equals("No disponible", StringComparison.OrdinalIgnoreCase))
        {
            return "No disponible";
        }

        var parts = value.Split('\\', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? $"{parts[0]}\\{parts[1]}\\[oculto]" : "[oculto]";
    }
}
