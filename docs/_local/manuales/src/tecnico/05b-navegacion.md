## Mapa de navegación técnico

Cada pantalla de Rice XR se enlaza aquí con su controlador, su recurso visual (UXML o prefab) y los eventos que consume o publica.

### Recorrido de pantallas

La @fig:t07-navegacion muestra el recorrido normal de pantallas y las desviaciones principales. Cada rectángulo es una pantalla o un grupo de paneles, y cada rombo, una decisión. Los círculos con letra son conectores: el recorrido continúa en el círculo con la misma letra. La línea discontinua es el abandono de la partida desde las opciones. La correspondencia con los estados del flujo se encuentra en la @sec:estados.

```mermaid {#fig:t07-navegacion caption="Navegación entre pantallas y rutas alternativas"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 1, "wrappingWidth": 130}}}%%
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

En el recorrido intervienen además los ajustes de inicio, la felicitación, el terreno, la omisión del tutorial y las opciones en partida:

- La introducción de sesión se muestra si `GameOptions.SkipIntro` es falso, y el plano se elige salvo que se reutilice el de la partida anterior.
- La felicitación aparece al diagnosticar todas las hojas requeridas del nivel, incluido el tutorial. Las hojas se encogen y, si quedan niveles, se pasa a la introducción del siguiente.
- El terreno se despliega tras elegir el plano, o al iniciar con un plano reutilizado.
- «Omitir tutorial» desplaza el inicio de la sesión al nivel de índice 1 («NIVEL 2» en la interfaz), de modo que el nodo del tutorial se omite.
- Las opciones en partida se abren desde la mano o el mando izquierdo y pausan la sesión hasta cerrarse (ver la @sec:opciones-partida).

### Correspondencia técnica

La @tab:t07-pantallas asocia cada pantalla con su controlador, su recurso y sus eventos. Las rutas de recursos son relativas a `Assets/RiceXR/` y los scripts a `Assets/RiceXR/Scripts/`. En la columna de eventos, **P** indica que la clase publica y **E** que escucha; los eventos del orquestador no se repiten en cada fila (ver la @tab:t05-eventos).

Tabla: Pantalla, controlador, recurso y eventos {#tab:t07-pantallas}

|Pantalla|Controlador (script)|Recurso (UXML o prefab)|Eventos|
|---|---|---|---|
|Menú principal|`MainMenuController` (`UI/MainMenu/`), con `LeaderboardController` (`Session/`)|`Prefabs/UI/MainMenu/MainMenuUI.prefab` (uGUI)|P `OnSessionStartRequested`; E `OnReturnToMenuRequested`|
|Opciones|`OptionsController`, `InGameOptionsOpener` (`UI/MainMenu/Options/`)|`Prefabs/UI/MainMenu/Options.prefab`|P `OnInGameOptionsToggled`, `OnReturnToMenuRequested`; opener E `OnReturnToMenuRequested`, `OnAllLevelsCompleted`|
|Introducción de sesión|`SessionIntroController` (`UI/SessionIntro/`)|`UI/SessionIntro/IntroWelcome`, `IntroContent`, `IntroSteps`, `IntroReady` y `IntroReadyButton` (`.uxml`)|P `OnSessionIntroPanelShown`; E `OnInGameOptionsToggled`, `OnReturnToMenuRequested`|
|Selección de plano|`PlaneConfigurationSpawner`, `ButtonPlaneLogic`, `PlayerProximityDetector` (`Spawning/`), `LoadingWaveController` y `RoomNoticeController` (`UI/PlaneSpawner/`)|`Prefabs/World/PlanePrefab.prefab`, `UI/PlaneSpawn/WaveBorder.uxml` y `PutHandOnPlane.uxml`; el cartel sin habitación usa `UI/Tutorial/TutorialMessage.uxml`|P `OnPlaneSelected`; el cartel E `OnRoomAvailabilityChanged`, `OnInGameOptionsToggled`, `OnReturnToMenuRequested`|
|Terreno|`SurfaceGroundController` (`Spawning/`)|`Prefabs/World/SurfaceGround.prefab`|E `OnFlowStateChanged`, `OnSessionStartRequested`, `OnReturnToMenuRequested`|
|Introducción de nivel|`LevelIntroController` (`UI/LevelIntro/`)|`UI/Tutorial/IntroPanel.uxml`; `UI/Messages/ButtonContinue.uxml` y `MsgFinalLevel.uxml` (miniguía del nivel final)|Eventos C# propios (`IntroPanelShown`, `IntroContinueRequested`); E `OnInGameOptionsToggled`, `OnReturnToMenuRequested`|
|Tutorial|`TutorialPanelController` y `PlayerFacingMessagePanel` (`UI/Tutorial/`, `UI/Common/`)|`UI/Tutorial/TutorialMessage.uxml` y `.uss`|P `OnTutorialStarted`, `OnTutorialCompleted`; E `OnPlantSelected`, `OnAllPlantsSelected`, `OnInGameOptionsToggled`, `OnReturnToMenuRequested`|
|Presentación de la enfermedad|`DiseaseIntroController`, `DiseaseIntroStepPanel`, `PlantDiseasePanelController` (`UI/DiseaseIntro/`)|`UI/DiseaseIntro/DiseaseIntroCover`, `Info`, `Severity`, `DiseaseIntroContinueButton` y `PlantDiseasePanel` (`.uxml`), `DiseaseIntro.uss`|P `OnDiseaseIntroPanelShown`, `OnDiseaseIntroContinued`; E `OnInGameOptionsToggled`, `OnReturnToMenuRequested`|
|Mensajes de felicitación|`UIGameListener`, `UIMessagesController` (`UI/Common/`)|`UI/Messages/MsgCongrats.uxml`|E `OnLevelStarted`, `OnLevelCompleted`, `OnAllLevelsCompleted`, `OnPlantSelected`, `OnAllPlantsSelected`, `OnInGameOptionsToggled`, `OnReturnToMenuRequested`; P `OnDiseaseAnalysisCompleted`|
|Jugar y diagnosticar|`DiseaseSelectionSystem`, `DiseaseSelectionView`, `BodyLeashedPanel` (`UI/DiseaseSelection/`)|`Prefabs/UI/DiseaseSeveritySelectorUI.prefab` (uGUI); feedback `UI/Messages/MsgCorrect.uxml` y `MsgIncorrect.uxml`|P `OnDiagnosisAttemptEvaluated`, `OnPlantSelected`, `OnAllPlantsSelected`; E `OnLevelStarted`, `OnReturningToMenu`, `OnInGameOptionsToggled`, `OnReturnToMenuRequested`|
|Fin de sesión|`EndSessionController` (`UI/EndSession/`)|`Prefabs/UI/FinalMenu/EndSessionUI.prefab` (uGUI)|E `OnAllLevelsCompleted`, `OnReturnToMenuRequested`; P `OnSaveCompleted`, `OnSessionEnded`, `OnReturningToMenu`, `OnReturnToMenuRequested`|

### Cómo usar la correspondencia

- Para **modificar el aspecto** de una pantalla, se edita el UXML o el prefab de la tercera columna. Los paneles en UI Toolkit usan el `PanelSettings` de `UI/Shared/PanelSettings.asset` (los marcadores de hoja usan `LeafMarkerPanelSettings.asset`) y los estilos de `UI/Shared/RiceXRUI.uss`, salvo los paneles de la introducción de sesión (`SessionIntro.uss`) y el mensaje del tutorial (`TutorialMessage.uss`); la @sec:ui-toolkit detalla el tamaño en el mundo y las reglas de ocultar y animar.
- Para **cambiar cuándo aparece** una pantalla, se revisan los eventos y el estado correspondiente en la @sec:estados. La mayoría de las pantallas no decide su propia aparición: reacciona a un evento del bus o a una llamada directa del orquestador.
- Para **agregar una pantalla nueva**, la @sec:receta-panel indica el patrón: un `UIDocument` colocado en la escena, un controlador que escuche el bus y, si el orquestador debe esperar a la pantalla, un evento de fin publicado con un fotograma de retardo (ver la @sec:eventos-sincronos).

> **Nota:** los botones de los paneles en UI Toolkit no son `ui:Button`; su cableado, y el de las pantallas en uGUI, se describe en la @sec:botones.
