namespace ChoskyDiag.Personality;

public static class LocalTemplates
{
    public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<PersonalityMode, string>> Templates =
        new Dictionary<string, IReadOnlyDictionary<PersonalityMode, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["ISSUE_DISK_CRITICAL_FULL"] = Modes(
                "La unidad {drive} presenta ocupación crítica del {usage}%. Quedan {freeGb} GB libres.",
                "Bro, tienes {drive} hasta arriba: {usage}% usado. Libera espacio cuanto antes.",
                "Tienes mazo de mierda en {drive}: {usage}% usado. Empieza por Descargas, vídeos viejos e instaladores.",
                "Tu disco principal está muy lleno. Liberar espacio puede mejorar estabilidad y rendimiento."),
            ["ISSUE_DISK_ALMOST_FULL"] = Modes(
                "La unidad {drive} presenta ocupación elevada del {usage}%.",
                "El {drive} está bastante lleno. Conviene hacer limpieza manual.",
                "El {drive} va cargadito. Mira Descargas, vídeos y juegos que ya no uses.",
                "Tu disco principal está bastante lleno. Puedes revisar archivos grandes sin borrar nada desde la app."),
            ["ISSUE_SECONDARY_DISK_FULL"] = Modes(
                "La unidad {drive} está al {usage}% de uso.",
                "Ojo con {drive}, está casi lleno.",
                "{drive} está reventado de datos. Revisa qué hay ahí.",
                "Una unidad secundaria está casi llena. Puede afectar instalaciones o capturas."),
            ["ISSUE_HEAVY_FOLDER"] = Modes(
                "Carpeta pesada detectada: {folder}, {sizeGb} GB.",
                "{folder} pesa {sizeGb} GB. Ahí puede haber espacio fácil de recuperar.",
                "{folder} pesa {sizeGb} GB. Buena candidata para revisar morralla.",
                "{folder} ocupa bastante espacio. Revísala manualmente si necesitas liberar disco."),
            ["ISSUE_STEAM_LIBRARY_HEAVY"] = Modes(
                "Biblioteca de Steam pesada: {sizeGb} GB en {path}.",
                "Tienes media vida metida en Steam: {sizeGb} GB en {path}. Antes de tocar Windows, mira juegos que no uses.",
                "Steam está gordísimo ahí: {sizeGb} GB. Borra o mueve juegos antes de hacer inventos raros.",
                "La biblioteca de Steam ocupa {sizeGb} GB. Revisar juegos instalados puede liberar bastante espacio."),
            ["ISSUE_APPDATA_LOCAL_HEAVY"] = Modes(
                "AppData Local pesa {sizeGb} GB. Revisar con precaución.",
                "Local pesa {sizeGb} GB. Puede haber caché de launchers, navegadores y programas, pero no borres a ciegas.",
                "AppData Local tiene {sizeGb} GB de posible morralla, pero ojo: no lo arrases sin mirar.",
                "AppData Local ocupa bastante. Revisa carpetas concretas con cuidado."),
            ["ISSUE_DISK_HEALTH_NOT_AVAILABLE"] = Modes(
                "Lectura profunda de salud interna del disco no incluida.",
                "Chodiag mira espacio, tipo de disco y eventos, pero no salud interna profunda.",
                "No meto subprogramas de disco. Si huele a almacenamiento, toca mirarlo aparte.",
                "Chodiag revisa señales visibles de disco, no lectura profunda interna."),
            ["ISSUE_DISK_HEALTH_OK"] = Modes(
                "En los datos disponibles no se ven errores críticos ni desgaste preocupante.",
                "En los datos disponibles no se ven errores críticos ni desgaste preocupante.",
                "La lectura disponible pinta bien. No veo drama de disco en esos datos.",
                "Los datos disponibles no muestran señales críticas en los discos leídos."),
            ["ISSUE_DISK_HEALTH_CRITICAL_WARNING"] = Modes(
                "NVMe Critical Warning={criticalWarning} en {disk}.",
                "Ojo: el NVMe {disk} informa Critical Warning. Haz copia y revisa el disco.",
                "Ese NVMe está levantando bandera roja. Backup antes de jugar a héroes.",
                "El NVMe informa una alerta crítica. Conviene hacer copia y revisar el disco."),
            ["ISSUE_DISK_HEALTH_UNSAFE_SHUTDOWNS"] = Modes(
                "Apagados inseguros registrados en {disk}: {unsafeShutdowns}.",
                "{disk} registra {unsafeShutdowns} apagados inseguros. Puede venir de cortes, cuelgues, fuente o apagados bruscos.",
                "{disk} lleva {unsafeShutdowns} apagados a lo bruto. Revisa estabilidad/cortes si sube.",
                "Hay apagados inseguros registrados. Puede indicar cortes, cuelgues o apagados forzados."),
            ["ISSUE_NVME_MEDIA_ERRORS"] = Modes(
                "Errores de integridad NVMe en {disk}.",
                "Hay errores de integridad en {disk}. Conviene backup y revisar el disco.",
                "{disk} marca errores de integridad. Backup y ojo.",
                "El NVMe informa errores de integridad. Conviene revisar salud y copia."),
            ["ISSUE_NVME_WEAR_INFO"] = Modes(
                "Desgaste NVMe informado en {disk}: {percentageUsed}% usado.",
                "{disk} lleva {percentageUsed}% de desgaste. Normal si no sube rápido.",
                "{disk}: {percentageUsed}% gastado. No es drama, pero queda apuntado.",
                "El NVMe informa {percentageUsed}% de uso. Es informativo si no hay otros errores."),
            ["ISSUE_DISK_HEALTH_TEMP_WARNING"] = Modes(
                "Temperatura de disco elevada en {disk}: {temperature} C.",
                "{disk} está calentito: {temperature} C. Revisa ventilación si se repite.",
                "{disk} va caliente: {temperature} C. Dale aire.",
                "La lectura de disco informa temperatura elevada. Conviene vigilarlo."),
            ["ISSUE_DISK_HEALTH_TEMP_CRITICAL"] = Modes(
                "Temperatura de disco crítica en {disk}: {temperature} C.",
                "{disk} está demasiado caliente: {temperature} C. Revisa ventilación cuanto antes.",
                "{disk} va tostado: {temperature} C. No lo ignores.",
                "La lectura de disco informa temperatura crítica. Conviene revisar ventilación y carga."),
            ["ISSUE_ADMIN_MODE"] = Modes(
                "La app se ejecutó como administrador.",
                "Se ejecutó como admin, así que puede ver más sensores de lo normal.",
                "Vas como admin; por una vez eso ayuda a leer sensores.",
                "La app se ejecutó como administrador, lo que puede mejorar lectura de sensores."),
            ["ISSUE_DISK_HEALTH_FAILED"] = Modes(
                "Un disco informa estado preocupante. Prioridad: copia de seguridad.",
                "Un disco está dando mala señal. Haz backup antes de tocar nada.",
                "Ese disco huele a susto. Backup ya, y luego miras sustitución.",
                "Un disco informa un estado preocupante. Lo más prudente es hacer copia de seguridad."),
            ["ISSUE_DISK_BAD_SECTORS"] = Modes(
                "Se detectaron sectores reasignados o pendientes en {disk}.",
                "{disk} tiene sectores tocados. No lo ignores si guarda cosas importantes.",
                "{disk} ya está marcando sectores chungos. Backup y vigilancia.",
                "Hay indicios de desgaste o errores en {disk}. Conviene tener copia actualizada."),
            ["ISSUE_NVME_WEAR_HIGH"] = Modes(
                "El NVMe {disk} informa Percentage Used={percentageUsed}.",
                "El SSD {disk} lleva bastante tralla: uso reportado {percentageUsed}%.",
                "Ese NVMe ha currado bastante: {percentageUsed}% de uso reportado.",
                "El SSD informa desgaste alto. No implica fallo inmediato, pero conviene vigilarlo."),
            ["ISSUE_RAM_POSSIBLE_XMP_DISABLED"] = Modes(
                "RAM {memoryType} a {speed} MHz. Posible XMP/EXPO desactivado si el kit es más rápido.",
                "Tu RAM va a {speed} MHz. Si compraste 6000 MHz, probablemente no la estás aprovechando.",
                "La RAM va a {speed} MHz. Si pagaste por más, mira XMP/EXPO en BIOS con calma.",
                "La RAM parece funcionar a velocidad base. Solo es una pista: confirma el modelo antes de cambiar BIOS."),
            ["ISSUE_RAM_OK"] = Modes(
                "RAM {memoryType} configurada correctamente a {speed} MHz.",
                "La RAM está perfecta a {speed} MHz. Aquí no hay drama de XMP/EXPO.",
                "La RAM va fina a {speed} MHz. Por aquí no viene el problema.",
                "La RAM está configurada correctamente a {speed} MHz."),
            ["ISSUE_GPU_DRIVER_VERY_OLD"] = Modes(
                "El driver de {gpu} parece tener {ageMonths} meses. Revisa actualización oficial.",
                "El driver de la GPU está muy viejo: {ageMonths} meses aprox.",
                "Ese driver de GPU tiene polvo: {ageMonths} meses. Mira la web oficial.",
                "El driver de la gráfica parece antiguo. Puedes revisar la web oficial del fabricante."),
            ["ISSUE_GPU_DRIVER_OLD"] = Modes(
                "El driver de {gpu} parece tener {ageMonths} meses.",
                "El driver de la gráfica tiene ya {ageMonths} meses. Puede merecer actualización.",
                "Driver de GPU viejillo: {ageMonths} meses. Revisa antes de culpar al juego.",
                "El driver de la gráfica no parece reciente. Una revisión manual puede ayudar."),
            ["ISSUE_GPU_DRIVER_RECENT"] = Modes(
                "Driver NVIDIA reciente: {version}, fecha {date}.",
                "El driver NVIDIA parece reciente ({date}). Yo lo dejaría como está.",
                "Driver NVIDIA al día ({date}). No empieces por tocar esto.",
                "El driver NVIDIA parece reciente. No hay recomendación de cambiarlo ahora."),
            ["ISSUE_NETWORK_PACKET_LOSS_SERIOUS"] = Modes(
                "Pérdida de paquetes seria: {packetLoss}%. Puede afectar gaming y streaming.",
                "Tienes {packetLoss}% de pérdida. Si notas microcortes o balas que no entran, puede venir de aquí.",
                "{packetLoss}% de pérdida de paquetes. Eso en online se nota y mucho.",
                "La red muestra pérdida de paquetes relevante. Puede explicar cortes en juegos o streaming."),
            ["ISSUE_NETWORK_PACKET_LOSS"] = Modes(
                "Pérdida de paquetes detectada: {packetLoss}%.",
                "Hay algo de pérdida de paquetes: {packetLoss}%. Puede causar tirones puntuales.",
                "La conexión pierde paquetes ({packetLoss}%). Para shooters, mala señal.",
                "Se detecta pérdida de paquetes leve. Conviene repetir el test y revisar Wi-Fi/cable."),
            ["ISSUE_NETWORK_JITTER_HIGH"] = Modes(
                "Jitter elevado: {jitter} ms.",
                "La latencia baila bastante: jitter {jitter} ms.",
                "El ping va dando bandazos: {jitter} ms de jitter.",
                "La conexión no es muy estable. El jitter alto puede causar microcortes."),
            ["ISSUE_NETWORK_LATENCY_HIGH"] = Modes(
                "Latencia alta: {latency} ms de media.",
                "El ping medio es alto: {latency} ms. Para jugar se puede notar.",
                "{latency} ms de ping medio. En competitivo vas vendido.",
                "La latencia media es alta. Puede afectar juegos online y llamadas."),
            ["ISSUE_NETWORK_LATENCY_WARNING"] = Modes(
                "Latencia elevada: {latency} ms de media.",
                "El ping está algo alto: {latency} ms.",
                "{latency} ms de media. Jugable, pero no ideal.",
                "La latencia no es crítica, pero podría mejorar."),
            ["ISSUE_NETWORK_OK"] = Modes(
                "Red correcta: {packetLoss}% pérdida, jitter {jitter} ms, latencia {latency} ms.",
                "La conexión está fina: {packetLoss}% de pérdida y jitter bajísimo. Si un juego va mal, no parece culpa de tu red en este test.",
                "La red va fina: {packetLoss}% pérdida y {jitter} ms de jitter. No huele a problema de conexión.",
                "La conexión se ve estable en este test: sin pérdida y jitter bajo."),
            ["ISSUE_CPU_TEMP_CRITICAL"] = Modes(
                "Temperatura CPU crítica: {sensor} a {value}{unit}.",
                "La CPU está demasiado caliente: {value}{unit}.",
                "La CPU va ardiendo: {value}{unit}. Revisa ventilación/pasta/perfil.",
                "La CPU está muy caliente. Conviene revisar ventilación antes de sesiones largas."),
            ["ISSUE_CPU_TEMP_HIGH"] = Modes(
                "Temperatura CPU elevada: {sensor} a {value}{unit}.",
                "La CPU está calentita: {value}{unit}.",
                "La CPU está sudando: {value}{unit}. Toca mirar airflow.",
                "La CPU está algo caliente. Puede bajar rendimiento si se mantiene así."),
            ["ISSUE_GPU_TEMP_CRITICAL"] = Modes(
                "Temperatura GPU crítica: {sensor} a {value}{unit}.",
                "La GPU está demasiado caliente: {value}{unit}.",
                "La GPU va tostada: {value}{unit}. Revisa polvo, curva y caja.",
                "La GPU está muy caliente. Revisa ventilación antes de exigirla más."),
            ["ISSUE_GPU_TEMP_HIGH"] = Modes(
                "Temperatura GPU elevada: {sensor} a {value}{unit}.",
                "La GPU está calentita: {value}{unit}.",
                "La GPU está sudando: {value}{unit}. Mira polvo y airflow.",
                "La GPU está algo caliente. Puede ser normal en carga, pero conviene vigilar."),
            ["ISSUE_GPU_TEMP_OK"] = Modes(
                "Temperatura GPU normal: {value}{unit}.",
                "La GPU está a {value}{unit}, temperatura normal.",
                "La GPU va fresquita: {value}{unit}. Bien ahí.",
                "La GPU muestra temperatura normal: {value}{unit}."),
            ["ISSUE_SSD_TEMP_OK"] = Modes(
                "Temperaturas SSD normales. Máximo detectado: {maxTemp}{unit}.",
                "Los SSD están en temperatura normal. Máximo visto: {maxTemp}{unit}.",
                "Los SSD no van tostados: máximo {maxTemp}{unit}.",
                "Las temperaturas de SSD disponibles son normales. Máximo: {maxTemp}{unit}."),
            ["ISSUE_CPU_TEMP_MISSING"] = Modes(
                "No se recibió temperatura CPU desde LibreHardwareMonitor.",
                "No he podido leer temperatura CPU. Algunos PCs no la exponen y no pasa nada.",
                "La temperatura CPU no aparece. A veces la placa o permisos no la exponen.",
                "No se pudo leer temperatura CPU. Puede depender de placa, sensores o permisos."),
            ["ISSUE_DISK_TEMP_HIGH"] = Modes(
                "Temperatura de disco elevada: {sensor} a {value}{unit}.",
                "Un disco está caliente: {value}{unit}.",
                "Ese disco está caliente: {value}{unit}. Vigila ventilación y repetición.",
                "Un disco informa temperatura elevada. Vigílalo si ocurre a menudo."),
            ["ISSUE_UNEXPECTED_SHUTDOWN"] = Modes(
                "Apagados/reinicios inesperados en 30 días: {unexpectedShutdowns30d}.",
                "Se detectan apagados/reinicios inesperados. Windows no cerró de forma limpia; puede ser corte, fuente, cuelgue, temperatura, XMP/OC, driver, pantallazo o reinicio forzado.",
                "Hay apagados inesperados en eventos: {unexpectedShutdowns30d}. Conviene mirar estabilidad sin inventar causas.",
                "Se detectan apagados o reinicios inesperados. Conviene revisar contexto, repetición y estabilidad."),
            ["ISSUE_KERNEL_POWER_41"] = Modes(
                "Kernel-Power 41 detectado: {kernelPower41_30d} eventos en 30 días.",
                "Kernel-Power 41 detectado: Windows se reinició sin apagado limpio. Sin BugCheck puede apuntar a corte, fuente, bloqueo duro, botón físico, térmica o reinicio forzado.",
                "Kernel-Power 41 aparece. No dice la causa, solo que Windows no cerró limpio.",
                "Kernel-Power 41 indica reinicio sin apagado limpio. No confirma causa por sí solo."),
            ["ISSUE_EVENTLOG_6008"] = Modes(
                "EventLog 6008 detectado: {eventLog6008_30d} eventos en 30 días.",
                "Windows registró apagado anterior inesperado (EventLog 6008).",
                "EventLog 6008: Windows registró que el apagado anterior fue inesperado.",
                "Windows registró un apagado anterior inesperado."),
            ["ISSUE_BUGCHECK_RECENT"] = Modes(
                "BugChecks recientes en 30 días: {bugChecks30d}.",
                "Hay pantallazo azul registrado. Conviene revisar código, drivers, RAM/XMP, GPU y almacenamiento.",
                "Hay BSOD registrado. Conviene revisar código y contexto.",
                "Se registró un pantallazo azul. Conviene revisar el código y eventos cercanos."),
            ["ISSUE_WHEA_RECENT"] = Modes(
                "Eventos WHEA recientes en 30 días: {whea30d}.",
                "Hay eventos WHEA. Puede estar relacionado con estabilidad hardware: CPU, RAM/XMP, PCIe, GPU o voltajes.",
                "WHEA aparece en eventos. Puede ser hardware/estabilidad, hay que mirarlo con calma.",
                "Hay eventos WHEA recientes. Conviene revisar estabilidad de hardware."),
            ["ISSUE_EVENT_DISK_ERRORS"] = Modes(
                "Eventos de disco/storage recientes: {diskEvents}.",
                "Hay {diskEvents} eventos de disco/Ntfs/storage. Revisa salud de disco manualmente y haz backup si se repiten.",
                "{diskEvents} eventos de disco. Vigila si se repiten o aumentan.",
                "Hay eventos relacionados con disco o sistema de archivos."),
            ["ISSUE_EVENT_GPU_DRIVER"] = Modes(
                "Eventos GPU/driver recientes: {gpuEvents}.",
                "Hay {gpuEvents} eventos de GPU/driver. Compatible con driver gráfico, temperatura, undervolt/OC o inestabilidad.",
                "{gpuEvents} eventos de GPU/driver. Mira driver y estabilidad gráfica.",
                "El historial registra eventos relacionados con GPU o driver gráfico."),
            ["ISSUE_RIOT_VANGUARD_CRASHES"] = Modes(
                "Riot Vanguard / vgm.exe está fallando repetidamente: {count} crashes.",
                "Riot Vanguard / vgm.exe está fallando repetidamente. Es sospechoso habitual para crashes, anticheat y juegos.",
                "vgm.exe está cayendo mucho. Riot Vanguard queda como sospechoso fuerte para crashes/juegos.",
                "Riot Vanguard / vgm.exe registra fallos repetidos. Conviene revisarlo si hay crashes en juegos."),
            ["ISSUE_EVENT_WINDOWS_UPDATE"] = Modes(
                "Eventos Windows Update recientes.",
                "Windows Update tiene eventos recientes. Si hay fallos de updates, mira códigos y últimos parches.",
                "Windows Update registra eventos recientes.",
                "Hay eventos recientes de Windows Update."),
            ["ISSUE_EVENT_WHEA"] = Modes(
                "Eventos WHEA/hardware detectados.",
                "Hay eventos WHEA. Compatible con hardware, RAM/XMP, CPU, PCIe, GPU o estabilidad.",
                "WHEA aparece en eventos. Puede ser estabilidad/hardware, pero hay que mirar contexto.",
                "Se detectan eventos WHEA. Conviene revisar estabilidad, RAM/XMP, CPU, GPU o PCIe."),
            ["ISSUE_EVENTLOG_NOT_AVAILABLE"] = Modes(
                "Historial de eventos no disponible.",
                "No pude leer el Visor de eventos. El diagnóstico sigue, pero falta esa pieza.",
                "Sin eventos falta una parte importante del historial del sistema.",
                "No se pudo leer el Visor de eventos."),
            ["ISSUE_EVENTLOG_PARSE_WARNING"] = Modes(
                "Algunos logs no pudieron leerse o parsearse correctamente.",
                "Algunos logs dieron aviso de lectura/parseo. El informe sigue, pero puede faltar una parte del historial.",
                "Algún log no se pudo parsear. No rompe el diagnóstico, pero falta contexto.",
                "Hubo avisos leyendo eventos. El diagnóstico continúa con los datos disponibles."),
            ["ISSUE_DISPLAY_NOT_AVAILABLE"] = Modes(
                "Información de pantallas no disponible.",
                "No pude leer datos de monitor/pantallas.",
                "La parte de monitor no devolvió datos.",
                "No se pudo leer información de pantallas."),
            ["ISSUE_MONITOR_GENERIC"] = Modes(
                "El monitor principal aparece como genérico.",
                "El monitor principal sale como genérico. Si faltan Hz o la imagen va rara, revisa perfil/driver del monitor o cable.",
                "Windows ve el monitor como genérico. Si esperabas 144/240 Hz, revisa configuración y cable.",
                "El monitor aparece como genérico. Puede faltar EDID, perfil, driver o identificación correcta."),
            ["ISSUE_MONITOR_60HZ_GAMING"] = Modes(
                "Pantalla a 60 Hz. Si el monitor es de alta frecuencia, revisar configuración avanzada.",
                "La pantalla está a 60 Hz. Si debería ir a 144/165/240 Hz, revisa Configuración > Pantalla avanzada.",
                "Pantalla a 60 Hz. Si tienes monitor de alta frecuencia, revisa la configuración.",
                "La pantalla está a 60 Hz. Si el monitor soporta más, conviene revisar la configuración."),
            ["ISSUE_MONITOR_OK"] = Modes(
                "Monitor detectado a {hz} Hz.",
                "Monitor detectado correctamente a {hz} Hz.",
                "El monitor va a {hz} Hz. Bien.",
                "El monitor aparece configurado a {hz} Hz."),
            ["ISSUE_BACKGROUND_APPS_HEAVY"] = Modes(
                "Varias apps/launchers abiertos: {apps}.",
                "El PC no parece roto por esto: hay varios launchers/apps abiertos ({apps}) consumiendo RAM.",
                "Hay varias apps abiertas: {apps}. Eso suma RAM.",
                "Hay varias apps abiertas. Puede explicar consumo de RAM o arranque pesado."),
            ["ISSUE_STARTUP_HEAVY"] = Modes(
                "Programas de inicio detectados: {count}.",
                "Hay {count} programas de inicio. Si el arranque va lento, revisa cuáles necesitas.",
                "{count} elementos arrancan con Windows. Puede afectar al inicio si sobran.",
                "Hay bastantes programas de inicio. Conviene revisarlos manualmente si el arranque es lento."),
            ["SYSTEM_OK"] = Modes(
                "No se han detectado problemas importantes.",
                "Todo pinta bastante bien con las pruebas disponibles.",
                "No veo problemas importantes ahora mismo.",
                "No aparecen problemas importantes en este diagnóstico.")
        };

    private static IReadOnlyDictionary<PersonalityMode, string> Modes(string tecnico, string colega, string bruto, string suave)
    {
        return new Dictionary<PersonalityMode, string>
        {
            [PersonalityMode.Tecnico] = tecnico,
            [PersonalityMode.Colega] = colega,
            [PersonalityMode.ChoskyBruto] = bruto,
            [PersonalityMode.Suave] = suave
        };
    }
}
