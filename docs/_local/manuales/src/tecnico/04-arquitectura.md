# Arquitectura {#sec:arquitectura}

Los subsistemas de Rice XR se coordinan mediante un bus estático de eventos (`GameEventBus`) y un único orquestador de estados (`GameFlowController`).

## Principios

**Un bus de eventos estático como único canal de notificación.** Ningún sistema conoce a otro para avisarle de un cambio de estado. Quien tiene algo que anunciar llama a un método `GameEventBus.Publish*`; quien necesita reaccionar se suscribe al evento. Esto permite agregar o retirar oyentes (UI, audio, métricas) sin tocar la lógica del juego: por ejemplo, la narración es un oyente más del bus y `GameFlowController` no la referencia.

**Un único orquestador del flujo.** `GameFlowController` es la única fuente de verdad de la máquina de estados (`FlowState`). Decide qué ocurre a continuación a partir de los eventos que recibe. No genera hojas ni dibuja paneles; de la presentación solo gestiona los planos azules, que anima al ocultarlos y destruye al volver al menú. El @sec:flujos describe sus estados y transiciones.

**Presentación separada del flujo.** Los mensajes, la narración y el terreno reaccionan a eventos y estados. El orquestador sí invoca directamente tres controladores de presentación: `SessionIntroController.ShowSequence`, `LevelIntroController.ShowIntro` y `TutorialPanelController.ShowAndStart`/`ResetAndHide`. También oculta el selector con `DiseaseSelectionSystem.HideAnimated`. Un caso explícito: la presentación de la enfermedad no tiene un `FlowState` propio, porque ocurre dentro de `WaitingForDiseaseAnalysis`, y si el estado la nombrara, `GameFlowController` tendría que conocer paneles.

**Una sola escena.** Todo el recorrido sucede en `Main.unity` sin cargas. Los sistemas persistentes son singletons con patrón `Instance` (`Awake` con `Destroy(gameObject)` si ya existe). Los niveles se instancian y destruyen como prefabs bajo `SceneInteractionManager`.

**Lógica pura aislada.** Las reglas sin dependencia de motor (`DiagnosisEvaluator`, `LeafSpawnPlan`, `GroundMeshBuilder`, `GuidancePlacement`, `LeafSeverity`) viven en el assembly `RiceXR.Core` para poder probarlas sin escena.

> **Nota:** la mayoría de notificaciones de estado pasan por `GameEventBus`, pero coexisten otros canales en el código vigente:
>
> - **Eventos C# de instancia:** `TutorialPanelController.TutorialActChanged` y `GuidedPhaseCompleted` (los escucha `GameNarrationController`), y los eventos de `DiseaseSelectionView` (`DiseaseChosen`, `SeverityChosen`, `BackRequested`, `ConfirmRequested`), que escucha `DiseaseSelectionSystem`.
> - **Eventos estáticos de `GrabbableLeafListener`:** `SelectionUpdated` y `SelectionCleared`, escuchados por `TutorialPanelController` y `LeafWindController`.
> - **Llamadas directas de orden o navegación:** `GameFlowController` invoca `SceneInteractionManager`, `SessionIntroController`, `LevelIntroController`, `TutorialPanelController`, `PlaneConfigurationSpawner`, `SessionMetricsTracker` y `DiseaseSelectionSystem`; `UIGameListener` invoca `DiseaseIntroController.ShowIntro`, `PlantDiseasePanelController.Show`/`Hide`, `UIMessagesController.ShowCongrats`/`HideAll` y `TutorialPanelController.Hide`; `TutorialPanelController` bloquea y habilita el selector con `DiseaseSelectionSystem.SetPanelAvailability`; `DiseaseSelectionSystem` consulta a `GrabbableLeafListener`; `GameNarrationController` e `InGameOptionsOpener` leen `GameFlowController.Instance.CurrentState`; y tanto `OptionsController` como `EndSessionController` invocan `MainMenuController.ShowMainMenu()`.

## Componentes

La @fig:t05-componentes agrupa los componentes principales según su rol frente a `GameEventBus`: flecha doble indica que publica y escucha; flecha hacia el bus, que solo publica; flecha desde el bus, que solo escucha. Los sistemas que no interactúan con el bus aparecen en un bloque separado. El catálogo completo está en el @sec:anexo-clases.

