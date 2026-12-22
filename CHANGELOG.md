# CHANGELOG

## Sin publicar - 2026-12-22

Estado: rediseño del informe HTML. El diagnóstico y las puntuaciones no cambian.

### Changed

- Informe HTML más sobrio y legible: sin degradados ni brillos, un solo menú por tamaño de pantalla, tablas que no ensanchan la página y versión para imprimir.
- El radar pasa a ser una lista de barras por áreas, de peor a mejor, con la puntuación escrita.
- Las barras de puntuación usan rojo o ámbar cuando la nota es baja (antes salían siempre en verde).

### Fixed

- Faltaba la etiqueta `viewport`: en el móvil el informe se veía en miniatura.

### Added

- `ExampleReportTests`: pasa un PC inventado por el motor real y, con `CHODIAG_EXAMPLE_REPORT`, guarda el informe.

## v0.8.19-private - 2026-09-29

Estado: actualización de plataforma, sin cambios funcionales.

### Changed

- .NET 8 → **.NET 10 (LTS)**: SDK `10.0.400` en `global.json` y `TargetFramework` `net10.0-windows` en la app y los tests. El ejecutable portable self-contained incluye ya el runtime de .NET 10.
- `System.Management` y `System.Diagnostics.EventLog` 10.0.12; `Microsoft.NET.ILLink.Tasks` 10.0.12 (sigue fijado para que el lock file cubra el publish single-file).
- Tests: xUnit 2 → **xUnit v3** sobre Microsoft.Testing.Platform (el runner de `dotnet test` en .NET 10). Se retiran `Microsoft.NET.Test.Sdk` y `xunit.runner.visualstudio`; el comando pasa a `dotnet test --solution ChoskyDiag.sln`.
- CI con `actions/checkout@v5` y `actions/setup-dotnet@v5`.
- Lock files regenerados; `dotnet list package --vulnerable` sin avisos.

## v0.8.18-private - 2026-09-28

Estado: revisión de bugs, privacidad, robustez y limpieza de código. El diagnóstico sigue siendo portable y read-only.

### Fixed

- **Timeouts y paralelismo de collectors reales.** Varios collectors (discos, Visor de eventos, USB) hacían su trabajo síncrono antes del primer `await`, así que se ejecutaban en serie en el hilo principal y su timeout nunca llegaba a aplicarse. Ahora todos corren en segundo plano, en paralelo y con timeout efectivo (incluidos los síncronos: sistema, placa/BIOS, RAM, sensores, pantallas y seguridad).
- **Score hundido por repetición.** Cada sensor o dispositivo con el mismo problema restaba por separado (ocho núcleos a 90 °C = -80). Ahora cada código de problema penaliza una sola vez, con su peor severidad, y las temperaturas generan un único aviso por componente con el sensor más caliente.
- **Sensores mal clasificados.** Cualquier hardware con "AMD" o "Intel" en el nombre contaba como CPU: una GPU Radeon o un SSD Intel generaban falsos "CPU a 100 °C / throttling", y las CPU AMD (`Core (Tctl/Tdie)`) no se reconocían. Se usa el tipo de hardware real de LibreHardwareMonitor y un clasificador único (`SensorClassifier`).
- El hotspot y la memoria VRAM (`Memory Junction`) se juzgaban con los umbrales del núcleo GPU, y "Memory Junction" se usaba como hotspot en el delta Core/Hotspot. Ahora tienen umbrales propios y el delta usa solo el hotspot real. Los sensores Intel "Distance to TjMax" ya no se interpretan como temperatura.
- El score restaba 3 puntos en todas las ejecuciones por la "lectura profunda de disco no incluida", una limitación fija del producto; y la confianza máxima alcanzable era 4/5.
- Una rama del razonamiento sobre discos era inalcanzable; la sospecha de disco muestra ahora el texto prudente correcto (eventos de storage sin lectura de salud).
- Jitter de red calculado mezclando los pings de todos los destinos en una serie: los saltos gateway→Internet lo inflaban. Ahora es la media del jitter de cada destino. Los pings a los destinos van en paralelo (antes, con la red caída, agotaban el timeout y se perdía el informe de red entero) y se prefiere el adaptador con gateway frente a adaptadores virtuales.
- dxdiag/msinfo32/powercfg quedaban en ejecución si el collector se cancelaba; y si fallaban, se leía el artefacto de una ejecución anterior como si fuera nuevo.
- Los dispositivos con problema solo se buscaban entre los 160 primeros dispositivos PnP.
- `--offline --online` o `--online-drivers --safe-mode` dependían del orden: ahora las opciones restrictivas ganan siempre.
- Handles de proceso sin liberar en el collector de rendimiento.

