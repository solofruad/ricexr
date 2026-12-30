# Anexo A: Clases y archivos {#sec:anexo-clases}

El código del juego vive en `Assets/RiceXR/Scripts/`, agrupado aquí por subsistema; las pruebas están en `Assets/Tests/EditMode/`. Salvo la lógica pura de `RiceXR.Core`, que usa ese espacio de nombres, y `PlaneConfigurationSpawner`, declarado en `Meta.XR.MRUtilityKit`, las clases del juego no declaran `namespace`.

Las tablas de cada subsistema relacionan cada archivo `.cs` con su clase y su responsabilidad (rutas relativas a `Assets/RiceXR/Scripts/`, salvo las pruebas), y debajo se presentan las fichas. Los archivos cuyo nombre difiere del de su clase se listan en la @tab:t04-nombres.

## Cómo leer una ficha de clase

Cada clase se presenta bajo un encabezado con su nombre real en el código; el archivo que la contiene figura en la tabla de su subsistema. Una ficha contiene:

- **Base:** clase base, interfaces implementadas y modificadores.
- **Responsabilidad:** una o dos frases.
- **API clave:** tabla con miembro, tipo y descripción, limitada a lo relevante. Las clases pequeñas se describen en un párrafo.
- **Colaboradores:** eventos del bus que publica o escucha, y las clases que referencia.

La comunicación entre sistemas pasa por el bus estático `GameEventBus`. En los diagramas, una dependencia punteada rotulada con un nombre de evento indica publicación o escucha de ese evento; una asociación continua indica una referencia directa. Los diagramas muestran solo miembros representativos.

## Flujo

El subsistema de flujo (`Flow/`, @tab:a-flujo) decide qué ocurre y en qué orden. `GameFlowController` es la única fuente de verdad del estado (`FlowState`); `SceneInteractionManager` solo crea y destruye niveles, y `GameEventBus` transporta las notificaciones.

Un único bus desacopla a los emisores (menú, botón de plano) del orquestador. Las relaciones del subsistema con el bus y con el resto de componentes aparecen en la @fig:t05-componentes y la @fig:t05-llamadas.

