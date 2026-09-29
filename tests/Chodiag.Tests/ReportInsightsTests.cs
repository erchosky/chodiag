using ChoskyDiag.Analysis;
using ChoskyDiag.Reports;

namespace Chodiag.Tests;

public sealed class ReportInsightsTests
{
    [Fact]
    public void Ethernet_100mbps_is_real_problem_and_recommendation()
    {
        var result = TestDiagnosticFactory.ResultWithIssues(
            new Issue("ISSUE_ETHERNET_LINK_100MBPS", Severity.Warning, "Ethernet negociado a 100 Mbps", "Cable sospechoso.", new Dictionary<string, string>()));

        Assert.Contains(ReportInsights.RealProblems(result), issue => issue.Code == "ISSUE_ETHERNET_LINK_100MBPS");
        Assert.Contains(ReportInsights.Recommendations(result), recommendation => recommendation.Contains("cable Ethernet", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Full_system_disk_is_real_problem_and_recommendation()
    {
        var result = TestDiagnosticFactory.ResultWithIssues(
            new Issue("ISSUE_DISK_CRITICAL_FULL", Severity.Critical, "Disco lleno", "C: está lleno.", new Dictionary<string, string>()));

        Assert.Contains(ReportInsights.RealProblems(result), issue => issue.Code == "ISSUE_DISK_CRITICAL_FULL");
        Assert.Contains(ReportInsights.Recommendations(result), recommendation => recommendation.Contains("disco principal", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Multiple_antivirus_support_issue_is_real_problem()
    {
        var result = TestDiagnosticFactory.ResultWithIssues(
            new Issue("SUPPORT_MULTIPLE_ANTIVIRUS", Severity.Warning, "Varios antivirus", "Hay más de un antivirus activo.", new Dictionary<string, string>()));

        Assert.Contains(ReportInsights.RealProblems(result), issue => issue.Code == "SUPPORT_MULTIPLE_ANTIVIRUS");
    }

    [Fact]
    public void Kernel_power_and_whea_are_real_problems()
    {
        var result = TestDiagnosticFactory.ResultWithIssues(
            new Issue("ISSUE_KERNEL_POWER_41", Severity.Warning, "Kernel-Power", "Apagado inesperado.", new Dictionary<string, string>()),
            new Issue("ISSUE_WHEA_RECENT", Severity.Warning, "WHEA", "Error hardware.", new Dictionary<string, string>()));

        var problems = ReportInsights.RealProblems(result);

        Assert.Contains(problems, issue => issue.Code == "ISSUE_KERNEL_POWER_41");
        Assert.Contains(problems, issue => issue.Code == "ISSUE_WHEA_RECENT");
        Assert.Contains(ReportInsights.Recommendations(result), recommendation => recommendation.Contains("fuente", StringComparison.OrdinalIgnoreCase));
    }
}