### Privacy

- En modo enmascarado las direcciones IPv6 globales de los adaptadores salían completas en el JSON (solo se ocultaban las `fe80::`). Se enmascaran como las IPv4 y las listas `*Raw` de red ya no conservan direcciones completas.
- El nombre del equipo y del usuario se ocultan también dentro de textos libres (mensajes de eventos, logs), no solo en sus campos.
- El log crecía sin límite entre ejecuciones y el support-pack enmascarado lo incluía entero, con rutas `C:\Users\<usuario>` y datos de ejecuciones anteriores (incluso de `--full-private-data`). Ahora cada ejecución empieza log nuevo (se conserva el anterior como `.previous.log`) y el support-pack enmascarado lleva `Chodiag-redacted.log`.

### Changed

- Si la carpeta del EXE no permite escribir (Program Files, unidad protegida...), informes y logs van a `%LOCALAPPDATA%\Chodiag` en lugar de fallar.
- Los argumentos no reconocidos se avisan en consola y log en lugar de ignorarse en silencio.
- `Program.cs` (500 líneas) dividido en `DiagnosticRunner`, `CollectorRunner`, `FallbackReports` y `ConsoleHelp`. `DiagnosticEngine`, `NetworkCollector`, `HumanReportGenerator` (incluido un método de 500 líneas), `AttackPlanBuilder`, `ReportInsights` y `AuxiliaryDiagnosticsCollector` divididos en clases parciales por área.

### Removed

- Código muerto de "salud profunda de disco" (modelos SMART/NVMe, reglas, textos y redacción de un stub que siempre devolvía vacío) y el estado duplicado `NativeDiskHealthStatus`.
- ~25 copias de helpers de formato (`FormatGb`, `FormatMb`, `FormatLinkSpeed`, `FormatSeverity`, `FormatDate`, `Sha256`), 4 copias de clasificadores de sensores y 2 de `BuildLimitations`.
- Sobrecarga sin uso en `SupportPackService`, parámetro sin uso en el runner y `using` sin uso.

### Tests

- De 50 a 69 tests: motor de diagnóstico (antes sin tests), sensores, score, CLI, rutas, rotación de log, jitter, timeouts de collectors y privacidad (IPv6, nombre de equipo, log del support-pack).
- CI en GitHub Actions: restore bloqueado, build con warnings como error, tests y formato.

## Archive maintenance - 2026-07-22

### Fixed

- `wevtutil.exe` se termina junto con su arbol de procesos si la lectura XML agota el timeout o se cancela, evitando procesos auxiliares huerfanos.
- Formato de codigo normalizado y documentacion de estado alineada con `0.8.17-private`.

### Changed

- Dependencias `System.Diagnostics.EventLog`, `System.Management` y `xunit` actualizadas solo dentro de su linea compatible.
- Lock files de NuGet habilitados para restauraciones reproducibles a largo plazo.
- `.gitignore` protege archivos `.env` y conserva un `.env.example` seguro que documenta que esta version no necesita variables de entorno.
- El fixture de privacidad usa una identidad ficticia y ya no conserva un nombre de usuario local real.

## v0.8.17-private - 2026-06-22

Estado: hotfix crítico de privacidad y readiness de release.

### Fixed

- Privacy hotfix para JSON: `NetworkReport` en modo normal enmascara IPs privadas, gateways, DNS, MACs, rutas de usuario y direcciones IPv6 link-local antes de exportar.
- Support-pack manifest usa rutas relativas dentro del pack (`reports/...`, `logs/...`) en vez de rutas absolutas locales.
- Tests de privacidad cubren JSON normal, manifiesto de privacidad y manifest de support-pack.
- Packaging limpia ZIPs antiguos de `dist/` y bloquea reports/logs reales en el portable final.

### Safety

