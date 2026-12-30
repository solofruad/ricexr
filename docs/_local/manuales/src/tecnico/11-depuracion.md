# Depuración y deuda técnica {#sec:depuracion}

Los prefijos de log y la tabla de trampas conocidas concentran las herramientas de diagnóstico del proyecto, y la lista de limitaciones recoge la deuda técnica. Los atajos de editor se describen en la @sec:atajos.

## Prefijos de log

Casi todos los logs llevan un prefijo entre corchetes que identifica al sistema; `SceneInteractionManager`, `Leaf`, `LevelIntroController`, `ButtonPlaneLogic` y `PlayerProximityDetector` emiten además algunos mensajes sin él. Filtrar la consola de Unity por los prefijos más útiles (@tab:t17-logs) permite seguir un flujo concreto.

Tabla: Prefijos de log {#tab:t17-logs}

| Prefijo | Origen |
|---|---|
| `[GameFlow]` | Transiciones de `FlowState`: `FlowState X -> Y (razón)` |
| `[GameEventBus]` | Cada evento publicado |
| `[DiseaseSelection]` | Selector de diagnóstico |
| `[Tutorial]` | Actos del tutorial |
| `[Narration]` | Líneas no encontradas, sin audio o con audios nulos |
| `[SessionIntro]`, `[LevelIntro]`, `[DiseaseIntro]` | Controladores de introducciones |
| `[Metrics]`, `[Saver]`, `[Leaderboard]`, `[EndSession]` | Sesión y persistencia |
| `[RiceXRMigration]`, `[Enfermedades]` | Herramientas de editor |
| `[SurfaceGround]`, `[LeavesSpawner]` | Terreno y generación de hojas |
| `[InGameOptions]`, `[InGameOptionsSetup]`, `[Options]`, `[BodyLeashedPanel]` | Opciones en partida y paneles anclados al cuerpo |

`[GameFlow]` es el prefijo de referencia: una sesión que se cuelga casi siempre se identifica por la última transición registrada, cotejada con los diagramas de la @sec:estados.

## Trampas conocidas {#sec:trampas}

Ante un cuelgue, un panel invisible o una animación que no corre, conviene contrastar primero el síntoma con los casos conocidos (@tab:t17-trampas).

Tabla: Trampas conocidas {#tab:t17-trampas}

| Síntoma | Causa | Solución |
|---|---|---|
| La sesión se cuelga tras un panel | Evento publicado en el mismo fotograma que `GameFlowController` espera | Publicar desde una corrutina con `yield return null` |
| Panel de UI invisible o gigante | `worldSpaceSize` en metros en lugar de píxeles | Usar píxeles y la escala del Transform |
| Panel sin estilos, sin error | Referencia `project://` por ruta tras mover un archivo | Reescribir la ruta o usar GUID |
| `rootVisualElement` nulo | GameObject del `UIDocument` desactivado | Ocultar con `display` y `opacity` |
| Animaciones que no corren en Quest | `DOVirtual.DelayedCall` en Android/IL2CPP | Usar corrutinas |
| Callbacks sobre objetos destruidos | Tweens sin `SetLink` | `SetLink(gameObject, KillOnDestroy)` o `KillOnDisable` según ciclo de vida (ver la @sec:tweens) y `DOKill()` |
| Selección de plano descartada | Plano elegido fuera de `WaitingForPlaneSelection` | Generar los planos en `BeginPlaneSelection()` |
| Narración que no filtra | `oncePerLevel` antes del primer nivel de la sesión, con `_currentLevelIndex` en −1 | Usar `oncePerSession` |
| Migración abortada a medias | Severidad no habilitada en `DiseaseDefinition` | Habilitarla y repetir |
| El viento no sigue la máscara pintada | FBX sin `Col`: el shader usa el canal R del color de vértice como máscara | Hornear `Col` y reexportar |
| Estado residual con Domain Reload desactivado | Eventos estáticos no limpiados | Mantener `ClearAllListeners` |
| Texturas o prefabs rotos tras mover assets | `.meta` no movido | Mover siempre archivo y `.meta` con `git mv` |

> **Importante:** antes de añadir un publicador de `OnDiseaseAnalysisCompleted` debe revisarse la @sec:bus.

## Limitaciones conocidas y deuda técnica {#sec:deuda}

- **Pausa cooperativa incompleta:** con las opciones en partida abiertas no se detienen la física de las hojas soltadas ni su crecimiento, viento o quemado (ver la @sec:pausa).
  - El cronómetro de las métricas sigue avanzando durante la pausa (ver la @sec:resultado-sesion).
  - «Salir de la app» (`Application.Quit()`) solo está disponible desde Opciones en el menú principal; abandonar una partida con «Regresar al menú» no guarda la sesión.
- **Fallo de guardado sin mensaje en pantalla:** `saveButtonLabel` no está asignado en `EndSessionUI.prefab`; el jugador solo lo sabe por la voz, si está activada.
- **Migrador de hojas:** `RiceXRMigration` coloca la base y la hoja por separado, por lo que repetir la migración puede desalinearlas (ver la @tab:t13-migrador).
- **Persistencia JSON/CSV no atómica:** un fallo al guardar puede duplicar la sesión al reintentar (ver la @sec:persistencia).
- **API obsoleta en Unity 6:** `GameFlowController`, `GameNarrationController`, `InGameOptionsOpener` y `OptionsController` usan `FindObjectOfType`.
- **Identidad y firma:** deben configurarse antes de distribuir la aplicación (ver la @sec:identidad).
- **Líneas sin audio:** `LEVEL2_INTRO`, `LEVEL2_EXPLAIN`, `LEVEL3_INTRO`, `LEVEL3_EXPLAIN` y `PROGRESS_DONE` no tienen clips en `NarrationLineLibrary.asset`; al dispararse registran `[Narration] Sin audios para <id>`.
- **Valores de escena frente a código:** varios campos tienen un valor distinto en `Main.unity` y en el código (por ejemplo, `observeToDiagnoseDelay` es 8 en la escena y 3 en el código; `loadDuration` del plano es 3 en el prefab y 5 en el código). Manda el valor de la escena.
