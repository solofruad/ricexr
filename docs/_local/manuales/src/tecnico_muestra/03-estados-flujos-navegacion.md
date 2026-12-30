# Estados, flujos y navegación {#sec:flujos}

La sesión completa transcurre en una sola escena (`Assets/Scenes/Main.unity`), controlada por una máquina de estados que decide qué ocurre tras cada evento. Este capítulo reúne los estados del flujo, el mapa de navegación entre pantallas, las rutas alternativas y el funcionamiento de la pausa cooperativa.

## Estados del flujo {#sec:estados}

`GameFlowController` es la única fuente de verdad del estado del juego, representado por el enumerado `FlowState`. Cada cambio pasa por un único punto de transición que registra `[GameFlow] FlowState X -> Y (razón)` en la consola y publica `OnFlowStateChanged`. La @tab:flowstate enumera los estados activos.

Tabla: Valores activos de FlowState {#tab:flowstate compacta}

| Valor | Estado | Significado |
|:---:|---|---|
| `0` | `None` | Valor inicial antes de ejecutarse `Awake` |
| `1` | `Idle` | Menú principal visible, sin sesión en curso |
| `2` | `WaitingForPlaneSelection` | Planos azules generados; se espera la elección de una superficie |
| `3` | `DisablingPlanes` | Los planos azules se encogen y se despliega el terreno flotante |
| `4` | `LevelIntro` | Introducción del nivel (panel «Niveles», precedido de una miniguía en el final) |
| `5` | `Tutorial` | Arranque del tutorial guiado |
| `6` | `LevelStarting` | Se publica `OnLevelStarted`; las hojas todavía no han brotado |
| `7` | `WaitingForDiseaseAnalysis` | Presentación de la enfermedad (o espera del nivel final) antes de generar las hojas |
| `8` | `LevelPlaying` | Hojas visibles; el jugador diagnostica |
| `9` | `WaitingForLevelCompletion` | Se alcanzaron las hojas requeridas; se muestra la felicitación |
| `10` | `LevelTransition` | Pausa breve y retirada de hojas antes del siguiente nivel |
| `11` | `AllLevelsCompleted` | Fin de los cuatro niveles; se muestra el panel de fin de sesión |
| `13` | `SessionIntro` | Introducción de sesión (entre el menú y la elección de superficie) |

> **Importante:** los valores nuevos de `FlowState` se agregan siempre al final y nunca se renumeran, porque Unity serializa los enumerados por su número entero. Por esa razón `SessionIntro` vale `13` aunque ocurra antes que `WaitingForPlaneSelection`. La presentación de la enfermedad no tiene un estado propio: ocurre dentro de `WaitingForDiseaseAnalysis` para mantener la presentación desacoplada del orquestador.

Las figuras @fig:estados-inicio y @fig:estados-nivel muestran las transiciones en notación UML. Los rombos son puntos de elección, el texto entre corchetes es la condición de cada salida y los círculos con letra conectan un bloque con el siguiente.

```mermaid {#fig:estados-inicio caption="Máquina de estados: inicio de sesión y elección de superficie"}
stateDiagram-v2
  state intro <<choice>>
  state plano <<choice>>
  state "Inicio de nivel (figura siguiente)" as CicloNivel
  [*] --> Idle
  Idle --> intro : OnSessionStartRequested
  intro --> SessionIntro : [introducción activa]
  intro --> plano : [sin introducción]
  SessionIntro --> plano : fin de la introducción
  plano --> WaitingForPlaneSelection : [sin plano reutilizado]
  plano --> CicloNivel : [plano reutilizado]
  WaitingForPlaneSelection --> DisablingPlanes : OnPlaneSelected [opciones cerradas]
  DisablingPlanes --> CicloNivel : OnPlanesHidden
```

```mermaid {#fig:estados-nivel caption="Máquina de estados: ciclo de nivel y cierre"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 2, "wrappingWidth": 180, "nodeSpacing": 14, "rankSpacing": 20}}}%%
flowchart TB
  subgraph C1["1. Arranque del nivel"]
    direction LR
    INI@{ shape: f-circ, label: " " } --> Q1@{ shape: choice, label: " " }
    A1(("A")) --> Q1
    Q1 -->|"[con<br/>intro]"| LI("LevelIntro")
    Q1 -->|"[sin<br/>intro]"| Q2@{ shape: choice, label: " " }
    LI --> Q2
    Q2 -->|"[tutorial]"| TU("Tutorial")
    Q2 -->|"[otro<br/>nivel]"| B1(("B"))
    TU -->|"Tutorial<br/>Started"| B1
  end
  subgraph C2["2. Juego"]
    direction LR
    B2(("B")) --> LS("Level<br/>Starting")
    LS -->|"[otro<br/>nivel]"| WA("WaitingFor<br/>DiseaseAnalysis")
    LS -->|"[tutorial]"| LP("Level<br/>Playing")
    WA -->|"Analysis<br/>Completed"| LP
    LP -->|"AllPlants<br/>Selected"| C1C(("C"))
  end
  subgraph C3["3. Cierre y transición"]
    direction LR
    C2C(("C")) --> WC("WaitingFor<br/>LevelCompletion")
    WC -->|"Analysis<br/>Completed"| LT("Level<br/>Transition")
    LT --> Q3@{ shape: choice, label: " " }
    Q3 -->|"[quedan<br/>niveles]"| A2(("A"))
    Q3 -->|"[último<br/>nivel]"| AL("AllLevels<br/>Completed")
    AL -->|"ReturnToMenu<br/>Requested"| ID("Idle")
  end
  C1 ~~~ C2
  C2 ~~~ C3
```

Conviene recordar cinco reglas de transición:

- `OnReturnToMenuRequested` devuelve el flujo a `Idle` desde cualquier estado, cancela transiciones pendientes y recoge el terreno.
- Los planos azules solo se generan al entrar en `WaitingForPlaneSelection`; cualquier selección recibida fuera de ese estado se descarta. Si MRUK no entrega una habitación, se publica `OnRoomAvailabilityChanged(false)` y el flujo vuelve a consultarla cada `0,5 s` hasta que aparece (`true`).
- En el tutorial (`tutorialLevelIndex = 0`), `TutorialPanelController` publica `OnTutorialStarted`, lo que hace atravesar de forma síncrona `LevelStarting` hasta `LevelPlaying` para que las hojas broten mientras el jugador lee la primera instrucción.
- En el nivel final (`totalLevels - 1`), `WaitingForDiseaseAnalysis` no muestra paneles de enfermedad: solo espera `congratsDuration` (`3 s` en `Main.unity`; `2 s` por defecto en el código) antes de generar las hojas.
- La espera de transición entre niveles (`levelTransitionDelay = 1,1 s`) solo descuenta tiempo cuando las opciones en partida están cerradas y se aborta si cambia el identificador interno de sesión.

*En el código: `GameFlowController.cs` y `GameEventBus.cs`.*

## Mapa de navegación {#sec:navegacion}

La @fig:navegacion muestra el recorrido entre pantallas en notación ISO 5807: cada rectángulo es una pantalla o grupo de paneles, cada rombo es una decisión con todas sus salidas rotuladas, los círculos con letra continúan el recorrido y la línea discontinua representa el abandono desde Opciones en partida.

```mermaid {#fig:navegacion caption="Mapa de navegación entre pantallas y rutas alternativas"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 1, "wrappingWidth": 115, "nodeSpacing": 18, "rankSpacing": 22}}}%%
flowchart TB
  subgraph INI["1. Inicio y superficie"]
    direction LR
    M(["Menú"]) <--> O["Opciones<br/>(o Salir)"]
    M --> D0{"¿Con<br/>intro?"}
    D0 -->|"Sí"| SI["Intro de<br/>sesión"]
    D0 -->|"No"| D1{"¿Plano<br/>nuevo?"}
    SI --> D1
    D1 -->|"Sí"| SP["Elegir<br/>plano"]
    D1 -->|"No"| A1(("A"))
    SP --> A1
  end
  subgraph NIV["2. Nivel"]
    direction LR
    A2(("A")) --> LI["Intro de<br/>nivel"]
    LI --> D2{"¿Nivel?"}
    D2 -->|"1"| TU["Tutorial"]
    D2 -->|"2 y 3"| DI["Enfermedad"]
    D2 -->|"final"| JG["Jugar"]
    DI --> JG
    TU --> FE["Felicitación"]
    JG --> FE
    FE --> B1(("B"))
  end
  subgraph FIN["3. Siguiente nivel o cierre"]
    direction LR
    B2(("B")) --> D3{"¿Quedan<br/>niveles?"}
    D3 -->|"Sí"| A3(("A"))
    D3 -->|"No"| FS["Fin de sesión"]
    FS --> ME(["Menú"])
    OP["Opciones<br/>en partida"] -.->|"Regresar al menú"| ME
  end
  INI ~~~ NIV
  NIV ~~~ FIN
```

La @tab:pantallas relaciona cada pantalla con su controlador y sus recursos visuales bajo `Assets/RiceXR/`.

Tabla: Pantallas, controladores y recursos visuales {#tab:pantallas compacta}

| Pantalla | Controlador | Recurso (prefab o UXML) |
|---|---|---|
| Menú principal | `MainMenuController`, `LeaderboardController` | `Prefabs/UI/MainMenu/MainMenuUI.prefab` (uGUI) |
| Opciones | `OptionsController`, `InGameOptionsOpener` | `Prefabs/UI/MainMenu/Options.prefab` (uGUI) |
| Intro de sesión | `SessionIntroController` | `UI/SessionIntro/IntroWelcome`, `IntroContent`, `IntroSteps`, `IntroReady`, `IntroReadyButton` (`.uxml`) |
| Selección de plano | `PlaneConfigurationSpawner`, `ButtonPlaneLogic`, `LoadingWaveController`, `RoomNoticeController` | `Prefabs/World/PlanePrefab.prefab`, `UI/PlaneSpawn/WaveBorder.uxml`, `PutHandOnPlane.uxml`, `UI/Tutorial/TutorialMessage.uxml` |
| Terreno flotante | `SurfaceGroundController` | `Prefabs/World/SurfaceGround.prefab` |
| Intro de nivel | `LevelIntroController` | `UI/Tutorial/IntroPanel.uxml`, `UI/Messages/ButtonContinue.uxml`, `MsgFinalLevel.uxml` |
| Tutorial | `TutorialPanelController`, `PlayerFacingMessagePanel` | `UI/Tutorial/TutorialMessage.uxml` |
| Enfermedad y ficha | `DiseaseIntroController`, `DiseaseIntroStepPanel`, `PlantDiseasePanelController` | `UI/DiseaseIntro/DiseaseIntroCover`, `Info`, `Severity`, `DiseaseIntroContinueButton`, `PlantDiseasePanel` (`.uxml`) |
| Felicitación | `UIGameListener`, `UIMessagesController` | `UI/Messages/MsgCongrats.uxml` |
| Selector y feedback | `DiseaseSelectionSystem`, `DiseaseSelectionView`, `BodyLeashedPanel` | `Prefabs/UI/DiseaseSeveritySelectorUI.prefab` (uGUI), `UI/Messages/MsgCorrect.uxml`, `MsgIncorrect.uxml` |
| Fin de sesión | `EndSessionController` | `Prefabs/UI/FinalMenu/EndSessionUI.prefab` (uGUI) |

Para modificar el aspecto de una pantalla se edita su prefab o UXML; para cambiar cuándo aparece o desaparece, se revisan las suscripciones al bus descritas en el @sec:modulos.

## Rutas alternativas y pausa cooperativa {#sec:rutas}

La @tab:rutas resume las desviaciones del recorrido normal.

Tabla: Rutas alternativas del flujo {#tab:rutas compacta}

| Ruta | Condición | Efecto |
|---|---|---|
| Omitir introducción | `GameOptions.SkipIntro` | Salta `SessionIntro` y pasa directo a la bifurcación de plano |
| Omitir tutorial | `GameOptions.SkipTutorial` | La sesión comienza en el nivel de índice `1` (Nivel 2) |
| Omitir selección de plano | Botón alterno visible si hay plano guardado | Reutiliza el plano anterior, salta `DisablingPlanes` y redespliega el terreno |
| Sin habitación en el visor | Permiso de espacio denegado o cuarto sin escanear | `RoomNoticeController` muestra «No encontramos tu habitación»; no hay planos ni voz hasta que la habitación aparece |
| Regresar al menú en partida | Botón «Regresar al menú» en Opciones | Devuelve el flujo a `Idle` sin guardar la sesión, conserva el plano y recoge el terreno |

Al abrir Opciones en partida se aplica una **pausa cooperativa**: `OptionsController` publica `OnInGameOptionsToggled(true)` manteniendo `Time.timeScale` en `1`, de modo que el seguimiento de cabeza y manos y las animaciones del propio menú siguen fluidos. Los paneles activos, la narración y las corrutinas de espera del flujo se suspenden hasta cerrar el panel. En cambio, la física de una hoja ya soltada, el viento, el crecimiento, el quemado y el cronómetro de métricas siguen avanzando.

*En el código: `OptionsController.cs`, `GameFlowController.cs` y `UIGameListener.cs`.*