- Sin cambios de diagnóstico, scoring, EventLog, ReasoningEngine, AttackPlan ni HTML visual.
- La app sigue siendo portable y read-only.

## v0.8.16-private - 2026-06-21

Estado: diagnóstico Ethernet Link Speed añadido a Network Health, Reasoning y Plan de Ataque.

### Changed

- Network collector detecta velocidad negociada actual, capacidad gigabit inferida y marca Ethernet a 100 Mbps como sospecha fuerte solo si el adaptador parece soportar 1Gbps o más.
- Network Health penaliza el enlace cableado a 100 Mbps y añade motivo humano orientado a cable, puerto, switch o mala negociación.
- Problemas reales, Reasoning Engine, Knowledge Base y Plan de Ataque incluyen playbook específico para cable/puerto Ethernet a 100 Mbps.
- HTML, informe humano, informe técnico, ChatGPT report y JSON muestran velocidad negociada, capacidad inferida, lectura y pruebas recomendadas.

### Safety

- Solo lectura: no cambia DNS, MTU, firewall, rutas, servicios ni propiedades del adaptador.
- El HTML del usuario mantiene contenido de diagnóstico del PC y no mezcla auditoría/deuda técnica interna del código.

## v0.8.14-private - 2026-06-21

Estado: HTML premium final y ChatGPT report más útil.

### Changed

- HTML reorganizado para lectura delante del usuario: diagnóstico rápido, Plan de Ataque, problemas reales, sospechas, lo bueno, ruido, evidencias y detalle técnico plegado.
- Dashboard visual con sidebar sticky, navegación interna, radar de seis dimensiones, cards de salud y barras animadas CSS.
- Copy buttons sin dependencias externas para valores clave del informe.
- Evidencias técnicas separan lo importante de ruido/contexto y pliegan tablas largas con `details/summary`.
- Plan de Ataque queda como sección estrella con playbooks completos y pasos interpretables.
- ChatGPT report incluye playbooks activados, evidencias exactas, qué no confirma y ruido descartado/contextual.

### Safety

- Sin CDN, sin fuentes remotas y sin llamadas externas para renderizar el HTML.
- Sin reparaciones automáticas, sin borrar, sin cerrar procesos y sin modificar Windows.
- No se mezcla auditoría interna del código con el diagnóstico del PC.

## v0.8.13-private - 2026-06-21

Estado: Plan de Ataque convertido a playbooks de diagnóstico.

### Changed

- Cada paso del Plan de Ataque incluye señal detectada, traducción humana, evidencia exacta, hipótesis, prueba segura, cómo interpretar si mejora, qué hacer si no mejora y qué no confirma.
- Playbooks específicos para GPU/driver/TDR, RAM/XMP/EXPO, Riot Vanguard/Valorant, Kernel-Power/apagados, storage/disco, red/bufferbloat, USB/periféricos y módulos base de Windows.
- HTML Premium muestra el Plan de Ataque como sección principal con formato de playbook.
- ChatGPT report exporta el Plan de Ataque completo para que el análisis externo tenga evidencias y contraindicaciones claras.

### Safety

- No ejecuta reparaciones.
- No cambia Windows, drivers, registro, servicios, firewall, BIOS, red ni archivos del usuario.
- SFC/DISM, rollback de driver, XMP off, QoS/DNS o cambios físicos se mencionan solo como pruebas manuales para técnico/usuario.

## v0.8.12-private - 2026-06-21

Estado: inteligencia gaming/hardware integrada, read-only.

### Added

- GPU Hotspot Delta Detector: calcula GPU Hotspot - GPU Core cuando LibreHardwareMonitor expone ambos sensores.
- Hardware Acceleration Risk Detector para Chrome, Edge, Discord, Opera, Brave, OBS y Streamlabs, elevado solo si hay contexto GPU/TDR/monitor.
- USB Topology View simplificada por controlador/root hub desde WMI en modo solo lectura.
- Reglas Knowledge Base: `GPU_HOTSPOT_DELTA_HIGH`, `GPU_HOTSPOT_DELTA_EXTREME`, `DISCORD_HARDWARE_ACCELERATION_CONTEXT`, `CHROME_HARDWARE_ACCELERATION_CONTEXT`, `MULTI_MONITOR_ACCELERATION_CONTEXT`, `USB_HIGH_TRAFFIC_SHARED_CONTROLLER`.
- Integración en Reasoning Engine, Attack Plan, HTML Premium, TXT humano, TXT técnico, ChatGPT report y JSON.

