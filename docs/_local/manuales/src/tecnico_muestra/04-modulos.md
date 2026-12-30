# Módulos y comunicación {#sec:modulos}

Este capítulo explica cómo se comunican los módulos de Rice XR y describe las responsabilidades y reglas clave de sus cuatro subsistemas principales: interacción XR, interfaz, narración y sesión.

## Cómo se comunican los módulos {#sec:comunicacion}

El núcleo de comunicación es `GameEventBus`, una clase estática síncrona que desacopla a los sistemas que anuncian cambios de estado de quienes reaccionan a ellos. Las órdenes de control directo (generar un nivel, iniciar una introducción o bloquear el selector) se hacen mediante llamadas directas, y unos pocos eventos C# de instancia conectan piezas puntuales: el agarre de hojas (`GrabbableLeafListener`), los actos del tutorial para la voz (`TutorialPanelController`) y las selecciones de la vista del diagnóstico (`DiseaseSelectionView`).

La @fig:componentes agrupa las piezas según su rol frente al bus, y la @fig:llamadas resume las llamadas directas principales entre orquestación, interfaz, menú y sesión.

```mermaid {#fig:componentes caption="Componentes según su rol frente a GameEventBus"}
flowchart TB
  BUS(("<b>GameEventBus</b><br/>Bus estático síncrono"))
  PUB["<b>Solo publican</b><br/>ButtonPlaneLogic, OptionsController"]
  PS_FL["<b>Orquestación y diagnóstico</b><br/>GameFlowController, DiseaseSelectionSystem"]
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

```mermaid {#fig:llamadas caption="Llamadas directas principales entre orquestación, UI, menú y sesión"}
%%{init: {"flowchart": {"nodeSpacing": 14, "rankSpacing": 28}}}%%
flowchart LR
  GFC["<b>GameFlowController</b>"] --> GFC_T["SceneInteractionManager · PlaneConfigurationSpawner<br/>SessionIntroController · LevelIntroController<br/>TutorialPanelController · SessionMetricsTracker<br/>DiseaseSelectionSystem"]
  UGL["<b>UIGameListener</b>"] --> UGL_T["DiseaseIntroController · PlantDiseasePanelController<br/>UIMessagesController · TutorialPanelController"]
  TPC["<b>TutorialPanelController</b>"] --> TPC_T["DiseaseSelectionSystem · GrabbableLeafListener · Leaf"]
  SGC["<b>SurfaceGroundController</b>"] --> SGC_T["SceneInteractionManager"]
  ESC["<b>EndSessionController</b>"] --> MMC["<b>MainMenuController</b>"]
  ESC --> ESC_T["SessionMetricsTracker · SessionDataSaver"]
  OPT["<b>OptionsController</b>"] --> MMC
  OPT --> NR["NarrationReproductor"]
  MMC --> OPT
  MMC --> MMC_T["SceneInteractionManager · DiseaseSelectionSystem<br/>LeaderboardController"]
  LBC["<b>LeaderboardController</b>"] --> SDS["SessionDataSaver"]
```

La @tab:eventos lista los 24 eventos activos del bus, quién los publica y qué módulos los escuchan.

Tabla: Eventos activos de GameEventBus {#tab:eventos compacta}

| Evento | Publica | Escucha |
|---|---|---|
| `OnSessionStartRequested` | `MainMenuController` | `GameFlowController`, `SurfaceGroundController`, `GameNarrationController` |
| `OnSessionIntroPanelShown` | `SessionIntroController` | `GameNarrationController` |
| `OnRoomAvailabilityChanged` | `GameFlowController` | `RoomNoticeController`, `GameNarrationController` |
| `OnPlaneSelected` | `ButtonPlaneLogic` | `GameFlowController` |
| `OnPlanesHidden` | `GameFlowController` | `GameFlowController` |
| `OnLevelIntroStarted` | `GameFlowController` | `GameNarrationController` |
| `OnLevelIntroCompleted` | `GameFlowController` | `GameFlowController` |
| `OnTutorialStarted` | `TutorialPanelController` | `GameFlowController`, `GameNarrationController` |
| `OnTutorialCompleted` | `TutorialPanelController` | `GameFlowController`, `GameNarrationController` |
| `OnLevelStarted` | `GameFlowController` | `UIGameListener`, `DiseaseSelectionSystem`, `SessionMetricsTracker`, `GameNarrationController` |
| `OnLevelSpawned` | `GameFlowController` | `GameNarrationController` |
| `OnPlantSelected` | `DiseaseSelectionSystem` | `UIGameListener`, `TutorialPanelController`, `GameNarrationController` |
| `OnDiagnosisAttemptEvaluated` | `DiseaseSelectionSystem` | `SessionMetricsTracker`, `GameNarrationController` |
| `OnAllPlantsSelected` | `DiseaseSelectionSystem` | `GameFlowController`, `UIGameListener`, `TutorialPanelController` |
| `OnDiseaseIntroPanelShown` | `DiseaseIntroController` | `GameNarrationController` |
| `OnDiseaseIntroContinued` | `DiseaseIntroController` | `GameNarrationController` |
| `OnDiseaseAnalysisCompleted` | `UIGameListener` | `GameFlowController` |
| `OnLevelCompleted` | `GameFlowController` | `UIGameListener`, `SessionMetricsTracker`, `GameNarrationController` |
| `OnAllLevelsCompleted` | `GameFlowController` | `UIGameListener`, `EndSessionController`, `InGameOptionsOpener`, `GameNarrationController` |
| `OnInGameOptionsToggled` | `OptionsController` | `GameFlowController`, `GameNarrationController`, `UIGameListener`, `UIMessagesController`, `DiseaseIntroController`, `PlantDiseasePanelController`, `DiseaseSelectionSystem`, `LevelIntroController`, `SessionIntroController`, `TutorialPanelController`, `RoomNoticeController` |
| `OnSaveCompleted` | `EndSessionController` | `GameNarrationController` |
| `OnReturningToMenu` | `EndSessionController` | `DiseaseSelectionSystem`, `GameNarrationController` |
| `OnReturnToMenuRequested` | `EndSessionController`, `OptionsController` | Todos los controladores de flujo, UI, entrada, sesión, terreno y agarre |
| `OnFlowStateChanged` | `GameFlowController` | `SurfaceGroundController`, `GameNarrationController` |

Tres reglas son indispensables al trabajar con el bus:

1. **Suscripción y publicación:** todo componente debe suscribirse en `OnEnable()`, desuscribirse en `OnDisable()` y emitir únicamente mediante los métodos `Publish*` (nunca invocando el evento directo), para evitar referencias colgadas sobre objetos destruidos.
2. **Eventos síncronos (trampa de orden):** `GameFlowController` publica `OnLevelStarted` **antes** de armar su bandera interna de espera. Cualquier evento publicado como reacción y esperado por el orquestador (como `OnDiseaseAnalysisCompleted`) debe emitirse desde una corrutina que espere al menos un fotograma (`yield return null`); si se emite de forma síncrona se pierde y la sesión queda detenida. Además, `OnDiseaseAnalysisCompleted` cumple dos funciones según la espera activa: hacer brotar las hojas tras presentar la enfermedad o avanzar de nivel tras la felicitación.
3. **Limpieza al arrancar:** `ClearAllListeners()` se ejecuta automáticamente en `SubsystemRegistration` (antes de cualquier `OnEnable()`), evitando que queden suscriptores de ejecuciones previas cuando *Domain Reload* está desactivado. Todo evento nuevo debe añadirse a esa limpieza.

*En el código: `GameEventBus.cs`, `GameFlowController.cs` y `UIGameListener.cs`.*

## Interacción XR y entorno {#sec:xr}

Toda la detección del entorno y la entrada XR pasan por el SDK de Meta (`com.meta.xr.sdk.all`):

- **MRUK y origen de la habitación:** `RoomSourceSelector` se ejecuta antes que MRUK (`DefaultExecutionOrder(-1000)`). En Android fija el origen `Device` para usar solo la habitación real escaneada; en editor y PC conserva el respaldo de habitaciones de ejemplo.
- **Planos azules:** `PlaneConfigurationSpawner` (en el namespace `Meta.XR.MRUtilityKit`) filtra por la máscara `Labels: 904`, que corresponde a mesas (`TABLE`), almacenamiento (`STORAGE`), camas (`BED`) y superficies clasificadas como «otro» (`OTHER`). Conserva la escala vertical en `1` y separa el plano `0,03 m` sobre la superficie real (`0,1 m` por defecto en código).
- **Selección mantenida y escala real:** `LoadingWaveController` llena la barra de carga mientras se mantiene el toque o el rayo (`3 s` en `PlanePrefab.prefab`; `5 s` por defecto en código). Al completarse, `ButtonPlaneLogic` publica `OnPlaneSelected` usando `lossyScale` (no `localScale`), porque MRUK escala el objeto padre y la escala local daría un área errónea.
- **Manos y mandos excluyentes:** `OVRManager` tiene `SimultaneousHandsAndControllersEnabled` en `0`, de modo que manos y mandos nunca actúan a la vez.

La @tab:entradas resume qué mecanismo recibe cada acción del jugador.

Tabla: Entradas del jugador y componentes receptores {#tab:entradas compacta}

| Acción | Mecanismo | Consumidor |
|---|---|---|
| Pulsar un botón de UI Toolkit | `PokeInteractable` (con `PokeFrontSideFilter`) y `RayInteractable` | `HandleContinueClicked`, `HandleReadyClicked` |
| Pulsar menú principal u Opciones | `RayInteractable`, `PokeInteractable` y `PointableCanvas` (uGUI) | `MainMenuController`, `OptionsController` |
| Mantener sobre un plano azul | `PokeInteractable` y `RayInteractable` con `InteractableUnityEventWrapper` | `LoadingWaveController` |
| Agarrar una hoja | Agarre directo sin rayo (`Grabbable` y `PointableUnityEventWrapper`) | `Leaf`, `GrabbableLeafListener` |
| Selector y fin de sesión (uGUI) | Rayo o toque sobre uGUI | `DiseaseSelectionView`, `EndSessionController` |
| Abrir Opciones (mano, menú del sistema) | Palma izquierda hacia la cara + pinza (`OVRInput.Button.Start`) | `InGameOptionsOpener` |
| Abrir Opciones (mano, palma arriba) | Palma izquierda abierta hacia arriba `1 s` (`IActiveState`) | `InGameOptionsOpener` |
| Abrir Opciones (mando) | Botón ☰ del mando izquierdo (`ControllerButtonUsageActiveState`) | `InGameOptionsOpener` |
| Atajos de editor (`C` y `O`) | Input System nuevo (`#if UNITY_EDITOR`) | `DiseaseSelectionSystem`, `InGameOptionsOpener` |

Para evitar toques accidentales desde atrás, `PokeFrontSideFilter` admite únicamente pulsaciones por la cara frontal del panel (tolerancia de `0,005 m`), mientras `PokeButtonFeedback` aplica las clases visuales de hover y pulsado. Al soltar una hoja, `LeafPhysicsController` la mantiene cinemática hasta recibir la velocidad de lanzamiento del SDK (`WhenThrown`), con un respaldo al fotograma siguiente si ese evento no llega.

`InGameOptionsOpener` aplica filtros estrictos para evitar aperturas accidentales al manipular hojas (@fig:opener). El gesto de palma arriba es de flanco (debe soltarse para volver a disparar) e incluye `ActiveStateNot(PalmTowardsFace)` para no chocar con el gesto de menú del sistema.

```mermaid {#fig:opener caption="Decisión al detectar un disparador de Opciones en partida"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 8, "wrappingWidth": 180, "nodeSpacing": 24, "rankSpacing": 26}}}%%
flowchart LR
    A(["Disparador activo<br/>(pinza izq., palma 1 s,<br/>☰ izq. o tecla O)"]) --> B{"¿Abierto?"}
    B -->|"Sí"| C{"¿Contexto<br/>InGame?"}
    B -->|"No"| E{"¿Estado válido y<br/>sin hoja agarrada?"}
    C -->|"Sí"| CL(["Cerrar panel"])
    C -->|"No"| IG(["Ignorar"])
    E -->|"No"| IG
    E -->|"Sí"| OP(["Abrir en partida"])
```

Para la ubicación en el espacio: `SurfaceGroundController` genera la isla de pasto con `GroundMeshBuilder` (sin colisionadores ni entrada), `BodyLeashedPanel` ancla el selector al lado opuesto de la mano con zona muerta (`yawDeadZone = 45°` y `positionDeadZone = 0,4 m` en `Main.unity`) y `GuidancePanelPlacer` (apoyado en `GuidancePlacement`) coloca los paneles de guía fuera del volumen de hojas (`leafHeight = 0,9 m`, `volumeMargin = 0,15 m`).

La @fig:clases-selector resume las relaciones entre las clases del selector y la hoja.

```mermaid {#fig:clases-selector caption="Clases principales del selector de diagnóstico y la hoja"}
%%{init: {"flowchart": {"nodeSpacing": 18, "rankSpacing": 30}}}%%
flowchart LR
  REF["DiseaseSelectionView<br/>BodyLeashedPanel<br/>DiseaseCatalog"]
  DSS["<b>DiseaseSelectionSystem</b><br/>+PanelAvailable: bool<br/>+OnSubmit()<br/>+SetPanelAvailability(bool)"]
  DEP["GrabbableLeafListener<br/>DiagnosisEvaluator<br/>Leaf"]
  DSS -->|"referencia"| REF
  DSS -.->|"consulta y evalúa"| DEP
```

*En el código: `PlaneConfigurationSpawner.cs`, `RoomSourceSelector.cs`, `WaveBorderController.cs`, `ButtonLogic.cs`, `InGameOptionsOpener.cs`, `BodyLeashedPanel.cs` y `SurfaceGroundController.cs`.*

## Interfaz: UI Toolkit y uGUI {#sec:ui}

Las cuatro pantallas con controles nativos (menú principal, Opciones, selector de diagnóstico y fin de sesión) usan uGUI. El resto de los paneles usa **UI Toolkit** (`UIDocument`) en espacio de mundo con `Assets/RiceXR/UI/Shared/PanelSettings.asset` (`pixelsPerUnit = 100`), salvo los marcadores de hoja, que usan `LeafMarkerPanelSettings.asset`.

El tamaño de un panel de UI Toolkit en metros sigue la fórmula:

```
metros = píxeles / 100 × escala mundial del Transform
```

En modo `Fixed`, el ancho y el alto de `worldSpaceSize` se expresan **en píxeles** (pasar metros deja el panel invisible); en modo `Dynamic`, el tamaño sale del diseño raíz. Ningún panel crea su `UIDocument` por código: todos se montan en escena para poder comprobar su tamaño con el gizmo del quad. Además, los botones de UI Toolkit no son `ui:Button`: son `VisualElement` normales que reciben entrada mediante `PokeInteractable` y `RayInteractable` cableados a métodos públicos sin parámetros.

La @fig:montaje ilustra el montaje típico en `Main.unity` usando como ejemplo la presentación de enfermedad.

```mermaid {#fig:montaje caption="Montaje en escena de la presentación de enfermedad"}
flowchart TD
    A["DiseaseIntroController"] -->|"referencia"| B["PanelCover"]
    A -->|"referencia"| C["PanelInfo"]
    A -->|"referencia"| D["PanelSeverity"]
    A -->|"referencia"| E["ContinueButton"]
    B -->|"componentes"| F["DiseaseIntroStepPanel<br/>UIDocument + BillboardUI"]
    C -->|"componentes"| F
    D -->|"componentes"| F
    E -->|"componentes"| G["BillboardUI + PokeInteractable + RayInteractable<br/>InteractableUnityEventWrapper (×2)<br/>PokeButtonFeedback + PokeFrontSideFilter"]
    E -->|"hijo ButtonVisual"| V["UIDocument propio<br/>(sortingOrder: 1)"]
    G -->|"UnityEvent _whenSelect"| H["HandleContinueClicked()"]
```

Cuatro reglas evitan errores silenciosos en UI Toolkit:

- **Ocultar sin desactivar:** nunca desactivar el `GameObject` de un `UIDocument` (su `rootVisualElement` pasa a ser nulo); se oculta con `style.display = None` y `opacity`.
- **Esperar un fotograma:** tras hacer visible un panel se espera un fotograma (`yield return null`) antes de animarlo o leer `resolvedStyle`.
- **Animar y temporizar:** la opacidad se anima con DOTween sobre una variable `float` local (`DOKill()` previo y `SetLink` según el ciclo de vida). Los retardos usan siempre corrutinas, nunca `DOVirtual.DelayedCall`, que falla en silencio en Android con IL2CPP.
- **Estilos USS en Unity 6:** no existen `linear-gradient()` ni `@keyframes` (se usan `PanelSheen.png` y DOTween desde C#), los colores con transparencia sobre variables se escriben con `rgba()`, y todo panel nuevo consume los tokens `--quest-*` de `Assets/RiceXR/UI/Shared/RiceXRUI.uss`. La clase `reveal` activa la entrada escalonada con `UIRevealSequence` en el orden del UXML (salvo `SessionIntroController`, que conserva su propia lógica interna).

La @fig:clases-ui muestra la jerarquía de paneles de mensaje y la orquestación de la interfaz por nivel.

```mermaid {#fig:clases-ui caption="Jerarquía de paneles de mensaje y orquestación en UIGameListener"}
%%{init: {"class": {"nodeSpacing": 14, "rankSpacing": 24, "padding": 4}}}%%
classDiagram
    direction TB
    class PlayerFacingMessagePanel {
        +Show(title, body, icon)
        +Hide()
        +SetSuspended(bool)
    }
    class DiseaseIntroStepPanel {
        +SetAnchor(pos)
        +ShowStep(view)
        +PlayReveal()
    }
    class DiseaseIntroController {
        +ShowIntro(disease, cb)
        +HandleContinueClicked()
    }
    class TutorialPanelController {
        +ShowAndStart()
        +ResetAndHide()
    }
    class UIGameListener
    class PlantDiseasePanelController {
        +Show(disease)
        +Hide()
    }
    class UIMessagesController {
        +ShowCongrats(text)
        +HideAll()
    }
    PlayerFacingMessagePanel <|-- DiseaseIntroStepPanel
    DiseaseIntroController o-- DiseaseIntroStepPanel
    TutorialPanelController o-- PlayerFacingMessagePanel
    UIGameListener o-- DiseaseIntroController
    UIGameListener o-- PlantDiseasePanelController
    UIGameListener o-- UIMessagesController
    UIGameListener o-- TutorialPanelController
```

*En el código: `PlayerFacingMessagePanel.cs`, `DiseaseIntroController.cs`, `UIGameListener.cs`, `UIRevealSequence.cs` y `PokeButtonFeedback.cs`.*

## Narración {#sec:narracion}

El sistema de narración se compone de cuatro piezas: `GameNarrationController` (escucha el bus y los actos del tutorial), `NarrationLineLibrary` (`ScriptableObject` con `50` entradas), `NarrationReproductor` (cola de clips y `AudioSource`, respetando `GameOptions.VoicesEnabled` y `VoicePitch`) y `GameNarrationLineIds` (constantes de identificadores), sobre `54` archivos `.mp3` en `Assets/Resources/Audio/Narration/Spanish/` (@fig:clases-narracion).

```mermaid {#fig:clases-narracion caption="Clases del subsistema de narración"}
classDiagram
    class GameNarrationController
    class NarrationReproductor {
        +Speak(clip)
        +SpeakQueued(clip)
        +SetPaused(bool)
        +Stop()
    }
    class NarrationLineLibrary {
        +TryGetLine(id, line) bool
    }
    class GameOptions {
        <<static>>
        +VoicesEnabled bool
        +VoicePitch float
    }
    GameNarrationController --> NarrationReproductor
    GameNarrationController --> NarrationLineLibrary
    NarrationReproductor --> GameOptions
```

Una línea solo llega al reproductor si pasa tres comprobaciones (@fig:narracion).

```mermaid {#fig:narracion caption="Recorrido de una línea de narración"}
%%{init: {"layout": "dagre", "flowchart": {"minNodeWidth": 10, "padding": 6, "wrappingWidth": 160, "nodeSpacing": 20, "rankSpacing": 22}}}%%
flowchart LR
    A(["Evento del bus<br/>o del tutorial"]) --> G{"¿Opciones cerradas<br/>y voces activas?"}
    G -->|"Sí"| B{"¿Línea válida y<br/>permitida?"}
    B -->|"Sí"| C{"¿Clip<br/>válido?"}
    C -->|"Sí"| F(["Reproduce o encola<br/>y registra"])
    G -->|"No"| X(["Se descarta"])
    B -->|"No"| X
    C -->|"No"| X
```

La @tab:reglas-narracion resume las reglas de repetición que controla cada entrada de `NarrationLineLibrary`.

Tabla: Reglas de repetición de NarrationLineEntry {#tab:reglas-narracion compacta}

| Regla | Efecto |
|---|---|
| `enabled` | Si es falsa, la línea nunca se reproduce |
| `oncePerSession` | Suena como máximo una vez por sesión |
| `oncePerLevel` | Suena como máximo una vez por nivel |
| `cooldownSec` | Espera mínima en segundos entre repeticiones (`Time.time`) |
| `firstErrorOnly` | Solo suena en el primer error del nivel |

> **Advertencia:** antes de que comience el primer nivel (`_currentLevelIndex = -1`), las reglas `oncePerLevel` y `firstErrorOnly` no filtran nada. Para líneas de introducción de sesión o selección de plano debe usarse siempre `oncePerSession`.

La indicación `START_SELECT_PLANE` se dispara al entrar en `WaitingForPlaneSelection` (diferida un fotograma y cancelada si no hay habitación). El nivel final usa `FinalWarning` automáticamente y las líneas de cierre se encolan para no cortarse entre sí. No existe una API pública de reproducción: para narrar desde otro sistema se publica un evento en el bus y se añade su manejador en `GameNarrationController`.

*En el código: `GameNarrationController.cs`, `NarrationReproductor.cs`, `NarrationLineLibrary.cs` y `GameNarrationDefaults.cs`.*

## Sesión y clasificación {#sec:modulo-sesion}

Al completarse el cuarto nivel, `EndSessionController` detiene el cronómetro en `SessionMetricsTracker`, muestra el resumen y, al pulsar «CONTINUAR», guarda mediante `SessionDataSaver`. Al regresar al menú, `LeaderboardController` recarga `sessions.json` y ordena los registros por menor tiempo total (@fig:clases-sesion). El formato exacto de los archivos y las claves de `PlayerPrefs` se detallan en el @sec:datos-sesion.

```mermaid {#fig:clases-sesion caption="Clases de sesión, persistencia y clasificación"}
classDiagram
    class EndSessionController {
        +ShowEndPanel()
    }
    class SessionMetricsTracker {
        +StartSession()
        +EndSession(nickname) SessionResult
    }
    class SessionDataSaver {
        +SaveSession(result) bool
        +LoadAllSessions() List
    }
    class LeaderboardController {
        +Populate()
    }
    EndSessionController --> SessionMetricsTracker
    EndSessionController --> SessionDataSaver
    LeaderboardController --> SessionDataSaver
```

*En el código: `EndSessionController.cs`, `SessionMetricsTracker.cs`, `SessionDataSaver.cs` y `LeaderboardController.cs`.*
