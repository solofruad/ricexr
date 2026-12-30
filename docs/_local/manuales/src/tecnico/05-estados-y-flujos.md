# Estados, flujos y navegación {#sec:flujos}

La máquina de estados de `GameFlowController` gobierna el ciclo completo de la sesión a través de cinco recorridos principales.

## Estados del flujo

El enumerado `FlowState` (`Assets/RiceXR/Scripts/Flow/GameEventBus.cs`) describe en qué fase está la sesión con los valores de la @tab:t06-flowstate. Solo `GameFlowController` modifica el estado, mediante `TransitionTo(next, reason)`. Esa función no hace nada si el estado es el mismo; en caso contrario, registra `[GameFlow] FlowState X -> Y (razón)` y publica `OnFlowStateChanged`.

Tabla: Valores de `FlowState` {#tab:t06-flowstate}

|Valor|Nombre|Significado|
|---|---|---|
|0|`None`|Valor inicial antes de `Awake`|
|1|`Idle`|Menú principal visible; sin sesión en curso|
|2|`WaitingForPlaneSelection`|Planos azules generados; se espera la selección|
|3|`DisablingPlanes`|Los planos se encogen y se despliega el terreno|
|4|`LevelIntro`|Introducción del nivel (panel «Niveles», precedido de una miniguía en el nivel final)|
|5|`Tutorial`|Se arranca el tutorial guiado|
|6|`LevelStarting`|Se publica `OnLevelStarted`; el nivel aún no creció|
|7|`WaitingForDiseaseAnalysis`|Presentación de la enfermedad; después crecen las hojas|
|8|`LevelPlaying`|Hojas visibles; el jugador diagnostica|
|9|`WaitingForLevelCompletion`|Todas las hojas requeridas acertadas; se muestra la felicitación|
|10|`LevelTransition`|Retardo y avance al siguiente nivel|
|11|`AllLevelsCompleted`|Fin de los niveles; panel de fin de sesión|
|12|`SessionEnding`|Declarado; ninguna transición lo asigna|
|13|`SessionIntro`|Introducción de sesión (entre el menú y el plano)|

> **Importante:** los valores nuevos de `FlowState` se agregan siempre al final y nunca se renumeran. Por eso `SessionIntro` vale 13 aunque se ejecute antes que `WaitingForPlaneSelection`.

Dos estados no tienen transición de entrada: `None` (solo el valor inicial) y `SessionEnding` (únicamente lo consulta `InGameOptionsOpener` para bloquear el panel de opciones). La presentación de la enfermedad no tiene estado propio; ocurre dentro de `WaitingForDiseaseAnalysis`.

## Diagrama de estados {#sec:estados}

La @fig:t06-estados-inicio y la @fig:t06-estados-nivel muestran las transiciones de la máquina de estados. Con un plano reutilizado, el flujo salta directamente a `StartCurrentLevelFlow()` sin pasar por `DisablingPlanes`. El tutorial atraviesa `LevelStarting` antes de `LevelPlaying`.

Los rombos son puntos de elección y el texto entre corchetes es la condición de cada salida. Los círculos con letra de la @fig:t06-estados-nivel son conectores: el recorrido continúa en el círculo con la misma letra.

```mermaid {#fig:t06-estados-inicio caption="Máquina de estados de GameFlowController: inicio de sesión y selección de superficie"}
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
  WaitingForPlaneSelection --> DisablingPlanes : OnPlaneSelected [!_inGameOptionsOpen]
  DisablingPlanes --> CicloNivel : OnPlanesHidden
```

```mermaid {#fig:t06-estados-nivel caption="Máquina de estados de GameFlowController: ciclo de nivel y cierre"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 4, "wrappingWidth": 200}}}%%
flowchart TB
  subgraph C1["1. Arranque: StartCurrentLevelFlow()"]
    direction LR
    INI@{ shape: f-circ, label: " " } --> Q1@{ shape: choice, label: " " }
    A1(("A")) --> Q1
    Q1 -->|"[con<br/>intro]"| LI("LevelIntro")
    Q1 -->|"[sin intro]"| Q2@{ shape: choice, label: " " }
    LI --> Q2
    Q2 -->|"[tutorial]"| TU("Tutorial")
    Q2 -->|"[otro nivel]"| B1(("B"))
    TU -->|"OnTutorial<br/>Started"| B1
  end
  subgraph C2["2. Juego"]
    direction LR
    B2(("B")) --> LS("LevelStarting")
    LS -->|"[otro<br/>nivel]"| WA("WaitingFor<br/>DiseaseAnalysis")
    LS -->|"[tutorial]"| LP("LevelPlaying")
    WA -->|"OnDisease<br/>Analysis<br/>Completed"| LP
    LP -->|"OnAllPlants<br/>Selected"| C1C(("C"))
  end
  subgraph C3["3. Cierre y transición"]
    direction LR
    C2C(("C")) --> WC("WaitingFor<br/>LevelCompletion")
    WC -->|"OnDisease<br/>Analysis<br/>Completed"| LT("Level<br/>Transition")
    LT --> Q3@{ shape: choice, label: " " }
    Q3 -->|"[quedan<br/>niveles]"| A2(("A"))
    Q3 -->|"[último<br/>nivel]"| AL("AllLevels<br/>Completed")
    AL -->|"OnReturn<br/>ToMenu<br/>Requested"| ID("Idle")
  end
  C1 ~~~ C2
  C2 ~~~ C3
```

Algunas transiciones son condicionales y otras se aceptan sin comprobar el estado:

- `ReturnToMenuRequested` lleva a `Idle` desde cualquier estado, sin guarda. La @fig:t06-estados-nivel solo representa el caso normal, desde `AllLevelsCompleted`.
- `SessionIntro` solo se atraviesa si `runSessionIntro` está activo, existe `SessionIntroController` y `GameOptions.SkipIntro` es falso.
- El plano se reutiliza si la sesión se inicia con la selección de planos omitida y `SceneInteractionManager` conserva uno (`HasSelectedPlane`).
- `LevelIntro` solo se atraviesa si `runLevelIntro` está activo y existe `LevelIntroController`. En caso contrario, el flujo salta directamente a `Tutorial` o `LevelStarting`.
- `LevelStarting` pasa a `LevelPlaying` directamente en el tutorial (tras `TutorialStarted`). `AfterLevelIntroCompleted` también lo hace con el índice del tutorial cuando falta `TutorialPanelController` o cuando `GameOptions.SkipTutorial` se activa después de iniciar la sesión; por la vía normal no ocurre, porque con el tutorial omitido la sesión empieza en `tutorialLevelIndex + 1`. Los demás niveles pasan por `WaitingForDiseaseAnalysis`, incluido el nivel final, cuyo "análisis" es solo una espera de `congratsDuration` en `UIGameListener`.
- `AllPlantsSelected` no tiene guarda de estado: se acepta aunque el estado no sea `LevelPlaying`.
- Los planos solo se generan dentro de `BeginPlaneSelection()`, al entrar en `WaitingForPlaneSelection`, porque `HandlePlaneSelected` descarta en silencio cualquier selección en otro estado. Si MRUK no tiene ninguna habitación, el flujo permanece en ese estado, publica `OnRoomAvailabilityChanged(false)` y vuelve a consultarla cada 0,5 s; cuando aparece, genera los planos y publica `OnRoomAvailabilityChanged(true)`.

## Flujo 1: inicio de sesión y selección de plano

En las cinco secuencias siguientes, las flechas continuas representan llamadas directas y las discontinuas marcadas con `«bus»`, eventos publicados mediante `GameEventBus`. Una flecha `«bus»` que vuelve a su emisor indica un evento cuyos oyentes, si los hay, no aparecen en la figura. La @fig:t06-sec-inicio cubre desde la pulsación de «Iniciar» hasta `StartCurrentLevelFlow()`. La introducción de sesión es opcional (`GameOptions.SkipIntro`) y la selección de plano se omite si hay un plano reutilizable.

```mermaid {#fig:t06-sec-inicio caption="Secuencia de inicio de sesión y selección de plano"}
sequenceDiagram
  participant MM as MainMenu<br/>Controller
  participant GF as GameFlow<br/>Controller
  participant PC as PlaneConfiguration<br/>Spawner
  participant BP as ButtonPlaneLogic
  participant SG as SurfaceGround<br/>Controller
  MM-->>GF: «bus» SessionStartRequested<br/>(tras CanStartSession)
  MM-->>SG: «bus» SessionStartRequested<br/>(Deploy / Retract)
  opt intro activa
    Note over GF: runSessionIntro && !SkipIntro
    GF->>GF: SessionIntroController<br/>.ShowSequence()
    GF-->>GF: «bus» SessionIntroCompleted
  end
  alt !reutiliza plano
    GF->>PC: SpawnForRoom(room)
    BP-->>GF: «bus» PlaneSelected (poke/rayo 3 s)
    GF-->>SG: «bus» FlowState(DisablingPlanes)
    SG->>SG: Deploy()
    GF->>GF: encoge 0,5 s → PlanesHidden
  end
  GF->>GF: StartCurrentLevel<br/>Flow()
```

`MainMenuController` valida la configuración con `SceneInteractionManager.CanStartSession` antes de publicar; si falla, registra un error y no inicia. En el plano azul, `LoadingWaveController` llena una barra mientras se mantiene la selección por poke o rayo (3 s según `PlanePrefab.prefab`; el valor por defecto del código es 5 s) y, al completarse, dispara `ButtonPlaneLogic.OnButtonClicked`, que publica el plano elegido (ver la @sec:escala-planos). Al soltar antes de tiempo, la barra se desvanece durante 1 s (`fadeDuration`) y vuelve a cero; si se retoma la selección mientras se desvanece, continúa desde donde estaba. Tras la selección, `GameFlowController` encoge los planos con DOTween (0,5 s, `Ease.InBack`) antes de publicar `OnPlanesHidden`.

## Flujo 2: nivel de aprendizaje

La @fig:t06-sec-nivel muestra un nivel con presentación de la enfermedad. Es el recorrido de los niveles de índice 1 y 2 («NIVEL 2» y «NIVEL 3» en la interfaz); el nivel final omite los paneles y el tutorial sigue la @sec:flujo-tutorial.

```mermaid {#fig:t06-sec-nivel caption="Secuencia de un nivel de aprendizaje"}
sequenceDiagram
  participant GF as GameFlow<br/>Controller
  participant LI as LevelIntro<br/>Controller
  participant UG as UIGameListener
  participant DI as DiseaseIntro<br/>Controller
  participant SM as SceneInteraction<br/>Manager
  GF->>LI: ShowIntro() [LevelIntro]
  LI-->>GF: callback de fin
  GF-->>GF: «bus»<br/>OnLevelIntroCompleted
  GF->>GF: StartSessionMetrics<br/>IfNeeded() [LevelStarting]
  GF-->>UG: «bus» OnLevelStarted (síncrono)
  UG->>DI: ShowIntro(data, callback)
  GF->>GF: arma espera<br/>[WaitingForDiseaseAnalysis]
  DI->>DI: portada, qué es, cuánto avanzó<br/>(Continuar ×3)
  DI-->>UG: callback de fin
  UG->>UG: PlantDiseasePanel<br/>Controller.Show(data)
  UG->>UG: espera 1 fotograma
  UG-->>GF: «bus» OnDiseaseAnalysisCompleted
  GF->>SM: SpawnCurrentLevel()
  GF->>GF: [LevelPlaying]<br/>«bus» OnLevelSpawned
```

El orden de ejecución importa. `OnLevelStarted` se publica antes de que `GameFlowController` arme `_waitingAnalysisToSpawnLevel`, y `UIGameListener` inicia la presentación dentro de ese evento.

Como la presentación dura varios segundos, el indicador suele estar armado al terminar; cuando faltan datos de enfermedad y la presentación termina de inmediato, la publicación diferida de `UIGameListener` evita que se pierda el evento (ver la @sec:eventos-sincronos). Además, `DiseaseIntroController.ShowIntro` invoca el callback incluso sin contenido, para evitar que el nivel quede detenido. La excepción es una llamada que llega con otra presentación en curso: se ignora con un aviso y su callback no se invoca.

La ficha de consulta permanece visible durante todo el nivel. El progreso de plantas acertadas se muestra dentro del aviso de acierto (`MsgCorrect.uxml`); lo compone el método privado `DiseaseSelectionSystem.BuildProgressText`.

## Flujo 3: tutorial {#sec:flujo-tutorial}

El nivel de índice 0 («NIVEL 1» en la interfaz) es el tutorial (`tutorialLevelIndex`). Lo particular de este nivel es que el panel (`TutorialPanelController`) dispara el inicio del juego y el orquestador responde generando el nivel (@fig:t06-sec-tutorial): las hojas aparecen mientras el jugador lee la primera instrucción.

```mermaid {#fig:t06-sec-tutorial caption="Secuencia del tutorial guiado"}
sequenceDiagram
  participant GF as GameFlow<br/>Controller
  participant TP as TutorialPanel<br/>Controller
  participant SM as SceneInteraction<br/>Manager
  participant GL as GrabbableLeaf<br/>Listener
  participant DS as DiseaseSelection<br/>System
  GF->>TP: ShowAndStart() [Tutorial]
  TP->>DS: SetPanelAvailability(false)
  TP-->>GF: «bus» OnTutorialStarted
  GF->>SM: SpawnCurrentLevel()<br/>[LevelStarting → LevelPlaying]
  TP->>TP: acto GRAB_LEAF
  GL-->>TP: SelectionUpdated<br/>(evento estático)
  TP->>TP: OBSERVE_LEAF (8 s)<br/>→ REVEAL_HINT (20 s)
  TP->>TP: DIAGNOSE_FIRST<br/>_LEAF
  TP->>DS: SetPanelAvailability(true)
  DS-->>TP: «bus» OnPlantSelected(true, n, req)
  opt quedan hojas (n < req)
    TP->>TP: acto FREE_PRACTICE<br/>_SECOND_LEAF
    DS-->>TP: «bus» OnPlantSelected(true, req, req)
  end
  TP->>TP: acto COMPLETED →<br/>«bus» OnTutorialCompleted
```

El tutorial recorre seis actos en orden: `GRAB_LEAF`, `OBSERVE_LEAF`, `REVEAL_HINT`, `DIAGNOSE_FIRST_LEAF`, `FREE_PRACTICE_SECOND_LEAF` y `COMPLETED`.

- El selector de diagnóstico permanece bloqueado hasta `DIAGNOSE_FIRST_LEAF`.
- Los temporizadores usan corrutinas con los valores efectivos de la escena: `observeToDiagnoseDelay` = 8 s controla el paso de `OBSERVE_LEAF` a `REVEAL_HINT`, y `hintToDiagnoseDelay` = 20 s, el de `REVEAL_HINT` a `DIAGNOSE_FIRST_LEAF` (los valores por defecto del código son 3 s).
- Si el jugador suelta la hoja durante la fase guiada, el acto retrocede a `GRAB_LEAF` y, al agarrar de nuevo, retoma el acto previo.
- Un diagnóstico correcto cierra la fase guiada y pasa a práctica libre o a `COMPLETED`, según las hojas pendientes.
- El tutorial termina con el `OnPlantSelected(true)` que alcanza las hojas requeridas. `OnAllPlantsSelected` se publica justo después y `TutorialPanelController` lo descarta porque el tutorial ya está completo.

> **Nota:** el estado de flujo del tutorial es `Tutorial` solo hasta que se publica `OnTutorialStarted`; a partir de ahí, `LevelStarting` y `LevelPlaying` ocurren de forma síncrona dentro de `ShowAndStart()`. `OnTutorialCompleted` no hace avanzar el nivel: el avance sigue la ruta de diagnóstico de la @sec:flujo-diagnostico.

## Flujo 4: diagnóstico de una hoja {#sec:flujo-diagnostico}

La @fig:t06-sec-diagnostico detalla el ciclo de una hoja, desde el agarre hasta el avance de nivel. `DiseaseSelectionSystem` no recibe notificación del agarre: consulta cada fotograma (`LateUpdate`) a `GrabbableLeafListener.ActualLeafGrabbed`.

```mermaid {#fig:t06-sec-diagnostico caption="Secuencia de diagnóstico de una hoja y avance de nivel"}
sequenceDiagram
  participant L as Leaf
  participant GL as GrabbableLeaf<br/>Listener
  participant DS as DiseaseSelection<br/>System
  participant UG as UIGameListener
  participant GF as GameFlow<br/>Controller
  L->>GL: SetActiveSelection(...)
  DS->>GL: LateUpdate: ActualLeafGrabbed
  DS->>DS: OnSubmit() →<br/>MatchesAvailable()
  DS-->>DS: «bus» DiagnosisAttempt<br/>Evaluated
  alt acierto
    DS->>L: BurnAndDisable()
    DS-->>UG: «bus» PlantSelected(true) tras 3 s
    opt alcanza plantsRequired
      DS-->>GF: «bus» AllPlantsSelected
      DS-->>UG: «bus» AllPlantsSelected<br/>(felicitación 3 s)
      UG-->>GF: «bus» DiseaseAnalysisCompleted
      GF-->>UG: «bus» LevelCompleted (tras 1,1 s)
      GF->>GF: Despawn y<br/>AdvanceLevelIndex()
    end
  else error
    DS-->>UG: «bus» PlantSelected(false)
  end
```

La evaluación, los avisos, las métricas y el paso al siguiente nivel siguen estas reglas:

- La validación recorre **todas** las manchas de la hoja y acierta si alguna coincide. Con `MarginOfError` = 0 en el prefab del selector, la coincidencia es exacta; una severidad `-1` en la mancha actúa como comodín entre las severidades disponibles del modelo.
- `PlantSelected(true)` se publica al **terminar** el feedback (`feedbackDuration` = 3 s), no al instante del acierto. En el error se publica de inmediato.
- Un intento sobre una hoja ya resuelta en el nivel se ignora (`_identifiedLeavesThisLevel`), para no distorsionar las métricas.
- `SessionMetricsTracker` registra cada `OnDiagnosisAttemptEvaluated`, `OnLevelStarted` y `OnLevelCompleted`.
- Al completar un nivel, `CompleteLevelAndAdvance` es una corrutina: `DespawnCurrentLevel()` encoge las hojas (`LeavesSpawner.ShrinkOut`, `shrinkDuration` 0,45 s más un escalonado) y destruye el nivel; el retardo previo es `levelTransitionDelay` = 1,1 s. Si quedan niveles, llama a `StartCurrentLevelFlow`, que entra en `LevelIntro` solo si `runLevelIntro` está activo y existe `LevelIntroController` (si no, pasa a `Tutorial` o `LevelStarting`); si no quedan, publica `OnAllLevelsCompleted` y pasa a `AllLevelsCompleted`.

## Flujo 5: fin de sesión y regreso al menú

El panel final se muestra al recibir `OnAllLevelsCompleted`, que el orquestador publica antes de la transición a `AllLevelsCompleted` (@fig:t06-sec-fin). `EndSessionController.HandleAllLevelsCompleted` llama primero a `PlaceInFrontOfCamera()` y después a `ShowAnimated()`, que invoca `ShowEndPanel()`; este llama a `SessionMetricsTracker.EndSession("")`, de modo que la medición de la sesión se cierra al mostrar el panel y no al guardar.

```mermaid {#fig:t06-sec-fin caption="Secuencia de fin de sesión, guardado y regreso al menú"}
sequenceDiagram
  participant GF as GameFlow<br/>Controller
  participant ES as EndSession<br/>Controller
  participant MT as SessionMetrics<br/>Tracker
  participant SD as SessionDataSaver
  participant MM as MainMenu<br/>Controller
  GF-->>ES: «bus» AllLevelsCompleted
  ES->>ES: PlaceInFrontOf<br/>Camera()
  ES->>ES: ShowAnimated() →<br/>ShowEndPanel()
  ES->>MT: EndSession("")
  MT-->>ES: SessionResult
  Note over ES: El jugador pulsa<br/>«CONTINUAR»
  ES->>SD: SaveSession(result) [o «Anónimo»]
  alt guardado correcto
    ES-->>ES: «bus» SaveCompleted,<br/>SessionEnded
    ES-->>ES: «bus»<br/>ReturningToMenu
    ES-->>GF: «bus» (tras 2 s)<br/>ReturnToMenuRequested
    ES-->>MM: «bus» ReturnToMenuRequested
    ES->>MM: ShowMainMenu() (Populate)
  else fallo
    ES-->>ES: «bus» SaveCompleted(false)
  end
```

El apodo lo asigna `OnSaveClicked`; si está vacío o solo tiene espacios se guarda como `"Anónimo"`. Si falla la escritura, el panel permanece abierto con el botón activo para reintentar y la narración reproduce `SAVE_FAIL`. El rótulo del botón sigue siendo «CONTINUAR», porque `saveButtonLabel` no está asignado en `EndSessionUI.prefab`.

Tras un guardado correcto, el regreso al menú se publica unos 2 s después: 1,2 s de espera y 0,8 s en los que el panel se encoge (`animDuration` en `Main.unity`; 0,3 s por defecto en el código).

Al regresar al menú ocurren estas acciones:

- `GameFlowController.ResetFlowState()` incrementa `_flowSessionToken` (invalida corrutinas o callbacks previos), limpia sus indicadores y cancela la transición de nivel pendiente; después se llama a `ClearActivePlanes()`.
- `SessionIntroController.ResetState()` y `LevelIntroController.ResetState()` reinician las introducciones y `TutorialPanelController.ResetAndHide()` oculta el tutorial.
- `PrepareForNextSession(0, preservar)` conserva el plano seleccionado (habilita el botón «Iniciar (Omitir selección de planos)») y `GameFlowController` pasa a `Idle`.
- `SurfaceGroundController` recoge el terreno y `MainMenuController.ShowMainMenu()` reubica el menú frente al jugador.

## Rutas alternativas

El recorrido normal cambia según las opciones del jugador, los botones de inicio y regreso y el contenido de las hojas (@tab:t06-rutas).

Tabla: Rutas alternativas del flujo {#tab:t06-rutas}

|Ruta|Condición|Efecto|
|---|---|---|
|Omitir introducción|`GameOptions.SkipIntro`|No se entra a `SessionIntro`; se pasa a la bifurcación de plano|
|Omitir tutorial|`GameOptions.SkipTutorial`|La sesión empieza en el nivel `tutorialLevelIndex + 1`|
|Omitir selección de plano|Botón de inicio alterno, visible si hay plano guardado|Se reutiliza el plano y no se pasa por `DisablingPlanes`; el terreno se redespliega al recibir `OnSessionStartRequested`|
|Sin habitación en el visor|Permiso de espacio denegado o habitación sin escanear|`RoomNoticeController` muestra el cartel «No encontramos tu habitación» y no hay planos ni voz hasta que la habitación aparece|
|Volver al menú en partida|Botón «Regresar al menú» de Opciones|`OnReturnToMenuRequested` lleva a `Idle`; no se guarda la sesión y se conserva el plano|
|Hoja sana añadida a un nivel|Lista `diseaseSpots` vacía|Diagnosticarla publica un intento incorrecto y suma un fallo (`LevelMetrics.failCount`)|

> **Nota:** abrir las opciones en partida aplica una pausa cooperativa que no detiene el tiempo del motor; su alcance se describe en la @sec:pausa, y su efecto sobre las métricas, en la @sec:resultado-sesion.
