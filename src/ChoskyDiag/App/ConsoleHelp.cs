namespace ChoskyDiag.App;

/// <summary>Ayuda de línea de comandos y self-test estático (sin diagnosticar).</summary>
internal static class ConsoleHelp
{
    public static void PrintHelp()
    {
        Console.WriteLine("Chodiag - Radiografía portable para PCs Windows");
        Console.WriteLine();
        Console.WriteLine("Uso:");
        Console.WriteLine("  Chodiag [--menu] [--mode tecnico|colega|bruto|suave] [--output RUTA] [--offline|--online|--safe-mode] [--skip-network] [--online-drivers] [--event-days 30] [--support-pack] [--no-pause] [--no-intro] [--matrix|--fun] [--music|--no-music] [--no-troll-progress|--quiet] [--professional] [--full-private-data]");
        Console.WriteLine("  Chodiag --open downloads|storage|windowsupdate|nvidia [--no-pause]");
        Console.WriteLine("  Chodiag --self-test [--no-pause]");
        Console.WriteLine();
        Console.WriteLine("Notas de seguridad:");
        Console.WriteLine("  No borra archivos, no toca el registro, no cambia servicios, no instala drivers.");
        Console.WriteLine("  Red básica: adaptador, gateway/DNS, ping a gateway/DNS/1.1.1.1/8.8.8.8, DNS lookup, jitter y packet loss.");
        Console.WriteLine("  Red online: con --online o diagnóstico completo mide download/upload contra Cloudflare Speed Test.");
        Console.WriteLine("  --online-drivers solo habilita recomendación/enlace oficial; no descarga ni instala.");
        Console.WriteLine("  --event-days N define cuántos días de eventos leer. Por defecto: 30.");
        Console.WriteLine("  --support-pack genera un ZIP en reports/ con informes, log y README read-only.");
        Console.WriteLine("  dxdiag/msinfo/powercfg/batteryreport solo se generan con --support-pack --full-private-data.");
        Console.WriteLine("  --menu fuerza el menú interactivo. Sin argumentos, el EXE abre menú por defecto.");
        Console.WriteLine("  --no-pause evita la espera final de tecla para uso en scripts.");
        Console.WriteLine("  --no-intro desactiva la intro Matrix troll. --matrix/--fun la fuerzan incluso con --no-pause.");
        Console.WriteLine("  --no-troll-progress desactiva el ticker troll continuo. --quiet también lo desactiva.");
        Console.WriteLine("  --professional desactiva intro, música y ticker troll; mantiene el mismo diagnóstico read-only.");
        Console.WriteLine("  --music fuerza música opcional si existe assets/soundtrack.mp3 o .wav; --no-music la desactiva.");
        Console.WriteLine("  --self-test valida rutas/assets sin ejecutar diagnóstico.");
        Console.WriteLine("  --full-private-data desactiva el enmascarado conservador de informes. Úsalo solo si no vas a compartirlos públicamente.");
    }

    public static void PrintSelfTest(AppPaths paths)
    {
        Console.WriteLine($"{AppInfo.ProductName} {AppInfo.Version} - self-test estático");
        Console.WriteLine("========================================");
        Console.WriteLine("No se ejecuta diagnóstico, no se ejecuta dxdiag/msinfo/powercfg y no se modifica el sistema.");
        Console.WriteLine();
        Console.WriteLine($"Base: {paths.BaseDirectory}");
        Console.WriteLine($"Reports: {paths.ReportsDirectory} ({Directory.Exists(paths.ReportsDirectory)})");
        Console.WriteLine($"Logs: {paths.LogsDirectory} ({Directory.Exists(paths.LogsDirectory)})");
        Console.WriteLine();

        PrintFileAudit("soundtrack MP3", Path.Combine(paths.BaseDirectory, "assets", "soundtrack.mp3"));
        PrintFileAudit("soundtrack WAV", Path.Combine(paths.BaseDirectory, "assets", "soundtrack.wav"));
        Console.WriteLine();
        Console.WriteLine("Disco: Chodiag revisa espacio, tipo de disco, eventos de almacenamiento y señales visibles de disco.");
        Console.WriteLine("No realiza lectura profunda de salud interna del disco ni ejecuta instaladores.");
    }

    private static void PrintFileAudit(string label, string path)
    {
        Console.WriteLine($"{label}:");
        Console.WriteLine(path);
        if (!File.Exists(path))
        {
            Console.WriteLine("Estado: no encontrado");
            Console.WriteLine();
            return;
        }

        var info = new FileInfo(path);
        Console.WriteLine("Estado: encontrado");
        Console.WriteLine($"Tamaño: {info.Length} bytes");
        var sha256 = Sha256OfFile(path);
        Console.WriteLine($"SHA256: {sha256}");
        Console.WriteLine();
    }
}