### Safety

- Sin reparaciones automáticas.
- Sin cerrar procesos, tocar registro, servicios, firewall, drivers, BIOS, red o configuración de Windows.
- USB topology no modifica score y solo se presenta como contexto si hay síntomas.

## v0.8.11-private - 2026-06-21

Estado: casos reales extra de soporte gaming/Windows.

### Added

- Support Cases estructurados en JSON/HTML/TXT/ChatGPT.
- WHEA/XMP/EXPO/RAM inestable como lectura prudente, sin afirmar RAM mala.
- Juegos en HDD cruzando rutas de launchers con tipo de medio de la unidad cuando Windows lo expone.
- OneDrive sincronizando Documentos/Escritorio/Imágenes y rutas de configs/saves como contexto.
- Varios antivirus/motores de seguridad activos.
- SSD muy lleno y C: con menos margen como señal más fuerte.
- USB flapping reforzado para capturadoras, cámaras, audio USB e HID.
- RAM mezclada / dual channel sospechoso.
- BIOS antigua con CPU moderna o contexto WHEA/USB/TPM/BSOD.
- Windows Update/TiWorker/servicing trabajando o atascado.

### Changed

- Los discos ahora incluyen `MediaType` cuando WMI permite mapear unidad lógica a disco físico.
- Reasoning Engine, Knowledge Base, Plan de Ataque, HTML, TXT humano, TXT técnico y ChatGPT report consumen Support Cases.

### Safety

- Sin reparaciones automáticas.
- Sin borrar, mover, desinstalar ni cerrar procesos.
- Sin tocar BIOS, registro, servicios, firewall, drivers ni SoftwareDistribution.

## v0.8.10-private - 2026-06-21

Estado: diagnostico avanzado Windows/gaming, read-only.

### Added

- Deteccion TDR / pantallazos negros / driver GPU reset: Display 4101, nvlddmkm, amdkmdag, atikmdag, igdkmd64 y mensajes de timeout/reset.
- Resource Exhaustion / OOM: Microsoft-Windows-Resource-Exhaustion-Detector ID 2004 y señales de memoria virtual.
- Crash Correlation Engine con ventana principal ±30s y contexto ±5min.
- Deteccion de monitor principal a 60 Hz cuando Windows expone modos >=120 Hz.
- Fast Startup / uptime fantasma: aviso por uptime >14/30/60 dias.
- Señales de corrupcion/runtime Windows por crashes repetidos en ntdll.dll, kernelbase.dll, kernel32.dll y ucrtbase.dll.
- Kernel-Processor-Power 37 como CPU throttling / firmware power limit.
- Bufferbloat en modo completo/online: ping base, ping bajo carga, delta, jitter y recomendaciones.

### Changed

- EventLog separa `GPU/Driver TDR`, `Memory/OOM` y `CPU Throttling` de eventos genericos.
- Reasoning Engine, Knowledge Base, Plan de Ataque, HTML, TXT colega, TXT tecnico, ChatGPT y JSON integran las nuevas señales.

### Safety

- No GUI/WPF/Avalonia.
- No Spectre.Console.
- No SFC/DISM automatico.
- No auto-fix, auto-upload, auto-updater ni cambios de configuracion.
- Bufferbloat solo hace HTTP/ping temporal en modo online/completo.

## v0.8.9-private - 2026-06-21

Estado: pasada tecnica gaming/streaming real, read-only.

### Added

- `UsbFlappingCollector` para detectar reconexiones repetidas USB/PnP desde EventLog System y DriverFrameworks-UserMode en modo solo lectura.
- Seccion HTML/TXT/ChatGPT/JSON `USB / Perifericos inestables` con dispositivo, tipo, counts 1h/24h/7d, impacto posible y prueba segura.
- `Overlay & Gaming Risk Radar` con overlays, anticheats, herramientas de OC/monitorizacion, perifericos/RGB, audio/streaming y navegadores pesados.
- Detector prudente de throttling con sensores disponibles: CPU/GPU temp, clocks, load, hotspot y power si LibreHardwareMonitor los expone.
- Integracion con Reasoning Engine y Plan de Ataque para USB flapping, overlay/GPU, anticheats multiples y throttling posible.

