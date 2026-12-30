# Backlog de Fixes de Código y Activos — Rice XR

Índice de mejoras y deuda técnica detectada durante la auditoría de `Manual_Tecnico_RiceXR_v2.docx`. No se aplicó ningún cambio bajo `Assets/`, `Packages/` ni `ProjectSettings/`: este documento conecta cada posible corrección de código/assets con la **sección** del manual técnico que deberá actualizarse cuando se implemente.

> **Referencia de secciones:** numeración de `docs/_local/manuales/out/Manual_Tecnico_RiceXR.docx` (11 capítulos y anexos A, B y C). Los números los asigna el generador; si cambia la estructura, buscar la sección por el título en el archivo fuente indicado.

## Tabla resumen

| ID | Prioridad | Tema | Archivo(s) principal(es) | Sección del manual |
|---|---|---|---|---|
| FIX-01 | P0 | Pausar cronómetro de métricas en Opciones en partida | `Assets/RiceXR/Scripts/Session/SessionMetricsTracker.cs` | §4.6, §5.8, §6.1.4.1, §6.4.1, §11.3, §A.8.1 |
| FIX-02 | P1 | Escritura atómica y aislamiento de fallo JSON/CSV | `Assets/RiceXR/Scripts/Session/SessionDataSaver.cs` | §4.6, §6.4.2, §6.4.3, §11.3, §A.8.2 |
| FIX-03 | P1 | **Resuelto (`fb4287e`)** — Añadir `SetLink` a tweens de `LoadingWaveController` | `Assets/RiceXR/Scripts/UI/PlaneSpawner/WaveBorderController.cs` | §6.2.6, §11.2, §A.4.11 |
| FIX-04 | P1 | Agregar `guid=` a las 15 referencias `project://database/` | `Assets/RiceXR/UI/**/*.uxml`, `*.uss` | §3.8.3, §6.2.8 |
| FIX-05 | P2 | Migrar 11 llamadas obsoletas a `FindObjectOfType<T>(true)` | `GameFlowController.cs`, `GameNarrationController.cs`, `InGameOptionsOpener.cs`, `OptionsController.cs` | §11.3, §A.2.2 |
| FIX-06 | P2 | Migrar `SessionIntroController` a `UIRevealSequence` | `Assets/RiceXR/Scripts/UI/SessionIntro/SessionIntroController.cs` | §6.2.5.1 |
| FIX-07 | P2 | Identidad propia y keystore de release Android | `ProjectSettings/ProjectSettings.asset` | §6.4.4, §10.2.2, §10.2.6, §11.3 |
| FIX-08 | P2 | Retirar paquetes XR instalados sin uso | `Packages/manifest.json` | §2.3, §3.2 |
| FIX-09 | P3 | Limpiar código/activos huérfanos y eventos sin oyente | `BurnLeaf.hlsl`, prefabs `OLD*`, `GameEventBus.cs` | §3.8.1, §3.8.4, §4.3, §5.1 |
| FIX-10 | P3 | Pipeline CI/CD para pruebas EditMode | `.github/workflows/` | §10.1.4, §10.2.6 |
| FIX-11 | P1 | **Resuelto (`089b7da`)** — Evitar la habitación de ejemplo de MRUK en el visor y avisar al jugador | `Assets/Scenes/Main.unity`, `GameFlowController.cs`, `GameEventBus.cs` | §3.7, §10.2.6, §11.3 y manual de usuario |
| FIX-12 | P1 | Mostrar en pantalla el resultado del guardado | `Assets/RiceXR/Prefabs/UI/FinalMenu/EndSessionUI.prefab`, `EndSessionController.cs` | §5.7, §11.3 |
| FIX-13 | P2 | Conservar el origen común de hoja y base al migrar | `Assets/RiceXR/Scripts/Editor/RiceXRMigration.cs` | §8.4.2, §9.1, §11.3 |

---

## Detalle por fix

