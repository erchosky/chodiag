using ChoskyDiag.Collectors;

namespace Chodiag.Tests;

public sealed class ApplicationCrashParserTests
{
    public static IEnumerable<object[]> CrashMessages()
    {
        yield return
        [
            """
            Faulting application name: VALORANT-Win64-Shipping.exe, version: 1.0.0.0
            Faulting module name: RiotClientServices.dll, version: 1.0.0.0
            Exception code: 0xc0000005
            """,
            "VALORANT-Win64-Shipping.exe",
            "RiotClientServices.dll",
            "0xc0000005"
        ];

        yield return
        [
            """
            Faulting application name: Discord.exe, version: 1.0.9059.0
            Faulting module name: ntdll.dll, version: 10.0.22621.0
            Exception code: 0xe0434352
            """,
            "Discord.exe",
            "ntdll.dll",
            "0xe0434352"
        ];

        yield return
        [
            """
            Nombre de la aplicación con errores: chrome.exe, versión: 126.0.0.0
            Nombre del módulo con errores: chrome_elf.dll, versión: 126.0.0.0
            Código de excepción: 0xc0000409
            """,
            "chrome.exe",
            "chrome_elf.dll",
            "0xc0000409"
        ];

        yield return
        [
            """
            Faulting application name: Game-Win64-Shipping.exe, version: 5.3.0.0
            Faulting module name: Game-Win64-Shipping.exe, version: 5.3.0.0
            Exception code: 0xc0000005
            """,
            "Game-Win64-Shipping.exe",
            "Game-Win64-Shipping.exe",
            "0xc0000005"
        ];
    }

    [Theory]
    [MemberData(nameof(CrashMessages))]
    public void ParseApplicationCrash_extracts_executable_module_and_exception_code(string message, string executable, string module, string exceptionCode)
    {
        var parsed = EventLogCollector.ParseApplicationCrash(message);

        Assert.Equal(executable, parsed.Executable);
        Assert.Equal(module, parsed.Module);
        Assert.Equal(exceptionCode, parsed.ExceptionCode);
    }
}