### Changed

- Overlays/anticheats no penalizan por existir: solo suben prioridad si coinciden con crashes, eventos GPU, varios anticheats, audio complejo o RAM muy alta.
- La lectura profunda de salud interna del disco queda documentada como pospuesta: no se añade IOCTL/NVMe parcial sin validacion real en Windows.

### Safety

- Sin herramientas externas de disco.
- Sin herramientas externas nuevas.
- Sin reparar, borrar, cerrar procesos, tocar drivers, registro, servicios, firewall, BIOS ni configuracion de red.

## v0.8.8-private - 2026-06-21

Estado: pasada grande de producto, claridad de informes y reasoning.

### Changed

- HTML convertido en informe principal de producto con resumen ejecutivo, plan de ataque, problemas reales, sospechas, cosas buenas, ruido y evidencias tecnicas.
- Informe para ChatGPT reorganizado con instruccion inicial fuerte, plan seguro/reversible, problemas reales, contraevidencias y ruido probable.
- Informe de colega ampliado con plan de ataque, problemas reales, contraevidencias, pruebas seguras y "no confirmado".
- Reasoning Engine V2 con sospechosos que incluyen evidencia a favor, contraevidencia, confianza, por que importa, prueba recomendada y limites de confirmacion.
- Knowledge Base ampliada para estabilidad, GPU, anticheats, ruido de Windows, red, streaming y almacenamiento.
- Recuperacion de espacio ahora prioriza sitios revisables y marca riesgo; AppData/Windows no se recomiendan como borrado a ciegas.

### Added

- `AttackPlanBuilder` para generar prioridades accionables, seguras y reversibles.
- `StorageRecoveryAdvisor` para indicar donde recuperaria espacio primero sin proponer limpieza destructiva.

### Safety

- Sin collectors nuevos grandes.
- Sin instalador, sin reparaciones, sin borrar archivos y sin tocar registro, servicios, firewall, drivers, BIOS ni configuracion de red.
- El ticker troll y la musica opcional se mantienen intactos.

## v0.8.7-private - 2026-06-18

Estado: hotfix real de progreso continuo.

### Added

- `ConsoleTrollProgressTicker` real con `Start()`, `Stop()`, `SetPhase()` y `Dispose()`.
- Ticker no bloqueante con `CancellationToken`.
- Frases por fase: Sistema, Sensores, Discos, Eventos, Red, Streaming, Monitores, Auxiliares, Reportes, Support-pack y Validación final.
- Más de 120 frases, con pool por fase para no repetir hasta agotar.
- Frases especiales cuando una fase tarda más de 15 segundos.
- Flag `--no-troll-progress`.
- Flag `--quiet`, que también apaga el ticker.

### Fixed

- Sustituido `TICKER_START skipped=ConsoleTrollProgressTicker_not_present` por ticker funcional.
- El ticker sigue vivo durante Matrix, collectors, EventLog, dxdiag/msinfo/powercfg, reportes y support-pack.
- Música opcional valida y loguea la ruta absoluta de `assets/soundtrack.mp3`.
- Si la música no existe, loguea `MusicSkipped=file_not_found`.
- Si MCI no puede abrir/reproducir el audio, loguea el código y no bloquea diagnóstico.

## v0.8.6-private - 2026-06-18

Estado: hotfix de menú y arranque interactivo.

### Fixed

- El menú ahora acepta explícitamente `D1`, `D2`, `NumPad1`, `NumPad2`, `Enter` y `Escape`.
- La opción 1 muestra confirmación visual inmediata antes de iniciar diagnóstico.
- La opción 2 muestra confirmación clara: Enter/S inicia, Escape/N vuelve al menú.
- Añadido logging de auditoría: `MENU_SHOWN`, `MENU_SELECTION`, `MENU_OPTION_NORMAL`, `MENU_OPTION_COMPLETE`, `MENU_AFTER_SELECTION`, `DIAGNOSTIC_START`, `MATRIX_START`, `MUSIC_START`, `TICKER_START`.
- La música opcional arranca en background para que MCI/audio nunca bloquee el diagnóstico.
- El diagnóstico imprime `DIAGNOSTIC_START` y ruta del log antes de Matrix/audio.