```mermaid {#fig:t05-componentes caption="Diagrama de componentes según su rol exacto frente a GameEventBus"}
flowchart TB
  BUS(("<b>GameEventBus</b><br/>Bus estático síncrono"))
  PUB["<b>Solo publican</b><br/>ButtonPlaneLogic<br/>OptionsController"]
  PS_FL["<b>Orquestación y diagnóstico</b><br/>GameFlowController<br/>DiseaseSelectionSystem"]
  PS_UI["<b>Presentación (pub. y esc.)</b><br/>MainMenuController, SessionIntroController,<br/>TutorialPanelController, DiseaseIntroController,<br/>UIGameListener, EndSessionController"]
  SUB_UI["<b>UI y entrada (solo esc.)</b><br/>LevelIntroController, UIMessagesController,<br/>PlantDiseasePanelController, InGameOptionsOpener,<br/>RoomNoticeController"]
  SUB_M["<b>Mundo, sesión y narración</b><br/>GrabbableLeafListener, SurfaceGroundController,<br/>SessionMetricsTracker, GameNarrationController"]
  NOBUS["<b>Sin acceso al bus (llamada directa)</b><br/>SceneInteractionManager, PlaneConfigurationSpawner,<br/>SessionDataSaver, LeaderboardController, NarrationReproductor"]

  PUB -->|"solo publican"| BUS
  PS_FL <-->|"publican y escuchan"| BUS
  PS_UI <-->|"publican y escuchan"| BUS
  BUS -->|"solo escuchan"| SUB_UI
  BUS -->|"solo escuchan"| SUB_M
  style NOBUS stroke-dasharray: 5 5
```

Los componentes también se comunican sin pasar por el bus: con llamadas directas entre orquestación, UI, menú y sesión, de las que la @fig:t05-llamadas recoge las principales, y con eventos C#, sondeo y consultas de estado (@fig:t05-canales-cs).

```mermaid {#fig:t05-llamadas caption="Llamadas directas de orquestación, UI, menú y sesión"}
%%{init: {"flowchart": {"nodeSpacing": 12, "rankSpacing": 26}}}%%
flowchart LR
  GFC["<b>GameFlowController</b>"] --> GFC_T["SceneInteractionManager · PlaneConfigurationSpawner<br/>SessionIntroController · LevelIntroController<br/>TutorialPanelController · SessionMetricsTracker<br/>DiseaseSelectionSystem"]
  UGL["<b>UIGameListener</b>"] --> UGL_T["DiseaseIntroController · PlantDiseasePanelController<br/>UIMessagesController · TutorialPanelController"]
  TPC["<b>TutorialPanelController</b>"] --> TPC_T["DiseaseSelectionSystem (SetPanelAvailability)<br/>GrabbableLeafListener (ActualLeafGrabbed)<br/>Leaf (marcadores)"]
  SGC["<b>SurfaceGroundController</b>"] --> SGC_T["SceneInteractionManager (SelectedSurface)"]
  ESC["<b>EndSessionController</b>"] --> MMC["<b>MainMenuController</b>"]
  ESC --> ESC_T["SessionMetricsTracker (EndSession)<br/>SessionDataSaver (SaveSession)"]
  OPT["<b>OptionsController</b>"] --> MMC
  OPT --> NR["NarrationReproductor (SetVoices, Pitch)"]
  MMC --> OPT
  MMC --> MMC_T["SceneInteractionManager (CanStartSession)<br/>DiseaseSelectionSystem (catalog)<br/>LeaderboardController (Populate)"]
  LBC["<b>LeaderboardController</b>"] --> SDS["SessionDataSaver (LoadAllSessions)"]
```

```mermaid {#fig:t05-canales-cs caption="Eventos C# fuera del bus, sondeo y consultas de estado"}
%%{init: {"flowchart": {"nodeSpacing": 14, "rankSpacing": 32}}}%%
flowchart LR
  DSS["<b>DiseaseSelectionSystem</b>"] --> DSS_T["GrabbableLeafListener (LateUpdate: ActualLeafGrabbed)<br/>DiagnosisEvaluator (MatchesAvailable)<br/>Leaf (BurnAndDisable) · BodyLeashedPanel (Attach, Detach)"]
  SIM["<b>SceneInteractionManager</b>"] --> SIM_T["GrabbableLeafListener (ClearAllSelection)<br/>LeavesSpawner (Activate, ShrinkOut)<br/>DiseaseSelectionSystem (Hide, HideAnimated)"]
  IGO["<b>InGameOptionsOpener</b>"] --> IGO_T["GameFlowController (CurrentState)<br/>GrabbableLeafListener (ActualLeafGrabbed)<br/>OptionsController (OpenInGame, Close)"]
  GNC["<b>GameNarrationController</b>"] --> GNC_T["GameFlowController (CurrentState)<br/>NarrationReproductor (Speak, SetPaused, Stop)"]
  DSV["<b>DiseaseSelectionView</b>"] -.->|"eventos de opción"| DSS
  GLL["<b>GrabbableLeafListener</b>"] -.->|"SelectionUpdated / Cleared"| GLL_T["TutorialPanelController<br/>LeafWindController"]
  TPC["<b>TutorialPanelController</b>"] -.->|"TutorialActChanged<br/>GuidedPhaseCompleted"| GNC
```

