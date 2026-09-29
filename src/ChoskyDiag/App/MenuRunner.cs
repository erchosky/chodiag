using ChoskyDiag.Logging;

namespace ChoskyDiag.App;

public static class MenuRunner
{
    public static CliOptions? ShowInteractiveMenu(CliOptions options, SimpleLogger? logger = null)
    {
        logger?.Info("MENU_SHOWN");
        while (true)
        {
            Console.WriteLine($"{AppInfo.ProductName.ToUpperInvariant()} {AppInfo.Version}");
            Console.WriteLine();
            Console.WriteLine("Elige diagnóstico:");
            Console.WriteLine();
            Console.WriteLine("[1] Diagnóstico normal");
            Console.WriteLine("Recomendado para casi todos los casos.");
            Console.WriteLine();
            Console.WriteLine("[2] Diagnóstico completo");
            Console.WriteLine("Más profundo y más lento.");
            Console.WriteLine();
            Console.Write("Selecciona opción [1/2]: ");

            var key = Console.ReadKey(intercept: true);
            Console.WriteLine();
            logger?.Info($"MENU_SELECTION=Key:{key.Key};Char:{PrintableChar(key.KeyChar)}");
            if (key.Key == ConsoleKey.Escape)
            {
                logger?.Info("MENU_SELECTION=Escape");
                return null;
            }

            if (IsNormalDiagnosticKey(key))
            {
                logger?.Info("MENU_OPTION_NORMAL");
                Console.WriteLine("Opción 1 seleccionada: diagnóstico normal.");
                Console.WriteLine("Arrancando diagnóstico...");
                logger?.Info("MENU_AFTER_SELECTION");
                return options with
                {
                    EventDays = 90,
                    SupportPack = false,
                    FullPrivateData = false,
                    Offline = true,
                    Online = false,
                    OnlineDrivers = false,
                    SkipNetwork = false,
                    SafeAction = null,
                    SelfTest = false,
                    ShowHelp = false,
                    Menu = false
                };
            }

            if (IsCompleteDiagnosticKey(key))
            {
                logger?.Info("MENU_OPTION_COMPLETE");
                logger?.Info("MODE_COMPLETE_SELECTED");
                Console.WriteLine("Opción 2 seleccionada: diagnóstico completo.");
                Console.WriteLine("Este modo tarda más y puede generar dxdiag/msinfo/powercfg/batteryreport si aplica.");
                Console.WriteLine("Sigue siendo local, portable y read-only.");
                Console.Write("Pulsa Enter o S para iniciar. Pulsa Escape o N para volver al menú: ");
                var confirm = Console.ReadKey(intercept: true);
                Console.WriteLine();
                logger?.Info($"MENU_SELECTION=CompleteConfirm Key:{confirm.Key};Char:{PrintableChar(confirm.KeyChar)}");
                if (confirm.Key == ConsoleKey.Escape || confirm.KeyChar is 'n' or 'N')
                {
                    Console.WriteLine();
                    logger?.Info("MENU_SELECTION=CompleteCancelled");
                    continue;
                }

                if (confirm.Key is not ConsoleKey.Enter && confirm.KeyChar is not ('s' or 'S' or 'y' or 'Y'))
                {
                    Console.WriteLine("Confirmación no reconocida. Vuelvo al menú.");
                    Console.WriteLine();
                    logger?.Info("MENU_SELECTION=CompleteInvalidConfirm");
                    continue;
                }

                Console.WriteLine("Arrancando diagnóstico completo...");
                logger?.Info("MENU_AFTER_SELECTION");
                logger?.Info("COMPLETE_OPTIONS supportPack=True fullPrivateData=True eventDays=90 online=True");
                return options with
                {
                    EventDays = 90,
                    SupportPack = true,
                    FullPrivateData = true,
                    Offline = false,
                    Online = true,
                    OnlineDrivers = false,
                    SkipNetwork = false,
                    SafeAction = null,
                    SelfTest = false,
                    ShowHelp = false,
                    Menu = false
                };
            }

            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine("Pulsa 1 o 2. No hace falta Enter en este menú.");
            }
            else
            {
                Console.WriteLine("Elige 1 o 2. También valen D1/D2 y NumPad1/NumPad2.");
            }

            Console.WriteLine();
        }
    }

    private static bool IsNormalDiagnosticKey(ConsoleKeyInfo key)
    {
        return key.Key is ConsoleKey.D1 or ConsoleKey.NumPad1 || key.KeyChar == '1';
    }

    private static bool IsCompleteDiagnosticKey(ConsoleKeyInfo key)
    {
        return key.Key is ConsoleKey.D2 or ConsoleKey.NumPad2 || key.KeyChar == '2';
    }

    private static string PrintableChar(char value)
    {
        return char.IsControl(value) ? $"U+{(int)value:X4}" : value.ToString();
    }
}
