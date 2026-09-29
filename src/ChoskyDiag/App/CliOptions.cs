using ChoskyDiag.Personality;

namespace ChoskyDiag.App;

public sealed record CliOptions(
    PersonalityMode Mode,
    string? OutputDirectory,
    bool SkipNetwork,
    bool OnlineDrivers,
    bool Offline,
    bool Online,
    bool SafeMode,
    bool NoPause,
    bool FullPrivateData,
    int EventDays,
    bool SupportPack,
    bool NoIntro,
    bool ForceIntro,
    bool NoMusic,
    bool ForceMusic,
    bool NoTrollProgress,
    bool Professional,
    bool Quiet,
    bool Menu,
    string? SafeAction,
    bool SelfTest,
    bool ShowHelp,
    IReadOnlyList<string> UnknownArguments)
{
    public static CliOptions Parse(string[] args)
    {
        var mode = PersonalityMode.Colega;
        string? output = null;
        var skipNetwork = false;
        var onlineDrivers = false;
        var offline = false;
        var online = false;
        var safeMode = false;
        var noPause = false;
        var fullPrivateData = false;
        var eventDays = 30;
        var supportPack = false;
        var noIntro = false;
        var forceIntro = false;
        var noMusic = false;
        var forceMusic = false;
        var noTrollProgress = false;
        var professional = false;
        var quiet = false;
        var menu = false;
        string? safeAction = null;
        var selfTest = false;
        var showHelp = false;
        var unknown = new List<string>();

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i].Trim();
            switch (arg.ToLowerInvariant())
            {
                case "--help":
                case "-h":
                    showHelp = true;
                    break;
                case "--mode":
                    if (i + 1 < args.Length)
                    {
                        mode = ParseMode(args[++i]);
                    }
                    break;
                case "--output":
                    if (i + 1 < args.Length)
                    {
                        output = args[++i];
                    }
                    break;
                case "--skip-network":
                    skipNetwork = true;
                    break;
                case "--online-drivers":
                    onlineDrivers = true;
                    break;
                case "--offline":
                    offline = true;
                    skipNetwork = true;
                    onlineDrivers = false;
                    break;
                case "--online":
                    online = true;
                    onlineDrivers = true;
                    break;
                case "--safe-mode":
                    safeMode = true;
                    skipNetwork = true;
                    onlineDrivers = false;
                    break;
                case "--no-pause":
                    noPause = true;
                    break;
                case "--no-intro":
                    noIntro = true;
                    break;
                case "--matrix":
                case "--fun":
                    forceIntro = true;
                    break;
                case "--no-music":
                    noMusic = true;
                    break;
                case "--music":
                    forceMusic = true;
                    break;
                case "--no-troll-progress":
                    noTrollProgress = true;
                    break;
                case "--professional":
                    professional = true;
                    noIntro = true;
                    noMusic = true;
                    noTrollProgress = true;
                    break;
                case "--quiet":
                    quiet = true;
                    noTrollProgress = true;
                    break;
                case "--menu":
                    menu = true;
                    break;
                case "--self-test":
                    selfTest = true;
                    break;
                case "--full-private-data":
                    fullPrivateData = true;
                    break;
                case "--event-days":
                    if (i + 1 < args.Length && int.TryParse(args[++i], out var parsedDays))
                    {
                        eventDays = Math.Clamp(parsedDays, 1, 365);
                    }
                    break;
                case "--support-pack":
                    supportPack = true;
                    break;
                case "--open":
                    if (i + 1 < args.Length)
                    {
                        safeAction = args[++i];
                    }
                    break;
                default:
                    unknown.Add(arg);
                    break;
            }
        }

        // Las opciones restrictivas ganan siempre, sin depender del orden de los argumentos:
        // --offline o --safe-mode nunca deben acabar haciendo peticiones a Internet.
        if (offline || safeMode)
        {
            online = false;
            onlineDrivers = false;
            skipNetwork = true;
        }

        return new CliOptions(mode, output, skipNetwork, onlineDrivers, offline, online, safeMode, noPause, fullPrivateData, eventDays, supportPack, noIntro, forceIntro, noMusic, forceMusic, noTrollProgress, professional, quiet, menu, safeAction, selfTest, showHelp, unknown);
    }

    private static PersonalityMode ParseMode(string value)
    {
        return value.Trim().ToLowerInvariant() switch
        {
            "tecnico" or "técnico" => PersonalityMode.Tecnico,
            "colega" => PersonalityMode.Colega,
            "bruto" or "chosky" or "choskybruto" or "chosky-bruto" or "chosky bruto" => PersonalityMode.ChoskyBruto,
            "suave" => PersonalityMode.Suave,
            _ => PersonalityMode.Colega
        };
    }
}
