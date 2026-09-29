using ChoskyDiag.Collectors;
using ChoskyDiag.Models;

namespace Chodiag.Tests;

public sealed class EventLogClassificationTests
{
    [Theory]
    [InlineData("System", "Microsoft-Windows-Kernel-Power", 41, "The system has rebooted without cleanly shutting down first.", "Power", "Kernel-Power 41")]
    [InlineData("System", "EventLog", 6008, "The previous system shutdown was unexpected.", "Power", "EventLog 6008")]
    [InlineData("System", "Microsoft-Windows-WER-SystemErrorReporting", 1001, "BugcheckCode 30 BugcheckParameter1 0x0", "BSOD", "Pantallazo azul")]
    [InlineData("System", "Microsoft-Windows-WHEA-Logger", 18, "A fatal hardware error has occurred.", "Hardware", "Error hardware/WHEA")]
    [InlineData("System", "Microsoft-Windows-WHEA-Logger", 19, "A corrected hardware error has occurred.", "Hardware", "Error hardware/WHEA")]
    [InlineData("System", "Display", 4101, "Display driver nvlddmkm stopped responding and has recovered.", "GPU/Driver TDR", "Driver GPU reset / TDR")]
    [InlineData("System", "nvlddmkm", 0, "The description for Event ID 0 from source nvlddmkm cannot be found.", "GPU/Driver TDR", "Driver GPU reset / TDR")]
    [InlineData("System", "Ntfs", 55, "A corruption was discovered in the file system structure.", "Disk", "Disco o sistema de archivos")]
    [InlineData("System", "Microsoft-Windows-Kernel-Boot", 153, "Virtualization-based security is disabled.", "Security/Virtualization", "VBS desactivado")]
    [InlineData("System", "User32", 1074, "The process C:\\Windows\\System32\\RuntimeBroker.exe has initiated the restart.", "Shutdown", "Apagado/reinicio iniciado")]
    public void Classify_known_events_preserves_category_and_area(string log, string provider, int eventId, string message, string expectedCategory, string expectedArea)
    {
        var classification = EventLogCollector.Classify(log, provider, eventId, message);

        Assert.Equal(expectedCategory, classification.Category);
        Assert.Equal(expectedArea, classification.SuspectedArea);
    }

    [Theory]
    [InlineData("DistributedCOM", 10016, "The application-specific permission settings do not grant Local Activation permission.", "DistributedCOM", "ignorar por ahora")]
    [InlineData("Microsoft-Windows-TPM-WMI", 1796, "The trusted platform module encountered an informational event.", "TPM", "ignorar por ahora")]
    [InlineData("Display", 4123, "High dynamic range can be enabled on this display.", "Display/HDR", "ignorar por ahora")]
    public void Noise_events_keep_expected_importance(string provider, int eventId, string message, string expectedCategory, string expectedImportance)
    {
        var classification = EventLogCollector.Classify("System", provider, eventId, message);
        var summary = new EventLogSummary(
            DateTimeOffset.UtcNow,
            "System",
            provider,
            eventId,
            "Error",
            message,
            classification.Category,
            classification.SuspectedArea,
            classification.Recommendation,
            1,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

        Assert.Equal(expectedCategory, classification.Category);
        Assert.Equal(expectedImportance, EventLogCollector.ImportanceOf(summary));
    }

    [Fact]
    public void Windows_error_reporting_keeps_context_classification()
    {
        var classification = EventLogCollector.Classify(
            "Application",
            "Windows Error Reporting",
            1001,
            "Fault bucket, type 0 Event Name: APPCRASH Response: Not available");

        Assert.Equal("Windows Error Reporting", classification.Category);
        Assert.Equal("Windows Error Reporting", classification.SuspectedArea);
    }
}