El bus desacopla los subsistemas entre sí: la presentación, el mundo, la sesión y la narración reaccionan a eventos. Las únicas referencias a `GameFlowController` son las lecturas de `GameFlowController.Instance.CurrentState` en `GameNarrationController` e `InGameOptionsOpener`. El orquestador llama directamente a otros controladores porque decide cuándo generar un nivel, cuándo mostrar los planos o cuándo arrancar las introducciones y el tutorial.

## Bus de eventos {#sec:bus}

`GameEventBus` (`Assets/RiceXR/Scripts/Flow/GameEventBus.cs`) es una clase estática con un evento `Action` por hecho del juego y un método `Publish*` por evento. Cada `Publish*` escribe una línea de registro `[GameEventBus] ...` y después invoca al evento. El bus define 27 eventos (@tab:t05-eventos).

Tabla: Eventos de `GameEventBus` {#tab:t05-eventos}

|Evento|Firma|Publica|Escucha|
|---|---|---|---|
|`OnSessionStartRequested`|`bool skipPlaneSelection`|`MainMenuController`|`GameFlowController`, `SurfaceGroundController`, `GameNarrationController`|
|`OnSessionIntroStarted`|(ninguno)|`GameFlowController`|Sin oyentes|
|`OnSessionIntroPanelShown`|`string narrationLineId`|`SessionIntroController`|`GameNarrationController`|
|`OnSessionIntroCompleted`|(ninguno)|`GameFlowController`|Sin oyentes|
|`OnRoomAvailabilityChanged`|`bool available`|`GameFlowController`|`RoomNoticeController`, `GameNarrationController`|
|`OnPlaneSelected`|`Vector3, Quaternion, Vector3`|`ButtonPlaneLogic`|`GameFlowController`|
|`OnPlanesHidden`|(ninguno)|`GameFlowController`|`GameFlowController`|
|`OnLevelIntroStarted`|(ninguno)|`GameFlowController`|`GameNarrationController`|
|`OnLevelIntroCompleted`|(ninguno)|`GameFlowController`|`GameFlowController` (manejador vacío)|
|`OnTutorialStarted`|(ninguno)|`TutorialPanelController`|`GameFlowController`, `GameNarrationController`|
|`OnTutorialCompleted`|(ninguno)|`TutorialPanelController`|`GameFlowController` (vacío), `GameNarrationController`|
|`OnLevelStarted`|`int index, int total, int required`|`GameFlowController`|`UIGameListener`, `DiseaseSelectionSystem`, `SessionMetricsTracker`, `GameNarrationController`|
|`OnLevelSpawned`|`int index`|`GameFlowController`|`GameNarrationController`|
|`OnPlantSelected`|`bool isCorrect, int selected, int required`|`DiseaseSelectionSystem`|`UIGameListener`, `TutorialPanelController`, `GameNarrationController`|
|`OnDiagnosisAttemptEvaluated`|`string disease, int severity, bool correct`|`DiseaseSelectionSystem`|`SessionMetricsTracker`, `GameNarrationController`|
|`OnAllPlantsSelected`|(ninguno)|`DiseaseSelectionSystem`|`GameFlowController`, `UIGameListener`, `TutorialPanelController`|
|`OnDiseaseIntroPanelShown`|`string narrationLineId`|`DiseaseIntroController`|`GameNarrationController`|
|`OnDiseaseIntroContinued`|(ninguno)|`DiseaseIntroController`|`GameNarrationController`|
|`OnDiseaseAnalysisCompleted`|(ninguno)|`UIGameListener`|`GameFlowController`|
|`OnLevelCompleted`|`int index`|`GameFlowController`|`UIGameListener`, `SessionMetricsTracker`, `GameNarrationController`|
|`OnAllLevelsCompleted`|(ninguno)|`GameFlowController`|`UIGameListener`, `EndSessionController`, `InGameOptionsOpener`, `GameNarrationController`|
|`OnInGameOptionsToggled`|`bool isOpen`|`OptionsController`|`GameFlowController`, `GameNarrationController`, `UIGameListener`, `UIMessagesController`, `DiseaseIntroController`, `PlantDiseasePanelController`, `DiseaseSelectionSystem`, `LevelIntroController`, `SessionIntroController`, `TutorialPanelController`|
|`OnSaveCompleted`|`bool ok`|`EndSessionController`|`GameNarrationController`|
|`OnSessionEnded`|(ninguno)|`EndSessionController`|Sin oyentes|
|`OnReturningToMenu`|(ninguno)|`EndSessionController`|`DiseaseSelectionSystem`, `GameNarrationController`|
|`OnReturnToMenuRequested`|(ninguno)|`EndSessionController`, `OptionsController`|`GameFlowController`, `MainMenuController`, `SurfaceGroundController`, `InGameOptionsOpener`, `GrabbableLeafListener`, `GameNarrationController`, `SessionMetricsTracker`, `UIGameListener`, `UIMessagesController`, `DiseaseIntroController`, `PlantDiseasePanelController`, `DiseaseSelectionSystem`, `EndSessionController`, `LevelIntroController`, `SessionIntroController`, `TutorialPanelController`|
|`OnFlowStateChanged`|`FlowState prev, FlowState next, string reason`|`GameFlowController`|`SurfaceGroundController`, `GameNarrationController`|

Dos eventos no hacen avanzar el nivel, aunque su nombre lo sugiera, y otro tiene dos significados:

- `GameFlowController` se suscribe a `OnLevelIntroCompleted` y `OnTutorialCompleted` con manejadores vacíos. El avance real ocurre por la ruta `AllPlantsSelected` y `DiseaseAnalysisCompleted`, no por estos eventos.
- `OnDiseaseAnalysisCompleted` tiene dos significados según el indicador interno que esté armado en `GameFlowController`: hacer crecer las hojas tras presentar la enfermedad, o avanzar al siguiente nivel tras el mensaje de felicitación. Cualquier publicador nuevo cae en la rama que esté armada en ese momento.

> **Importante:** `OnReturnToMenuRequested` tiene dos publicadores distintos (`EndSessionController` tras guardar y `OptionsController` desde el botón «Regresar al menú»). Un oyente nuevo debe asumir ambos orígenes.

## Trampa de orden: los eventos son síncronos {#sec:eventos-sincronos}

Los eventos del bus son llamadas a delegados: el publicador no retorna hasta que terminan todos los manejadores. `GameFlowController` publica `OnLevelStarted` **antes** de armar sus indicadores internos.

Si un oyente de `OnLevelStarted` publica de inmediato `OnDiseaseAnalysisCompleted`, el orquestador recibe el evento cuando todavía no lo espera y lo descarta; el nivel no arranca y la sesión queda colgada.

```csharp
// GameFlowController.AfterLevelIntroCompleted (simplificado)
GameEventBus.PublishLevelStarted(levelIndex, totalLevels, plantsRequired); // los oyentes corren aquí
if (RequiresDiseaseAnalysisBeforeSpawn(levelIndex))
{
    _waitingAnalysisToSpawnLevel = true;  // el indicador se arma DESPUÉS
    TransitionTo(FlowState.WaitingForDiseaseAnalysis, "AwaitDiseaseAnalysis");
}
```

La regla es que cualquier evento publicado **como reacción** a otro, y que `GameFlowController` espere, debe salir desde una corrutina que aguarde al menos un fotograma. `UIGameListener` lo aplica con `PublishAnalysisNextFrame()`:

```csharp
private IEnumerator PublishAnalysisNextFrame()
{
    yield return null;
    while (_inGameOptionsOpen) yield return null;
    _flowCoroutine = null;
    GameEventBus.PublishDiseaseAnalysisCompleted();
}
```

Los retardos se implementan con corrutinas (ver la @sec:tweens).

## Reglas de suscripción

- Suscribirse en `OnEnable()` y desuscribirse en `OnDisable()`. Es obligatorio: un manejador que no se retira queda colgado en un evento estático y se invoca sobre un objeto destruido.
- Publicar siempre con los métodos `Publish*`, nunca invocar el evento directamente.
- Los manejadores no deben suponer un orden entre suscriptores. El orden de suscripción al bus no está garantizado entre `GameObject`s.
- Un manejador que necesita el estado ya consolidado debe diferirse un fotograma (ver la @sec:eventos-sincronos).

### Limpieza al arrancar {#sec:limpieza-bus}

`GameEventBus.ClearAllListeners()` pone a `null` todos los eventos. Un método estático privado marcado con `RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)` lo invoca antes de que cualquier `MonoBehaviour` ejecute `OnEnable`. Así, con el *Domain Reload* desactivado, los eventos estáticos no conservan suscriptores de la ejecución anterior, y no se afecta a los singletons persistentes. Al agregar un evento nuevo debe añadirse también a `ClearAllListeners()`; olvidarlo deja suscriptores obsoletos tras reentrar a *Play Mode*. Ese mecanismo no debe retirarse, y cualquier campo estático nuevo con estado de sesión debe reiniciarse de forma análoga.

## Decisiones de arquitectura (ADR)

El código vigente descansa en cuatro decisiones estructurales principales, cada una con sus consecuencias técnicas (@tab:t05-adr).

Tabla: Decisiones de arquitectura (ADR) y consecuencias {#tab:t05-adr}

| Decisión | Contexto | Consecuencias |
|---|---|---|---|
| **ADR-1: Bus estático síncrono (`GameEventBus`)** | Coordinar flujo, UI, métricas, terreno y narración dentro de una sola escena sin que cada emisor referencie a sus oyentes. | El bus no depende de assets ni de referencias de escena, pero los eventos son síncronos: condicionan cómo se publican las respuestas que espera `GameFlowController` (ver la @sec:eventos-sincronos). Además, `OnDiseaseAnalysisCompleted` acumula dos significados (ver la @tab:t05-eventos). |
| **ADR-2: Pausa cooperativa sin `Time.timeScale`** | Abrir el panel de opciones en partida manteniendo la renderización y el seguimiento XR activos. | Mantiene fluidas las manos, la cámara y los tweens de UI del propio menú, pero exige que **todos** los sistemas temporales escuchen `OnInGameOptionsToggled`. El alcance actual de la pausa se describe en la @sec:pausa, y su efecto sobre las métricas, en la @sec:resultado-sesion. |
| **ADR-3: `RiceXR.Core` puro sin referencia a `Assembly-CSharp` en tests** | Ejecutar pruebas unitarias NUnit rápidas sin cargar `Main.unity` ni el SDK de Meta. | La lógica pura (`DiagnosisEvaluator`, `LeafSeverity`, `LeafSpawnPlan`, `GroundMeshBuilder`, `GuidancePlacement`) queda bien aislada, pero los `[UnityTest]` de `RiceXR.Tests.EditMode` (`DiagnosisFlowTests`, `InGameOptionsAndFlowTests`) pierden validación en tiempo de compilación (ver la @sec:pruebas). |
| **ADR-4: Persistencia local JSON/CSV sin base de datos** | La aplicación opera 100 % offline en Meta Quest con volúmenes pequeños de sesiones extraídas por `adb pull`. | Elimina infraestructura externa y dependencias nativas adicionales, pero `SessionDataSaver.SaveSession` reescribe ambos archivos completos sin escritura atómica (`.tmp` + reemplazo). Un guardado fallido puede duplicar la sesión al reintentar (ver la @sec:persistencia). |

## Esperas que respetan la pausa cooperativa {#sec:esperas-pausa}

La pausa cooperativa no detiene el tiempo del motor, de modo que una espera del flujo debe descontarla por sí misma (ver la @sec:pausa). `GameFlowController` lo hace en `DelayedCompleteLevelAndAdvance(idx, token)`, la corrutina que inicia `HandleDiseaseAnalysisCompleted`: espera `levelTransitionDelay` con un bucle `while (elapsed < levelTransitionDelay)` que solo acumula `Time.deltaTime` cuando `!_inGameOptionsOpen` y aborta si cambia `_flowSessionToken`. Antes de llamar a `CompleteLevelAndAdvance(idx)` vuelve a esperar mientras las opciones sigan abiertas. Las esperas nuevas del flujo que deban respetar la pausa siguen este patrón.
