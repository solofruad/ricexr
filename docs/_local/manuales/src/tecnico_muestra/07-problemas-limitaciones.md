# Problemas frecuentes y limitaciones {#sec:problemas}

Este capítulo reúne los prefijos de registro útiles para depurar, los fallos habituales con su solución y las limitaciones actuales del proyecto.

## Prefijos de log {#sec:logs}

La mayoría de los mensajes de consola llevan un prefijo entre corchetes que permite filtrar un subsistema concreto (@tab:logs).

Tabla: Prefijos de registro en consola {#tab:logs compacta}

| Prefijo | Origen |
|---|---|
| `[GameFlow]` | Transiciones de `FlowState`: punto de partida ante cualquier sesión detenida |
| `[GameEventBus]` | Cada evento publicado en el bus |
| `[DiseaseSelection]` | Validación y visibilidad del selector de diagnóstico |
| `[Tutorial]` | Actos y mensajes del tutorial |
| `[Narration]` | Líneas no encontradas, sin clips o con audios nulos |
| `[SessionIntro]`, `[LevelIntro]`, `[DiseaseIntro]` | Controladores de introducciones y presentación |
| `[Metrics]`, `[Saver]`, `[Leaderboard]`, `[EndSession]` | Métricas, guardado JSON/CSV y clasificación |
| `[RiceXRMigration]`, `[Enfermedades]` | Herramientas de migración y validación de hojas |
| `[SurfaceGround]`, `[LeavesSpawner]` | Terreno flotante y generación de hojas |
| `[InGameOptions]`, `[Options]`, `[BodyLeashedPanel]` | Opciones en partida y anclaje del selector |
| `[RoomNotice]` | Aviso cuando no hay habitación escaneada |

## Problemas frecuentes {#sec:trampas}

La @tab:problemas resume los síntomas más frecuentes al mantener o ampliar Rice XR.

Tabla: Problemas frecuentes, causa y solución {#tab:problemas compacta}

| Síntoma | Causa | Solución |
|---|---|---|
| La sesión se detiene tras cerrar un panel | Evento síncrono antes de que el orquestador arme la espera | Publicar desde corrutina tras `yield return null` |
| Panel de UI invisible o desproporcionado | `worldSpaceSize` en metros en lugar de píxeles | Usar píxeles y ajustar escala del `Transform` |
| Panel sin estilos, sin error en consola | Referencia `project://database/` sin `guid=` tras mover archivos | Actualizar ruta o guardar con `guid=` (@tab:rutas-silenciosas) |
| `rootVisualElement` nulo | `GameObject` del `UIDocument` desactivado | Ocultar con `style.display = None` y `opacity` |
| Retardos que no se ejecutan en el visor | `DOVirtual.DelayedCall` en Android con IL2CPP | Usar corrutinas |
| Errores sobre objetos destruidos | Tweens sin `SetLink` | Añadir `DOKill()` y `SetLink` |
| Selección de plano ignorada | Plano elegido fuera de `WaitingForPlaneSelection` | Generar planos al entrar en ese estado |
| Narración que repite frases | `oncePerLevel` usado antes del primer nivel | Usar `oncePerSession` antes de iniciar el nivel |
| Migración de hojas abortada | Severidad > `0` sin habilitar en `DiseaseDefinition` | Habilitarla en el activo y reejecutar |
| El viento no respeta el peso pintado | FBX exportado sin el atributo `Col` | Hornear `Col` en Blender y reexportar (@sec:blender) |
| Base de la hoja con fondo rectangular | Textura sin canal alfa | Reexportar el PNG con transparencia |
| Suscriptores antiguos al reentrar en Play | *Domain Reload* desactivado sin limpiar evento estático | Añadir `OnXxx = null;` en `ClearAllListeners()` |
| Referencias rotas tras mover assets | Se movió el archivo sin su `.meta` | Mover ambos con `git mv` o desde Unity |

## Limitaciones conocidas {#sec:limitaciones}

- **Pausa incompleta:** física, viento, quemado y cronómetro (`Time.unscaledTime`) siguen en Opciones.
- **Botón final:** `saveButtonLabel` no está asignado en `EndSessionUI.prefab`; mantiene «CONTINUAR».
- **Escritura no atómica:** si falla `sessions.csv` tras `sessions.json`, reintentar puede duplicar.
- **Recolocación al migrar:** repetir `RiceXRMigration` puede desplazar la base respecto a la hoja.
- **Líneas sin audio:** `LEVEL2_INTRO`, `LEVEL2_EXPLAIN`, `LEVEL3_INTRO`, `LEVEL3_EXPLAIN` y `PROGRESS_DONE` no tienen clip.
- **Identidad y API:** mantiene `DefaultCompany`, firma de depuración, ID de plantilla URP (`com.UnityTechnologies.com.unity.template.urpblank`) y `FindObjectOfType` en cuatro scripts.
- **Escena frente a código:** si difieren (p. ej., `loadDuration` o tutorial), prevalece `Main.unity` o el prefab.