## v0.8.5-private - 2026-06-18

Estado: mejora de evidencia tecnica y UX de diagnostico.

### Added

- Resumen dxdiag en HTML, TXT humano, TXT tecnico y ChatGPT report.
- Parseo defensivo de GPU, version/fecha de driver GPU, DirectX, sonido, captura/video y problemas detectados por dxdiag.
- Soporte opcional de msinfo en diagnostico completo mediante export legible local con timeout.
- Resumen msinfo de placa, BIOS, Secure Boot, modo BIOS/UEFI, dispositivos con problema y conflictos.
- Evidencias del Visor de eventos separadas en:
  - eventos que importan,
  - eventos que probablemente son ruido,
  - eventos que requieren contexto.
- Application crashes agrupados con exe, modulo, codigo de excepcion, count, primera fecha y ultima fecha cuando el evento lo expone.
- Pregunta explicita al final del informe ChatGPT para pedir plan de diagnostico sin afirmar causas al 100%.

### Changed

- El informe ya no trata dxdiag/msinfo como simples archivos auxiliares: resume lo importante como evidencia tecnica.
- DistributedCOM, TPM, VBS/Kernel-Boot y eventos informativos quedan degradados como ruido/contexto salvo que coincidan con sintomas.
- Kernel-Power 41, EventLog 6008, BugCheck 1001, WHEA, Disk/Ntfs/storage y Display/nvlddmkm quedan destacados como evidencias relevantes.

### Safety

- dxdiag/msinfo/powercfg/batteryreport solo se ejecutan en diagnostico completo.
- Todos los artefactos auxiliares tienen timeout.
- Si dxdiag/msinfo fallan o tardan demasiado, el diagnostico continua.
- Sin reparaciones, sin cambios de configuracion, sin instaladores y sin acciones destructivas.

## v0.8.16-private - 2026-06-18

Estado: cierre privado de limpieza, arquitectura y confianza.

### Changed

- Eliminado el soporte empaquetado para herramientas externas de salud profunda de discos.
- La lectura profunda de discos queda documentada como revision manual externa, fuera del flujo de Chodiag.
- Versionado alineado en proyecto y runtime: `0.8.16-private`.
- `Program.cs` queda mas pequeno al extraer menu, resumen final, generacion de informes, validacion de salidas y support-pack.
- HTML reorganizado para reutilizar estilos y centralizar escape de texto.
- La musica queda documentada como asset aportado por el usuario/generado externamente.

### Added

- `Chodiag-privacy-manifest.json`.
- `Chodiag-privacy-summary.txt`.
- Los ficheros de privacidad se incluyen en support-pack.
- Documentacion explicita del namespace interno historico `ChoskyDiag` frente al producto publico `Chodiag`.

### Safety

- Portable y read-only.
- Sin instalador.
- Sin borrar archivos.
- Sin modificar registro.
- Sin tocar firewall, servicios, drivers ni Windows Update.
- Sin limpiar ni reparar automaticamente.
- Sin cerrar apps del usuario.
- Sin modificar configuracion de red.
- Sin ejecutar herramientas externas de disco.

### Packaging

- ZIP privado sin PDBs.
- ZIP privado sin informes reales, logs reales, minidumps, dxdiag, powercfg ni battery reports reales.
- ZIP privado sin herramientas externas de disco.
- ZIP privado puede incluir `assets/soundtrack.mp3`; para publicarlo hay que revisar derechos de uso y redistribucion.

## Legacy / Earlier private builds

- v0.8.3-private fue una ronda de precision, packaging privado, Matrix/musica y hardening de UX.
- v0.8.2-private introdujo Reasoning Engine, Network Health, Streaming Health, menu interactivo, support-pack y self-test.
- v0.3.x-beta privada corrigio falsos positivos de eventos, clasifico mejor Vanguard/GPU/Disk/BSOD y redujo ruido en informes.
- v0.2-alpha anadio informes HTML/TXT/tecnico/JSON/ChatGPT, pausa final para doble click, event-days, support-pack y collectors ampliados.
- v0.1-alpha fue el prototipo inicial portable read-only con sistema, RAM, discos, red, drivers, sensores, TXT/JSON/HTML y logs locales.
