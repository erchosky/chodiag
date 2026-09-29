# Chodiag

Radiografia portable y read-only para PCs Windows.

Chodiag analiza hardware, estabilidad, red, streaming, eventos y sospechosos probables sin modificar el sistema.

La pieza principal es el HTML: primero muestra el resumen ejecutivo, despues el plan de ataque y solo al final deja el detalle tecnico largo.

## Estado del proyecto

La version actual es `0.8.19-private` (ver `CHANGELOG.md`). El producto principal esta implementado, compila y dispone de una suite de regresion (69 tests) que se ejecuta en CI. Sigue siendo una beta privada: necesita validacion adicional en varios PCs Windows, el ejecutable no esta firmado y los diagnosticos completos dependen de APIs y herramientas integradas de Windows.

No usa base de datos, autenticacion, almacenamiento remoto ni variables de entorno. Las unicas comunicaciones externas opcionales son las pruebas de red contra Cloudflare y el enlace oficial de descarga de NVIDIA; no hay telemetria ni subida automatica de informes.

## Restaurar y desarrollar

Requisitos:

- .NET SDK `10.0.400` o una feature band 10.0 posterior compatible, segun `global.json` ([descarga](https://dotnet.microsoft.com/download/dotnet/10.0)).
- macOS, Linux o Windows para restaurar, compilar y ejecutar los tests con Windows targeting habilitado.
- Windows 10/11 x64 para ejecutar el diagnostico real y validar WMI, Event Log, sensores, `dxdiag`, `msinfo32` y `powercfg`.
- Bash, `zip` y `unzip` para ejecutar `scripts/package-private.sh`.

Desde la raiz del proyecto:

```bash
dotnet restore ChoskyDiag.sln --locked-mode
dotnet build ChoskyDiag.sln -c Release --no-restore
dotnet test --solution ChoskyDiag.sln -c Release --no-build
dotnet format ChoskyDiag.sln --verify-no-changes --no-restore
```

Para iniciar desde codigo en Windows:

```powershell
dotnet run --project src/ChoskyDiag/ChoskyDiag.csproj -- --menu
```

Para una compilacion portable privada de produccion:

```bash
./scripts/package-private.sh
```

El script publica un EXE autocontenido `win-x64`, genera `dist/Chodiag-portable-win-x64.zip` y comprueba que no incluya PDB, dumps, informes/logs reales ni artefactos auxiliares privados. El ZIP de archivo de codigo fuente descrito en `docs/ARCHIVE_REPORT_2026-07-22.md` es distinto del ZIP portable.

No hay `.env` que configurar. `.env.example` documenta expresamente esta ausencia y sirve como recordatorio para no introducir secretos en futuras versiones.

Arquitectura resumida:

- `src/ChoskyDiag/Collectors`: adquisicion read-only de datos locales y pruebas de red opcionales.
- `src/ChoskyDiag/Analysis`: clasificacion, scoring y razonamiento basado en evidencias.
- `src/ChoskyDiag/Reports`: informes HTML, TXT, JSON, privacidad y plan de ataque.
- `src/ChoskyDiag/App`: CLI, menu, rutas, progreso, musica y experiencia de consola. `DiagnosticRunner` orquesta la ejecucion y `CollectorRunner` lanza cada collector en paralelo con timeout y fallback.
- `src/ChoskyDiag/Common`: formatos compartidos por consola e informes.
- `src/ChoskyDiag/Packaging`: validacion de salidas y support-pack.
- `tests/Chodiag.Tests`: pruebas unitarias y de regresion.

No existe despliegue a servidor: la distribucion prevista es un ZIP portable para Windows. Para retomar el desarrollo, revisar primero `CHANGELOG.md`, `docs/REFACTOR_PLAN.md` y `docs/ARCHIVE_REPORT_2026-07-22.md`; despues restaurar en modo locked, ejecutar toda la validacion y probar los dos modos en una maquina Windows.

## Uso rapido en 3 pasos

1. Descomprime el ZIP.
2. Click derecho en `Chodiag.exe` y ejecuta como administrador.
3. Elige modo, espera a que termine y abre `reports/Chodiag-report.html`.

Si la carpeta de Chodiag no permite escribir (por ejemplo dentro de Program Files), los informes y logs se guardan en `%LOCALAPPDATA%\Chodiag` y la consola lo indica.

El menu permite:

   - `[1] Diagnostico normal`
   - `[2] Diagnostico completo`

## Que hace

- Hardware, Windows, placa base, BIOS, CPU, GPU y RAM.
- Temperaturas y sensores disponibles.
- Discos, espacio, carpetas grandes y eventos de almacenamiento en modo lectura.
- Drivers GPU.
- BSOD, minidumps listados sin copiarlos y Visor de eventos.
- En modo completo, genera dxdiag/msinfo/powercfg/batteryreport como artefactos locales con timeout y resume lo importante en los informes.
- Evidencias técnicas separadas por importancia: eventos que importan, probable ruido, eventos que requieren contexto y crashes de aplicaciones.
- Network Health con latencia, jitter, packet loss, DNS, upload, link speed Ethernet y diagnostico gaming/streaming.
- Streaming Health con perfiles 720p60, 1080p60, 1440p60 y 4K60.
- USB/periféricos inestables: reconexiones repetidas, PnP, hubs, audio USB, capturadoras y cámaras si Windows lo expone.
- Overlay & Gaming Risk Radar: overlays, anticheats, OC/monitorización, periféricos/RGB, audio virtual y herramientas streaming.
- Inteligencia gaming/hardware: delta GPU Core/Hotspot, apps con aceleración gráfica y topología USB simplificada como contexto.
- Throttling prudente: señales térmicas/power/clocks desde sensores disponibles, sin inventar cuando faltan datos.
- Diagnóstico avanzado Windows/gaming: TDR/GPU reset, OOM/memoria virtual, correlaciones de crashes, Hz de monitor, uptime largo, Kernel-Processor-Power 37 y bufferbloat.
- Casos reales extra de soporte: WHEA/XMP, juegos en HDD, OneDrive, doble antivirus, SSD ahogado, RAM mezclada, BIOS antigua y Windows Update/TiWorker.
- Dispositivos conectados, audio, video y capturadoras.
- Reasoning Engine local con Top Suspects, Knowledge Base y descartes prudentes.
- Plan de ataque seguro y reversible en formato playbook: señal detectada, traducción humana, evidencia, prueba segura, cómo interpretar si mejora, qué hacer si no mejora y qué NO queda confirmado.
- Informes HTML, TXT colega, TXT tecnico, TXT para ChatGPT, JSON, manifiesto de privacidad y log.

## Que NO hace

- No instala nada.
- No borra nada.
- No modifica Windows.
- No toca registro.
- No toca firewall.
- No toca servicios.
- No instala drivers.
- No cambia DNS, MTU ni rutas.
- No repara automaticamente.
- No limpia el sistema.
- No cierra apps del usuario.
- No envia datos por defecto.
- No ejecuta herramientas externas de disco.

## Modos

| Area | Diagnostico normal | Diagnostico completo |
| --- | --- | --- |
| Informes HTML/TXT/JSON/ChatGPT | Si | Si |
| Log local | Si | Si |
| Support-pack | No por defecto | Si |
| Privacidad | Enmascarado conservador | Mas detalle tecnico con `full-private-data` |
| dxdiag / msinfo | No | Si, con timeout |
| powercfg / batteryreport | No | Si, si aplica y con timeout |
| Network online | Offline por defecto | Puede hacer tests online permitidos |
| Uso recomendado | Revision rapida y privada | Soporte profundo |

### Diagnostico normal

Uso recomendado para el 80-90% de casos.

- Genera informes sueltos y log.
- No genera support-pack por defecto.
- No ejecuta dxdiag, msinfo, powercfg /energy ni batteryreport.
- No hace pruebas pesadas.
- Mantiene privacidad conservadora.
- Usa `event-days 90` desde el menu.

### Diagnostico completo

Uso para casos serios o soporte mas profundo.

- Genera support-pack completo.
- Usa `full-private-data`.
- Puede ejecutar dxdiag, msinfo, powercfg /energy y batteryreport si aplica.
- Puede hacer tests online permitidos por el modo.
- Tarda mas.
- Puede incluir mas datos tecnicos del equipo.

### Modo profesional

El modo profesional ajusta el tono de salida para soporte tecnico: menos broma, mas evidencia, mismo diagnostico y mismas reglas. No activa reparaciones ni cambia Windows.

## Archivos generados

```text
reports/Chodiag-report.html
reports/Chodiag-report.txt
reports/Chodiag-technical.txt
reports/Chodiag-for-ChatGPT.txt
reports/Chodiag-report.json
reports/Chodiag-privacy-manifest.json
reports/Chodiag-privacy-summary.txt
logs/Chodiag.log
logs/Chodiag.previous.log   (log de la ejecucion anterior)
```

Cada ejecucion empieza un log nuevo.

Con support-pack:

```text
reports/Chodiag-Support-Pack-YYYYMMDD-HHMMSS.zip
```

En diagnostico completo pueden aparecer tambien:

```text
reports/dxdiag.txt
reports/msinfo32.txt
reports/powercfg-energy.html
reports/battery-report.html
```

Estos artefactos se generan localmente, tienen timeout y no bloquean el diagnostico si fallan.

## Evidencias técnicas

Chodiag resume dxdiag, msinfo y Visor de eventos en HTML/TXT/ChatGPT.

dxdiag:

- GPU.
- Version y fecha de driver GPU.
- Version DirectX.
- Problemas detectados por dxdiag.
- Dispositivos de sonido.
- Dispositivos de captura/video si aparecen.

msinfo:

- Placa base.
- BIOS.
- Secure Boot.
- Modo BIOS/UEFI.
- Dispositivos con problema.
- Conflictos.
- Drivers/servicios destacados si aparecen en el export.

Visor de eventos:

- Eventos que importan: Kernel-Power 41, EventLog 6008, BugCheck 1001, WHEA, Disk/Ntfs/storage, Display/nvlddmkm y crashes repetidos.
- Eventos probablemente ruido: DistributedCOM, TPM aislado, VBS/Kernel-Boot informativo, HDR informativo.
- Eventos que requieren contexto: Windows Update, Defender, Service Control Manager, User32 shutdown y crashes aislados.
- Application crashes agrupados con exe, modulo, codigo de excepcion, count y ultima fecha cuando Windows lo expone.

## Discos y salud profunda

Chodiag revisa espacio, tipo de disco, eventos de almacenamiento y señales visibles de disco.

No realiza lectura profunda de salud interna del disco, no instala servicios de disco y no modifica unidades.

## Privacidad

- El modo normal enmascara datos sensibles de forma conservadora.
- El JSON normal tambien se genera desde datos enmascarados: IPs privadas, IPv6 globales, gateway, DNS, MACs, rutas de usuario, nombre de usuario y seriales se ocultan o se reducen.
- El nombre del equipo y del usuario tambien se ocultan dentro de textos libres, como mensajes del Visor de eventos.
- El support-pack en modo enmascarado incluye `Chodiag-redacted.log` en lugar del log bruto.
- El modo completo puede incluir mas detalle tecnico, especialmente si se usa `--full-private-data`.
- Cada ejecucion genera `Chodiag-privacy-manifest.json` y `Chodiag-privacy-summary.txt`.
- El manifiesto indica modo, version, archivos generados, campos visibles/enmascarados y artefactos externos.
- No subas informes publicamente sin revisarlos.
- `--full-private-data` debe usarse solo si sabes con quien vas a compartir el resultado.

## Network Health

Chodiag ejecuta tests offline salvo `--skip-network` o `--safe-mode`:

- Adaptador activo.
- Ethernet/WiFi.
- Link speed.
- Capacidad Ethernet inferida cuando el modelo del adaptador lo permite.
- IP enmascarada.
- Gateway.
- DNS.
- Ping gateway.
- Ping DNS.
- Ping `1.1.1.1`.
- Ping `8.8.8.8`.
- Latencia media, minima y maxima.
- Jitter.
- Packet loss.

Con `--online` o diagnostico completo puede hacer pruebas ligeras contra Cloudflare Speed Test. No cambia configuracion de red.

Si detecta Ethernet negociado a 100 Mbps en un adaptador que parece soportar 1Gbps o mas, lo marca como sospecha de cable, puerto, switch limitado o mala negociacion. No cambia propiedades del adaptador ni confirma que la tarjeta de red este rota.

## Streaming Health

Streaming Health es una estimacion orientativa. No garantiza que un PC emita perfecto: depende de OBS/Streamlabs, escena, juego, bitrate, encoder, plataforma, drivers, temperatura y red en ese momento.

Evalua score general, perfiles 720p60/1080p60/1440p60/4K60, gaming + streaming, encoder probable, upload, audio/dispositivos y confidence.

## Gaming / Streaming real

Chodiag añade señales pensadas para stutter, cierres raros, cortes de Discord/OBS y periféricos.

USB / Periféricos inestables:

- Lee eventos USB/PnP en modo solo lectura.
- Detecta reconexiones repetidas en 1h/24h/7d.
- Marca capturadoras, cámaras, audio USB, HID y hubs cuando es posible.
- No cambia puertos, no instala drivers y no repara nada.

Overlay & Gaming Risk Radar:

- Detecta procesos conocidos como Discord/Overwolf/RTSS/MSI Afterburner/NVIDIA Overlay/Steam/Xbox Game Bar/Razer/Logitech/iCUE/Armoury/SteelSeries/Elgato/Voicemeeter/NVIDIA Broadcast/Vanguard/EAC/BattlEye/Faceit/OBS/Streamlabs y navegadores pesados.
- No penaliza por existir.
- Solo los sube como sospechosos si coinciden con crashes, eventos GPU, varios anticheats, audio complejo o uso alto de RAM.

Inteligencia gaming/hardware:

- Calcula delta GPU Core/Hotspot si los sensores existen.
- Detecta Chrome, Edge, Discord, Opera, Brave, OBS y Streamlabs como contexto de aceleración gráfica si coinciden con TDR/eventos GPU/multi-monitor.
- Muestra topología USB simplificada y avisa si cámaras, capturadoras, audio USB o ratón comparten controlador.
- No marca USB como crítico, no cambia score por topología y no modifica nada del sistema.

Throttling:

- Usa sensores disponibles de LibreHardwareMonitor.
- Si hay indicios, dice "posible".
- Si no hay datos, dice "no disponible".
- Una lectura en reposo no confirma throttling bajo carga.

Lectura profunda de disco:

- Pospuesto por seguridad y calidad.
- No se ejecutan herramientas externas de disco.
- No se modifica ninguna unidad.

## Diagnóstico avanzado Windows/gaming

Chodiag intenta traducir eventos raros de Windows a lenguaje útil:

- TDR / pantallazos negros: Display 4101, nvlddmkm/amdkmdag/atikmdag/igdkmd64 y resets/timeouts de driver GPU.
- Resource Exhaustion / OOM: eventos donde Windows cierra o limita programas por RAM/paginación.
- Correlaciones de crashes: cruza cierres de apps/juegos con eventos cercanos en ±30 segundos y contexto ±5 minutos.
- Monitor 60 Hz vs modos detectados: avisa si el principal está a 60 Hz y Windows expone 120 Hz o más.
- Uptime largo / Fast Startup: recuerda que reiniciar no es lo mismo que apagar con Inicio rápido.
- Crashes en ntdll/kernelbase/kernel32/ucrtbase: recomienda SFC/DISM manual si muchas apps distintas fallan igual.
- Kernel-Processor-Power 37: CPU limitada por firmware/energía/temperatura.
- Bufferbloat: en modo completo/online mide ping base y ping bajo carga.

Chodiag no ejecuta `sfc`, `DISM`, ni cambia configuración. Solo informa y recomienda acciones manuales.

## Casos reales extra de soporte

Chodiag añade reglas de soporte con lenguaje prudente:

- WHEA/XMP/EXPO/RAM inestable.
- Juegos modernos en HDD.
- Documentos/Escritorio/Imágenes sincronizados con OneDrive.
- Más de un antivirus/motor de seguridad.
- SSD o C: sin margen.
- USB flapping en capturadoras, cámaras, audio USB o HID.
- RAM mezclada o configuración poco óptima.
- BIOS antigua con CPU moderna o contexto de estabilidad.
- Windows Update/TiWorker/servicing trabajando o atascado.

Estas reglas no reparan ni cambian nada. Solo explican por qué podría importar, qué evidencia hay y qué NO queda confirmado.

## Reasoning Engine

Motor local de reglas. No usa IA, GPT, APIs ni internet.

Genera Top Suspects, Evidence, Why it matters, Knowledge Base Matches, BSOD Intelligence, Que miraria Chosky primero y Lo que NO parece el problema.

El lenguaje es prudente: "compatible con", "podria indicar", "conviene revisar" y "no confirma causa por si solo".

Cada sospecha intenta separar:

- Evidencia a favor.
- Contraevidencia.
- Prueba segura/reversible.
- Riesgo.
- Que NO queda confirmado.

El HTML y el informe para ChatGPT incluyen tambien "Plan de ataque", "Problemas reales", "Cosas ignorables" y "Lo bueno / no tocaría primero".

## Musica / Matrix

La intro Matrix es visual y no afecta al diagnostico.

Durante el diagnostico se muestra un ticker troll continuo cada pocos segundos para que la ventana no parezca congelada mientras Windows lee eventos, dxdiag, msinfo o powercfg.

Musica opcional:

```text
assets/soundtrack.mp3
assets/soundtrack.wav
```

El archivo `assets/soundtrack.mp3`, si existe, es musica aportada por el usuario/generada externamente, por ejemplo con Google/IA u otra fuente externa. Chodiag solo intenta reproducirla localmente. No descarga musica, no la genera y no la necesita para diagnosticar.

Flags utiles:

```text
--no-intro
--no-troll-progress
--quiet
--no-music
--music
--professional
```

## Uso avanzado

```powershell
Chodiag.exe --support-pack
Chodiag.exe --support-pack --full-private-data --event-days 90
Chodiag.exe --event-days 30
Chodiag.exe --online
Chodiag.exe --offline
Chodiag.exe --safe-mode
Chodiag.exe --skip-network
Chodiag.exe --self-test
Chodiag.exe --no-intro
Chodiag.exe --no-troll-progress
Chodiag.exe --quiet
Chodiag.exe --professional
Chodiag.exe --no-music
Chodiag.exe --no-pause
Chodiag.exe --output C:\Ruta\Informes
```

## Limitaciones

- No sustituye diagnostico manual.
- No confirma causas al 100%.
- Streaming Health es una estimacion.
- Network Health depende de la red en ese momento.
- Algunos datos requieren ejecutar como administrador.
- No repara automaticamente.
- El EXE no esta firmado; Windows SmartScreen puede avisar.
- El namespace interno historico sigue siendo `ChoskyDiag`; el producto, binario, informes y textos de usuario son `Chodiag`.

## Repositorio vs ZIP portable

El repositorio no incluye `assets/soundtrack.mp3`: es musica aportada por el usuario y sus derechos de redistribucion no estan confirmados (`.gitignore` la excluye). Si la copias localmente en `assets/`, `scripts/package-private.sh` la incluye en tu ZIP portable privado.

Checklist para una release publica del ejecutable:

- Generar el ZIP portable sin musica privada.
- Revisar copyright/licencia de cualquier asset.
- Valorar firma de codigo para reducir avisos SmartScreen.
- Mantener la filosofia portable y read-only.
