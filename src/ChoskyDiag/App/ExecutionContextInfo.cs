using ChoskyDiag.Personality;

namespace ChoskyDiag.App;

public sealed record ExecutionContextInfo(
    string Version,
    PersonalityMode Mode,
    int EventDays,
    bool SupportPack,
    bool FullPrivateData,
    bool Online,
    bool Offline,
    bool SafeMode,
    bool SkipNetwork,
    bool OnlineDrivers,
    bool MatrixIntroActive,
    bool AuxiliaryDiagnosticsExecuted)
{
    public static ExecutionContextInfo FromOptions(CliOptions options, bool matrixIntroActive)
    {
        return new ExecutionContextInfo(
            AppInfo.Version,
            options.Mode,
            options.EventDays,
            options.SupportPack,
            options.FullPrivateData,
            options.Online,
            options.Offline,
            options.SafeMode,
            options.SkipNetwork,
            options.OnlineDrivers,
            matrixIntroActive,
            !options.SafeMode);
    }

    public string PrivacyMode => FullPrivateData ? "full-private-data" : "enmascarado";
    public string NetworkMode => SkipNetwork || SafeMode ? "skip-network" : Online || FullPrivateData ? "online-speedtest" : "basic-offline";
}
