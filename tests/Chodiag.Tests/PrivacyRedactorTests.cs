using System.IO.Compression;
using System.Text.Json;
using ChoskyDiag.App;
using ChoskyDiag.Analysis;
using ChoskyDiag.Models;
using ChoskyDiag.Packaging;
using ChoskyDiag.Personality;
using ChoskyDiag.Reports;

namespace Chodiag.Tests;

public sealed class PrivacyRedactorTests
{
    [Fact]
    public void RedactText_masks_private_ips_macs_and_user_paths()
    {
        const string input = """
        Gateway 192.168.1.42
        MAC AA:BB:CC:DD:EE:FF
        Path C:\Users\ExampleUser\Documents\dump.txt
        Unix /Users/ExampleUser/Documents/report.txt
        Domain DESKTOP-01\ExampleUser
        """;

        var redacted = PrivacyRedactor.RedactText(input);

        Assert.Contains("192.168.x.x", redacted);
        Assert.Contains("[mac oculta]", redacted);
        Assert.Contains("[usuario]", redacted);
        Assert.DoesNotContain("AA:BB:CC:DD:EE:FF", redacted);
        Assert.DoesNotContain("ExampleUser", redacted, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RedactText_masks_global_ipv6_but_keeps_times_and_loopback()
    {
        var redacted = PrivacyRedactor.RedactText("IPv6 2a02:9130:8a7f:1c00:4d2e:91ff:fe3a:77b1 a las 12:30:45, loopback ::1");

        Assert.DoesNotContain("fe3a:77b1", redacted);
        Assert.Contains("2a02:9130:[oculto]", redacted);
        Assert.Contains("12:30:45", redacted);
        Assert.Contains("::1", redacted);
    }

    [Fact]
    public void RedactText_hides_this_machine_name_inside_free_text()
    {
        var machine = Environment.MachineName;
        var redacted = PrivacyRedactor.RedactText($"El equipo {machine} se reinició sin apagado limpio.");

        Assert.DoesNotContain(machine, redacted, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[equipo local]", redacted);
    }

    [Fact]
    public void Sanitized_network_raw_address_lists_never_keep_full_addresses()
    {
        var result = TestDiagnosticFactory.ResultWithSnapshot(TestDiagnosticFactory.Snapshot() with
        {
            Network = TestDiagnosticFactory.Snapshot().Network with
            {
                Adapters = new[]
                {
                    new NetworkAdapterInfo("Ethernet", "Intel", "Ethernet 802.3", "**:**:**:**:EE:FF", true,
                        new[] { "192.168.x.x", "2a02:9130:****" }, new[] { "192.168.x.x" }, new[] { "192.168.x.x" },
                        new[] { "192.168.1.42", "2a02:9130:8a7f:1c00:4d2e:91ff:fe3a:77b1" }, new[] { "192.168.1.1" }, new[] { "192.168.1.1" },
                        1_000_000_000, true, false, 1_000_000_000, false, "OK")
                }
            }
        });

        var adapter = Assert.Single(PrivacyRedactor.Sanitize(result).Snapshot.Network.Adapters);

        Assert.DoesNotContain(adapter.IpAddressesRaw, ip => ip.Contains("192.168.1.42") || ip.Contains("fe3a:77b1"));
        Assert.DoesNotContain(adapter.GatewaysRaw, ip => ip.Contains("192.168.1.1"));
    }

    [Fact]
    public void RedactText_keeps_public_ips_visible()
    {
        var redacted = PrivacyRedactor.RedactText("Cloudflare 1.1.1.1");

        Assert.Contains("1.1.1.1", redacted);
    }

    [Fact]
    public void RedactText_large_input_does_not_leak_sensitive_values()
    {
        var input = new string('A', 120_000) + """
        Gateway 192.168.1.42
        MAC AA:BB:CC:DD:EE:FF
        Path C:\Users\Pepe\Documents\dump.txt
        """;

        var redacted = PrivacyRedactor.RedactText(input);

        Assert.DoesNotContain("192.168.1.42", redacted);
        Assert.DoesNotContain("AA:BB:CC:DD:EE:FF", redacted, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"C:\Users\Pepe", redacted, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Normal_json_export_after_redaction_does_not_include_raw_network_or_user_data()
    {
        var result = BuildSensitiveResult();

        var json = new JsonExporter().Export(PrivacyRedactor.Sanitize(result));

        AssertDoesNotContainSensitiveData(json);
        Assert.Contains("192.168.x.x", json);
        Assert.Contains("10.0.x.x", json);
        Assert.Contains("172.20.x.x", json);
        Assert.Contains("fe80::[oculto]", json);
        Assert.Contains("[mac oculta]", json);
        Assert.Contains("[usuario]", json);
    }

    [Fact]
    public void Privacy_manifest_states_normal_json_redaction_is_active()
    {
        var context = new ExecutionContextInfo(
            "0.8.17-private",
            PersonalityMode.Tecnico,
            90,
            true,
            false,
            false,
            true,
            false,
            false,
            false,
            false,
            true);

        var output = new PrivacyManifestGenerator().Generate(context, new ReportPathsPreview(new[] { "Chodiag-report.json" }));

        Assert.Contains("networkRawIpAddresses", output.Json);
        Assert.Contains("networkGateways", output.Json);
        Assert.Contains("networkDnsServers", output.Json);
        Assert.Contains("jsonExportSanitized", output.Json);
        Assert.Contains("Modo normal: HTML, TXT, ChatGPT report y JSON se generan desde datos enmascarados.", output.Json);
    }

    [Fact]
    public void Support_pack_manifest_uses_relative_pack_paths()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChodiagPrivacyTest-" + Guid.NewGuid().ToString("N"));
        var reports = Path.Combine(root, "reports");
        var logs = Path.Combine(root, "logs");
        Directory.CreateDirectory(reports);
        Directory.CreateDirectory(logs);

        try
        {
            var paths = AppPaths.Create(null, root, root);
            foreach (var file in new[] { paths.TxtReportPath, paths.TechnicalReportPath, paths.ChatGptReportPath, paths.JsonReportPath, paths.HtmlReportPath, paths.PrivacyManifestPath, paths.PrivacySummaryPath })
            {
                File.WriteAllText(file, "test");
            }

            File.WriteAllText(paths.LogPath, "FINAL_OUTPUTS html=C:\\Users\\ExampleUser\\Chodiag\\reports\\Chodiag-report.html gateway=192.168.1.42\n");

            var reportPaths = new ReportPaths(paths.TxtReportPath, paths.TechnicalReportPath, paths.ChatGptReportPath, paths.JsonReportPath, paths.HtmlReportPath, paths.PrivacyManifestPath, paths.PrivacySummaryPath);
            var context = new ExecutionContextInfo("0.8.17-private", PersonalityMode.Tecnico, 90, true, false, false, true, false, false, false, false, true);

            var zipPath = SupportPackService.Create(reportPaths, paths, context, EmptyAuxiliary());
            var manifestJson = File.ReadAllText(Path.Combine(reports, "support-pack-manifest.json"));
            var manifest = JsonSerializer.Deserialize<SupportPackManifest>(manifestJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.NotNull(manifest);
            Assert.All(manifest!.Files, file =>
            {
                Assert.StartsWith(file.Name.EndsWith(".log", StringComparison.OrdinalIgnoreCase) ? "logs/" : "reports/", file.PackPath);
                Assert.DoesNotContain(root, file.PackPath, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("/Users/", file.PackPath, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(":\\Users\\", file.PackPath, StringComparison.OrdinalIgnoreCase);
            });

            using var archive = ZipFile.OpenRead(zipPath);
            Assert.Contains(archive.Entries, entry => entry.FullName == "reports/Chodiag-report.html");
            // Modo enmascarado: el log va redactado y nunca el log bruto.
            Assert.DoesNotContain(archive.Entries, entry => entry.FullName == "logs/Chodiag.log");
            var logEntry = Assert.Single(archive.Entries, entry => entry.FullName == "logs/Chodiag-redacted.log");
            using var reader = new StreamReader(logEntry.Open());
            var logText = reader.ReadToEnd();
            Assert.DoesNotContain("ExampleUser", logText);
            Assert.DoesNotContain("192.168.1.42", logText);
            Assert.Contains(archive.Entries, entry => entry.FullName == "reports/support-pack-manifest.json");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static DiagnosticResult BuildSensitiveResult()
    {
        var snapshot = TestDiagnosticFactory.Snapshot();
        snapshot = snapshot with
        {
            BoardBios = snapshot.BoardBios with
            {
                DomainOrWorkgroup = "DESKTOP-01",
                CurrentUser = @"DESKTOP-01\Pepe"
            },
            Network = snapshot.Network with
            {
                Targets = new[]
                {
                    new PingTargetReport("Gateway 192.168.1.1", "192.168.1.1", 6, 6, 0, 1, 0, new long[] { 1 }),
                    new PingTargetReport("IPv6 fe80::abcd:1234", "fe80::abcd:1234%12", 6, 6, 0, 1, 0, new long[] { 1 })
                },
                Adapters = new[]
                {
                    new NetworkAdapterInfo(
                        "Realtek Adapter",
                        @"Adapter C:\Users\Pepe\driver",
                        "Ethernet",
                        "AA:BB:CC:DD:EE:FF",
                        true,
                        new[] { "192.168.1.23", "fe80::abcd:1234%12" },
                        new[] { "192.168.1.1" },
                        new[] { "10.0.0.1", "172.20.1.1" },
                        new[] { "192.168.1.23", "fe80::abcd:1234%12" },
                        new[] { "192.168.1.1" },
                        new[] { "10.0.0.1", "172.20.1.1" },
                        100_000_000,
                        true,
                        false,
                        1_000_000_000,
                        true,
                        @"Gateway 192.168.1.1 DNS 10.0.0.1 MAC AA:BB:CC:DD:EE:FF Path C:\Users\Pepe")
                },
                Message = @"Network path C:\Users\Pepe gateway 192.168.1.1 mac AA:BB:CC:DD:EE:FF"
            },
            Disks = snapshot.Disks with
            {
                FolderSizes = new[] { new FolderSizeInfo("Documents", @"C:\Users\Pepe\Documents", 1, 1, 1, false, "/Users/Pepe/private") }
            }
        };

        return TestDiagnosticFactory.ResultWithSnapshot(
            snapshot,
            new Issue("ISSUE_PRIVACY_FIXTURE", Severity.Info, "Privacy", @"Path C:\Users\Pepe IP 192.168.1.50 MAC AA:BB:CC:DD:EE:FF", new Dictionary<string, string>
            {
                ["unix"] = "/Users/Pepe/report.txt",
                ["gateway"] = "192.168.1.1"
            }));
    }

    private static void AssertDoesNotContainSensitiveData(string text)
    {
        Assert.DoesNotContain("192.168.1.", text);
        Assert.DoesNotContain("10.0.0.1", text);
        Assert.DoesNotContain("172.20.1.1", text);
        Assert.DoesNotContain("fe80::abcd:1234", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("AA:BB:CC:DD:EE:FF", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"C:\Users\Pepe", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("/Users/Pepe", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Pepe", text, StringComparison.OrdinalIgnoreCase);
    }

    private static AuxiliaryDiagnosticsReport EmptyAuxiliary()
    {
        return new AuxiliaryDiagnosticsReport(
            new DxDiagReport(false, "Omitido", string.Empty, false, "Omitido", new DxDiagSummary("No disponible", Array.Empty<DxDiagGpuInfo>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())),
            new MsInfoReport(false, "Omitido", string.Empty, false, "Omitido", new MsInfoSummary("No disponible", "No disponible", "No disponible", "No disponible", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())),
            new PowerCfgReport(false, "Omitido", string.Empty, false),
            new BatteryReport(false, "Omitido", false, string.Empty),
            new ReliabilityReport(false, "Omitido", Array.Empty<ReliabilityRecordInfo>()),
            new MinidumpReport(false, "Omitido", 0, null, Array.Empty<MinidumpInfo>()),
            new DeviceReport(false, "Omitido", Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>(), Array.Empty<DeviceInfo>()));
    }
}
