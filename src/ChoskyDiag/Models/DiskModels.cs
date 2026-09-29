namespace ChoskyDiag.Models;

public sealed record DiskReport(
    IReadOnlyList<DiskInfo> Drives,
    IReadOnlyList<FolderSizeInfo> FolderSizes,
    DiskHealthReport DiskHealth);

public sealed record DiskInfo(
    string Name,
    string Label,
    string DriveFormat,
    string DriveType,
    string MediaType,
    bool IsReady,
    long TotalBytes,
    long FreeBytes,
    double UsedPercent);

public sealed record FolderSizeInfo(
    string Name,
    string Path,
    long SizeBytes,
    int FilesScanned,
    int DirectoriesScanned,
    bool Incomplete,
    string? Note);

/// <summary>
/// Chodiag no lee la salud interna (SMART/NVMe) de los discos: solo espacio, tipo y eventos.
/// Este registro deja constancia explícita de esa limitación en los informes.
/// </summary>
public sealed record DiskHealthReport(string Message)
{
    public static DiskHealthReport NotIncluded { get; } = new(
        "Chodiag revisa espacio, tipo de disco, eventos de almacenamiento y señales visibles de disco. No realiza lectura profunda de salud interna del disco.");
}