### FIX-01 [P0] — Pausar cronómetro de `SessionMetricsTracker` al abrir Opciones en partida
- **Ubicación:** `Assets/RiceXR/Scripts/Session/SessionMetricsTracker.cs:77-80, 104, 123, 138, 171` (y prueba en `Assets/Tests/EditMode/InGameOptionsAndFlowTests.cs`).
- **Problema:** `SessionMetricsTracker` no se suscribe a `GameEventBus.OnInGameOptionsToggled` y calcula `totalTimeSeconds` y `timeToComplete` restando `Time.unscaledTime`. El tiempo que el jugador pasa en el menú de opciones infla las métricas y el leaderboard.
- **Cambio sugerido:** Suscribirse a `OnInGameOptionsToggled` en `OnEnable()`/`OnDisable()`, registrar el instante de inicio de pausa y acumular `_pausedDurationSession` y `_pausedDurationLevel` para restarlos en `EndSession()`, `HandleLevelCompleted()` y `GetCurrentSessionTime()`. Añadir test en `InGameOptionsAndFlowTests.cs`.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/04-arquitectura.md` (§4.6, ADR-2): actualizar la consecuencia de la pausa cooperativa.
  - `src/tecnico/05-estados-y-flujos.md` (§5.8): actualizar la nota sobre la pausa.
  - `src/tecnico/06a-interaccion-xr.md` (§6.1.4.1): quitar la frase sobre el cronómetro de las métricas.
  - `src/tecnico/06d-persistencia.md` (§6.4.1): reescribir el párrafo que explica que las métricas siguen avanzando (es la explicación única).
  - `src/tecnico/90-anexo-a-clases.md` (§A.8.1): añadir `OnInGameOptionsToggled` a los eventos escuchados.
  - `src/tecnico/11-depuracion.md` (§11.3): retirar el ítem del cronómetro.

### FIX-02 [P1] — Escritura atómica y aislamiento de fallo JSON/CSV en `SessionDataSaver`
- **Ubicación:** `Assets/RiceXR/Scripts/Session/SessionDataSaver.cs:62-80`.
- **Problema:** `SaveSession()` sobrescribe directamente `sessions.json` con `File.WriteAllText` y después llama a `WriteCsv()`. Si falla el CSV, el método retorna `false` aunque el JSON ya quedó actualizado; si el usuario reintenta desde el panel final, la sesión se duplica en `sessions.json`.
- **Cambio sugerido:** Escribir a un archivo temporal (`sessions.json.tmp` / `sessions.csv.tmp`) y reemplazar de forma atómica (`File.Replace` o `File.Move`), y tratar el fallo de exportación CSV como advertencia sin hacer retornar `false` al guardado del JSON.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/04-arquitectura.md` (§4.6, ADR-4): actualizar la consecuencia.
  - `src/tecnico/06d-persistencia.md` (§6.4.2 y §6.4.3): documentar la escritura atómica y el manejo separado de errores CSV.
  - `src/tecnico/90-anexo-a-clases.md` (§A.8.2): actualizar la descripción de `SaveSession`.
  - `src/tecnico/11-depuracion.md` (§11.3): eliminar el punto de persistencia no atómica.

### FIX-03 [P1] — Añadir `SetLink` a los tweens de `LoadingWaveController` — **RESUELTO (`fb4287e`)**
- **Ubicación:** `Assets/RiceXR/Scripts/UI/PlaneSpawner/WaveBorderController.cs` (líneas 107, 154, 164, 186, 196).
- **Estado:** Resuelto en el commit `fb4287e`. Las cinco llamadas `DOTween.To(...)` en `StartWavesAnimation()`, `StartLoading()` y `ResetLoading()` ahora incluyen `.SetLink(gameObject, LinkBehaviour.KillOnDisable)`.
- **Actualización en el manual aplicada:**
  - `src/tecnico/06b-ui-toolkit.md` (§6.2.6): `LoadingWaveController` figura entre las clases que usan `KillOnDisable`.
  - `src/tecnico/90-anexo-a-clases.md` (§A.4.11): ficha de `LoadingWaveController`.

### FIX-04 [P1] — Añadir `guid=` a las 15 referencias `project://database/` sin GUID
- **Ubicación:** Archivos `.uxml` y `.uss` bajo `Assets/RiceXR/UI/` (entre ellos `DiseaseIntro.uss:40`, `DiseaseIntroContinueButton.uxml:12`, `DiseaseIntroInfo.uxml:21-22`, `DiseaseMarker.uss:20`, `MsgCongrats.uxml:2`, `MsgFinalLevel.uxml:2`, `MsgNextLevel.uxml:2`, `PutHandOnPlane.uxml:2`, `IntroReady.uxml:2`).
- **Problema:** Las referencias por ruta sin `?fileID=...&guid=...` se rompen en silencio si el asset referenciado se mueve de carpeta.
- **Cambio sugerido:** Reescribir cada `project://database/Assets/RiceXR/...` con `?fileID=...&guid=<GUID_del_meta>` o abrir y volver a guardar los UXML desde UI Builder.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/03b-estructura.md` (§3.8.3): actualizar la lista de archivos referenciados por ruta.
  - `src/tecnico/06b-ui-toolkit.md` (§6.2.8): revisar la advertencia.

### FIX-05 [P2] — Migrar 11 llamadas obsoletas a `FindObjectOfType<T>(true)`
- **Ubicación:**
  - `Assets/RiceXR/Scripts/Flow/GameFlowController.cs:538, 541, 544, 547, 550, 553`
  - `Assets/RiceXR/Scripts/Narration/GameNarrationController.cs:120, 123`
  - `Assets/RiceXR/Scripts/UI/MainMenu/Options/InGameOptionsOpener.cs:69`
  - `Assets/RiceXR/Scripts/UI/MainMenu/Options/OptionsController.cs:253, 256`
- **Problema:** `FindObjectOfType` está marcado como obsoleto en Unity 6.
- **Cambio sugerido:** Reemplazar por `FindFirstObjectByType<T>(FindObjectsInactive.Include)`.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/90-anexo-a-clases.md` (§A.2.2): actualizar el método de resolución de referencias.
  - `src/tecnico/11-depuracion.md` (§11.3): retirar el ítem.

