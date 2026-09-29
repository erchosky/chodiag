# ARCHIVE REPORT - Chodiag

> Informe histórico del archivado de la 0.8.17-private. Los pendientes que lista se revisaron en la 0.8.18; ver `CHANGELOG.md` y `docs/REFACTOR_PLAN.md`.

Fecha de archivado: 2026-07-22  
Version archivada: 0.8.17-private  
Plataforma objetivo: Windows 10/11 x64  

## Resumen del proyecto

Chodiag es una aplicacion de consola portable y read-only escrita en C#/.NET 8. Recoge evidencia local de hardware, Windows, discos, red, eventos, estabilidad y contexto gaming/streaming; la analiza sin reparar automaticamente el equipo y genera informes HTML, TXT, JSON, un manifiesto de privacidad y, opcionalmente, un support-pack.

La arquitectura se divide en collectors, analisis/razonamiento, informes, aplicacion de consola, acciones seguras y empaquetado. No usa base de datos, autenticacion, backend, almacenamiento remoto ni despliegue web.

## Estado encontrado

- El proyecto no incluia metadatos de Git; no habia historial local con el que comparar o recuperar cambios.
- Existian artefactos regenerables `bin/`, `obj/`, `.DS_Store` y un ZIP portable anterior en `dist/`.
- La solucion restauraba, compilaba sin advertencias y superaba 50 pruebas antes de las reparaciones.
- El formateador detectaba dos archivos con whitespace inconsistente.
- `REFACTOR_PLAN.md` seguia identificando la version como 0.8.16 y marcaba como pendientes tests y auditoria de packaging que ya existian.
- No existian lock files de NuGet ni un `.env.example`.
- La lectura alternativa de Event Log mediante `wevtutil.exe` no terminaba explicitamente el proceso si agotaba el timeout o se cancelaba.
- Una prueba de privacidad contenia el nombre del usuario local como dato de ejemplo.

## Copia de seguridad previa

Antes de modificar el proyecto se creo:

`ChosDiag_BACKUP_PRE_ARCHIVE_2026-07-22.tar.gz` (guardado junto al directorio del proyecto)

SHA-256: `c18eba2c346cfa3f949fefcf3970eaa9abd99e5241251121366aed4eb4b5b0cb`

## Bugs y errores corregidos

- `wevtutil.exe` y su arbol de procesos se terminan si su lectura XML falla por timeout o cancelacion. Esto evita dejar procesos auxiliares huerfanos durante un diagnostico degradado.
- Se normalizo el formato de `Program.cs` y `ReasoningEngine.TopSuspects.cs`; el formateador queda limpio.
- Se reemplazo el nombre del usuario local en el fixture de privacidad por `ExampleUser`.
- Se corrigieron inconsistencias de version y estado en la documentacion.

## Mejoras de mantenibilidad y recuperacion

- Se habilitaron lock files de NuGet en ambos proyectos y se generaron `packages.lock.json` para restauracion reproducible.
- README ampliado con requisitos, arquitectura, restauracion locked, build, tests, lint/formato, ejecucion, packaging, servicios externos, limitaciones y pasos para retomar el desarrollo.
- `.gitignore` ahora excluye `.env` y variantes, manteniendo solo `.env.example`.
- Se creo `.env.example`; la version archivada no requiere variables de entorno.
- Se actualizo `REFACTOR_PLAN.md` para separar trabajo completado de deuda real.

## Dependencias modificadas

- `System.Diagnostics.EventLog`: 10.0.0 -> 10.0.10.
- `System.Management`: 10.0.2 -> 10.0.10.
- `xunit`: 2.9.2 -> 2.9.3.
- `Microsoft.NET.ILLink.Tasks` 8.0.28 se fijo como tooling privado para que el mismo lock file cubra build normal y publish single-file.
- No se realizaron actualizaciones major de .NET, Microsoft.NET.Test.Sdk ni xunit runner.
- El escaneo de NuGet no encontro paquetes vulnerables en los origenes configurados el 2026-07-22.

## Seguridad, secretos y datos privados