Tabla: Archivos de `Flow/` {#tab:a-flujo}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `Flow/GameEventBus.cs` | `FlowState`, `GameEventBus` | Bus estático síncrono de eventos y enum de estados |
| `Flow/GameFlowController.cs` | `GameFlowController` | Máquina de estados; única fuente de verdad de `FlowState` |
| `Flow/SceneInteractionManager.cs` | `SceneInteractionManager`, `LevelConfig` | Generación y retirada de niveles; guarda el plano elegido |

### GameEventBus y FlowState

- **Base:** `static class` (y `enum FlowState` en el mismo archivo). Miembros: @tab:t08-gameeventbus.
- **Responsabilidad:** bus estático y síncrono de eventos del juego. Cada evento `OnXxx` se publica con su método `PublishXxx`; ningún sistema invoca los eventos directamente.

Tabla: Ficha de GameEventBus y FlowState {#tab:t08-gameeventbus}

| Miembro | Tipo | Descripción |
|---|---|---|
| `Publish*()` | `static void` | Un método por evento (por ejemplo `PublishLevelStarted(int, int, int)`) |
| `ClearAllListeners()` | `static void` | Vacía todos los eventos; lo invoca el método privado `ResetStaticListenersOnStartup`, que lleva el atributo `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` |
| `FlowState` | `enum` | `None=0` a `SessionIntro=13`; los valores nuevos se agregan al final |

**Colaboradores:** los sistemas que anuncian un cambio de estado o reaccionan a él.

### GameFlowController

- **Base:** `MonoBehaviour` (singleton `Instance`). Miembros: @tab:t08-gameflowcontroller.
- **Responsabilidad:** máquina de estados del flujo de juego. Escucha el bus, decide las transiciones de `FlowState`, y las registra con el prefijo `[GameFlow]`. No genera hojas ni dibuja paneles; anima, oculta y destruye los planos azules.

Tabla: Ficha de GameFlowController {#tab:t08-gameflowcontroller}

| Miembro | Tipo | Descripción |
|---|---|---|
| `Instance` | `GameFlowController` | Singleton |
| `CurrentState` | `FlowState` | Estado actual (lectura pública) |
| `SelectedPlanePosition`, `SelectedPlaneRotation` | `Vector3`, `Quaternion` | Transform del plano elegido |
| `HasSelectedPlane` | `bool` | Indica si hubo selección de plano en la sesión activa (`ResetFlowState()` lo reinicia a `false` al iniciar sesión y al volver al menú; con plano reutilizado vuelve a `true` al continuar tras la introducción; el plano reutilizable persiste en `SceneInteractionManager.HasSelectedPlane`) |
| `tutorialLevelIndex` | `int` (serializado) | Índice del nivel tutorial (0) |
| `levelTransitionDelay` | `float` (serializado) | Pausa entre niveles (1,1 s) |

Las referencias a `SceneInteractionManager`, `SessionIntroController`, `LevelIntroController`, `TutorialPanelController`, `PlaneConfigurationSpawner` y `MainMenuController` son campos serializados con resolución automática mediante `FindObjectOfType` si faltan. La espera entre niveles sigue el patrón de la @sec:esperas-pausa.

**Colaboradores:**
- **Escucha:** `SessionStartRequested`, `PlaneSelected`, `PlanesHidden`, `LevelIntroCompleted` (manejador vacío), `TutorialStarted`, `TutorialCompleted` (manejador vacío), `AllPlantsSelected`, `DiseaseAnalysisCompleted`, `InGameOptionsToggled` y `ReturnToMenuRequested`.
- **Publica:** `SessionIntroStarted`, `SessionIntroCompleted`, `RoomAvailabilityChanged`, `LevelIntroStarted`, `LevelIntroCompleted`, `LevelStarted`, `LevelSpawned`, `LevelCompleted`, `AllLevelsCompleted`, `PlanesHidden` y `FlowStateChanged`.
- **Referencias directas:** `SceneInteractionManager` (`PrepareForNextSession`, `OnAnchorButtonClicked`, `SpawnCurrentLevel`, `DespawnCurrentLevel`, `AdvanceLevelIndex` y consultas de índice y plano), `SessionIntroController` (`ShowSequence`, `ResetState`), `LevelIntroController` (`ShowIntro`, `ResetState`), `TutorialPanelController` (`ShowAndStart`, `ResetAndHide`), `PlaneConfigurationSpawner` (`SpawnForRoom`, `SetSpawnedPlanesActive`, `ClearSpawnedPlanes`), `MRUK.Instance`, `SessionMetricsTracker.StartSession`, `DiseaseSelectionSystem.HideAnimated` y `GameOptions`.

### SceneInteractionManager

- **Base:** `MonoBehaviour` (singleton). Contiene la clase serializable anidada `LevelConfig { levelPrefab, plantsRequired }`. Miembros: @tab:t08-sceneinteractionmanager.
- **Responsabilidad:** instanciar y destruir el prefab del nivel actual bajo `spawnParent`, y conservar el transform del plano seleccionado. No orquesta el flujo.

Tabla: Ficha de SceneInteractionManager {#tab:t08-sceneinteractionmanager}

| Miembro | Tipo | Descripción |
|---|---|---|
| `OnAnchorButtonClicked(pos, rot, scale)` | `void` | Guarda el plano elegido |
| `SpawnCurrentLevel()` | `void` | Instancia el nivel y configura su `LeavesSpawner` |
| `DespawnCurrentLevel()` | `IEnumerator` | Encoge las hojas y destruye el nivel |
| `AdvanceLevelIndex()` | `void` | Pasa al siguiente nivel |
| `PrepareForNextSession(idx, preservePlane)` | `void` | Reinicia el índice y opcionalmente conserva el plano |
| `CanStartSession(catalog, out error)` | `bool` | Valida que cada nivel permita diagnosticar con el catálogo |
| `SelectedSurfacePosition`, `SelectedSurfaceSize` | `Vector3`, `Vector2` | Origen del terreno (plano menos `surfaceOffset`, 0,03 m) y su tamaño |

`LevelConfig` mantiene `plantsRequired` con `[Min(1)]`, y `levelConfigs` filtra prefabs nulos al construir los niveles en ejecución.

**Colaboradores:** invocado por `GameFlowController` y `MainMenuController`; `SurfaceGroundController`, `GuidancePanelPlacer`, `UIMessagesController`, `PlantDiseasePanelController` y `LevelIntroController` leen el plano seleccionado. Configura `LeavesSpawner` (`ConfigureArea`, `ConfigureDiagnosis`, `Activate`, `ShrinkOut`), lo consulta con `CanDiagnoseWith` y llama a `GrabbableLeafListener.ClearAllSelection` y a `DiseaseSelectionSystem.Hide` y `HideAnimated`. No usa el bus.

## Núcleo (RiceXR.Core)

El ensamblado `RiceXR.Core` (`Core/`, @tab:a-core) contiene lógica pura sin referencias al motor (`noEngineReferences`), por lo que se prueba en modo EditMode sin escena. Su espacio de nombres es `RiceXR.Core`.

Tabla: Archivos de `Core/` {#tab:a-core}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `Core/DiagnosisEvaluator.cs` | `DiagnosisEvaluator`, `Spot` | Valida un diagnóstico contra las manchas de la hoja |
| `Core/LeafSeverity.cs` | `LeafSeverity` | Extrae la severidad del prefijo del nombre del mesh |
| `Core/LeafSpawnPlan.cs` | `LeafSpawnPlan` | Elige el prefab de cada hoja del nivel garantizando las diagnosticables requeridas |
| `Core/GroundMeshBuilder.cs` | `GroundMeshBuilder`, `GroundShape`, `GroundMeshData` | Malla determinista del terreno flotante |
| `Core/GuidancePlacement.cs` | `GuidancePlacement` y structs | Coloca un panel de guía fuera del volumen de juego |

### DiagnosisEvaluator

- **Base:** `static class`, con la estructura anidada `Spot(diseaseName, severity)`. Miembros: @tab:t08-diagnosisevaluator.
- **Responsabilidad:** decidir si un diagnóstico coincide con la mancha esperada de una hoja.

Tabla: Ficha de DiagnosisEvaluator {#tab:t08-diagnosisevaluator}

| Miembro | Tipo | Descripción |
|---|---|---|
| `Matches(spot, disease, severity, margin)` | `bool` | Enfermedad exacta; severidad `-1` es comodín; rechaza severidad fuera de 1 a 9 y márgenes negativos |
| `MatchesAvailable(spot, disease, severity, margin, available)` | `bool` | Igual, exigiendo además que la severidad elegida esté en la lista disponible; la esperada también debe estarlo, salvo que sea el comodín `-1` |
| `IsCorrect(spots, disease, severity, margin)` | `bool` | Verdadero si alguna mancha coincide; solo lo usan las pruebas |

`DiseaseSelectionSystem.OnSubmit` evalúa el diagnóstico con `MatchesAvailable`.

### LeafSeverity

- **Base:** `static class`.
- Extrae la severidad del prefijo numérico del nombre de un mesh con `TryParseMeshName(name, out severity)`. El nombre debe empezar por dígitos seguidos de un carácter que no sea dígito ni espacio (`^(\d+)[^\d\s]`) y el valor debe estar entre 0 y 9: `09Pyri` da 9 y `10Pyri` se rechaza. También rechaza nombres vacíos y terminados en `.base`. Lo usan las herramientas de editor.

### LeafSpawnPlan

- **Base:** `static class`.
- `Create(diagnosable, count, required, random)` devuelve los índices de prefab para un nivel: las primeras `required` posiciones se eligen solo entre prefabs diagnosticables y el resto entre todos. Lo usa `LeavesSpawner`.

### GroundMeshBuilder

- **Base:** `static class` con `struct GroundShape` y `class GroundMeshData`.
- `Build(in GroundShape)` genera de forma determinista (por `Seed`) la malla del terreno flotante: una tapa con UV en metros y una raíz de roca que se afila. `OutlinePoint` y `SamplePoint` exponen el contorno y el muestreo. Lo usa `SurfaceGroundController`.

### GuidancePlacement

- **Base:** `static class` con `struct GuidancePoint`, `GuidanceVolume` y `GuidancePlacementOptions`.
- `Resolve(head, forward, volume, options)` conserva la posición frente a la cabeza si no toca el volumen de juego y, si lo toca, coloca el panel detrás del borde lejano o encima; `IsInsideVolume(point, volume, margin)` comprueba la pertenencia al volumen. Es la contraparte pura de `GuidancePanelPlacer`.

## Hoja y generación

Este subsistema (`Leaf/`, @tab:a-hoja; `Spawning/` y la barra de carga, @tab:a-spawning) genera las hojas, los planos y el terreno, y gestiona el agarre y el quemado.

Tabla: Archivos de `Leaf/` {#tab:a-hoja}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `Leaf/Leaf.cs` | `DiseaseSpot`, `Leaf` | Lista de manchas, marcadores, quemado y notificación de agarre |
| `Leaf/GrabbableObjectListener.cs` | `GrabbableLeafListener`, `SelectionHand` | Estado global de agarre y eventos de selección |
| `Leaf/BurnLeafRenderer.cs` | `BurnLeafRenderer` | Animación de quemado con `_BurnProgress` |
| `Leaf/LeafWindController.cs` | `LeafWindController` | Parámetros de viento por instancia |
| `Leaf/LeafPhysicsController.cs` | `LeafPhysicsController` | Cinemática en reposo y agarre; física al soltar |

Tabla: Archivos de `Spawning/` y de la barra de carga {#tab:a-spawning}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `Spawning/LeavesSpawner.cs` | `LeavesSpawner` | Genera y anima las hojas de un nivel |
| `Spawning/PlaneConfigurationSpawner.cs` | `PlaneConfigurationSpawner` | Planos azules sobre superficies MRUK |
| `Spawning/ButtonLogic.cs` | `ButtonPlaneLogic` | Publica el plano elegido |
| `Spawning/PlayerProximityDetector.cs` | `PlayerProximityDetector` | Muestra u oculta UI al entrar el jugador en el plano |
| `Spawning/SurfaceGroundController.cs` | `SurfaceGroundController`, `GroundDecoration` | Terreno flotante bajo las hojas |
| `Spawning/RoomSourceSelector.cs` | `RoomSourceSelector` | Origen de la habitación de MRUK según la plataforma |
| `UI/PlaneSpawner/WaveBorderController.cs` | `LoadingWaveController` | Barra de carga, olas y estados de poke/rayo del plano azul |
| `UI/PlaneSpawner/RoomNoticeController.cs` | `RoomNoticeController` | Cartel que avisa de que no hay habitación |

### Leaf

- **Base:** `MonoBehaviour`. El mismo archivo define `DiseaseSpot`. Miembros: @tab:t08-leaf.
- **Responsabilidad:** representa una hoja con cero o más manchas, gestiona sus marcadores `UIDocument`, el quemado y la notificación de agarre.

Tabla: Ficha de Leaf {#tab:t08-leaf}

| Miembro | Tipo | Descripción |
|---|---|---|
| `diseaseSpots` | `List<DiseaseSpot>` | Manchas; lista vacía significa hoja sana |
| `IsHealthy` | `bool` | La lista de manchas está vacía |
| `IsDiagnosable(catalog)` | `bool` | Alguna mancha pertenece al catálogo y su severidad está habilitada en la enfermedad o es `-1` |
| `SetMarkersVisibility(bool)` | `void` | Muestra u oculta los marcadores |
| `SetMarkersAvailability(bool)` | `void` | Habilita o inhabilita los marcadores |
| `BurnAndDisable()` | `void` | Quema la hoja y la desactiva |
| `IsBurning` | `bool` | Quemado en curso |

`DiseaseSpot` es una clase serializable (`disease`, `severity`, `markerObject`) detallada en el @sec:datos. Los marcadores se rellenan de forma diferida porque `rootVisualElement` de un `UIDocument` puede no existir en `Start()`.

**Colaboradores:** engancha `PointableUnityEventWrapper` y notifica a `GrabbableLeafListener`; usa `BurnLeafRenderer` y `LeafWindController`; es invocada por `DiseaseSelectionSystem`, `TutorialPanelController` y `LeavesSpawner`, que la instancia y consulta `IsDiagnosable` e `IsHealthy`.

### GrabbableLeafListener

- **Base:** `MonoBehaviour` (singleton), con el enumerado anidado `SelectionHand { Unknown, Left, Right }`. Miembros: @tab:t08-grabbableleaflistener.
- **Responsabilidad:** estado global del agarre de hojas.

Tabla: Ficha de GrabbableLeafListener {#tab:t08-grabbableleaflistener}

| Miembro | Tipo | Descripción |
|---|---|---|
| `SelectionUpdated` | `static event (Leaf, SelectionHand, Transform)` | Se agarró o cambió la hoja activa |
| `SelectionCleared` | `static event (Leaf)` | Se soltó la hoja |
| `ActualLeafGrabbed` | `Leaf` | Hoja agarrada actualmente |
| `ActiveSelectionHand`, `ActiveSelectionAnchor` | `SelectionHand`, `Transform` | Mano y ancla de la selección |
| `SetActiveSelection(leaf, hand, anchor)` | `void` | Registra el agarre |
| `ClearActiveSelection(leaf)` | `void` | Limpia el agarre |
| `ClearAllSelection()` | `void` | Limpia cualquier agarre activo; lo llaman `SceneInteractionManager` al destruir el nivel y el propio componente al recibir `ReturnToMenuRequested` |

`Leaf`, `DiseaseSelectionSystem`, `TutorialPanelController`, `LeafWindController`, `InGameOptionsOpener` y `SceneInteractionManager` consumen estos miembros; `BodyLeashedPanel` usa el enumerado `SelectionHand`. `TutorialPanelController` y `LeafWindController` se suscriben a los eventos estáticos.

### BurnLeafRenderer

- **Base:** `MonoBehaviour` con `RequireComponent(Renderer)`.
- Anima el quemado mediante un `MaterialPropertyBlock` que escribe `_BurnProgress`. `Burn(Action onComplete)` espera `delayBeforeBurn` (1,0 s) y avanza durante `burnDuration` (1,5 s); `SetBurn(float)` fija el progreso manualmente. Lo invoca `Leaf`.

### LeafWindController

- **Base:** `MonoBehaviour`.
- Provee los parámetros de viento por instancia; el movimiento se calcula en el *shader* (`Shaders/LeafWind.hlsl`). El viento se suprime mientras la hoja está agarrada y mientras se muestran sus marcadores (`SetMarkersVisible(bool)`). `RiceXRMigration` lo añade a los prefabs v2.

### LeafPhysicsController

- **Base:** `sealed`, `MonoBehaviour` con `Rigidbody` y `Grabbable` requeridos.
- La hoja permanece cinemática en reposo y durante el agarre. Al soltarla espera a que el SDK de Meta calcule la velocidad de lanzamiento (`WhenThrown`) y entonces pasa a dinámica con gravedad. Si `WhenThrown` no llega en el fotograma siguiente, la corrutina de respaldo `ReleaseFallbackNextFrame` la libera con velocidad cero y registra un aviso `[LeafPhysics]`.

### LeavesSpawner

- **Base:** `MonoBehaviour`. Miembros: @tab:t08-leavesspawner.
- **Responsabilidad:** genera las hojas de un nivel en un área y las anima con DOTween (escala 0 a su tamaño con curva); también las encoge antes de destruir el nivel.

Tabla: Ficha de LeavesSpawner {#tab:t08-leavesspawner}

| Miembro | Tipo | Descripción |
|---|---|---|
| `ConfigureArea(areaSize, parent)` | `void` | Define el área y el padre |
| `ConfigureDiagnosis(required)` | `void` | Mínimo de hojas diagnosticables |
| `CanDiagnoseWith(catalog, out error)` | `bool` | Comprueba que el catálogo es el del nivel y que hay al menos una hoja diagnosticable |
| `Activate()` | `void` | Inicia la generación |
| `ShrinkOut()` | `float` | Encoge las hojas y devuelve la duración total |
| `grassCount` | `int` | `-1` indica cálculo automático |
| `totalSpawnDuration`, `growDuration` | `float` | 10 s y 4 s en el código; los prefabs de nivel fijan otros valores |

Los prefabs de nivel heredan de `SpawnLeavesBase.prefab`, que fija `totalSpawnDuration` = 4 s y `growDuration` = 1,4 s. `TutorialGuiado` y `NEWPyriculariaTutorial` sobrescriben `totalSpawnDuration` a 1 s; `NEWRynchoTutorial` y `Mixto` conservan los 4 s. Ningún nivel sobrescribe `growDuration`.

`ShrinkOut` usa `shrinkDuration` (0,45 s) y `shrinkStagger` (0,4 s). `LeavesSpawner` colabora con `LeafSpawnPlan`, `DiseaseCatalog` y `SceneInteractionManager`.

### PlaneConfigurationSpawner

- **Base:** `AnchorPrefabSpawner` (MRUK).
- Genera los planos azules interactivos sobre las superficies reales detectadas. `SpawnForRoom(MRUKRoom)` los crea; `SeparacionVertical` los eleva sobre la superficie (0,03 m en `Main.unity`; 0,1 m por defecto en el código). `GameFlowController` lo invoca desde `BeginPlaneSelection()`.

### ButtonPlaneLogic

- **Base:** `MonoBehaviour`.
- `OnButtonClicked()` publica `PlaneSelected(posición del visual, rotación del propio objeto (transform.rotation), (lossyScale.x, 1, lossyScale.y) del visual)`. Se invoca por el `UnityEvent` `OnLoadComplete` de `LoadingWaveController`, cableado en `PlanePrefab.prefab`. La razón de usar `lossyScale` se explica en la @sec:escala-planos.

### PlayerProximityDetector

- **Base:** `MonoBehaviour` con `BoxCollider` en modo disparador.
- Al entrar o salir el jugador del plano azul (filtrado por capa y etiqueta) muestra u oculta la interfaz informativa. En `Start` traslada la escala del objeto a los visuales y a la superficie. Vive en `PlanePrefab`.

### SurfaceGroundController

- **Base:** `MonoBehaviour` (singleton). El archivo incluye la clase serializable `GroundDecoration`. Miembros: @tab:t08-surfaceground.
- **Responsabilidad:** terreno flotante bajo las hojas; solo presentación, sin colisionadores ni entrada. Se despliega con `Deploy()` y se recoge con `Retract()`.

Tabla: Ficha de SurfaceGroundController {#tab:t08-surfaceground}

| Miembro | Tipo | Descripción |
|---|---|---|
| `Deploy()` | `void` | Genera la malla con una semilla nueva y despliega el terreno |
| `Retract()` | `void` | Recoge el terreno |
| `GroundDecoration` | clase serializable | Modelo, densidad y grupos de decoración; cada modelo se normaliza por sus *bounds* |

Escucha `FlowStateChanged` (`DisablingPlanes` despliega), `SessionStartRequested` (despliega con plano reutilizado, recoge en otro caso) y `ReturnToMenuRequested` (recoge). Usa `GroundMeshBuilder` y `SceneInteractionManager.SelectedSurfaceSize`.

### LoadingWaveController

- **Base:** `MonoBehaviour`, con `UIDocument`.
- Barra de carga y ondas del borde del plano azul. Recibe eventos de `PokeInteractable` y `RayInteractable` mediante dos `InteractableUnityEventWrapper`: `OnHoverEnter()`, `OnHoverExit()`, `StartLoading()` y `ResetLoading()`. Al completarse dispara el `UnityEvent` `OnLoadComplete`, enlazado a `ButtonPlaneLogic.OnButtonClicked`. El funcionamiento y el valor de `loadDuration` se describen en la @sec:seleccion-plano.

### RoomSourceSelector

- **Base:** `sealed`, `MonoBehaviour` con `RequireComponent(MRUK)` y `DefaultExecutionOrder(-1000)`.
- En `Awake`, antes que el de MRUK, fija `SceneSettings.DataSource`: `Device` en Android y el valor de la escena en el editor y en PC. `ResolveSource(configured, isHeadset)` contiene la regla. Vive en el objeto `[BuildingBlock] MR Utility Kit` de `Main.unity`.

### RoomNoticeController

- **Base:** `MonoBehaviour`.
- Muestra el cartel «No encontramos tu habitación» en un `PlayerFacingMessagePanel` (`RoomNoticePanel` en `Main.unity`). El título y el cuerpo se editan en el Inspector.
- Escucha `RoomAvailabilityChanged` (muestra con `false`, oculta con `true`), `InGameOptionsToggled` (lo suspende) y `ReturnToMenuRequested` (lo oculta).

## Diagnóstico y enfermedad

Este subsistema reúne la presentación de la enfermedad, el selector de diagnóstico y el modelo de datos de una enfermedad (`UI/DiseaseIntro/` y `UI/DiseaseSelection/`, @tab:a-enfermedad).

Tabla: Archivos de `UI/DiseaseIntro/` y `UI/DiseaseSelection/` {#tab:a-enfermedad}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `UI/DiseaseIntro/DiseaseIntroController.cs` | `DiseaseIntroController` | Secuencia de tres paneles con «Continuar» |
| `UI/DiseaseIntro/DiseaseIntroStepPanel.cs` | `DiseaseIntroStepView`, `DiseaseIntroStepPanel` | Uno de los tres paneles y sus datos |
| `UI/DiseaseIntro/DiseaseIntroContent.cs` | `DiseaseIntroContent`, `DiseaseIntroRow` | Textos de los tres paneles |
| `UI/DiseaseIntro/PlantDiseasePanelController.cs` | `PlantDiseasePanelController` | Ficha de consulta del nivel |
| `UI/DiseaseIntro/DiseaseSeverityReferences.cs` | `DiseaseSeverityReferences` | Columnas de referencia fotográfica |
| `UI/DiseaseSelection/DiseaseSelectionSystem.cs` | `DiseaseSelectionSystem` | Menú de diagnóstico y evaluación |
| `UI/DiseaseSelection/DiseaseSelectionView.cs` | `DiseaseSelectionView` | Presentación del selector en dos pasos |
| `UI/DiseaseSelection/DiagnosisOptionView.cs` | `DiagnosisOptionView` | Botón de una opción del selector |
| `UI/DiseaseSelection/BodyLeashedPanel.cs` | `BodyLeashedPanel` | Ancla el selector al cuerpo |
| `UI/DiseaseSelection/DiseaseDefinition.cs` | `PanelDiseaseData`, `DiseaseDefinition`, `DiseaseSeverity` | Modelo de datos de una enfermedad |
| `UI/DiseaseSelection/DiseaseCatalog.cs` | `DiseaseCatalog` | Lista de enfermedades del juego |

La @fig:t08-clases-selector resume las referencias y dependencias del selector al evaluar el diagnóstico contra todas las manchas de la hoja agarrada. El modelo de datos de `Leaf`, `DiseaseSpot`, `DiseaseDefinition` y `DiseaseCatalog` se muestra en la @fig:t09-modelo-autoria.

```mermaid {#fig:t08-clases-selector caption="Clases del selector de diagnóstico: referencias y dependencias"}
%%{init: {"flowchart": {"nodeSpacing": 18, "rankSpacing": 30}}}%%
flowchart LR
  REF["DiseaseSelectionView<br/>(ShowDiseases / ShowSeverities)<br/>BodyLeashedPanel (Attach / Detach)<br/>DiseaseCatalog"]
  DSS["<b>DiseaseSelectionSystem</b><br/>+PanelAvailable: bool<br/>+OnSubmit()<br/>+SetPanelAvailability(bool)"]
  DEP["GrabbableLeafListener (LateUpdate)<br/>DiagnosisEvaluator (MatchesAvailable)<br/>Leaf (BurnAndDisable)"]
  DSS -->|"referencias"| REF
  DSS -.->|"usa / consulta"| DEP
```

### DiseaseSelectionSystem

- **Base:** `MonoBehaviour` (singleton). Miembros: @tab:t08-diseaseselectionsystem.
- **Responsabilidad:** menú flotante de diagnóstico en dos pasos (enfermedad, severidad) que aparece al agarrar una hoja y se ancla al cuerpo del jugador; evalúa la respuesta y da retroalimentación.

Tabla: Ficha de DiseaseSelectionSystem {#tab:t08-diseaseselectionsystem}

| Miembro | Tipo | Descripción |
|---|---|---|
| `catalog`, `view`, `panelPlacement` | referencias públicas | Catálogo, vista y anclaje |
| `MarginOfError` | `int` | Margen de severidad (0 en el prefab: coincidencia exacta) |
| `PanelAvailable` | `bool` | Si el selector puede mostrarse |
| `SetPanelAvailability(bool)` | `void` | Habilita o bloquea el selector (lo usa el tutorial) |
| `ShowAnimated()`, `Show()`, `Hide()`, `HideAnimated()` | `void` | Visibilidad; `HideAnimated()` solo llama a `Hide()` y no anima |
| `OnSubmit()` | `void` | Evalúa el diagnóstico y publica el resultado |
| `ResetSelection()` | `void` | Limpia la elección |

`feedbackDuration` (3 s) controla el aviso de acierto o error.

**Colaboradores:** escucha `LevelStarted`, `ReturningToMenu`, `InGameOptionsToggled` y `ReturnToMenuRequested`; publica `DiagnosisAttemptEvaluated`, `PlantSelected` y `AllPlantsSelected`; usa `GrabbableLeafListener`, `BodyLeashedPanel`, `DiagnosisEvaluator` y `Leaf`.

### DiseaseSelectionView

- **Base:** `MonoBehaviour` (uGUI/TMP).
- Presentación pura del selector: paso 1 con las enfermedades (paginadas de cuatro en cuatro) y paso 2 con las severidades en rejilla de tres. Expone los eventos `DiseaseChosen`, `SeverityChosen`, `BackRequested` y `ConfirmRequested`, y los métodos `ShowDiseases(catalog)`, `ShowSeverities(disease, selected)` y `SetInteractionEnabled(bool)`. Crea opciones con `DiagnosisOptionView`.

### DiagnosisOptionView

- **Base:** `MonoBehaviour`.
- Botón de opción reutilizable del selector; `Bind(text, selected, action)` fija su texto, estado y acción.

### BodyLeashedPanel

- **Base:** `sealed`, `MonoBehaviour`.
- Ancla el selector al cuerpo del jugador, en el lado opuesto a la mano que agarra, con una zona muerta. `Attach(SelectionHand)` y `Detach()` controlan el anclaje; `IsAttached` lo refleja. Los valores de `bodyOffset`, `yawDeadZone`, `positionDeadZone` y `tiltAngle` se indican en la @sec:anclaje-selector.

### DiseaseDefinition, PanelDiseaseData y DiseaseSeverity

- **Base:** `DiseaseDefinition : ScriptableObject`; `PanelDiseaseData` y `DiseaseSeverity` son clases serializables.
- Modelo de datos de una enfermedad: identificador estable, textos del panel y severidades habilitadas. Expone `DisplayName`, `AvailableSeverities`, `AllowsSeverity(value)`, `SeveritySummary` e `IsValid(out error)`. Su estructura de campos se detalla en el @sec:datos. Se crea con el menú `Create > Rice XR > Enfermedad`.

### DiseaseCatalog

- **Base:** `ScriptableObject`.
- Lista de enfermedades del juego. `Contains(disease)` y `IsValid(out error)` (no vacío, sin nulos, enfermedades válidas e identificadores únicos). Lo consumen el selector, `LeavesSpawner`, `Leaf.IsDiagnosable` y la validación previa al inicio (`CanStartSession`). Menú `Create > Rice XR > Catálogo de enfermedades`.

### DiseaseIntroController

- **Base:** `MonoBehaviour`.
- Muestra tres paneles (portada, qué es, cuánto ha avanzado), cada uno esperando «Continuar», en una posición común calculada una sola vez.
- `ShowIntro(DiseaseDefinition, Action)` invoca el callback incluso sin contenido, para no bloquear el arranque del nivel; si ya hay una presentación en curso, ignora la llamada con un aviso y no invoca su callback; `HandleContinueClicked()` avanza, `ResetState()` reinicia e `IsRunning` indica ejecución.
- Publica `DiseaseIntroPanelShown(lineId)` y `DiseaseIntroContinued`. Habilita y deshabilita conjuntamente el `PokeInteractable` y el `RayInteractable` del botón continuar (`SetContinuePokeInteractable`). Escucha `InGameOptionsToggled` y `ReturnToMenuRequested`.

### DiseaseIntroStepPanel

- **Base:** `PlayerFacingMessagePanel`; el archivo define también `DiseaseIntroStepView`.
- Un panel de la presentación. Hereda anclaje, billboard y desvanecimiento, y añade el llenado de sus elementos (categoría, nombre científico, imagen, hasta tres filas, imagen de avance y referencias de severidad) con `SetAnchor`, `ShowStep(view)`, `PlayReveal()` y `CancelReveal()`. Las filas sin datos se ocultan.

### DiseaseIntroContent y DiseaseIntroRow

- **Base:** clases serializables.
- Textos y recursos de los tres paneles, con un identificador de narración por panel. `HasContent` decide si se encadenan los paneles. Sus campos se describen en el @sec:datos.

### PlantDiseasePanelController

- **Base:** `MonoBehaviour`.
- Ficha de consulta que queda disponible durante el nivel. `Show(DiseaseDefinition)` la coloca a su altura final porque las hojas crecen a la vez; también `Hide()`, `SetSeverityEvolutionImage`, `StartCarousel()` y `StopCarousel()`. Escucha `InGameOptionsToggled` y `ReturnToMenuRequested`; no publica eventos, lo hace `UIGameListener`.

### DiseaseSeverityReferences

- **Base:** `static class`.
- `Apply(root, severities)` rellena las columnas de referencia fotográfica; solo muestra los valores 1, 3, 5, 7 y 9 y únicamente si hay `referenceImage`.

## Interfaz común

La interfaz usa UI Toolkit en espacio de mundo para la mayoría de los paneles y uGUI para el menú principal, las opciones, el selector y el panel final; sus componentes comunes están en `UI/Common/` (@tab:a-common). El cableado de los botones se describe en la @sec:botones.

Tabla: Archivos de `UI/Common/` {#tab:a-common}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `UI/Common/UIGameListener.cs` | `UIGameListener` | Orquesta la UI por nivel |
| `UI/Common/UIMessagesController.cs` | `UIMessagesController`, `LabelExtensions` | Panel de felicitación (`MsgCongrats.uxml`) |
| `UI/Common/PlayerFacingMessagePanel.cs` | `PlayerFacingMessagePanel` | Mensaje único anclado frente al jugador |
| `UI/Common/GuidancePanelPlacer.cs` | `GuidancePanelPlacer` | Adaptador Unity de `GuidancePlacement` |
| `UI/Common/PokeButtonFeedback.cs` | `PokeButtonFeedback` | Realce visual de hover (poke y rayo) y pulsado en botones UI Toolkit |
| `UI/Common/PokeFrontSideFilter.cs` | `PokeFrontSideFilter` | Acepta solo pokes por la cara frontal |
| `UI/Common/BillboardUI.cs` | `BillboardUI` | Orienta un objeto hacia la cámara |
| `UI/Common/UIRevealSequence.cs` | `UIRevealSequence` | Entrada escalonada de elementos `reveal` |

La jerarquía de paneles parte de `PlayerFacingMessagePanel` (@fig:t08-clases-ui), y la orquestación está a cargo de `UIGameListener` (@fig:t08-clases-ui-orq). El diagrama de decisión para abrir las opciones en partida se presenta en la @fig:t10-opener.

```mermaid {#fig:t08-clases-ui caption="Jerarquía de paneles de mensaje"}
classDiagram
    class PlayerFacingMessagePanel {
        +Show(title, body, icon)
        +UpdateBody(body)
        +Hide()
        +HideImmediate()
        +SetSuspended(bool)
        #ResolvePlacementPosition()
        #ApplyExtraContent()
    }
    class DiseaseIntroStepPanel {
        +SetAnchor(pos)
        +ShowStep(view)
        +PlayReveal() IEnumerator
    }
    class DiseaseIntroController {
        +ShowIntro(disease, onCompleted)
        +HandleContinueClicked()
        +ResetState()
    }
    class TutorialPanelController {
        +ShowAndStart()
        +Hide()
        +ResetAndHide()
    }
    PlayerFacingMessagePanel <|-- DiseaseIntroStepPanel
    DiseaseIntroController o-- DiseaseIntroStepPanel
    TutorialPanelController o-- PlayerFacingMessagePanel
```

```mermaid {#fig:t08-clases-ui-orq caption="Orquestación de interfaz en UIGameListener"}
classDiagram
    direction LR
    class UIGameListener {
        -diseaseDataPerLevel
    }
    class DiseaseIntroController {
        +ShowIntro(disease, onCompleted)
        +ResetState()
    }
    class PlantDiseasePanelController {
        +Show(disease)
        +Hide()
    }
    class UIMessagesController {
        +ShowCongrats(subtitle)
        +HideAll()
        +HideAllImmediate()
    }
    class TutorialPanelController {
        +Hide()
        +ResetAndHide()
    }
    class GameEventBus {
        <<static>>
    }
    UIGameListener o-- DiseaseIntroController
    UIGameListener o-- PlantDiseasePanelController
    UIGameListener o-- UIMessagesController
    UIGameListener o-- TutorialPanelController
    UIGameListener ..> GameEventBus : DiseaseAnalysisCompleted
```

### PlayerFacingMessagePanel

- **Base:** `MonoBehaviour`, con `RequireComponent(UIDocument, BillboardUI)`. Miembros: @tab:t08-playerfacingmessagepanel.
- **Responsabilidad:** muestra un único mensaje a la vez, anclado frente al jugador, con desvanecimiento.

Tabla: Ficha de PlayerFacingMessagePanel {#tab:t08-playerfacingmessagepanel}

| Miembro | Tipo | Descripción |
|---|---|---|
| `Show(title, body, iconElementName)` | `void` | Ancla el panel y lo muestra; cada llamada re-ancla |
| `UpdateBody(body)` | `void` | Cambia el cuerpo |
| `Hide()`, `HideImmediate()` | `void` | Oculta con o sin desvanecimiento |
| `SetSuspended(bool)` | `virtual void` | Pausa animaciones y oculta o restaura el panel al abrir opciones en partida |
| `ResolvePlacementPosition()` | `protected virtual` | Dónde anclar |
| `ApplyExtraContent()` | `protected virtual` | Enlazar elementos propios de una subclase |
| `Start()`, `OnDisable()`, `OnDestroy()` | `protected virtual` | Ciclo de vida |

**Colaboradores:** `GuidancePanelPlacer` para la posición; la usan `TutorialPanelController`, `RoomNoticeController` y `DiseaseIntroStepPanel`.

### GuidancePanelPlacer

- **Base:** `static class`.
- Adaptador de Unity sobre `GuidancePlacement`: `TryResolve(distance, heightOffset, leafHeight, margin, out position)` devuelve falso si no hay cámara o plano seleccionado. Lo usan `PlayerFacingMessagePanel` y `UIMessagesController`.

### BillboardUI

- **Base:** `MonoBehaviour`.
- Mantiene un objeto orientado a la cámara, con bloqueo del eje Y o libre.

### UIRevealSequence

- **Base:** `static class`.
- `Prepare(root, offsetY)` y `Run(...)` encadenan la entrada escalonada de los elementos con clase `reveal`, en el orden en que aparecen en el UXML.

### PokeButtonFeedback

- **Base:** `MonoBehaviour`.
- Combina el estado de `PokeInteractable` y de un `RayInteractable` opcional (respaldo con `GetComponent<RayInteractable>()`). Aplica las clases `poke-hover`, `ray-hover` y `poke-pressed` y escala el botón; los valores se indican en la @sec:poke. Admite audio opcional (`audioSource`, `hoverClip`, `pressClip`).

### PokeFrontSideFilter

- **Base:** `sealed`, `MonoBehaviour, IGameObjectFilter`.
- `Filter(GameObject)` acepta solo toques por la cara frontal del panel; la tolerancia y los paneles donde se asigna se indican en la @sec:poke.

### UIGameListener

- **Base:** `MonoBehaviour`. Miembros: @tab:t08-uigamelistener.
- **Responsabilidad:** orquesta la interfaz por nivel, distinguiendo el nivel tutorial, los niveles de aprendizaje (presentación de la enfermedad en tres paneles y ficha de consulta) y el nivel final.

Tabla: Ficha de UIGameListener {#tab:t08-uigamelistener}

| Miembro | Tipo | Descripción |
|---|---|---|
| `diseaseDataPerLevel[]` | `DiseaseDefinition[]` | Enfermedad por nivel, en el orden de `levelConfigs` |
| `tutorialLevelIndex` | `int` | Nivel tutorial |
| `congratsDuration` | `float` | Duración de la felicitación y espera previa a las hojas del nivel final (3 s en escena; 2 s por defecto en el código) |

`UIGameListener` escucha `LevelStarted`, `LevelCompleted`, `AllLevelsCompleted`, `PlantSelected`, `AllPlantsSelected`, `InGameOptionsToggled` y `ReturnToMenuRequested`, y publica `DiseaseAnalysisCompleted` (ver la @sec:eventos-sincronos).

### UIMessagesController

- **Base:** `MonoBehaviour` (con la extensión interna `LabelExtensions`).
- Panel de felicitación en UI Toolkit (`MsgCongrats.uxml`): `ShowCongrats(subtitle)`, `HideAll()` y `HideAllImmediate()`.
- Escucha `OnInGameOptionsToggled` y `OnReturnToMenuRequested`.
- Con `avoidPlayVolume`, `leafHeight` (0,9) y `volumeMargin` (0,15), coloca el panel fuera del volumen de las hojas cuando hay un plano seleccionado.

## Menú, introducciones, tutorial y fin de sesión

Este grupo reúne el menú principal, las opciones, las introducciones, el tutorial y el panel de fin de sesión, en el resto de `UI/` (@tab:a-menu).

Tabla: Archivos restantes de `UI/` {#tab:a-menu}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `UI/MainMenu/MainMenuController.cs` | `MainMenuController` | Menú principal e inicio de sesión |
| `UI/MainMenu/Options/GameOptions.cs` | `GameOptions` | Opciones persistentes en `PlayerPrefs` |
| `UI/MainMenu/Options/OptionsController.cs` | `OptionsController` | Panel de opciones en dos contextos, pausa cooperativa y salida de la app |
| `UI/MainMenu/Options/OptionsContext.cs` | `OptionsContext` | Enum `MainMenu` o `InGame` |
| `UI/MainMenu/Options/InGameOptionsOpener.cs` | `InGameOptionsOpener` | Decide cuándo se abre el panel en partida (tres disparadores) |
| `UI/SessionIntro/SessionIntroController.cs` | `SessionIntroStep`, `SessionIntroController` | Introducción de sesión dirigida por datos |
| `UI/LevelIntro/LevelIntroController.cs` | `MiniGuideType`, `MiniGuideRule`, `LevelIntroController` | Intro por nivel |
| `UI/Tutorial/TutorialPanelController.cs` | `TutorialGuidanceAct`, `TutorialPanelController` | Actos del tutorial |
| `UI/Tutorial/TutorialMessage.cs` | `TutorialMessage` | Dato de un mensaje del tutorial |
| `UI/EndSession/EndSessionController.cs` | `EndSessionController` | Panel de fin de sesión |

### MainMenuController

- **Base:** `MonoBehaviour` (uGUI).
- Gestiona los botones «Iniciar», «Iniciar (Omitir selección de planos)» (solo visible con plano guardado) y Opciones.
- `ShowMainMenu()` muestra el menú, lo reubica frente al jugador con el método privado `PlaceInFrontOfPlayer()` al volver de una sesión y actualiza la clasificación con `LeaderboardController.Populate()`.
- Valida con `SceneInteractionManager.CanStartSession` antes de iniciar, publica `SessionStartRequested(skipPlane)` y escucha `ReturnToMenuRequested`.

### GameOptions

- **Base:** `static class`.
- Opciones persistentes en `PlayerPrefs`: `SkipIntro`, `SkipTutorial`, `VoicesEnabled` y `VoicePitch` (acotada a 0,5 a 3). Las claves se documentan en la @sec:playerprefs.

### OptionsController y OptionsContext

- **Base:** `OptionsController` es `MonoBehaviour`; `OptionsContext` es un `enum`.
- Gestiona el panel de opciones en dos contextos (`enum OptionsContext { MainMenu, InGame }`) mediante `ToggleFromMainMenu()`, `OpenInGame()`, `Close()`, `IsOpen` y `CurrentContext`.
- **En `InGame`:** se coloca frente al jugador y publica `OnInGameOptionsToggled` al abrir y al cerrar (ver la @sec:pausa).
- **Botón contextual:** en `MainMenu` muestra «Salir de la app» (método privado `ExitApplication()`); en `InGame` muestra «Regresar al menú» (cierra sin reanudar, publica `OnReturnToMenuRequested` y llama a `MainMenuController.ShowMainMenu()`).
- Usa las referencias serializadas; si falta la de un interruptor o la del botón, la localiza con `NameMatches`, que tolera el sufijo que añaden los prefabs anidados.

### InGameOptionsOpener

- **Base:** `MonoBehaviour`.
- Abre o cierra el panel en partida con `Toggle()`. Los tres disparadores, los estados en que se bloquea la apertura y las condiciones de cierre se describen en la @sec:opciones-partida.
- **Colaboradores:** escucha `ReturnToMenuRequested` y `AllLevelsCompleted`; consulta `GameFlowController.CurrentState` y `GrabbableLeafListener.ActualLeafGrabbed`, y llama a `OptionsController.OpenInGame()` y `Close()`.

### SessionIntroController

- **Base:** `MonoBehaviour` y clase serializable `SessionIntroStep { displayName, document, rootElementName, duration, narrationLineId, waitForPlayer }`.
- Introducción de sesión dirigida por datos. `ShowSequence(Action)` encadena pasos con corrutinas; el paso con `waitForPlayer` espera `HandleReadyClicked()`. Habilita y deshabilita conjuntamente el `PokeInteractable` y el `RayInteractable` del botón (`SetPokeInteractableEnabled`). `ResetState()` e `IsRunning`. Publica `SessionIntroPanelShown(lineId)` por panel.

### LevelIntroController

- **Base:** `MonoBehaviour`, con `enum MiniGuideType` y `MiniGuideRule`.
- Introducción por nivel: miniguía opcional configurada por reglas y panel «Niveles» con botón de continuar. En `Main.unity` solo está asignada la miniguía del nivel final; las demás se omiten con un aviso `[LevelIntro]`. Si no se pulsa el botón, el panel avanza solo a los 60 s (`introAutoAdvanceDelay`; 99 s por defecto en el código). `ShowIntro(levelIdx, total, Action)`, `HandleContinueClicked()`, `AdvanceFromIntro()`, `SetActiveLevel(...)`, `ResetState()`; habilita y deshabilita conjuntamente el `PokeInteractable` y el `RayInteractable` del botón (`SetContinuePokeInteractable`). Declara los eventos C# `IntroPanelShown` e `IntroContinueRequested`, que no tienen oyentes.

### EndSessionController

- **Base:** `MonoBehaviour` (singleton, uGUI).
- Panel de fin de sesión: muestra las métricas, pide el apodo y tiene un único botón, «CONTINUAR», que guarda y regresa al menú. Al recibir `AllLevelsCompleted`, `HandleAllLevelsCompleted` lo ubica frente a la cámara con `PlaceInFrontOfCamera()` y llama a `ShowAnimated()`, que invoca `ShowEndPanel()`. `ShowEndPanel()` cierra la medición con `SessionMetricsTracker.EndSession("")` al mostrar el panel; `OnSaveClicked` asigna después el apodo (`"Anónimo"` si está vacío) y guarda. Escucha `AllLevelsCompleted` y `ReturnToMenuRequested`; publica `SaveCompleted(bool)`, `SessionEnded`, `ReturningToMenu` y `ReturnToMenuRequested`. Usa `SessionMetricsTracker.EndSession`, `SessionDataSaver.SaveSession` y delega el regreso en `MainMenuController.ShowMainMenu()`.

### TutorialPanelController

- **Base:** `MonoBehaviour`; incluye `enum TutorialGuidanceAct`. Miembros: @tab:t08-tutorialpanelcontroller.
- Máquina de actos del tutorial (nivel de índice 0) con un mensaje a la vez frente al jugador.

Tabla: Ficha de TutorialPanelController {#tab:t08-tutorialpanelcontroller}

| Miembro | Tipo | Descripción |
|---|---|---|
| `ShowAndStart()` | `void` | Inicia el tutorial |
| `Hide()`, `ResetAndHide()` | `void` | Oculta el panel o reinicia el tutorial completo |
| `TutorialStarted`, `TutorialCompleted` | `event Action` | Inicio y fin; eventos de instancia sin oyentes (el bus recibe los equivalentes) |
| `GuidedPhaseCompleted` | `event Action` | Fin de la fase guiada |
| `TutorialActChanged` | `event Action<TutorialGuidanceAct>` | Cambio de acto |

El tutorial recorre `GRAB_LEAF`, `OBSERVE_LEAF`, `REVEAL_HINT`, `DIAGNOSE_FIRST_LEAF`, `FREE_PRACTICE_SECOND_LEAF` y `COMPLETED`. El enumerado empieza en `NONE` (0), el valor previo al primer acto.

- Bloquea el selector con `DiseaseSelectionSystem.SetPanelAvailability` hasta `DIAGNOSE_FIRST_LEAF`.
- Sus temporizadores usan corrutinas y se congelan mientras las opciones en partida están abiertas.
- **Publica:** `TutorialStarted` y `TutorialCompleted` en el bus.
- **Escucha:** `PlantSelected`, `AllPlantsSelected`, `InGameOptionsToggled`, `ReturnToMenuRequested` y los eventos de `GrabbableLeafListener`. `GameNarrationController` consume `GuidedPhaseCompleted` y `TutorialActChanged`.

### TutorialMessage

- **Base:** clase serializable `{ title, body, iconElement }`.
- El cuerpo admite `{0}` para el número de hojas por diagnosticar.

## Sesión y narración

El subsistema de sesión mide, guarda y clasifica cada partida; el de narración traduce eventos en voz (`Session/` y `Narration/`, @tab:a-sesion).

Tabla: Archivos de `Session/` y `Narration/` {#tab:a-sesion}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `Session/SessionMetricsTracker.cs` | `SessionMetricsTracker`, `LevelAttempt`, `LevelMetrics`, `SessionResult` | Métricas de la sesión |
| `Session/SessionDataSaver.cs` | `SessionDataSaver` | Persistencia en JSON y CSV |
| `Session/LeaderboardController.cs` | `LeaderboardController` | Tabla ordenada por tiempo ascendente |
| `Narration/GameNarrationController.cs` | `GameNarrationController` | Traduce eventos a líneas de voz |
| `Narration/NarrationReproductor.cs` | `NarrationReproductor` | Cola de clips y `AudioSource` |
| `Narration/NarrationLineLibrary.cs` | `NarrationLineEntry`, `NarrationLineLibrary` | Biblioteca de líneas |
| `Narration/GameNarrationDefaults.cs` | `GameNarrationLineIds` | Constantes de identificadores |

`EndSessionController` obtiene las métricas y las guarda, y `LeaderboardController` lee lo guardado para la clasificación (@fig:t08-clases-sesion).

```mermaid {#fig:t08-clases-sesion caption="Clases de sesión y persistencia"}
classDiagram
    class SessionMetricsTracker {
        +StartSession()
        +EndSession(nickname) SessionResult
    }
    class SessionDataSaver {
        +SaveSession(result) bool
        +LoadAllSessions() List
        +GetFilePath() string
    }
    class LeaderboardController {
        +Populate()
    }
    class EndSessionController {
        +ShowEndPanel()
    }
    class GameEventBus {
        <<static>>
    }
    EndSessionController --> SessionMetricsTracker
    EndSessionController --> SessionDataSaver
    EndSessionController ..> GameEventBus : publica y escucha
    LeaderboardController --> SessionDataSaver
    SessionMetricsTracker ..> GameEventBus : escucha eventos de nivel
```

`GameNarrationController` toma cada línea de `NarrationLineLibrary` según el evento y la reproduce con `NarrationReproductor` (@fig:t08-clases-narracion).

```mermaid {#fig:t08-clases-narracion caption="Clases de narración"}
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
    class GameEventBus {
        <<static>>
    }
    GameNarrationController --> NarrationReproductor
    GameNarrationController --> NarrationLineLibrary
    GameNarrationController ..> GameEventBus : escucha eventos de flujo
    NarrationReproductor --> GameOptions
```

### SessionMetricsTracker

- **Base:** `MonoBehaviour` (singleton, `DontDestroyOnLoad`). Declara como clases anidadas serializables `LevelAttempt`, `LevelMetrics` y `SessionResult`. Miembros: @tab:t08-sessionmetricstracker.
- **Responsabilidad:** mide en vivo el tiempo por nivel, los fallos y los intentos.

Tabla: Ficha de SessionMetricsTracker {#tab:t08-sessionmetricstracker}

| Miembro | Tipo | Descripción |
|---|---|---|
| `StartSession()` | `void` | Inicia la medición |
| `EndSession(nickname)` | `SessionResult` | Cierra y devuelve el resultado |
| `GetCurrentSessionTime()` | `float` | Segundos desde el inicio (`Time.unscaledTime`) |
| `GetTotalFailuresSoFar()` | `int` | Fallos acumulados |
| `GetCompletedLevelCount()` | `int` | Niveles completados |
| `GetLevelMetrics()` | `List<LevelMetrics>` | Detalle por nivel |

`SessionMetricsTracker` escucha `LevelStarted`, `DiagnosisAttemptEvaluated`, `LevelCompleted` y `ReturnToMenuRequested` (que reinicia las métricas activas). Las clases de datos se detallan en la @sec:persistencia.

### SessionDataSaver

- **Base:** `MonoBehaviour` (singleton, `DontDestroyOnLoad`). Miembros: @tab:t08-sessiondatasaver.
- Persiste las sesiones en JSON y CSV dentro de `Application.persistentDataPath`. Un envoltorio privado `SessionsFile { sessions }` contiene la lista serializada con `JsonUtility`.

Tabla: Ficha de SessionDataSaver {#tab:t08-sessiondatasaver}

| Miembro | Tipo | Descripción |
|---|---|---|
| `SaveSession(result)` | `bool` | Añade al JSON y reescribe el CSV; falso si hay excepción |
| `LoadAllSessions()` | `List<SessionResult>` | Lista vacía si el archivo falta o está corrupto |
| `ExportSessionsCsv()` | `void` | Reescribe `sessions.csv` (`ContextMenu`) |
| `DeleteSaveFile()` | `void` | Elimina el JSON (pruebas) |
| `GetFilePath()`, `GetCsvFilePath()` | `string` | Rutas de los archivos |

### LeaderboardController

- **Base:** `MonoBehaviour`.
- `Populate()` carga las sesiones con `SessionDataSaver.LoadAllSessions` y las ordena por `totalTimeSeconds` ascendente. Se invoca desde el menú principal y al volver de una sesión.

### GameNarrationController

- **Base:** `MonoBehaviour`.
- Traduce eventos del bus y del tutorial en identificadores de línea de `NarrationLineLibrary`, aplicando las reglas `cooldownSec`, `oncePerSession`, `oncePerLevel` y `firstErrorOnly`.
- `SpeakLine`, `SpeakLineQueued` y `SpeakSequence` son privados: para narrar desde otro sistema se publica un evento y se añade el manejador aquí.
- **Eventos de `GameEventBus` que escucha:**
  - Sesión y flujo: `SessionStartRequested`, `FlowStateChanged`, `RoomAvailabilityChanged`, `InGameOptionsToggled` (pausa/reanuda `NarrationReproductor`), `ReturningToMenu`, `ReturnToMenuRequested`.
  - Introducciones y tutorial: `SessionIntroPanelShown`, `DiseaseIntroPanelShown`, `DiseaseIntroContinued`, `LevelIntroStarted`, `TutorialStarted`, `TutorialCompleted` (más los eventos C# del tutorial).
  - Niveles y diagnóstico: `LevelStarted`, `LevelSpawned`, `DiagnosisAttemptEvaluated` (felicitación en el último acierto del nivel final), `PlantSelected`, `LevelCompleted`, `AllLevelsCompleted`, `SaveCompleted`.
- `START_SELECT_PLANE` se difiere un fotograma (corrutina `SpeakSelectPlaneNextFrame`); el motivo se explica en la @sec:narracion.

### NarrationReproductor

- **Base:** `MonoBehaviour`.
- Cola de clips con `Speak(clip)`, `SpeakQueued(clip)`, `Stop()`, `SetPaused(bool)`, `IsPaused`, `SetVoicesEnabled(bool)` y `SetVoicePitch(float)`; respeta `GameOptions.VoicesEnabled` y `VoicePitch`.

### NarrationLineLibrary y NarrationLineEntry

- **Base:** `NarrationLineLibrary : ScriptableObject`; `NarrationLineEntry` es una clase serializable.
- `NarrationLineLibrary` almacena una lista de `NarrationLineEntry` y la indexa por identificador: `TryGetLine(id, out line)`, `Lines` y `ForceRebuildIndex()`. El menú de creación es `Create > Hojas > Narration > Line Library`. Los campos se detallan en el @sec:datos.

### GameNarrationLineIds

- **Base:** `static class`.
- Constantes con los identificadores de línea (introducción de sesión, selección de plano, tutorial, introducciones de nivel y de enfermedad, progreso, aciertos, errores, guardado y regreso al menú).

## Herramientas de editor y pruebas

Las clases de `Editor/` y las pruebas de `Assets/Tests/EditMode/` solo existen en el editor y no entran en la compilación del dispositivo (@tab:a-editor). Las pruebas EditMode se describen en la @sec:pruebas.

Tabla: Archivos de `Editor/` y de pruebas {#tab:a-editor}

| Archivo | Clase | Responsabilidad |
|---|---|---|
| `Editor/RiceXRMigration.cs` | `RiceXRMigration` | Regenera hojas v2 desde el FBX |
| `Editor/DiseaseModelMigration.cs` | `DiseaseModelMigration` | Modelo, catálogo, niveles, selector y validación |
| `Editor/DiseaseModelVerification.cs` | `DiseaseModelVerification` | Verificación e idempotencia por línea de comandos |
| `Editor/DiseaseSpotDrawer.cs` | `DiseaseSpotDrawer` | Selector de severidad en el Inspector |
| `Editor/InGameOptionsSetup.cs` | `InGameOptionsSetup` | Monta en escena el grafo de gestos y el opener de opciones en partida |
| `Assets/Tests/EditMode/DiagnosisEvaluatorTests.cs` | `DiagnosisEvaluatorTests` | Pruebas del evaluador |
| `Assets/Tests/EditMode/DiseaseModelTests.cs` | `DiseaseModelTests` | Severidad, comodín, margen y reparto |
| `Assets/Tests/EditMode/DiagnosisFlowTests.cs` | `DiagnosisFlowTests` | Flujo del selector y anclaje del panel en Play Mode |
| `Assets/Tests/EditMode/GroundMeshBuilderTests.cs` | `GroundMeshBuilderTests` | Malla del terreno |
| `Assets/Tests/EditMode/GuidancePlacementTests.cs` | `GuidancePlacementTests` | Colocación de paneles |
| `Assets/Tests/EditMode/InGameOptionsAndFlowTests.cs` | `InGameOptionsAndFlowTests` | Pausa de narración, regreso al menú, botón contextual de opciones y marcador de pista del tutorial |
| `Assets/Tests/EditMode/RoomAvailabilityTests.cs` | `RoomAvailabilityTests` | Origen de la habitación y cartel de aviso |

### RiceXRMigration

- **Base:** `static class`.
- Regenera por lotes las hojas v2 desde los FBX: reimporta el modelo, crea los materiales y reconstruye la base y la hoja de cada prefab en cada ejecución. Entradas: menús `Tools/RiceXR/Migrar Hojas Ryncho v2` y `Tools/RiceXR/Migrar Hojas Pyri v2`, o en lote con `-executeMethod RiceXRMigration.MigratePyri` / `.MigrateRyncho`.

### DiseaseModelMigration

- **Base:** `static class`.
- Migra el modelo y el selector, repara los diagnósticos de las hojas v2 y valida la configuración (`Migrate()`, `RepairV2Leaves()`, `Validate()`). Expone `SeverityOf(prefab)`, que lee el prefijo del mesh, y `AssignDiagnosis(leaf, disease, severity)`.

### DiseaseModelVerification

- **Base:** `static class` sin menú.
- `Run()` y `MigrateAndRun()` se invocan con `-executeMethod`; la segunda comprueba la idempotencia de la migración comparando el texto de los archivos antes y después.

### DiseaseSpotDrawer

- **Base:** `PropertyDrawer` con `[CustomPropertyDrawer(typeof(DiseaseSpot))]`.
- Muestra un menú de severidad con «Cualquier severidad» (`-1`) y los valores del modelo, marcando «(no disponible)» los que no pertenecen a él.

### InGameOptionsSetup

- **Base:** `static class`.
- Herramienta de editor (`Tools/RiceXR/Montar apertura de opciones en partida`) que construye y cablea en la escena activa (`Main.unity`) el grafo de `IActiveState` del gesto de palma izquierda, el botón ☰ del mando izquierdo y `InGameOptionsOpener`.