### FIX-06 [P2] — Migrar `SessionIntroController` a `UIRevealSequence`
- **Ubicación:** `Assets/RiceXR/Scripts/UI/SessionIntro/SessionIntroController.cs:537-598`.
- **Problema:** Reimplementa manualmente la entrada escalonada de elementos `.reveal` (`PrepareReveals` y `RunStaggeredReveal`) duplicando `Assets/RiceXR/Scripts/UI/Common/UIRevealSequence.cs`.
- **Cambio sugerido:** Reemplazar los métodos internos por llamadas a `UIRevealSequence.Prepare` y `UIRevealSequence.Run` verificando que se conserve la pausa cooperativa de `_revealTweens`.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/06b-ui-toolkit.md` (§6.2.5.1): eliminar la nota sobre `SessionIntroController`.

### FIX-07 [P2] — Configurar identidad propia y keystore de release Android
- **Ubicación:** `ProjectSettings/ProjectSettings.asset`.
- **Problema:** Conserva `companyName: DefaultCompany`, `applicationIdentifier: com.UnityTechnologies.com.unity.template.urpblank` y `androidUseCustomKeystore: 0` (firma de depuración).
- **Cambio sugerido:** Definir identificador definitivo y keystore de firma antes de distribuir. Tener en cuenta que cambiar `applicationIdentifier` cambia la ruta de `Application.persistentDataPath` en Quest.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/06d-persistencia.md` (§6.4.4): actualizar la ruta de extracción.
  - `src/tecnico/10b-build-despliegue.md` (§10.2.2 y §10.2.6): actualizar identidad, firma y riesgos.
  - `src/tecnico/11-depuracion.md` (§11.3): retirar el ítem.

### FIX-08 [P2] — Retirar paquetes XR instalados sin uso
- **Ubicación:** `Packages/manifest.json`.
- **Problema:** `com.unity.xr.interaction.toolkit` (3.4.0) y `com.unity.xr.hands` (1.7.3) están instalados sin uso, aumentando el tiempo de importación y el riesgo de mezclar sistemas de interacción.
- **Cambio sugerido:** Confirmar que no existen dependencias transitivas y desinstalar ambos paquetes desde Package Manager.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/02-vision-general.md` (§2.3): revisar la remisión a los paquetes.
  - `src/tecnico/03-entorno.md` (§3.2): actualizar la tabla y el aviso (es la explicación única).

### FIX-09 [P3] — Limpiar código/activos huérfanos y eventos sin suscriptor
- **Ubicación:**
  - `Assets/RiceXR/Shaders/BurnLeaf.hlsl` (+ `.meta`): 0 referencias en todo el repositorio.
  - `Assets/RiceXR/Prefabs/Levels/OLDPyriculariaTutorial.prefab` y `OLDRynchoTutorial.prefab` (+ `.meta`): ninguna escena, prefab ni asset los referencia.
  - **No borrar `SpawnLeavesBase.prefab`:** los 4 niveles activos son variantes suyas y `Assets/RiceXR/Scripts/Editor/DiseaseModelMigration.cs:268` lo usa.
  - `Assets/RiceXR/Scripts/Flow/GameEventBus.cs:48, 58, 139` (`OnSessionIntroStarted`, `OnSessionIntroCompleted`, `OnSessionEnded`) y manejadores vacíos en `GameFlowController.cs:220, 242`.
- **Cambio sugerido:** Confirmar con el equipo si se eliminan o se les añade uso real. **No renumerar** valores de `FlowState` aunque `SessionEnding = 12` no tenga transición de entrada.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/03b-estructura.md` (§3.8.1 y §3.8.4): actualizar el árbol y la lista de prefabs.
  - `src/tecnico/04-arquitectura.md` (§4.3): actualizar la tabla de eventos.
  - `src/tecnico/05-estados-y-flujos.md` (§5.1): actualizar los estados sin transición de entrada.

