using ChoskyDiag.Analysis;
using ChoskyDiag.Models;
using ChoskyDiag.Reports;

namespace Chodiag.Tests;

public sealed class AttackPlanBuilderTests
{
    [Fact]
    public void Ethernet_100mbps_plan_mentions_cable_port_and_no_broken_card_certainty()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            Network = TestDiagnosticFactory.Snapshot().Network with
            {
                Adapters = new[]
                {
                    new NetworkAdapterInfo(
                        "Realtek PCIe 2.5GbE",
                        "Realtek Gaming 2.5GbE",
                        "Ethernet",
                        "[mac]",
                        true,
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        100_000_000,
                        true,
                        false,
                        2_500_000_000,
                        true,
                        "Ethernet negociado a 100 Mbps con capacidad inferida 2.5 Gbps.")
                }
            }
        };

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "cable Ethernet", "puerto del router/switch", "No confirma que la tarjeta de red esté rota");
    }

    [Fact]
    public void Kernel_power_plan_is_prudent_about_unclean_shutdowns()
    {
        var snapshot = WithEvents(summary: new EventSummary(0, 2, 4, 3, 2, 0, 0, 0, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>()));

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "apagado", "no se cerró correctamente", "Cruzar hora", "juegos", "No confirma fuente mala");
    }

    [Fact]
    public void Whea_plan_mentions_xmp_expo_stock_window_and_no_bad_ram_certainty()
    {
        var snapshot = WithEvents(summary: new EventSummary(0, 0, 0, 0, 0, 0, 2, 0, 0, 0, null, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>()));

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "WHEA", "XMP/EXPO", "stock 24-48h", "No confirma RAM mala");
    }

    [Fact]
    public void Gpu_tdr_plan_mentions_driver_actions_overlays_and_no_broken_gpu_certainty()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            Drivers = new DriverReport(
                new[] { new GpuDriverInfo("NVIDIA GeForce", "NVIDIA", "531.79", DateTimeOffset.Now.AddYears(-3), true) },
                new DriverUpdateCheckResult(false, "No disponible", null)),
            AdvancedDiagnostics = TestDiagnosticFactory.Snapshot().AdvancedDiagnostics with
            {
                Tdr = new TdrDiagnosticsReport(
                    3,
                    DateTimeOffset.UtcNow,
                    "Revisar",
                    "Display 4101 / nvlddmkm detectado.",
                    new[] { "Display 4101", "nvlddmkm" },
                    Array.Empty<string>())
            }
        };

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "Display 4101", "nvlddmkm", "rollback", "actualización limpia", "overlays", "No confirma GPU rota");
    }

    [Fact]
    public void Storage_plan_mentions_free_space_move_games_and_no_blind_deletes()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            Disks = TestDiagnosticFactory.Snapshot().Disks with
            {
                Drives = new[]
                {
                    new DiskInfo("C:\\", "Windows", "NTFS", "Fixed", "SSD", true, 1_000_000_000_000, 30_000_000_000, 97)
                }
            },
            Events = TestDiagnosticFactory.Snapshot().Events with
            {
                Summary = new EventSummary(0, 0, 0, 0, 0, 0, 0, 2, 0, 0, null, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>())
            }
        };

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "Liberar margen", "juegos", "moverlos a SSD", "AppData entera", "No tocar Windows");
    }

    [Fact]
    public void Usb_flapping_plan_mentions_cable_port_hub_and_no_broken_device_certainty()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            GamingDiagnostics = TestDiagnosticFactory.Snapshot().GamingDiagnostics with
            {
                UsbFlapping = new UsbFlappingReport(
                    true,
                    "USB flapping detectado.",
                    new[]
                    {
                        new UsbFlappingDevice("USB Camera", "capturadora", 2, 8, 10, 12, DateTimeOffset.UtcNow, "Sospechoso fuerte", "Cortes de vídeo/audio", "Probar puerto/cable")
                    })
            }
        };

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "Cambiar cable", "Cambiar puerto", "Evitar hub", "No confirma que el periférico sea la causa");
    }

    [Fact]
    public void Vanguard_plan_mentions_repair_overlays_and_does_not_tell_user_to_stop_playing()
    {
        var snapshot = WithEvents(events: new[]
        {
            Event("Application", "Application Error", 1000, "Error", "Faulting application name: vgm.exe Riot Vanguard", "Anticheat Crash", "Riot Vanguard / vgm.exe")
        });

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "Vanguard", "Riot", "reinstalar Vanguard", "Probar sin overlays");
        Assert.DoesNotContain("deja de jugar Valorant", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("desinstala Valorant", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void System_file_plan_mentions_manual_sfc_dism_and_not_auto_execution()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            AdvancedDiagnostics = TestDiagnosticFactory.Snapshot().AdvancedDiagnostics with
            {
                SystemFileCrashes = new SystemFileCrashReport(
                    3,
                    7,
                    new[] { "ntdll.dll", "kernelbase.dll" },
                    "Revisar",
                    "Varias apps fallan en módulos base.",
                    Array.Empty<string>())
            }
        };

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "sfc /scannow", "DISM /Online /Cleanup-Image /RestoreHealth", "Chodiag no los ejecuta");
    }

    [Fact]
    public void OneDrive_plan_mentions_pause_user_folders_and_no_delete()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            SupportCases = new SupportCasesReport(
                new[]
                {
                    new SupportCaseFinding(
                        "SUPPORT_ONEDRIVE_SYNCED_USER_FOLDERS",
                        "OneDrive en carpetas de usuario",
                        "OneDrive",
                        "Revisar",
                        "OneDrive sincroniza carpetas de usuario.",
                        new[] { "Documentos bajo OneDrive", "Escritorio bajo OneDrive" },
                        new[] { "Pausar OneDrive temporalmente" },
                        "No confirma que OneDrive sea culpable.")
                },
                Array.Empty<GameOnHddFinding>())
        };

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "Pausar OneDrive", "Documentos", "Escritorio", "No borrar carpetas");
    }

    [Fact]
    public void Multiple_antivirus_plan_mentions_main_antivirus_and_no_auto_uninstall()
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            SupportCases = new SupportCasesReport(
                new[]
                {
                    new SupportCaseFinding(
                        "SUPPORT_MULTIPLE_ANTIVIRUS",
                        "Varios antivirus/motores activos",
                        "Seguridad",
                        "Revisar",
                        "Hay más de un motor antivirus activo.",
                        new[] { "Más de un AntiVirusProduct activo" },
                        new[] { "Dejar solo un antivirus principal" },
                        "No confirma que el antivirus sea la causa.")
                },
                Array.Empty<GameOnHddFinding>())
        };

        var text = BuildPlanText(TestDiagnosticFactory.ResultWithSnapshot(snapshot));

        AssertContainsAll(text, "más de un motor antivirus", "antivirus principal", "No desinstalar automáticamente");
    }

    [Fact]
    public void Attack_plan_avoids_alarmist_certainty_and_unsafe_commands()
    {
        var result = TestDiagnosticFactory.ResultWithSnapshot(CombinedHighSignalSnapshot());

        var text = BuildPlanText(result);

        Assert.DoesNotContain("borra AppData", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("desinstala Valorant", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cambia piezas", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ejecuta SFC/DISM automáticamente", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RAM mala.", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("No confirma GPU rota", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fuente mala.", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("No confirma", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Important_steps_have_signal_human_translation_safe_action_and_not_confirmed()
    {
        var result = TestDiagnosticFactory.ResultWithSnapshot(CombinedHighSignalSnapshot());
        var steps = new AttackPlanBuilder().Build(result);

        Assert.NotEmpty(steps);
        foreach (var step in steps.Take(8))
        {
            Assert.False(string.IsNullOrWhiteSpace(step.SignalDetected));
            Assert.False(string.IsNullOrWhiteSpace(step.HumanTranslation));
            Assert.NotEmpty(step.WhatToTry ?? Array.Empty<string>());
            Assert.False(string.IsNullOrWhiteSpace(step.NotConfirmed));
        }
    }

    private static DiagnosticSnapshot CombinedHighSignalSnapshot()
    {
        return TestDiagnosticFactory.Snapshot() with
        {
            Network = TestDiagnosticFactory.Snapshot().Network with
            {
                Adapters = new[]
                {
                    new NetworkAdapterInfo("NIC", "2.5GbE", "Ethernet", "[mac]", true, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), 100_000_000, true, false, 2_500_000_000, true, "100 Mbps")
                }
            },
            Disks = TestDiagnosticFactory.Snapshot().Disks with
            {
                Drives = new[] { new DiskInfo("C:\\", "Windows", "NTFS", "Fixed", "SSD", true, 1_000_000_000_000, 30_000_000_000, 97) }
            },
            Events = TestDiagnosticFactory.Snapshot().Events with
            {
                Summary = new EventSummary(0, 2, 4, 3, 2, 1, 2, 1, 1, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, TimeSpan.FromHours(2), 0, Array.Empty<string>()),
                Events = new[] { Event("Application", "Application Error", 1000, "Error", "Faulting application name: vgm.exe Riot Vanguard", "Anticheat Crash", "Riot Vanguard / vgm.exe") }
            },
            AdvancedDiagnostics = TestDiagnosticFactory.Snapshot().AdvancedDiagnostics with
            {
                Tdr = new TdrDiagnosticsReport(3, DateTimeOffset.UtcNow, "Revisar", "Display 4101 / nvlddmkm detectado.", new[] { "Display 4101" }, Array.Empty<string>()),
                SystemFileCrashes = new SystemFileCrashReport(3, 7, new[] { "ntdll.dll", "kernelbase.dll" }, "Revisar", "Varias apps fallan en módulos base.", Array.Empty<string>())
            },
            GamingDiagnostics = TestDiagnosticFactory.Snapshot().GamingDiagnostics with
            {
                UsbFlapping = new UsbFlappingReport(true, "USB flapping", new[] { new UsbFlappingDevice("USB Camera", "capturadora", 2, 8, 10, 12, DateTimeOffset.UtcNow, "Sospechoso fuerte", "Cortes", "Probar cable") })
            }
        };
    }

    private static DiagnosticSnapshot WithEvents(EventSummary? summary = null, IReadOnlyList<EventLogSummary>? events = null)
    {
        var snapshot = TestDiagnosticFactory.Snapshot();
        return snapshot with
        {
            Events = snapshot.Events with
            {
                Summary = summary ?? snapshot.Events.Summary,
                Events = events ?? snapshot.Events.Events
            }
        };
    }

    private static EventLogSummary Event(string log, string provider, int id, string level, string message, string category, string area)
    {
        return new EventLogSummary(DateTimeOffset.UtcNow, log, provider, id, level, message, category, area, "Revisar", 6, DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow);
    }

    private static string BuildPlanText(DiagnosticResult result)
    {
        var steps = new AttackPlanBuilder().Build(result);
        return string.Join("\n", steps.Select(step => string.Join("\n", new[]
        {
            step.Title,
            step.Why,
            step.Evidence,
            step.Action,
            step.Risk,
            step.Confidence,
            step.NotConfirmed,
            step.SignalDetected,
            step.HumanTranslation,
            string.Join("\n", step.WhatToTry ?? Array.Empty<string>()),
            step.ExpectedIfImproves,
            step.IfNoChange,
            step.Hypothesis
        })));
    }

    private static void AssertContainsAll(string text, params string[] expected)
    {
        foreach (var item in expected)
        {
            Assert.Contains(item, text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
