using ChoskyDiag.Logging;

namespace ChoskyDiag.App;

public sealed class ConsoleTrollProgressTicker : IDisposable
{
    private static readonly TimeSpan SlowPhaseThreshold = TimeSpan.FromSeconds(15);

    private static readonly Dictionary<string, string[]> Phrases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Sistema"] =
        [
            "[SYS] Despertando a Windows de la siesta...",
            "[SYS] Preguntando al PC por qué existe...",
            "[SYS] Windows dice que todo bien. Sospechoso.",
            "[SYS] Revisando si el PC lleva tres reinicios traumáticos encima...",
            "[BIOS] Preguntando a la placa si hoy se porta bien...",
            "[CPU] Contando núcleos para ver si alguno se ha escondido...",
            "[WIN] Mirando la versión de Windows sin juzgar demasiado...",
            "[ADMIN] Comprobando si tenemos permisos o solo esperanza...",
            "[BOOT] Revisando cuánto lleva despierto este trasto...",
            "[SYS] Tomando la foto seria antes del drama...",
            "[CHOSKY] Si Windows responde rápido, hoy hay luna llena."
        ],
        ["Sensores"] =
        [
            "[SENSOR] Pidiendo temperaturas sin tocar ventiladores...",
            "[TEMP] Mirando si la GPU está fresquita o en modo tostadora...",
            "[CPU] Buscando grados Celsius con educación...",
            "[GPU] Preguntando a NVIDIA si hoy se porta bien...",
            "[SENSOR] LibreHardwareMonitor está husmeando en modo lectura...",
            "[TEMP] Si esto marca 200 grados, cerramos el chiringuito...",
            "[FAN] Escuchando ventiladores sin decirles qué hacer...",
            "[THERMAL] Separando calor real de paranoia gamer...",
            "[SENSOR] Buscando sensores que Windows esconde por vergüenza...",
            "[GPU] Mirando si el driver se levantó torcido...",
            "[CHOSKY] La temperatura no miente, pero a veces no aparece."
        ],
        ["Discos"] =
        [
            "[DISK] Buscando carpetas que se han comido el SSD...",
            "[STORAGE] Recalculando autoestima del C:\\...",
            "[APPDATA] Mirando si AppData ha engordado sin permiso...",
            "[STEAM] Contando juegos instalados que no vas a abrir nunca...",
            "[EPIC] Buscando el launcher que ocupa como un piso en Madrid...",
            "[DISK] Mirando espacio sin borrar ni un byte...",
            "[SSD] Separando disco lleno de disco roto...",
            "[CACHE] Oliendo cachés gigantes desde lejos...",
            "[XBOX] Preguntando a XboxGames cuánto mide hoy...",
            "[DOWNLOADS] Revisando la carpeta donde mueren los instaladores...",
            "[CHOSKY] No voy a borrar nada. Solo vengo a señalar culpables."
        ],
        ["Eventos"] =
        [
            "[EVENTLOG] Midiendo el drama del Visor de eventos...",
            "[POWER] Consultando al oráculo de Kernel-Power 41...",
            "[CRASH] Leyendo cadáveres de aplicaciones caídas...",
            "[BSOD] Sacando a pasear los pantallazos azules...",
            "[EVENTLOG] Windows tiene MUCHAS cosas que explicar...",
            "[WHEA] Preguntando al hardware si ha dejado pistas...",
            "[DCOM] Ignorando ruido de DistributedCOM con criterio...",
            "[TPM] Mirando TPM sin acusarlo de nada todavía...",
            "[VBS] Separando seguridad informativa de problema real...",
            "[WER] Leyendo reportes de errores sin dramatizar...",
            "[USER32] Distinguiendo apagado normal de corte seco..."
        ],
        ["Red"] =
        [
            "[NETWORK] Mirando si el router está de siesta...",
            "[PING] Tirando piedritas a Cloudflare...",
            "[DNS] Preguntando a Internet dónde vive Internet...",
            "[UPLOAD] Midiendo si puedes streamear o mandar señales de humo...",
            "[LAN] Preguntando al gateway si sigue vivo...",
            "[WIFI] Separando WiFi flojo de Internet flojo...",
            "[PACKET] Contando paquetes perdidos como calcetines...",
            "[JITTER] Midiendo temblores de red para shooters intensitos...",
            "[DNS] Si resolver nombres tarda, aquí cantará...",
            "[NET] Todo read-only: ni DNS, ni MTU, ni inventos raros.",
            "[CHOSKY] El router también tiene derecho a estar cansado."
        ],
        ["Streaming"] =
        [
            "[STREAM] Preguntando a OBS si existe o se esconde...",
            "[AUDIO] Contando micros que luego OBS no usa...",
            "[CAMERA] Buscando cámaras que Windows llama 'dispositivo genérico'...",
            "[NVENC] Preguntando al encoder si está para 1080p60 o para jubilarse...",
            "[UPLOAD] Cruzando bitrate con realidad...",
            "[OBS] Estimando streaming sin prometer milagros...",
            "[TWITCH] Calculando si 1080p60 va fino o va justo...",
            "[YOUTUBE] Mirando si 1440p60 es sueño o plan razonable...",
            "[AUDIO] Cuidado con tener tres mezcladores peleándose...",
            "[STREAM] Esto orienta, no sustituye una prueba real en OBS.",
            "[CHOSKY] Si el stream va mal, no siempre es culpa de Internet."
        ],
        ["Monitores"] =
        [
            "[MONITOR] Buscando el monitor que Windows llama genérico...",
            "[DISPLAY] Preguntando cuál es el de 144 Hz y cuál está castigado a 60...",
            "[HZ] Comprobando si estás jugando a 60 Hz sin saberlo...",
            "[EDID] Leyendo etiquetas de pantalla con lupa...",
            "[DISPLAY] Separando monitor secundario raro de problema real...",
            "[GPU] Mirando salidas de vídeo sin tocar configuración...",
            "[CAPTURE] Revisando capturadoras sin culparlas de entrada...",
            "[MONITOR] Si Windows lo llama genérico, yo también sospecho.",
            "[HZ] Los Hz no se inventan; se comprueban.",
            "[DISPLAY] Buscando pistas de cambios de pantalla...",
            "[CHOSKY] La pantalla principal manda. La secundaria protesta."
        ],
        ["Auxiliares"] =
        [
            "[DXDIAG] Preguntando a DirectX si se acuerda de algo...",
            "[MSINFO] Abriendo el libro gordo de Windows...",
            "[POWERCFG] Preguntando a energía quién impide dormir al PC...",
            "[BATTERY] Mirando batería solo si el equipo tiene batería...",
            "[DUMP] Listando minidumps sin copiarlos...",
            "[PNP] Revisando dispositivos con cara de 'yo no he sido'...",
            "[RELIABILITY] Consultando el historial de confiabilidad...",
            "[DXDIAG] Si DirectX tarda, no significa que estemos rotos...",
            "[MSINFO] Windows está escribiendo su autobiografía técnica...",
            "[AUX] Artefactos locales, timeout y cero reparaciones.",
            "[CHOSKY] Estamos leyendo pruebas, no tocando botones rojos."
        ],
        ["Reportes"] =
        [
            "[HTML] Poniendo el dashboard guapo...",
            "[REPORT] Montando el informe bonito...",
            "[GPT] Preparando el texto para que la IA no llore...",
            "[JSON] Guardando datos para los enfermos de los logs...",
            "[TXT] Traduciendo Windows a idioma humano...",
            "[TECH] Dejando evidencia técnica pegable...",
            "[PRIVACY] Tapando cosas que no hace falta enseñar...",
            "[HTML] Menos tabla infinita, más diagnóstico útil...",
            "[REPORT] Ordenando sospechosos sin vender humo...",
            "[JSON] Guardando la verdad en formato cuadrado...",
            "[CHOSKY] Si el informe pesa, es que Windows tenía cosas que contar."
        ],
        ["Support-pack"] =
        [
            "[ZIP] Empaquetando pruebas sin tocar nada raro...",
            "[PACK] Metiendo informes en la mochila...",
            "[PRIVACY] Revisando que no se cuele más de la cuenta...",
            "[ZIP] Comprimiendo evidencia local...",
            "[PACK] Añadiendo manifest con hashes...",
            "[SUPPORT] Dejando el paquete listo para soporte...",
            "[ZIP] Ni instaladores, ni dumps, ni magia negra...",
            "[PACK] Si cabe en un ZIP, Chosky sonríe un poco.",
            "[SUPPORT] Empaquetando sin borrar ni modificar nada...",
            "[ZIP] Haciendo mochila técnica con cuidado...",
            "[CHOSKY] Pack listo, pero sin meter la casa entera."
        ],
        ["Validación final"] =
        [
            "[CHECK] Comprobando que no se ha quedado nada a medias...",
            "[FINAL] Si esto sale verde, nos vamos a tomar algo...",
            "[CHOSKY] Si tarda, culpa de Windows. Si sale bien, mérito mío.",
            "[VALIDATION] Mirando que HTML, TXT, JSON y log existan...",
            "[CHECK] Revisando rutas finales...",
            "[FINAL] Comprobando que el informe no sea humo...",
            "[VALIDATION] Si falta algo, lo cantamos en log...",
            "[CHECK] Última vuelta antes de soltar el volante...",
            "[FINAL] Cerrando diagnóstico sin tocar Windows...",
            "[VALIDATION] Confirmando que no hemos roto la filosofía read-only...",
            "[CHOSKY] Último chequeo y te dejo abrir el HTML."
        ]
    };

    private static readonly Dictionary<string, string[]> SlowPhrases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Eventos"] =
        [
            "[EVENTLOG] Esto tarda porque Windows guarda traumas desde 2021...",
            "[EVENTLOG] El Visor de eventos está sacando archivadores viejos...",
            "[BSOD] Si hay pantallazos, Windows los sirve con calma."
        ],
        ["Auxiliares"] =
        [
            "[DXDIAG] DirectX está pensando fuerte. Mala señal no; solo Windows.",
            "[MSINFO] msinfo sigue escribiendo la enciclopedia del PC...",
            "[POWERCFG] Energía está tardando. No se toca nada, solo esperamos."
        ],
        ["Discos"] =
        [
            "[DISK] Las carpetas grandes no se pesan solas...",
            "[APPDATA] AppData tarda porque lleva años comiendo a escondidas...",
            "[STORAGE] Seguimos contando GB sin borrar nada."
        ],
        ["Red"] =
        [
            "[NETWORK] La red está contestando con pachorra...",
            "[PING] Seguimos midiendo latencia sin tocar el router...",
            "[UPLOAD] Si la subida tarda, al menos nos está diciendo algo."
        ],
        ["Reportes"] =
        [
            "[REPORT] Generar informes bonitos lleva más que quejarse...",
            "[HTML] El dashboard se está peinando...",
            "[JSON] Ordenando datos para que luego no duelan."
        ],
        ["Support-pack"] =
        [
            "[ZIP] El paquete sigue cerrando cremalleras...",
            "[PACK] Metiendo pruebas con cariño y sin datos de más...",
            "[SUPPORT] Soporte quiere contexto; Windows quiere tiempo."
        ]
    };

    private readonly SimpleLogger? _logger;
    private readonly bool _disabled;
    private readonly object _sync = new();
    private readonly Random _random = new();
    private readonly Dictionary<string, Queue<string>> _queues = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _cts;
    private Task? _task;
    private string _phase = "Sistema";
    private DateTimeOffset _phaseStartedAt = DateTimeOffset.Now;
    private bool _disposed;
    private bool _stopped;

    public ConsoleTrollProgressTicker(SimpleLogger? logger, bool disabled = false, string? disabledReason = null)
    {
        _logger = logger;
        _disabled = disabled;
        DisabledReason = disabledReason;
    }

    public string? DisabledReason { get; }

    public void Start()
    {
        if (_disabled)
        {
            _logger?.Info($"ProgressTickerSkipped={DisabledReason ?? "disabled"}");
            return;
        }

        if (_task is not null)
        {
            return;
        }

        try
        {
            _cts = new CancellationTokenSource();
            _task = Task.Run(() => RunAsync(_cts.Token));
            _logger?.Info("ProgressTickerStarted");
        }
        catch (Exception ex)
        {
            _logger?.Warn("ProgressTickerSkipped=start_failed", ex);
        }
    }

    public void SetPhase(string phase)
    {
        if (_disabled || string.IsNullOrWhiteSpace(phase))
        {
            return;
        }

        lock (_sync)
        {
            _phase = Phrases.ContainsKey(phase) ? phase : "Sistema";
            _phaseStartedAt = DateTimeOffset.Now;
        }

        _logger?.Info($"ProgressTickerPhase={phase}");
    }

    public void Stop()
    {
        if (_stopped)
        {
            return;
        }

        _stopped = true;
        try
        {
            _cts?.Cancel();
        }
        catch
        {
            // Ticker must never affect diagnostics.
        }

        _logger?.Info(_disabled ? $"ProgressTickerSkipped={DisabledReason ?? "disabled"}" : "ProgressTickerStopped");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _cts?.Dispose();
        _disposed = true;
    }

    private async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(_random.Next(2000, 4001)), token);
                WriteNextLine();
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger?.Warn("ProgressTickerLoopFailed; continuing diagnostics.", ex);
            }
        }
    }

    private void WriteNextLine()
    {
        string phase;
        DateTimeOffset started;
        lock (_sync)
        {
            phase = _phase;
            started = _phaseStartedAt;
        }

        var line = DateTimeOffset.Now - started > SlowPhaseThreshold && SlowPhrases.TryGetValue(phase, out var slow)
            ? slow[_random.Next(slow.Length)]
            : NextPhrase(phase);

        var original = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine(line);
        }
        finally
        {
            Console.ForegroundColor = original;
        }
    }

    private string NextPhrase(string phase)
    {
        lock (_sync)
        {
            if (!_queues.TryGetValue(phase, out var queue) || queue.Count == 0)
            {
                var source = Phrases.TryGetValue(phase, out var phrases) ? phrases : Phrases["Sistema"];
                queue = new Queue<string>(source.OrderBy(_ => _random.Next()));
                _queues[phase] = queue;
            }

            return queue.Dequeue();
        }
    }
}