### FIX-10 [P3] — Añadir CI/CD mínimo para pruebas EditMode
- **Ubicación:** `.github/workflows/` (no existe).
- **Problema:** No hay ejecución automatizada de pruebas EditMode.
- **Cambio sugerido:** Añadir workflow de pruebas EditMode (por ejemplo con GameCI).
- **Actualización en el manual si se aplica:**
  - `src/tecnico/10-pruebas.md` (§10.1.4): describir la ejecución automatizada.
  - `src/tecnico/10b-build-despliegue.md` (§10.2.6): retirar la mención a la verificación manual.

### FIX-11 [P1] — Evitar la habitación de ejemplo de MRUK en el visor y avisar al jugador — **RESUELTO (`089b7da`)**
- **Estado:** resuelto con `RoomSourceSelector`, `OnRoomAvailabilityChanged` y `RoomNoticeController`. Manuales técnico y de usuario actualizados. Falta probarlo en el Quest negando el permiso de espacio.
- **Ubicación:** `Assets/Scenes/Main.unity` (componente `MRUK`, `DataSource: 2`, 10 `RoomPrefabs`) y `Assets/RiceXR/Scripts/Flow/GameFlowController.cs:170-183`.
- **Problema:** con `DeviceWithPrefabFallback`, si el usuario deniega `USE_SCENE` o cancela el escaneo de una habitación sin configurar, el SDK carga una habitación de ejemplo y los planos azules aparecen sobre muebles inexistentes (`MRUK.cs`, `Awake` y `LoadScene`). Sin probar en el visor.
- **Cambio sugerido:** conservar el respaldo solo en el editor y usar `Device` en el visor, fijando `MRUK.SceneSettings.DataSource` antes de su `Awake`. Publicar un evento nuevo cuando no haya habitación y mostrar un aviso con `PlayerFacingMessagePanel`: sin él, el jugador se queda esperando en `WaitingForPlaneSelection`.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/03-entorno.md` (§3.7) y `src/tecnico/10b-build-despliegue.md` (§10.2.6): describir el origen por plataforma y el aviso.
  - `src/tecnico/04-arquitectura.md` (§4.3) y `src/tecnico/05b-navegacion.md`: añadir el evento y el panel.
  - `src/tecnico/11-depuracion.md` (§11.3): retirar el ítem.
  - `src/usuario/08-elegir-superficie.md:15` y `16-problemas.md:13`: describir el aviso nuevo. `02-requisitos.md:19` y `03-instalacion.md:22` pasan a ser exactos sin cambios.

### FIX-12 [P1] — Mostrar en pantalla el resultado del guardado
- **Ubicación:** `Assets/RiceXR/Prefabs/UI/FinalMenu/EndSessionUI.prefab:601` (`saveButtonLabel: {fileID: 0}`) y `Assets/RiceXR/Scripts/UI/EndSession/EndSessionController.cs:160, 321, 330`.
- **Problema:** `saveButtonLabel` no está asignado ni en el prefab ni en `Main.unity`, así que «¡Guardado!» y «Error al guardar» nunca se muestran. Con las voces desactivadas, un fallo de guardado no da ninguna señal.
- **Cambio sugerido:** cablear el rótulo del botón (el campo es de tipo `Text`; comprobar si el rótulo es TMP) y revisar que `ShowEndPanel` no cambie «CONTINUAR» por «Guardar».
- **Actualización en el manual si se aplica:**
  - `src/tecnico/05-estados-y-flujos.md` (§5.7): describir el mensaje del botón.
  - `src/tecnico/11-depuracion.md` (§11.3): retirar el ítem.

### FIX-13 [P2] — Conservar el origen común de hoja y base al migrar
- **Ubicación:** `Assets/RiceXR/Scripts/Editor/RiceXRMigration.cs:331, 340, 350-352` (`ComputeStandRotation` y `RotatedMinY` por mesh).
- **Problema:** la base y la hoja se apoyan en y = 0 por separado. En los FBX actuales la hoja empieza entre 0,035 y 0,107 m sobre el origen, y las bases de `3Pyri (2)`, `5Pyri (2) G`, `1Ryncho (1)`, `9Ryncho (1)` y `9Ryncho (2)` tienen el eje más largo en X. Los prefabs versionados tienen posición 0 y rotación identidad, de modo que repetir la migración los cambiaría. Deducido del código y de los vértices del FBX; sin ejecutar.
- **Cambio sugerido:** calcular rotación y altura una sola vez para el par y aplicarlas a los dos objetos. Confirmarlo antes en una copia.
- **Actualización en el manual si se aplica:**
  - `src/tecnico/08-contenido.md` (§8.4.2): retirar la advertencia.
  - `src/tecnico/09-mantenimiento.md` (§9.1, paso 6) y `src/tecnico/11-depuracion.md` (§11.3): retirar la mención.
