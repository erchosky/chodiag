using ChoskyDiag.Analysis;
using ChoskyDiag.Models;

namespace Chodiag.Tests;

public sealed class DiagnosticEngineTests
{
    [Fact]
    public void Several_hot_cpu_cores_produce_one_issue_and_one_penalty()
    {
        var result = Analyze(
            Cpu("Core #1", 90), Cpu("Core #2", 91), Cpu("Core #3", 92), Cpu("Core #4", 93), Cpu("CPU Package", 93));

        var hot = Assert.Single(result.Issues, issue => issue.Code == "ISSUE_CPU_TEMP_HIGH");
        Assert.Contains("93", hot.Message);
        Assert.Equal(Analyze(Cpu("CPU Package", 93)).Score, result.Score);
    }

    [Fact]
    public void Gpu_hotspot_and_memory_junction_are_not_judged_with_core_thresholds()
    {
        var result = Analyze(
            Gpu("GPU Core", 65),
            Gpu("GPU Hot Spot", 95),
            Gpu("GPU Memory Junction", 98));

        Assert.DoesNotContain(result.Issues, issue => issue.Code is "ISSUE_GPU_TEMP_HIGH" or "ISSUE_GPU_TEMP_CRITICAL" or "ISSUE_GPU_HOTSPOT_HIGH");
        Assert.Contains(result.Issues, issue => issue.Code == "ISSUE_GPU_TEMP_OK");
    }

    [Fact]
    public void Very_hot_gpu_hotspot_is_reported_separately()
    {
        var result = Analyze(Gpu("GPU Core", 80), Gpu("GPU Hot Spot", 107));

        Assert.Contains(result.Issues, issue => issue.Code == "ISSUE_GPU_HOTSPOT_HIGH");
        Assert.DoesNotContain(result.Issues, issue => issue.Code == "ISSUE_GPU_TEMP_HIGH");
    }

    [Fact]
    public void Amd_radeon_gpu_and_intel_ssd_are_not_mistaken_for_the_cpu()
    {
        var result = Analyze(
            new SensorReading("AMD Radeon RX 7900 XTX", "Temperature", "GPU Core", 97, "C", "GpuAmd"),
            new SensorReading("INTEL SSDPEKNW010T8", "Temperature", "Temperature", 50, "C", "Storage"));

        Assert.Contains(result.Issues, issue => issue.Code == "ISSUE_GPU_TEMP_CRITICAL");
        Assert.DoesNotContain(result.Issues, issue => issue.Code.StartsWith("ISSUE_CPU_TEMP_", StringComparison.Ordinal) && issue.Code != "ISSUE_CPU_TEMP_MISSING");
        Assert.Contains(result.Issues, issue => issue.Code == "ISSUE_CPU_TEMP_MISSING");
    }

    [Fact]
    public void Amd_cpu_temperature_is_recognised_by_hardware_type()
    {
        var result = Analyze(new SensorReading("AMD Ryzen 7 5800X", "Temperature", "Core (Tctl/Tdie)", 96, "C", "Cpu"));

        Assert.Contains(result.Issues, issue => issue.Code == "ISSUE_CPU_TEMP_CRITICAL");
    }

    [Fact]
    public void Intel_distance_to_tjmax_is_not_a_temperature_alarm()
    {
        var result = Analyze(Cpu("CPU Package", 45), Cpu("Core #1 Distance to TjMax", 90));

        Assert.DoesNotContain(result.Issues, issue => issue.Code is "ISSUE_CPU_TEMP_HIGH" or "ISSUE_CPU_TEMP_CRITICAL");
    }

    [Fact]
    public void Disk_deep_health_limitation_does_not_lower_the_score()
    {
        var result = Analyze();

        Assert.DoesNotContain(result.Issues, issue => issue.Code.StartsWith("ISSUE_DISK_HEALTH", StringComparison.Ordinal));
    }

    [Fact]
    public void Score_penalises_each_issue_code_once_with_its_worst_severity()
    {
        var issues = new[]
        {
            Issue("ISSUE_USB_FLAPPING_STRONG", Severity.Warning),
            Issue("ISSUE_USB_FLAPPING_STRONG", Severity.Warning),
            Issue("ISSUE_USB_FLAPPING_STRONG", Severity.Warning),
            Issue("ISSUE_BUGCHECK_RECENT", Severity.Warning),
            Issue("ISSUE_BUGCHECK_RECENT", Severity.Critical),
        };

        Assert.Equal(100 - 10 - 25, DiagnosticEngine.CalculateScore(issues));
    }

    private static DiagnosticResult Analyze(params SensorReading[] readings)
    {
        var snapshot = TestDiagnosticFactory.Snapshot() with
        {
            Sensors = new SensorSummary(readings.Length > 0, "Test", readings)
        };
        return new DiagnosticEngine().Analyze(snapshot);
    }

    private static SensorReading Cpu(string name, float value) => new("Intel Core i7-12700K", "Temperature", name, value, "C", "Cpu");

    private static SensorReading Gpu(string name, float value) => new("NVIDIA GeForce RTX 3080", "Temperature", name, value, "C", "GpuNvidia");

    private static Issue Issue(string code, Severity severity) => new(code, severity, code, code, new Dictionary<string, string>());
}