- No se encontraron `.env` reales, tokens, claves API, contrasenas, claves privadas, certificados privados ni cadenas de conexion en el arbol fuente final.
- No se detectaron variables de entorno consumidas por el codigo.
- Se elimino de los fixtures el nombre real del usuario local.
- No se pudo auditar exposicion historica porque la carpeta recibida no contiene `.git`.
- El modo `--full-private-data` puede generar informes privados en tiempo de ejecucion; esos informes, logs y support-packs no forman parte del archivo fuente limpio.

## Servicios externos y plataforma

- Cloudflare Speed Test: solo se usa con `--online` o diagnostico completo para medidas temporales de red.
- NVIDIA: solo se abre/enlaza la pagina oficial; no hay descarga ni instalacion automatica.
- Windows WMI, Event Log, Registry en lectura, `dxdiag`, `msinfo32` y `powercfg`: integraciones locales necesarias para el diagnostico completo.
- LibreHardwareMonitorLib y sus dependencias: lectura de sensores/hardware.

## Validaciones ejecutadas

- `dotnet restore ChoskyDiag.sln --locked-mode`: superado.
- `dotnet build ChoskyDiag.sln -c Release --no-restore -warnaserror`: superado, 0 warnings y 0 errores.
- `dotnet test ChoskyDiag.sln -c Release --no-build`: superado, 50/50 pruebas.
- `dotnet format ChoskyDiag.sln --verify-no-changes --no-restore`: superado despues de normalizar formato.
- `dotnet list ChoskyDiag.sln package --vulnerable --include-transitive`: sin vulnerabilidades conocidas reportadas.
- `scripts/package-private.sh`: superado; publish autocontenido win-x64 y auditoria del ZIP portable correctos.
- `dotnet run ... -- --self-test --no-pause --no-music`: superado en macOS sin ejecutar diagnosticos.
- `dotnet run ... -- --help --no-pause --no-music`: superado.
- `unzip -t dist/Chodiag-portable-win-x64.zip`: superado.
- Una copia fuente creada sin `bin/`, `obj/` ni `dist/` se restauro con `--locked-mode`, compilo y volvio a superar 50/50 pruebas: superado.

## Limitaciones y problemas pendientes

- No se ejecuto un diagnostico real end-to-end porque la auditoria se realizo en macOS y los collectors principales requieren Windows. Deben validarse los modos normal y completo en Windows 10/11 x64 antes de una release publica.
- No existe firma de codigo; SmartScreen puede mostrar avisos.
- Faltan pruebas en una muestra mas amplia de hardware, redes y configuraciones reales de Windows.
- La cancelacion de todos los collectors depende en parte de APIs de Windows y debe seguir verificandose en pruebas reales.
- `assets/soundtrack.mp3` se conserva porque forma parte de la experiencia opcional. Sus derechos de redistribucion no estan confirmados; debe retirarse de una release publica salvo que se acrediten.
- El namespace interno historico `ChoskyDiag` se conserva para evitar una migracion cosmetica de riesgo.

## Contenido excluido de la copia limpia

- `bin/`, `obj/`, publish y otros resultados de compilacion.
- `dist/` y ZIPs portables anteriores.
- `.DS_Store`, caches, logs y temporales.
- Informes reales, support-packs, dumps y artefactos de `dxdiag`, `msinfo32`, `powercfg` o battery report.
- Cualquier `.env` distinto de `.env.example` y formatos habituales de claves/certificados privados.

## Contenido importante conservado

- Todo `src/` y `tests/`.
- `ChoskyDiag.sln`, proyectos, `global.json` y ambos `packages.lock.json`.
- Scripts de packaging y validacion.
- README, changelog, plan de refactor, notas de licencia y avisos de terceros.
- `assets/soundtrack.mp3` y su documentacion por ser un recurso real opcional del producto.

## Pasos recomendados para continuar

1. Extraer el ZIP en una ruta local corta.
2. Instalar .NET SDK 8 compatible con `global.json`.
3. Ejecutar `dotnet restore ChoskyDiag.sln --locked-mode`.
4. Ejecutar build, tests y format verify indicados en README.
5. En Windows 10/11 x64, ejecutar primero `--self-test`, despues el modo normal y finalmente el completo como administrador.
6. Revisar privacidad de los informes generados antes de compartirlos.
7. Confirmar licencia del soundtrack y firma del ejecutable antes de publicar.
