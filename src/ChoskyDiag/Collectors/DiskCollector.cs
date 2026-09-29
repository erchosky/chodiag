using ChoskyDiag.Logging;
using ChoskyDiag.Models;

namespace ChoskyDiag.Collectors;

public sealed class DiskCollector
{
    private const int MaxFolderEntries = 150_000;
    private readonly SimpleLogger _logger;

    public DiskCollector(SimpleLogger logger)
    {
        _logger = logger;
    }

    /// <summary>Trabajo síncrono (recorre carpetas); se ejecuta vía CollectorRunner en segundo plano.</summary>
    public Task<DiskReport> CollectAsync(CancellationToken cancellationToken)
    {
        try
        {
            var drives = CollectDrives();
            var folderSizes = CollectFolderSizes(cancellationToken);
            return Task.FromResult(new DiskReport(drives, folderSizes, DiskHealthReport.NotIncluded));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Warn("Disk collection failed.", ex);
            return Task.FromResult(new DiskReport(
                Array.Empty<DiskInfo>(),
                Array.Empty<FolderSizeInfo>(),
                DiskHealthReport.NotIncluded));
        }
    }

    private IReadOnlyList<DiskInfo> CollectDrives()
    {
        var drives = new List<DiskInfo>();
        var mediaTypes = CollectLogicalDiskMediaTypes();

        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                drives.Add(ToDiskInfo(drive, mediaTypes.TryGetValue(drive.Name.TrimEnd('\\'), out var mediaType) ? mediaType : "No disponible"));
            }
        }
        catch (Exception ex)
        {
            _logger.Warn("Drive enumeration failed.", ex);
        }

        return drives;
    }

    private IReadOnlyList<FolderSizeInfo> CollectFolderSizes(CancellationToken cancellationToken)
    {
        var folders = new List<FolderSizeInfo>();

        foreach (var path in GetInterestingFolders())
        {
            try
            {
                if (Directory.Exists(path))
                {
                    folders.Add(CalculateFolderSize(path, cancellationToken));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.Warn($"Folder candidate skipped: {path}", ex);
            }
        }

        return folders.OrderByDescending(folder => folder.SizeBytes).ToList();
    }

    private DiskInfo ToDiskInfo(DriveInfo drive, string mediaType)
    {
        try
        {
            if (!drive.IsReady)
            {
                return new DiskInfo(drive.Name, string.Empty, string.Empty, drive.DriveType.ToString(), mediaType, false, 0, 0, 0);
            }

            var used = drive.TotalSize - drive.AvailableFreeSpace;
            var percent = drive.TotalSize > 0 ? used * 100d / drive.TotalSize : 0;
            return new DiskInfo(drive.Name, drive.VolumeLabel, drive.DriveFormat, drive.DriveType.ToString(), mediaType, true, drive.TotalSize, drive.AvailableFreeSpace, percent);
        }
        catch (Exception ex)
        {
            _logger.Warn($"Drive read failed: {drive.Name}", ex);
            return new DiskInfo(drive.Name, string.Empty, string.Empty, drive.DriveType.ToString(), mediaType, false, 0, 0, 0);
        }
    }

    private IReadOnlyDictionary<string, string> CollectLogicalDiskMediaTypes()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!OperatingSystem.IsWindows())
        {
            return result;
        }

        try
        {
            foreach (var logical in Wmi.Query("SELECT DeviceID FROM Win32_LogicalDisk WHERE DriveType=3", _logger))
            {
                var deviceId = logical.StringValue("DeviceID");
                if (string.IsNullOrWhiteSpace(deviceId))
                {
                    continue;
                }

                var partitions = Wmi.Query($"ASSOCIATORS OF {{Win32_LogicalDisk.DeviceID='{deviceId}'}} WHERE AssocClass=Win32_LogicalDiskToPartition", _logger);
                foreach (var partition in partitions)
                {
                    var partitionId = partition.StringValue("DeviceID");
                    if (string.IsNullOrWhiteSpace(partitionId))
                    {
                        continue;
                    }

                    var escaped = partitionId.Replace("\\", "\\\\").Replace("'", "\\'");
                    var disks = Wmi.Query($"ASSOCIATORS OF {{Win32_DiskPartition.DeviceID='{escaped}'}} WHERE AssocClass=Win32_DiskDriveToDiskPartition", _logger);
                    var disk = disks.FirstOrDefault();
                    if (disk is null)
                    {
                        continue;
                    }

                    result[deviceId] = BestMediaType(
                        disk.StringValue("MediaType", string.Empty),
                        disk.StringValue("Model", string.Empty),
                        disk.StringValue("Description", string.Empty));
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.Warn("Logical disk media type collection failed.", ex);
        }

        return result;
    }

    private static string BestMediaType(string mediaType, string model, string description)
    {
        var text = $"{mediaType} {model} {description}";
        if (text.Contains("SSD", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("NVMe", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Solid", StringComparison.OrdinalIgnoreCase))
        {
            return "SSD";
        }

        if (text.Contains("HDD", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Hard Disk", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Fixed hard disk", StringComparison.OrdinalIgnoreCase))
        {
            return "HDD";
        }

        return string.IsNullOrWhiteSpace(mediaType) ? "No disponible" : mediaType;
    }

    private static IEnumerable<string> GetInterestingFolders()
    {
        var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        yield return Path.Combine(user, "Downloads");
        yield return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        yield return Path.Combine(programFiles, "Steam", "steamapps", "common");
        yield return Path.Combine(programFilesX86, "Steam", "steamapps", "common");
        yield return Path.Combine(programFiles, "Epic Games");
        yield return Path.Combine(programFilesX86, "Epic Games");
        yield return @"C:\XboxGames";
        yield return @"D:\SteamLibrary\steamapps\common";
        yield return @"D:\Games";
    }

    private FolderSizeInfo CalculateFolderSize(string path, CancellationToken cancellationToken)
    {
        var filesScanned = 0;
        var dirsScanned = 0;
        var incomplete = false;
        long total = 0;

        try
        {
            var pending = new Stack<string>();
            pending.Push(path);

            while (pending.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var current = pending.Pop();
                dirsScanned++;

                try
                {
                    foreach (var file in Directory.EnumerateFiles(current))
                    {
                        try
                        {
                            total += new FileInfo(file).Length;
                            filesScanned++;
                            if (filesScanned >= MaxFolderEntries)
                            {
                                incomplete = true;
                                pending.Clear();
                                break;
                            }
                        }
                        catch
                        {
                            incomplete = true;
                        }
                    }

                    if (filesScanned >= MaxFolderEntries)
                    {
                        break;
                    }

                    foreach (var directory in Directory.EnumerateDirectories(current))
                    {
                        pending.Push(directory);
                    }
                }
                catch
                {
                    incomplete = true;
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Warn($"Could not scan folder size: {path}", ex);
            incomplete = true;
        }

        return new FolderSizeInfo(Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } name ? name : path, path, total, filesScanned, dirsScanned, incomplete, incomplete ? "Escaneo parcial por permisos, errores o límite de seguridad." : null);
    }

}
