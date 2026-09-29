# REFACTOR_PLAN

## Estado actual

Chodiag v0.8.19-private es una herramienta portable y read-only para diagnostico de PCs Windows.

Arquitectura actual:

- `Collectors`: lectura de sistema, placa/BIOS, RAM, discos, red, drivers, sensores, eventos, seguridad, display, rendimiento y diagnosticos auxiliares.
- `Analysis`: score general, issues, Reasoning Engine, Knowledge Base, BSOD Intelligence, Network Health y Streaming Health.
- `Reports`: HTML, TXT colega, TXT tecnico, TXT para ChatGPT, JSON, redaccion de privacidad y manifiesto de privacidad.
- `App`: menu, CLI flags, rutas portable, intro Matrix, musica, resumen final y self-test.
- `Packaging`: validacion de salidas y support-pack.
- `privacy`: enmascarado conservador por defecto; `--full-private-data` solo para soporte privado controlado.

El namespace interno historico sigue siendo `ChoskyDiag` para evitar una migracion grande y arriesgada antes del cierre privado. El producto, binario, informes y textos visibles para usuario son `Chodiag`.

## Done

- Menu interactivo 1/2.
- Pausa final para doble click.
- Support-pack.
- Manifest con hashes.
- Privacy manifest y privacy summary por ejecucion.
- Reasoning Engine.
- Knowledge Base.
- BSOD Intelligence.
- "Lo que NO parece el problema".
- Confidence score.
- Network Health.
- Streaming Health.
- Matrix intro.
- ConsoleTrollProgressTicker real con fases y cancelación.
- Musica local opcional.
- Informe HTML.
- Informe TXT colega.
- Informe TXT tecnico.
- Informe para ChatGPT.
- JSON completo.
- Self-test.
- Timeouts/fallbacks defensivos.
- dxdiag resumido como evidencia tecnica en informes.
- msinfo opcional en diagnostico completo con timeout.
- Visor de eventos separado en importante, ruido y contexto.
- Application crashes agrupados con exe/modulo/codigo cuando Windows lo expone.
- Extraccion de `MenuRunner`.
- Extraccion de `ConsoleSummaryRenderer`.
- Extraccion de `ReportGenerationService`.
- Extraccion de `OutputValidationService`.
- Extraccion de `SupportPackService`.
- CSS HTML separado en helper.
- Escape HTML centralizado.
- Herramientas externas de disco eliminadas del paquete y del flujo de ejecucion.
- README, changelog y notas de licencia alineadas con la 0.8.17-private.
- Tests de regresion para privacidad, informes, EventLog, Reasoning Engine, BSOD y Plan de Ataque.
- Auditoria automatizada del ZIP portable privado mediante `scripts/package-private.sh`.
- Collectors en paralelo con timeout y fallback reales (`CollectorRunner`), incluidos los sincronos.
- `Program.cs` separado en `DiagnosticRunner`, `CollectorRunner`, `FallbackReports` y `ConsoleHelp`.
- Clasificador unico de sensores basado en el tipo de hardware de LibreHardwareMonitor.
- Score por codigo de problema (sin penalizaciones repetidas) y tests del `DiagnosticEngine`.
- Ficheros grandes divididos en clases parciales por area.
- Log por ejecucion y log redactado en el support-pack enmascarado.
- CI en GitHub Actions.

## Pending

- Pruebas reales en mas PCs Windows.
- Ampliar tests de scoring, Network Health y Streaming Health con mas escenarios reales.
- Snapshot tests para HTML/TXT/ChatGPT con datos simulados.
- Unificar interfaz de collectors (hoy cada uno expone su propia firma `Collect`/`CollectAsync`).
- Cancelacion cooperativa dentro de consultas WMI individuales (hoy se cancela entre consultas).
- Migrar gradualmente el namespace interno `ChoskyDiag` a `Chodiag` solo cuando haya tests suficientes.
- EventLog streaming/audio mas especifico si aparecen eventos reales utiles.
- Comparacion before/after solo como informe, sin reparar ni modificar.

## Future

- Release publica en GitHub.
- Ejecutable firmado.
- Packaging publico sin musica privada.
- Split de packaging privado/publico.
- Dashboard web local estatico.
- Analizador portable avanzado de minidumps si se puede mantener read-only y sin dependencias peligrosas.
- Reglas declarativas versionadas para score/reasoning.

## No hacer

- Limpiador automatico.
- Registry cleaner.
- "Boost FPS".
- Cerrar procesos del usuario.
- Instalar drivers.
- Modificar servicios.
- Tocar firewall.
- Cambiar DNS, MTU o rutas.
- Reiniciar adaptadores.
- Tocar Windows Update.
- Reparar automaticamente.
- Borrar logs o archivos del usuario.
- Ejecutar comandos destructivos.
