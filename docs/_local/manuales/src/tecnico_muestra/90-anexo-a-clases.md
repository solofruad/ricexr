# Anexo A: Clases principales {#sec:anexo-clases}

Índice de las clases del proyecto agrupadas por carpeta. Las rutas son relativas a `Assets/RiceXR/Scripts/`, salvo las pruebas en `Assets/Tests/EditMode/`. Salvo `RiceXR.Core` (lógica pura) y `PlaneConfigurationSpawner` (`Meta.XR.MRUtilityKit`), el código no declara espacio de nombres.

Cuatro archivos tienen un nombre distinto al de la clase que contienen (@tab:trampas-nombres).

Tabla: Archivos cuyo nombre difiere de su clase {#tab:trampas-nombres compacta}

| Archivo | Clase real |
|---|---|
| `Leaf/GrabbableObjectListener.cs` | `GrabbableLeafListener` |
| `Spawning/ButtonLogic.cs` | `ButtonPlaneLogic` |
| `UI/PlaneSpawner/WaveBorderController.cs` | `LoadingWaveController` |
| `Narration/GameNarrationDefaults.cs` | `GameNarrationLineIds` |

## Flujo y núcleo puro

Tabla: Clases de Flow/ y Core/ {#tab:clases-flow-core compacta}

| Clase | Archivo | Función |
|---|---|---|
| `GameEventBus`, `FlowState` | `Flow/GameEventBus.cs` | Bus estático síncrono y enumerado de estados del juego |
| `GameFlowController` | `Flow/GameFlowController.cs` | Máquina de estados central de la sesión |
| `SceneInteractionManager`, `LevelConfig` | `Flow/SceneInteractionManager.cs` | Instancia y destruye niveles; guarda el plano elegido |
| `DiagnosisEvaluator`, `Spot` | `Core/DiagnosisEvaluator.cs` | Evalúa si un diagnóstico coincide con una mancha |
| `GroundMeshBuilder`, `GroundShape`, `GroundMeshData` | `Core/GroundMeshBuilder.cs` | Genera la malla determinista del terreno flotante |
| `GuidancePlacement` y structs | `Core/GuidancePlacement.cs` | Calcula posiciones seguras fuera del volumen de hojas |
| `LeafSeverity` | `Core/LeafSeverity.cs` | Extrae la severidad (`0`–`9`) del nombre de un mesh |
| `LeafSpawnPlan` | `Core/LeafSpawnPlan.cs` | Reparte prefabs garantizando las hojas diagnosticables |

## Hojas y generación de entorno

Tabla: Clases de Leaf/ y Spawning/ {#tab:clases-leaf-spawning compacta}

| Clase | Archivo | Función |
|---|---|---|
| `Leaf`, `DiseaseSpot` | `Leaf/Leaf.cs` | Manchas, marcadores, agarre y quemado de una hoja |
| `GrabbableLeafListener`, `SelectionHand` | `Leaf/GrabbableObjectListener.cs` | Estado global de la hoja agarrada actualmente |
| `BurnLeafRenderer` | `Leaf/BurnLeafRenderer.cs` | Anima el progreso de quemado en el material |
| `LeafWindController` | `Leaf/LeafWindController.cs` | Parámetros de viento por instancia |
| `LeafPhysicsController` | `Leaf/LeafPhysicsController.cs` | Mantiene la hoja cinemática y la libera al soltar |
| `LeavesSpawner` | `Spawning/LeavesSpawner.cs` | Genera, hace crecer y encoge las hojas del nivel |
| `PlaneConfigurationSpawner` | `Spawning/PlaneConfigurationSpawner.cs` | Crea planos azules sobre superficies MRUK |
| `ButtonPlaneLogic` | `Spawning/ButtonLogic.cs` | Publica el plano elegido con `lossyScale` |
| `PlayerProximityDetector` | `Spawning/PlayerProximityDetector.cs` | Activa avisos al entrar en el área del plano |
| `RoomSourceSelector` | `Spawning/RoomSourceSelector.cs` | Fija `Device` en Android y conserva respaldo en editor |
| `SurfaceGroundController`, `GroundDecoration` | `Spawning/SurfaceGroundController.cs` | Despliega y recoge el terreno flotante |

## Interfaz

Tabla: Clases de UI/ {#tab:clases-ui compacta}

| Clase | Archivo | Función |
|---|---|---|
| `UIGameListener` | `UI/Common/UIGameListener.cs` | Orquesta los paneles y avisos de cada nivel |
| `UIMessagesController` | `UI/Common/UIMessagesController.cs` | Muestra el panel de felicitación del nivel |
| `PlayerFacingMessagePanel` | `UI/Common/PlayerFacingMessagePanel.cs` | Panel reutilizable anclado frente al jugador |
| `GuidancePanelPlacer` | `UI/Common/GuidancePanelPlacer.cs` | Adaptador Unity de `GuidancePlacement` |
| `BillboardUI` | `UI/Common/BillboardUI.cs` | Orienta un panel hacia la cámara |
| `UIRevealSequence` | `UI/Common/UIRevealSequence.cs` | Entrada escalonada para elementos `.reveal` |
| `PokeButtonFeedback` | `UI/Common/PokeButtonFeedback.cs` | Clases visuales de hover y pulsado en UI Toolkit |
| `PokeFrontSideFilter` | `UI/Common/PokeFrontSideFilter.cs` | Acepta solo pulsaciones frontales |
| `DiseaseIntroController` | `UI/DiseaseIntro/DiseaseIntroController.cs` | Secuencia de tres paneles previos a un nivel |
| `DiseaseIntroStepPanel`, `DiseaseIntroStepView` | `UI/DiseaseIntro/DiseaseIntroStepPanel.cs` | Presenta un panel de la enfermedad |
| `DiseaseIntroContent`, `DiseaseIntroRow` | `UI/DiseaseIntro/DiseaseIntroContent.cs` | Datos serializables de los tres paneles |
| `DiseaseSeverityReferences` | `UI/DiseaseIntro/DiseaseSeverityReferences.cs` | Columnas fotográficas de referencia (`1, 3, 5, 7, 9`) |
| `PlantDiseasePanelController` | `UI/DiseaseIntro/PlantDiseasePanelController.cs` | Ficha de consulta visible durante el nivel |
| `DiseaseSelectionSystem` | `UI/DiseaseSelection/DiseaseSelectionSystem.cs` | Controla el selector flotante y evalúa respuestas |
| `DiseaseSelectionView` | `UI/DiseaseSelection/DiseaseSelectionView.cs` | Vista uGUI de enfermedad y severidad en dos pasos |
| `DiagnosisOptionView` | `UI/DiseaseSelection/DiagnosisOptionView.cs` | Botón reutilizable del selector |
| `BodyLeashedPanel` | `UI/DiseaseSelection/BodyLeashedPanel.cs` | Ancla el selector al cuerpo con zona muerta |
| `DiseaseDefinition`, `PanelDiseaseData`, `DiseaseSeverity` | `UI/DiseaseSelection/DiseaseDefinition.cs` | Modelo de datos de una enfermedad |
| `DiseaseCatalog` | `UI/DiseaseSelection/DiseaseCatalog.cs` | Catálogo de enfermedades válidas |
| `EndSessionController` | `UI/EndSession/EndSessionController.cs` | Resumen final, apodo, guardado y vuelta al menú |
| `LevelIntroController`, `MiniGuideRule` | `UI/LevelIntro/LevelIntroController.cs` | Panel «Niveles» y miniguía del nivel final |
| `MainMenuController` | `UI/MainMenu/MainMenuController.cs` | Menú principal e inicio de sesión |
| `GameOptions` | `UI/MainMenu/Options/GameOptions.cs` | Preferencias persistentes en `PlayerPrefs` |
| `OptionsController`, `OptionsContext` | `UI/MainMenu/Options/OptionsController.cs`, `OptionsContext.cs` | Panel de opciones en menú o en partida |
| `InGameOptionsOpener` | `UI/MainMenu/Options/InGameOptionsOpener.cs` | Gestiona los disparadores de Opciones en partida |
| `RoomNoticeController` | `UI/PlaneSpawner/RoomNoticeController.cs` | Aviso cuando no hay habitación escaneada |
| `LoadingWaveController` | `UI/PlaneSpawner/WaveBorderController.cs` | Barra de carga y ondas de los planos azules |
| `SessionIntroController`, `SessionIntroStep` | `UI/SessionIntro/SessionIntroController.cs` | Secuencia de bienvenida antes de elegir superficie |
| `TutorialPanelController`, `TutorialGuidanceAct` | `UI/Tutorial/TutorialPanelController.cs` | Actos guiados del tutorial (nivel 1) |
| `TutorialMessage` | `UI/Tutorial/TutorialMessage.cs` | Datos de cada mensaje del tutorial |

## Narración, sesión, editor y pruebas

Tabla: Clases de Narration/, Session/, Editor/ y EditMode/ {#tab:clases-resto compacta}

| Clase | Archivo | Función |
|---|---|---|
| `GameNarrationController` | `Narration/GameNarrationController.cs` | Traduce eventos en líneas de voz con reglas |
| `NarrationReproductor` | `Narration/NarrationReproductor.cs` | Cola de clips y reproducción por `AudioSource` |
| `NarrationLineLibrary`, `NarrationLineEntry` | `Narration/NarrationLineLibrary.cs` | Biblioteca de líneas y reglas de repetición |
| `GameNarrationLineIds` | `Narration/GameNarrationDefaults.cs` | Constantes de identificadores de narración |
| `SessionMetricsTracker` y clases anidadas | `Session/SessionMetricsTracker.cs` | Mide tiempos, fallos e intentos por nivel |
| `SessionDataSaver` | `Session/SessionDataSaver.cs` | Guarda y lee `sessions.json` y `sessions.csv` |
| `LeaderboardController` | `Session/LeaderboardController.cs` | Lista de clasificación ordenada por tiempo |
| `RiceXRMigration` | `Editor/RiceXRMigration.cs` | Regenera materiales y prefabs de hoja desde FBX |
| `DiseaseModelMigration` | `Editor/DiseaseModelMigration.cs` | Configura catálogo, diagnósticos, niveles y validación |
| `DiseaseModelVerification` | `Editor/DiseaseModelVerification.cs` | Verificación e idempotencia por línea de comandos |
| `DiseaseSpotDrawer` | `Editor/DiseaseSpotDrawer.cs` | Selector de severidad en el Inspector |
| `InGameOptionsSetup` | `Editor/InGameOptionsSetup.cs` | Monta el grafo de gestos en `Main.unity` |
| `DiagnosisEvaluatorTests` | `Assets/Tests/EditMode/DiagnosisEvaluatorTests.cs` | Pruebas del evaluador puro |
| `DiseaseModelTests` | `Assets/Tests/EditMode/DiseaseModelTests.cs` | Pruebas de severidad y reparto de hojas |
| `DiagnosisFlowTests` | `Assets/Tests/EditMode/DiagnosisFlowTests.cs` | Pruebas de flujo del selector y anclaje |
| `GroundMeshBuilderTests` | `Assets/Tests/EditMode/GroundMeshBuilderTests.cs` | Pruebas de la malla del terreno |
| `GuidancePlacementTests` | `Assets/Tests/EditMode/GuidancePlacementTests.cs` | Pruebas de colocación fuera del volumen |
| `InGameOptionsAndFlowTests` | `Assets/Tests/EditMode/InGameOptionsAndFlowTests.cs` | Pruebas de pausa, regreso y marcador |
| `RoomAvailabilityTests` | `Assets/Tests/EditMode/RoomAvailabilityTests.cs` | Pruebas de origen de habitación y aviso |
