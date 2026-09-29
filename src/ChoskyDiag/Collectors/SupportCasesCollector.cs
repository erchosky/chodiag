using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class SupportCasesCollector
{
    public SupportCasesReport Collect(DiagnosticSnapshot snapshot)
    {
        var findings = new List<SupportCaseFinding>();
        var gamesOnHdd = DetectGamesOnHdd(snapshot);

        AddWheaXmp(snapshot, findings);
        AddGamesOnHdd(gamesOnHdd, findings);
        AddOneDrive(snapshot, findings);
        AddDoubleAntivirus(snapshot, findings);
        AddSsdFull(snapshot, findings);
        AddUsbFlapping(snapshot, findings);
        AddRamFrankenstein(snapshot, findings);
        AddOldBios(snapshot, findings);
        AddWindowsUpdateStuck(snapshot, findings);

        return new SupportCasesReport(
            findings
                .GroupBy(f => f.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(f => SeverityRank(f.Severity)).First())
                .OrderByDescending(f => SeverityRank(f.Severity))
                .ThenBy(f => f.Category)
                .ToList(),
            gamesOnHdd);
    }

    private static void AddWheaXmp(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        var whea = snapshot.Events.Events.Where(e => e.Category == "Hardware" || e.Provider.Contains("WHEA", StringComparison.OrdinalIgnoreCase)).ToList();
        var wheaCount = whea.Sum(e => e.Count);
        var memorySignals = snapshot.Events.Events.Any(e => e.Message.Contains("memory_corruption", StringComparison.OrdinalIgnoreCase)) ||
                            snapshot.AdvancedDiagnostics.CrashCorrelations.Items.Any(c => c.Explanation.Contains("memoria", StringComparison.OrdinalIgnoreCase)) ||
                            snapshot.Events.Summary.BugCheckCount30d > 0 && snapshot.Events.Summary.UnexpectedShutdowns30d > 0;
        if (wheaCount == 0 && !memorySignals)
        {
            return;
        }

        var evidence = new List<string>();
        if (wheaCount > 0) evidence.Add($"{wheaCount} eventos WHEA en eventos leídos.");
        if (snapshot.Events.Events.Any(e => e.EventId is 17 or 18 or 19 && e.Provider.Contains("WHEA", StringComparison.OrdinalIgnoreCase))) evidence.Add("WHEA-Logger ID 17/18/19 detectado.");
        if (memorySignals) evidence.Add("BSOD/memory_corruption/reinicios inesperados presentes como contexto.");
        findings.Add(new SupportCaseFinding(
            "SUPPORT_WHEA_XMP_RAM",
            "WHEA / XMP / EXPO / RAM inestable",
            "Estabilidad",
            wheaCount >= 3 || memorySignals && wheaCount > 0 ? "Revisar" : "Info",
            "Compatible con inestabilidad de RAM/XMP/EXPO, IMC del procesador, CPU, placa, voltajes o PCIe. No confirma RAM mala por sí solo.",
            evidence,
            new[] { "Revisar si XMP/EXPO está activado.", "Probar perfil más conservador o stock 24-48h.", "MemTest/OCCT si procede.", "Revisar BIOS si CPU/placa moderna." },
            "No dice 'desactiva XMP y ya'; requiere prueba temporal y correlación con síntomas."));
    }

    private static IReadOnlyList<GameOnHddFinding> DetectGamesOnHdd(DiagnosticSnapshot snapshot)
    {
        return snapshot.Disks.FolderSizes
            .Where(folder => LooksGameLibrary(folder.Path))
            .Select(folder =>
            {
                var drive = DriveFromPath(folder.Path);
                var disk = snapshot.Disks.Drives.FirstOrDefault(d => NormalizeDrive(d.Name).Equals(drive, StringComparison.OrdinalIgnoreCase));
                return new { folder, drive, media = disk?.MediaType ?? "No disponible" };
            })
            .Where(item => item.media.Contains("HDD", StringComparison.OrdinalIgnoreCase) ||
                           item.media.Contains("hard", StringComparison.OrdinalIgnoreCase) ||
                           item.media.Contains("Fixed", StringComparison.OrdinalIgnoreCase))
            .Select(item => new GameOnHddFinding(
                item.folder.Path,
                item.drive,
                item.media,
                item.folder.SizeBytes,
                "Mover juegos modernos/pesados a SSD si sufres cargas largas, stutter por streaming de texturas o tirones. Dejar HDD para almacenamiento."))
            .OrderByDescending(item => item.SizeBytes)
            .Take(12)
            .ToList();
    }

    private static void AddGamesOnHdd(IReadOnlyList<GameOnHddFinding> gamesOnHdd, List<SupportCaseFinding> findings)
    {
        if (gamesOnHdd.Count == 0)
        {
            return;
        }

        findings.Add(new SupportCaseFinding(
            "SUPPORT_GAMES_ON_HDD",
            "Juegos modernos instalados en HDD",
            "Almacenamiento",
            "Revisar",
            "Juegos modernos instalados en disco mecánico. Compatible con cargas largas, stutter por streaming de texturas y tirones.",
            gamesOnHdd.Take(5).Select(g => $"{g.Path} ({FormatGb(g.SizeBytes)} GB, {g.MediaType})").ToList(),
            new[] { "Mover juegos pesados a SSD.", "Dejar HDD para almacenamiento.", "No todos los juegos en HDD están mal; priorizar modernos/pesados." },
            "No confirma que el HDD sea la causa si el juego no carga texturas o assets en tiempo real."));
    }

    private static void AddOneDrive(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        var evidence = new List<string>();
        var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var folders = new[]
        {
            ("Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)),
            ("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)),
            ("Pictures", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures))
        };
        foreach (var (name, path) in folders)
        {
            if (path.Contains("OneDrive", StringComparison.OrdinalIgnoreCase))
            {
                evidence.Add($"{name} está bajo OneDrive: {path}");
            }
        }

        if (snapshot.Performance.DetectedLaunchers.Any(a => a.Key == "onedrive") ||
            snapshot.Performance.TopMemoryProcesses.Any(p => p.Name.Equals("OneDrive", StringComparison.OrdinalIgnoreCase)))
        {
            evidence.Add("Proceso OneDrive activo.");
        }

        evidence.AddRange(snapshot.Disks.FolderSizes
            .Where(f => f.Path.Contains("OneDrive", StringComparison.OrdinalIgnoreCase) &&
                        (f.Path.Contains("Documents", StringComparison.OrdinalIgnoreCase) ||
                         f.Path.Contains("My Games", StringComparison.OrdinalIgnoreCase) ||
                         f.Path.Contains("Saved Games", StringComparison.OrdinalIgnoreCase)))
            .Take(4)
            .Select(f => $"Ruta de configs/saves/capturas bajo OneDrive: {f.Path}"));

        if (evidence.Count == 0)
        {
            return;
        }

        var priority = snapshot.Events.Evidence.ApplicationCrashes.Count > 0 || snapshot.GamingDiagnostics.UsbFlapping.Devices.Count > 0 ? "Revisar" : "Info";
        findings.Add(new SupportCaseFinding(
            "SUPPORT_ONEDRIVE_SYNCED_USER_FOLDERS",
            "OneDrive sincronizando Documentos/Escritorio",
            "Windows/Apps",
            priority,
            "Documentos/Escritorio están sincronizados con OneDrive. Puede afectar a juegos/apps que escriben saves, configs, logs o capturas en tiempo real.",
            evidence,
            new[] { "Revisar si el juego guarda configs/saves en Documentos.", "Pausar OneDrive para probar.", "Excluir carpetas si el usuario sabe.", "No borrar nada." },
            "No es crítico por sí solo; solo sube prioridad si coincide con stutters, crashes o problemas de guardado."));
    }

    private static void AddDoubleAntivirus(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        var av = snapshot.Security.AntivirusProducts
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (av.Count < 2)
        {
            return;
        }

        findings.Add(new SupportCaseFinding(
            "SUPPORT_MULTIPLE_ANTIVIRUS",
            "Varios antivirus/motores activos",
            "Seguridad",
            "Revisar",
            "Hay más de un antivirus activo. Eso puede duplicar escaneos, bloquear archivos y hundir rendimiento.",
            av,
            new[] { "Dejar solo un antivirus principal.", "No desinstalar automáticamente.", "Revisar protección en tiempo real." },
            "SecurityCenter no siempre expone estado exacto; revisar manualmente qué motores están activos en tiempo real."));
    }

    private static void AddSsdFull(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        foreach (var drive in snapshot.Disks.Drives.Where(d => d.IsReady && LooksSsd(d.MediaType) && d.UsedPercent >= 90))
        {
            var isSystem = drive.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase);
            var severity = isSystem && drive.UsedPercent >= 95 ? "Urgente" : "Revisar";
            findings.Add(new SupportCaseFinding(
                isSystem ? "SUPPORT_SYSTEM_SSD_CHOKED" : $"SUPPORT_SSD_CHOKED_{NormalizeDrive(drive.Name)}",
                isSystem ? "SSD del sistema sin margen" : "SSD muy lleno",
                "Almacenamiento",
                severity,
                "Un SSD muy lleno puede perder rendimiento, dejar poco margen a Windows Update, pagefile, cachés y juegos.",
                new[] { $"{drive.Name} está al {drive.UsedPercent:0.0}% usado; libre {FormatGb(drive.FreeBytes)} GB de {FormatGb(drive.TotalBytes)} GB; medio {drive.MediaType}." },
                new[] { "Liberar espacio.", "Mover juegos.", "Limpiar Downloads.", "Revisar launchers.", "No borrar AppData/Windows a ciegas." },
                "No confirma por sí solo stutter o crash, pero reduce margen del sistema."));
        }
    }

    private static void AddUsbFlapping(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        var impacted = snapshot.GamingDiagnostics.UsbFlapping.Devices
            .Where(d => d.Risk == "Sospechoso fuerte" ||
                        (d.Count24h >= 3 && d.DeviceType is "Capturadora" or "Cámara/video" or "Audio USB" or "HID/controles"))
            .ToList();
        if (impacted.Count == 0)
        {
            return;
        }

        findings.Add(new SupportCaseFinding(
            "SUPPORT_USB_FLAPPING_GAMING_STREAMING",
            "USB flapping en periféricos sensibles",
            "Periféricos",
            "Revisar",
            "Dispositivo USB reconectándose. Compatible con tirones, cortes de audio, cámara/capturadora inestable o input lag.",
            impacted.Take(6).Select(d => $"{d.DeviceName}: {d.Count1h} eventos 1h, {d.Count24h} eventos 24h, tipo {d.DeviceType}.").ToList(),
            new[] { "Probar otro puerto.", "Evitar hub.", "Cambiar cable.", "Revisar alimentación USB.", "Actualizar driver solo si hay evidencia." },
            "No confirma que el periférico sea causa si los eventos no coinciden con el síntoma."));
    }

    private static void AddRamFrankenstein(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        var modules = snapshot.Ram.Modules;
        if (modules.Count == 0)
        {
            return;
        }

        var evidence = new List<string>();
        if (modules.Count % 2 != 0) evidence.Add($"Número impar de módulos: {modules.Count}.");
        if (modules.Select(m => m.CapacityBytes).Distinct().Count() > 1) evidence.Add("Módulos con tamaños distintos.");
        if (modules.Select(m => m.Manufacturer).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1) evidence.Add("Fabricantes distintos.");
        if (modules.Select(m => m.ConfiguredClockSpeedMhz).Where(v => v is > 0).Distinct().Count() > 1) evidence.Add("Velocidades configuradas distintas.");
        var configured = modules.Select(m => m.ConfiguredClockSpeedMhz).Where(v => v is > 0).Select(v => v!.Value).ToList();
        var rated = modules.Select(m => m.SpeedMhz).Where(v => v is > 0).Select(v => v!.Value).ToList();
        if (configured.Count > 0 && rated.Count > 0 && configured.Min() < rated.Max() * 0.75) evidence.Add($"ConfiguredClockSpeed bajo frente a Speed: {configured.Min()} vs {rated.Max()} MHz.");
        if (evidence.Count == 0)
        {
            return;
        }

        var instability = snapshot.Events.Summary.WHEACount30d > 0 || snapshot.Events.Summary.BugCheckCount30d > 0 || snapshot.AdvancedDiagnostics.Tdr.Count30d > 0;
        findings.Add(new SupportCaseFinding(
            "SUPPORT_RAM_FRANKENSTEIN",
            "RAM mezclada / dual channel sospechoso",
            "Memoria",
            instability ? "Revisar" : "Info",
            "Configuración de RAM mezclada o poco óptima. Puede afectar rendimiento y estabilidad, pero no confirma fallo.",
            evidence,
            new[] { "Revisar módulos.", "Emparejar kits.", "Revisar XMP/EXPO.", "Comprobar dual channel si la placa lo permite." },
            "No marca crítico salvo que coincida con WHEA/BSOD/memory corruption."));
    }

    private static void AddOldBios(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        var biosDate = snapshot.BoardBios.BiosDate;
        if (biosDate is null)
        {
            return;
        }

        var ageYears = (DateTimeOffset.Now - biosDate.Value).TotalDays / 365.25;
        var modernCpu = LooksModernCpu(snapshot.System.CpuName);
        var hasContext = snapshot.Events.Summary.WHEACount30d > 0 ||
                         snapshot.GamingDiagnostics.UsbFlapping.Devices.Any(d => d.Risk != "Info") ||
                         snapshot.Events.Evidence.Noise.Any(e => e.GroupName.Contains("TPM", StringComparison.OrdinalIgnoreCase)) ||
                         snapshot.Events.Summary.BugCheckCount30d > 0;
        if (ageYears < 3.5 || !modernCpu && !hasContext)
        {
            return;
        }

        findings.Add(new SupportCaseFinding(
            "SUPPORT_OLD_BIOS_MODERN_CPU",
            "BIOS antigua con contexto de estabilidad",
            "Firmware",
            hasContext ? "Revisar" : "Info",
            "BIOS antigua puede afectar compatibilidad, estabilidad, USB, memoria y microcódigo, especialmente en Ryzen/Intel modernos.",
            new[] { $"BIOS {snapshot.BoardBios.BiosVersion} fecha {biosDate:yyyy-MM-dd}; CPU {snapshot.System.CpuName}; antigüedad {ageYears:0.0} años." },
            new[] { "Revisar changelog BIOS de la placa.", "Actualizar BIOS solo con cuidado y siguiendo fabricante.", "No hacerlo si el PC está inestable de electricidad." },
            "No dice actualizar BIOS urgente solo por fecha."));
    }

    private static void AddWindowsUpdateStuck(DiagnosticSnapshot snapshot, List<SupportCaseFinding> findings)
    {
        var wuErrors = snapshot.Events.Summary.WindowsUpdateErrorCount30d;
        var tiworker = snapshot.Performance.TopCpuProcesses
            .Concat(snapshot.Performance.TopMemoryProcesses)
            .Where(p => p.Name.Equals("TiWorker", StringComparison.OrdinalIgnoreCase) ||
                        p.Name.Equals("TrustedInstaller", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.CpuPercent)
            .FirstOrDefault();
        if (wuErrors == 0 && tiworker is null)
        {
            return;
        }

        var evidence = new List<string>();
        if (wuErrors > 0) evidence.Add($"{wuErrors} eventos Windows Update en 30 días.");
        if (tiworker is not null) evidence.Add($"{tiworker.Name} activo: CPU {tiworker.CpuPercent:0.0}%, RAM {FormatMb(tiworker.WorkingSetBytes)} MB.");
        findings.Add(new SupportCaseFinding(
            "SUPPORT_WINDOWS_UPDATE_SERVICING",
            "Windows Update / TiWorker trabajando o atascado",
            "Windows Update",
            wuErrors >= 3 || tiworker?.CpuPercent >= 10 ? "Revisar" : "Info",
            "Windows Update/servicing puede estar atascado o trabajando en segundo plano.",
            evidence,
            new[] { "Reiniciar.", "Dejar terminar updates.", "Revisar Windows Update.", "Si persiste, SFC/DISM manual.", "No limpiar SoftwareDistribution automáticamente." },
            "TiWorker activo puntualmente puede ser normal."));
    }

    private static bool LooksGameLibrary(string path)
    {
        return path.Contains("SteamLibrary", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("steamapps", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("Epic Games", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("XboxGames", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("Riot Games", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("Battle.net", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("Ubisoft", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("EA Games", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("Games", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksSsd(string mediaType)
    {
        return mediaType.Contains("SSD", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Contains("NVMe", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Contains("Solid", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksModernCpu(string cpu)
    {
        return cpu.Contains("Ryzen 5", StringComparison.OrdinalIgnoreCase) ||
               cpu.Contains("Ryzen 7", StringComparison.OrdinalIgnoreCase) ||
               cpu.Contains("Ryzen 9", StringComparison.OrdinalIgnoreCase) ||
               cpu.Contains("13th", StringComparison.OrdinalIgnoreCase) ||
               cpu.Contains("14th", StringComparison.OrdinalIgnoreCase) ||
               cpu.Contains("Ultra", StringComparison.OrdinalIgnoreCase) ||
               cpu.Contains("7800X3D", StringComparison.OrdinalIgnoreCase) ||
               cpu.Contains("9800X3D", StringComparison.OrdinalIgnoreCase);
    }

    private static string DriveFromPath(string path)
    {
        return path.Length >= 2 && path[1] == ':' ? path[..2] : "No disponible";
    }

    private static string NormalizeDrive(string drive)
    {
        return drive.TrimEnd('\\');
    }

    private static int SeverityRank(string severity)
    {
        return severity switch
        {
            "Urgente" => 3,
            "Revisar" => 2,
            "Info" => 1,
            _ => 0
        };
    }

}
