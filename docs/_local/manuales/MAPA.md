# MAPA — Rice XR (notas de referencia para redactores de manuales)

> Base: `HEAD a29d51c` (rama `ReformDiseaseSelectionSystem`), 2026-11-08. Todo lo afirmado se leyó en código, prefabs, escena o `ProjectSettings`. Lo no comprobado va marcado **NO VERIFICADO**.
> Rutas relativas a la raíz del repo. `S/` = `Assets/RiceXR/Scripts/`. Sin namespace salvo `RiceXR.Core`.
> Regla de precedencia: lo que dice el código/escena manda sobre `AGENTS.md`, `ENFERMEDADES.md` y los manuales existentes.

---

## 1. Inventario de clases

Leyenda de bus: **P** = publica, **E** = escucha. Singleton = `Instance` estático.

### 1.1 `S/Flow/`

| Archivo | Clase (base) | Responsabilidad | API clave | Colaboradores / bus |
|---|---|---|---|---|
| `GameEventBus.cs` | `enum FlowState`, `static class GameEventBus` | Bus estático síncrono de eventos + enum de estados (serializado, no renumerar) | `Publish*()` (uno por evento), `ClearAllListeners()` (auto con `RuntimeInitializeOnLoadMethod SubsystemRegistration`) | Todos los sistemas |
| `GameFlowController.cs` | `GameFlowController : MonoBehaviour` (singleton) | Máquina de estados de flujo; única fuente de verdad de `FlowState` | `CurrentState`, `SelectedPlanePosition/Rotation`, `HasSelectedPlane` (flag `_planeSelected`) | **E**: SessionStartRequested, PlaneSelected, PlanesHidden, LevelIntroCompleted (handler vacío), TutorialStarted, TutorialCompleted (vacío), AllPlantsSelected, DiseaseAnalysisCompleted, ReturnToMenuRequested. **P**: SessionIntroStarted/Completed, PlanesHidden, LevelIntroStarted/Completed, LevelStarted, LevelSpawned, LevelCompleted, AllLevelsCompleted, FlowStateChanged. Usa `SceneInteractionManager`, `SessionIntroController`, `LevelIntroController`, `TutorialPanelController`, `PlaneConfigurationSpawner`, `MainMenuController` (auto `FindObjectOfType`), `SessionMetricsTracker.StartSession`, `DiseaseSelectionSystem.HideAnimated`, `GameOptions` |
| `SceneInteractionManager.cs` | `SceneInteractionManager : MonoBehaviour` (singleton) + `LevelConfig {levelPrefab, plantsRequired}` | Spawn/despawn de niveles; cachea el plano elegido | `OnAnchorButtonClicked(pos,rot,scale)`, `SpawnCurrentLevel()`, `IEnumerator DespawnCurrentLevel()` (encoge y destruye; antes `DestroyCurrentLevel`), `AdvanceLevelIndex()`, `PrepareForNextSession(startIdx, preservePlane)`, `CanStartSession(catalog, out error)`, `GetCurrentLevelIndex/TotalLevels/CurrentPlantsRequired`, `HasSelectedPlane`, `SelectedSurfacePosition` (= plano − `surfaceOffset`·up, 0.03 m), `SelectedSurfaceSize` | Lo invocan `GameFlowController`, `MainMenuController`, `SurfaceGroundController`, `GuidancePanelPlacer`. Configura `LeavesSpawner` (`ConfigureArea`, `ConfigureDiagnosis`, `Activate`, `ShrinkOut`). No usa el bus |

### 1.2 `S/Core/` (assembly `RiceXR.Core`, `noEngineReferences: true`, lógica pura)

| Archivo | Tipo | Responsabilidad | API clave |
|---|---|---|---|
| `DiagnosisEvaluator.cs` | `static class` + `struct Spot(DiseaseName, Severity)` | Validación de diagnóstico | `Matches` (enfermedad exacta; severidad `-1`=comodín; rechaza severidad fuera de 1–9 y margen <0), `MatchesAvailable` (exige además que selección y esperada estén en la lista disponible), `IsCorrect` (alguna mancha) |
| `LeafSeverity.cs` | `static class` | Extrae severidad del prefijo del nombre del mesh | `TryParseMeshName(name, out sev)`; regex `^(\d+)[^\d\s]`, 0–9, rechaza `.base` |
| `LeafSpawnPlan.cs` | `static class` | Reparto de hojas: primeras `required` solo entre diagnosticables, resto entre todas | `int[] Create(IReadOnlyList<bool> diagnosable, count, required, Random)` |
| `GroundMeshBuilder.cs` | `static class`, `struct GroundShape`, `class GroundMeshData` | Malla del terreno flotante (tapa de pasto + raíz de roca), determinista por `Seed` | `Build(in GroundShape)`, `OutlinePoint`, `SamplePoint` |
| `GuidancePlacement.cs` | `static class`, `struct GuidancePoint/GuidanceVolume/GuidancePlacementOptions` | Coloca un panel de guía fuera del volumen de juego (detrás del borde lejano o encima) | `Resolve(head, forward, volume, options)`, `IsInsideVolume(point, volume, margin)` |

### 1.3 `S/Leaf/`

| Archivo | Clase (base) | Responsabilidad | API clave | Colaboradores |
|---|---|---|---|---|
| `Leaf.cs` | `DiseaseSpot` ([Serializable]) y `Leaf : MonoBehaviour` | Hoja: lista de manchas, marcadores UIDocument, quemado, notifica agarre | `diseaseSpots`, `IsHealthy` (lista vacía), `IsDiagnosable(catalog)`, `showMarkers`/`ableToShowMarkers`, `SetMarkersVisibility/Availability`, `HideMarkersImmediate`, `ToggleMarkers` (sin llamadores), `BurnAndDisable()`, `IsBurning` | Engancha `PointableUnityEventWrapper.WhenSelect/WhenUnselect` → `GrabbableLeafListener`; usa `BurnLeafRenderer`, `LeafWindController`. Llamada por `DiseaseSelectionSystem`, `TutorialPanelController` |
| `GrabbableObjectListener.cs` | **`GrabbableLeafListener`** (`MonoBehaviour`, singleton) + `enum SelectionHand {Unknown,Left,Right}` | Estado global de agarre | eventos estáticos `SelectionUpdated(Leaf,SelectionHand,Transform)`, `SelectionCleared(Leaf)`; `ActualLeafGrabbed`, `ActiveSelectionHand`, `ActiveSelectionAnchor`, `SetActiveSelection`, `ClearActiveSelection` | `Leaf`, `DiseaseSelectionSystem`, `TutorialPanelController`, `InGameOptionsOpener` |
| `BurnLeafRenderer.cs` | `BurnLeafRenderer : MonoBehaviour` (`RequireComponent Renderer`) | Animación de quemado vía `MaterialPropertyBlock` `_BurnProgress` | `Burn(Action onComplete)`, `SetBurn(float)`, `burnDuration`=1.5, `delayBeforeBurn`=1.0 | `Leaf` |
| `LeafWindController.cs` | `LeafWindController : MonoBehaviour` | Parámetros de viento por instancia (el movimiento ocurre en `Shaders/LeafWind.hlsl`); lo suprime durante la interacción | `SetMarkersVisible(bool)` | `Leaf`; lo añade `RiceXRMigration` |
| `LeafPhysicsController.cs` | `sealed LeafPhysicsController : MonoBehaviour` (`Rigidbody`, `Grabbable`) | Cinemática en reposo/agarre; al soltar pasa a dinámica con gravedad tras calcular velocidad de lanzamiento del SDK | — | Meta Interaction SDK `Grabbable` |

### 1.4 `S/Spawning/`

| Archivo | Clase (base) | Responsabilidad | API clave | Colaboradores |
|---|---|---|---|---|
| `LeavesSpawner.cs` | `LeavesSpawner : MonoBehaviour` | Genera y anima (DOTween) las hojas de un nivel | `ConfigureArea(Vector2, Transform)`, `ConfigureDiagnosis(required)`, `CanDiagnoseWith(catalog, out error)`, `Activate()`, `float ShrinkOut()` (nuevo), `RespawnGrass()`; campos `grassPrefabs`, `diseaseCatalog`, `grassCount` (-1 = auto), `isGrassAbleToShowMarker`, `totalSpawnDuration`=10, `growDuration`=4, `shrinkDuration`=0.45, `shrinkStagger`=0.4 | `SceneInteractionManager`, `LeafSpawnPlan` |
| `PlaneConfigurationSpawner.cs` | `PlaneConfigurationSpawner : AnchorPrefabSpawner` (MRUK) | Planos azules sobre superficies MRUK | `SpawnForRoom(MRUKRoom)`, `SeparacionVertical`=0.1, `CustomPrefabScaling`, `CustomPrefabAlignment` | `GameFlowController` (`BeginPlaneSelection`) |
| `ButtonLogic.cs` | **`ButtonPlaneLogic`** (`MonoBehaviour`) | Publica el plano elegido | `OnButtonClicked()` → **P** `PlaneSelected(visual.position, transform.rotation, (lossy.x,1,lossy.y))` | Se dispara por `OnLoadComplete` de `LoadingWaveController` (cableado en `PlanePrefab.prefab`) |
| `PlayerProximityDetector.cs` | `PlayerProximityDetector : MonoBehaviour` (BoxCollider trigger) | Muestra/oculta UI y escala visuales al entrar el jugador en el plano azul | trigger enter/exit por Layer/Tag | Prefab `PlanePrefab` |
| `SurfaceGroundController.cs` | `SurfaceGroundController : MonoBehaviour` (singleton) + `GroundDecoration` | Terreno flotante ("isla de pasto") bajo las hojas; solo presentación | `Deploy()`, `Retract()` | **E**: FlowStateChanged (`DisablingPlanes` → Deploy), SessionStartRequested (skipPlane+plano → Deploy; si no → Retract), ReturnToMenuRequested (Retract). Usa `GroundMeshBuilder`, `SceneInteractionManager` |

### 1.5 `S/UI/Common/`

| Archivo | Clase (base / interfaces) | Responsabilidad | API clave | Colaboradores / bus |
|---|---|---|---|---|
| `UIGameListener.cs` | `UIGameListener : MonoBehaviour` | Orquesta la UI por nivel (tutorial / aprendizaje / final) | campos `diseaseDataPerLevel[]`, `tutorialLevelIndex`, `congratsDuration` (escena=3) | **E**: LevelStarted, LevelCompleted, AllLevelsCompleted, PlantSelected, AllPlantsSelected, DiseaseAnalysisCompleted. **P**: `DiseaseAnalysisCompleted` (siempre en corrutina +1 frame; 3 sitios). Usa `UIMessagesController`, `PlantDiseasePanelController`, `DiseaseIntroController`, `TutorialPanelController` |
| `UIMessagesController.cs` | `UIMessagesController : MonoBehaviour` (+ `internal LabelExtensions`) | Paneles de progreso y felicitación (UI Toolkit) | `ShowProgress(current,total)`, `ShowCongrats(subtitle)`, `HideAll()`; `avoidPlayVolume`, `leafHeight`=0.9, `volumeMargin`=0.15 | `UIGameListener`, `GuidancePanelPlacer` |
| `PlayerFacingMessagePanel.cs` | `PlayerFacingMessagePanel : MonoBehaviour` (`UIDocument`, `BillboardUI`) | Un mensaje a la vez anclado frente a la cabeza | `Show(title, body, iconElement)`, `UpdateBody`, `Hide`, `HideImmediate`; hooks `ResolvePlacementPosition`, `ApplyExtraContent`, `Start/OnDisable/OnDestroy` (protected virtual) | `TutorialPanelController`, base de `DiseaseIntroStepPanel`; usa `GuidancePanelPlacer` |
| `GuidancePanelPlacer.cs` | `static class` | Adaptador Unity de `GuidancePlacement` | `TryResolve(distance, heightOffset, leafHeight, margin, out Vector3)` (false si no hay cámara o plano) | `SceneInteractionManager`, `PlayerFacingMessagePanel`, `UIMessagesController` |
| `PokeButtonFeedback.cs` | `PokeButtonFeedback : MonoBehaviour` | Hover/pulsado visual (clases USS `poke-hover`, `poke-pressed`, escala `hoverMinScale`/`pressedScale`) sobre botones UI Toolkit | lee `PokeInteractable` | 3 instancias en `Main.unity` |
| `PokeFrontSideFilter.cs` | `sealed PokeFrontSideFilter : MonoBehaviour, IGameObjectFilter` | Solo acepta pokes por la cara frontal (`backTolerance`=0.005) | `IGameObjectFilter.Filter` | 3 instancias en escena + 1 en `DiseaseSeveritySelectorUI.prefab`; se asigna en `_interactorFilters` del `PokeInteractable` |
| `BillboardUI.cs` | `BillboardUI : MonoBehaviour` | Orienta a la cámara (Y-lock o libre) | — | Paneles de mundo |
| `UIRevealSequence.cs` | `static class` | Entrada escalonada de elementos `.reveal` | `Prepare(root, offsetY)`, `Run(...)` | `DiseaseIntroStepPanel` |

### 1.6 `S/UI/DiseaseIntro/`

| Archivo | Clase (base) | Responsabilidad | API clave | Colaboradores / bus |
|---|---|---|---|---|
| `DiseaseIntroController.cs` | `DiseaseIntroController : MonoBehaviour` | 3 paneles (portada → qué es → cuánto avanzó), cada uno espera "Continuar" | `ShowIntro(DiseaseDefinition, Action)` (llama al callback siempre), `HandleContinueClicked()`, `ResetState()`, `IsRunning` | **P**: `DiseaseIntroPanelShown(lineId)`, `DiseaseIntroContinued`. Lo usa `UIGameListener`. Texto fijo `"\nEscala de referencia: 1, 3, 5, 7 y 9."` (L355) |
| `DiseaseIntroStepPanel.cs` | `DiseaseIntroStepPanel : PlayerFacingMessagePanel` + `DiseaseIntroStepView` | Un panel; rellena categoría, científico, imagen, filas (`MaxRows`=3) | `SetAnchor`, `ShowStep(view)`, `PlayReveal()`, `CancelReveal()` | `DiseaseIntroController`, `UIRevealSequence`, `DiseaseSeverityReferences` |
| `DiseaseIntroContent.cs` | `DiseaseIntroRow {title, detail}`, `DiseaseIntroContent` ([Serializable]) | Textos de los 3 paneles + `*NarrationLineId` | `HasContent` | Campo `intro` de `PanelDiseaseData` |
| `PlantDiseasePanelController.cs` | `PlantDiseasePanelController : MonoBehaviour` | Ficha de consulta del nivel (título, científico, descripción, carrusel, severidades de referencia, imagen de avance) | `Show(DiseaseDefinition)`, `Hide()`, `SetSeverityEvolutionImage`, `StartCarousel/StopCarousel` | `UIGameListener`. Ya no añade "Severidades disponibles" a la descripción |
| `DiseaseSeverityReferences.cs` | `static class` | Columnas de referencia fotográfica | `Apply(root, severities)`; **solo** valores 1,3,5,7,9 (`ScaleValues`) y solo si `referenceImage != null` | ficha y panel 3 |

### 1.7 `S/UI/DiseaseSelection/`

| Archivo | Clase (base) | Responsabilidad | API clave | Colaboradores / bus |
|---|---|---|---|---|
| `DiseaseSelectionSystem.cs` | `DiseaseSelectionSystem : MonoBehaviour` (singleton) | Menú de diagnóstico (2 pasos) que sigue a la hoja agarrada; evalúa y da feedback | `catalog`, `view`, `MarginOfError` (prefab=0), `PanelAvailable`, `SetPanelAvailability(bool)`, `ShowAnimated/Show/Hide/HideAnimated`, `OnSubmit()`, `ResetSelection()`; atajo editor: tecla **C** (`#if UNITY_EDITOR`) | **E**: LevelStarted, ReturningToMenu. **P**: `DiagnosisAttemptEvaluated(disease.id, severity, correct)`, `PlantSelected`, `AllPlantsSelected`. Usa `GrabbableLeafListener`, `BodyLeashedPanel`, `DiagnosisEvaluator`, `Leaf.BurnAndDisable` |
| `DiseaseSelectionView.cs` | `DiseaseSelectionView : MonoBehaviour` (uGUI/TMP) | Presentación: paso 1 enfermedades (pagina de a 4), paso 2 severidades (rejilla de 3) | eventos `DiseaseChosen`, `SeverityChosen(int)`, `BackRequested`, `ConfirmRequested`; `ShowDiseases`, `ShowSeverities`, `SetInteractionEnabled` | `DiagnosisOptionView` |
| `DiagnosisOptionView.cs` | `DiagnosisOptionView : MonoBehaviour` | Botón/opción del selector | `Bind(label, selected, onClick)` | `DiseaseSelectionView` |
| `BodyLeashedPanel.cs` | `sealed BodyLeashedPanel : MonoBehaviour` | Ancla el selector al cuerpo, lado opuesto a la mano que agarra, con zona muerta | `Attach(SelectionHand)`, `Detach()`, `IsAttached`; `bodyOffset`=(0.25,−0.25,0.42), `tiltAngle`=20° | `DiseaseSelectionSystem` |
| `DiseaseDefinition.cs` | `PanelDiseaseData`, `DiseaseDefinition : ScriptableObject`, `DiseaseSeverity` | Modelo de datos de enfermedad (ver §5.3) | `DisplayName`, `AvailableSeverities`, `AllowsSeverity(v)`, `SeveritySummary`, `IsValid(out err)`; menú `Create > Rice XR > Enfermedad` | Todo |
| `DiseaseCatalog.cs` | `DiseaseCatalog : ScriptableObject` | Lista de enfermedades del juego | `diseases`, `Contains`, `IsValid`; menú `Create > Rice XR > Catálogo de enfermedades` | Selector, `LeavesSpawner`, `Leaf.IsDiagnosable` |

### 1.8 Resto de `S/UI/`

| Archivo | Clase (base) | Responsabilidad | API / bus |
|---|---|---|---|
| `MainMenu/MainMenuController.cs` | `MainMenuController : MonoBehaviour` (uGUI) | Menú principal; botones Iniciar / Iniciar y omitir plano / Opciones | `ShowMainMenu()`. Valida con `CanStartSession` antes de iniciar. **P** `SessionStartRequested(skipPlane)`. **E** `ReturnToMenuRequested`. Llama `LeaderboardController.Populate()` |
| `MainMenu/Options/GameOptions.cs` | `static class GameOptions` | Opciones en `PlayerPrefs` (ver §5.2) | `SkipIntro`, `SkipTutorial`, `VoicesEnabled`, `VoicePitch` |
| `MainMenu/Options/OptionsController.cs` | `OptionsController : MonoBehaviour` | Panel de opciones en dos contextos | `ToggleFromMainMenu()`, `OpenInGame()`, `Close()`, `IsOpen`. **P** `ReturnToMenuRequested` (botón "Regresar al menú"). Suspende `DiseaseSelectionSystem` y para la narración |
| `MainMenu/Options/OptionsContext.cs` | `enum OptionsContext {MainMenu, InGame}` | — | — |
| `MainMenu/Options/InGameOptionsOpener.cs` | `InGameOptionsOpener : MonoBehaviour` | Cuándo abrir opciones en partida: gesto palma izquierda arriba + mano abierta (`gestureHoldSeconds`=1) o botón ☰ izquierdo (ambos `IActiveState`); bloqueado con hoja agarrada o `FlowState` ∈ {None, Idle, AllLevelsCompleted, SessionEnding}; atajo editor tecla **O** | `Toggle()`. **E** `ReturnToMenuRequested`, `AllLevelsCompleted` (cierra el panel) |
| `MainMenu/Options/HandAnchoredPanel.cs` | `HandAnchoredPanel : MonoBehaviour` | Panel anclado a la mano con seguimiento perezoso (`deadZone`) | `Attach()`, `Detach()` (antes de `SetActive(false)`) |
| `SessionIntro/SessionIntroController.cs` | `SessionIntroStep` ([Serializable]), `SessionIntroController` | Introducción: lista de pasos `{document, rootElementName, duration, narrationLineId, waitForPlayer}` | `ShowSequence(Action)`, `HandleReadyClicked()`, `ResetState()`, `IsRunning`. **P** `SessionIntroPanelShown(lineId)` |
| `LevelIntro/LevelIntroController.cs` | `enum MiniGuideType`, `MiniGuideRule`, `LevelIntroController` | Intro por nivel: miniguía opcional (reglas) + panel "Niveles" con indicadores `msgLevel1..4` y botón continuar | `ShowIntro(levelIdx,total,Action)`, `HandleContinueClicked()`, `AdvanceFromIntro()`, `SetActiveLevel`, `ResetState`; eventos C# `IntroPanelShown`, `IntroContinueRequested`. Escena: `introAutoAdvanceDelay`=60 (código 99), `miniGuideDuration`=3 (código 2.6) |
| `Tutorial/TutorialPanelController.cs` | `enum TutorialGuidanceAct`, `TutorialPanelController` | Máquina de actos del tutorial (nivel 0), 1 mensaje a la vez | `ShowAndStart()`, `Hide()`; eventos C# `TutorialStarted`, `GuidedPhaseCompleted`, `TutorialActChanged`, `TutorialCompleted`. **P** `TutorialStarted`, `TutorialCompleted`. **E** `PlantSelected`, `AllPlantsSelected`, `GrabbableLeafListener.SelectionUpdated/Cleared`. Bloquea el selector con `SetPanelAvailability`. Temporizadores en corrutinas |
| `Tutorial/TutorialMessage.cs` | `TutorialMessage {title, body, iconElement}` | Dato de mensaje; el cuerpo admite `{0}` = hojas por diagnosticar | — |
| `EndSession/EndSessionController.cs` | `EndSessionController : MonoBehaviour` (singleton parcial, uGUI) | Panel de fin: métricas, apodo, Guardar, volver al menú | `ShowEndPanel`, `ShowAnimated`, `PlaceAt`. **E** `AllLevelsCompleted`. **P** `EndPanelShown`, `SaveCompleted(bool)`, `SessionEnded`, `ReturningToMenu`, `ReturnToMenuRequested` |
| `PlaneSpawner/WaveBorderController.cs` | **`LoadingWaveController`** (`MonoBehaviour`, `UIDocument`) | Barra de carga + olas del borde del plano azul | `StartLoading()` (poke select), `ResetLoading()` (unselect), `UnityEvent OnLoadComplete`; `loadDuration` (código 5, **override 3 en `PlanePrefab.prefab`**) |

### 1.9 `S/Session/`

| Archivo | Clase | Responsabilidad | API / bus |
|---|---|---|---|
| `SessionMetricsTracker.cs` | `SessionMetricsTracker : MonoBehaviour` (singleton, DontDestroyOnLoad) + `LevelAttempt`, `LevelMetrics`, `SessionResult` | Métricas en vivo | `StartSession()`, `EndSession(nickname)`→`SessionResult`, `GetCurrentSessionTime`, `GetTotalFailuresSoFar`, `GetCompletedLevelCount`, `GetLevelMetrics`. **E** LevelStarted, DiagnosisAttemptEvaluated, LevelCompleted |
| `SessionDataSaver.cs` | `SessionDataSaver : MonoBehaviour` (singleton, DontDestroyOnLoad; hijo de `SessionMetricsTracker` en escena) | Persistencia JSON + CSV | `SaveSession(result)`→bool, `LoadAllSessions()`, `ExportSessionsCsv()` (ContextMenu), `DeleteSaveFile()`, `GetFilePath/GetCsvFilePath` |
| `LeaderboardController.cs` | `LeaderboardController : MonoBehaviour` | Tabla ordenada por `totalTimeSeconds` ascendente | `Populate()`; apodo vacío se muestra `": "` |

### 1.10 `S/Narration/`

| Archivo | Clase | Responsabilidad | API / bus |
|---|---|---|---|
| `GameNarrationController.cs` | `GameNarrationController : MonoBehaviour` | Mapea eventos a líneas de voz; reglas `cooldownSec`, `oncePerSession`, `oncePerLevel`, `firstErrorOnly`. `SpeakLine/SpeakSequence` privados | **E**: SessionStartRequested, SessionIntroPanelShown, DiseaseIntroPanelShown, DiseaseIntroContinued, LevelSpawned, FlowStateChanged (`WaitingForPlaneSelection` → `START_SELECT_PLANE`, diferido 1 frame), LevelIntroStarted, TutorialStarted/Completed, LevelStarted, PlantSelected, LevelCompleted, AllLevelsCompleted, EndPanelShown, SaveCompleted, ReturningToMenu; más `TutorialActChanged` y `GuidedPhaseCompleted` del tutorial |
| `NarrationReproductor.cs` | `NarrationReproductor : MonoBehaviour` | Cola de clips, respeta `VoicesEnabled`/`VoicePitch` | `Speak`, `SpeakQueued`, `Stop`, `SetVoicesEnabled`, `SetVoicePitch` |
| `NarrationLineLibrary.cs` | `NarrationLineEntry` ([Serializable]: id, description, enabled, cooldownSec, oncePerSession, oncePerLevel, firstErrorOnly, audioClips), `NarrationLineLibrary : ScriptableObject` | Biblioteca de líneas | `TryGetLine(id,out)`, `Lines`; menú `Create > Hojas > Narration > Line Library` (prefijo "Hojas" residual) |
| `GameNarrationDefaults.cs` | `static class GameNarrationLineIds` | Constantes de IDs (SESSION_INTRO_*, TUTORIAL_*, DISEASE_INTRO_*, PROGRESS_REMAIN_1..10, FIRST/SECOND/THIRD_CORRECT, LEVEL_COMPLETE, SAVE_OK/FAIL…) | — |

Clips: 54 `.mp3` en `Assets/Resources/Audio/Narration/Spanish/` (contado).

### 1.11 `S/Editor/` (solo editor)

| Archivo | Clase | Menú / uso |
|---|---|---|
| `RiceXRMigration.cs` | `static RiceXRMigration` | `Tools/RiceXR/Migrar Hojas Ryncho v2`, `Tools/RiceXR/Migrar Hojas Pyri v2`; batch `-executeMethod RiceXRMigration.MigrateRyncho` / `.MigratePyri` (ver §7) |
| `DiseaseModelMigration.cs` | `static DiseaseModelMigration` | `Tools/RiceXR/Enfermedades/Migrar modelo y selector`, `.../Reparar diagnósticos de hojas v2`, `.../Validar configuración`. Pública: `SeverityOf(prefab)` (lee prefijo del **mesh** sin `.base`; exige exactamente 1), `AssignDiagnosis(leaf, disease, severity)` |
| `DiseaseModelVerification.cs` | `static` | Sin menú. `-executeMethod DiseaseModelVerification.Run` o `.MigrateAndRun` (comprueba idempotencia byte a byte); capturas `Logs/selector-*.png` (requiere gráficos) |
| `DiseaseSpotDrawer.cs` | `DiseaseSpotDrawer : PropertyDrawer` (`[CustomPropertyDrawer(typeof(DiseaseSpot))]`) | Popup de severidad: "Cualquier severidad" (-1) + disponibles del modelo; marca "(no disponible)" |

### 1.12 Tests (`Assets/Tests/EditMode/`, assembly `RiceXR.Tests.EditMode`)

`asmdef`: refs `RiceXR.Core`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll`; solo plataforma Editor; `defineConstraints UNITY_INCLUDE_TESTS`. **No** referencia `Assembly-CSharp`: los tests de runtime acceden por reflexión (`Type.GetType("X, Assembly-CSharp")`).

| Archivo | Cubre |
|---|---|
| `DiagnosisEvaluatorTests.cs` | 10 `[Test]` de `DiagnosisEvaluator` |
| `DiseaseModelTests.cs` | `LeafSeverity` (casos `3Pyri (1)`→3, `0Pyri (3)`→0; rechaza `.base`, `Pyricularia3`, `10Pyri (1)`, vacío, null), lista discontinua, comodín, margen |
| `DiagnosisFlowTests.cs` | 2 `[UnityTest]` que entran en Play Mode: flujo real del selector (pasos, fallos, aciertos, hojas sanas) y `BodyLeashedPanel` (zona muerta y giro en Y) |
| `GroundMeshBuilderTests.cs` | 7 `[Test]` de malla |
| `GuidancePlacementTests.cs` | `GuidancePlacement` (124 líneas; no leído en detalle) |

---

## 2. Relaciones para diagramas de clases

Notación: `A —hereda→ B`, `A —usa→ B`, `A —P→ Evento`, `A —E→ Evento`, `A —contiene→ B` (composición/campo serializado).

### 2.1 Flujo
- `GameFlowController —usa→ SceneInteractionManager, SessionIntroController, LevelIntroController, TutorialPanelController, PlaneConfigurationSpawner, MainMenuController, SessionMetricsTracker, DiseaseSelectionSystem, GameOptions`
- `GameFlowController —E→ SessionStartRequested, PlaneSelected, PlanesHidden, LevelIntroCompleted, TutorialStarted, TutorialCompleted, AllPlantsSelected, DiseaseAnalysisCompleted, ReturnToMenuRequested`
- `GameFlowController —P→ SessionIntroStarted, SessionIntroCompleted, PlanesHidden, LevelIntroStarted, LevelIntroCompleted, LevelStarted, LevelSpawned, LevelCompleted, AllLevelsCompleted, FlowStateChanged`
- `MainMenuController —P→ SessionStartRequested`; `MainMenuController —E→ ReturnToMenuRequested`; `MainMenuController —usa→ SceneInteractionManager.CanStartSession, LeaderboardController, OptionsController`
- `ButtonPlaneLogic —P→ PlaneSelected`; `LoadingWaveController —(UnityEvent)→ ButtonPlaneLogic.OnButtonClicked`
- `PlaneConfigurationSpawner —hereda→ AnchorPrefabSpawner (MRUK)`
- `SceneInteractionManager —contiene→ List<LevelConfig>`; `—usa→ LeavesSpawner, DiseaseSelectionSystem, DiseaseCatalog`
- `LeavesSpawner —usa→ LeafSpawnPlan, DiseaseCatalog`
- `SurfaceGroundController —E→ FlowStateChanged, SessionStartRequested, ReturnToMenuRequested`; `—usa→ GroundMeshBuilder, SceneInteractionManager`
- `EndSessionController —P→ ReturnToMenuRequested` → `GameFlowController —E→`
- `GameEventBus —define→ FlowState`

### 2.2 Diagnóstico / Hoja
- `Leaf —contiene→ List<DiseaseSpot>`; `DiseaseSpot —ref→ DiseaseDefinition`, `markerObject (GameObject UIDocument)`
- `Leaf —usa→ BurnLeafRenderer, LeafWindController, PointableUnityEventWrapper`; `Leaf —usa→ GrabbableLeafListener.SetActiveSelection`
- `LeafPhysicsController —usa→ Rigidbody, Grabbable (Meta)`
- `GrabbableLeafListener —evento→ SelectionUpdated, SelectionCleared`
- `DiseaseSelectionSystem —usa→ DiseaseSelectionView, BodyLeashedPanel, GrabbableLeafListener, DiseaseCatalog, DiagnosisEvaluator (RiceXR.Core), Leaf.BurnAndDisable`
- `DiseaseSelectionSystem —E→ LevelStarted, ReturningToMenu`; `—P→ DiagnosisAttemptEvaluated, PlantSelected, AllPlantsSelected`
- `DiseaseSelectionView —contiene→ DiagnosisOptionView (prefab)`; `DiseaseSelectionView —evento→ DiseaseChosen/SeverityChosen/BackRequested/ConfirmRequested`
- `DiseaseCatalog —contiene→ List<DiseaseDefinition>`; `DiseaseDefinition —contiene→ PanelDiseaseData, List<DiseaseSeverity>`; `PanelDiseaseData —contiene→ DiseaseIntroContent`; `DiseaseIntroContent —contiene→ DiseaseIntroRow[]`
- `DiseaseDefinition, DiseaseCatalog, NarrationLineLibrary —hereda→ ScriptableObject`
- `DiseaseSpotDrawer —hereda→ PropertyDrawer`, aplica a `DiseaseSpot`
- `DiagnosisEvaluator —contiene→ Spot (struct)`; `LeafSeverity` lo usan `RiceXRMigration`, `DiseaseModelMigration`

### 2.3 UI
- `DiseaseIntroStepPanel —hereda→ PlayerFacingMessagePanel`; `PlayerFacingMessagePanel —requiere→ UIDocument, BillboardUI`
- `PlayerFacingMessagePanel, UIMessagesController —usa→ GuidancePanelPlacer —usa→ GuidancePlacement (Core), SceneInteractionManager`
- `UIGameListener —usa→ UIMessagesController, PlantDiseasePanelController, DiseaseIntroController, TutorialPanelController`; `—E→ LevelStarted, LevelCompleted, AllLevelsCompleted, PlantSelected, AllPlantsSelected, DiseaseAnalysisCompleted`; `—P→ DiseaseAnalysisCompleted`
- `DiseaseIntroController —contiene→ DiseaseIntroStepPanel ×3 (cover/info/severity)`; `—P→ DiseaseIntroPanelShown, DiseaseIntroContinued`
- `PlantDiseasePanelController —usa→ DiseaseSeverityReferences`
- `TutorialPanelController —contiene→ PlayerFacingMessagePanel, List<TutorialMessage>`; `—usa→ DiseaseSelectionSystem.SetPanelAvailability, Leaf, GrabbableLeafListener`; `—P→ TutorialStarted, TutorialCompleted`; `—E→ PlantSelected, AllPlantsSelected`
- `SessionIntroController —contiene→ List<SessionIntroStep>`; `—P→ SessionIntroPanelShown`
- `LevelIntroController —contiene→ List<MiniGuideRule>`
- `OptionsController —usa→ GameOptions, NarrationReproductor, DiseaseSelectionSystem, HandAnchoredPanel`; `—P→ ReturnToMenuRequested`
- `InGameOptionsOpener —usa→ OptionsController, GrabbableLeafListener, GameFlowController.CurrentState`; `—E→ ReturnToMenuRequested, AllLevelsCompleted`
- `PokeButtonFeedback —lee→ PokeInteractable`; `PokeFrontSideFilter —implementa→ IGameObjectFilter`
- `LoadingWaveController —hereda→ MonoBehaviour` (nombre de archivo `WaveBorderController.cs`)

### 2.4 Sesión / Narración
- `SessionMetricsTracker —E→ LevelStarted, DiagnosisAttemptEvaluated, LevelCompleted`; `—contiene→ SessionResult —contiene→ List<LevelMetrics> —contiene→ List<LevelAttempt>`
- `EndSessionController —usa→ SessionMetricsTracker.EndSession, SessionDataSaver.SaveSession, LeaderboardController.Populate`
- `SessionDataSaver —usa→ SessionResult (wrapper privado SessionsFile {sessions})`; `LeaderboardController —usa→ SessionDataSaver.LoadAllSessions`
- `GameNarrationController —usa→ NarrationReproductor, NarrationLineLibrary, TutorialPanelController (eventos C#)`; `—E→` (ver §1.10)
- `NarrationReproductor —usa→ GameOptions` (voces/pitch)
- Eventos sin suscriptor en código: `SessionIntroStarted`, `SessionEnded`. Suscriptores con handler vacío: `LevelIntroCompleted`, `TutorialCompleted` (en `GameFlowController`).

---

## 3. Máquina de estados (`GameFlowController`)

`FlowState` (`S/Flow/GameEventBus.cs:4`): `None=0, Idle=1, WaitingForPlaneSelection=2, DisablingPlanes=3, LevelIntro=4, Tutorial=5, LevelStarting=6, WaitingForDiseaseAnalysis=7, LevelPlaying=8, WaitingForLevelCompletion=9, LevelTransition=10, AllLevelsCompleted=11, SessionEnding=12, SessionIntro=13`.

`TransitionTo` no hace nada si el estado es el mismo; loguea `[GameFlow] FlowState X -> Y (razón)` y publica `FlowStateChanged`.

| # | Desde → Hasta | Razón (log) | Disparador / condición | Línea |
|---|---|---|---|---|
| 1 | None → Idle | `Awake` | Arranque | 64 |
| 2 | Idle/None → SessionIntro | `ShowSessionIntro` | `SessionStartRequested` y `runSessionIntro && sessionIntroController != null && !GameOptions.SkipIntro`. Ignorado si el estado no es Idle/None | 131 |
| 3 | Idle (sin intro) o SessionIntro (callback) → WaitingForPlaneSelection | `SessionStartRequested` | `ContinueAfterSessionIntro` con plano NO reutilizado; luego `planeSpawner.SpawnForRoom(room)` | 165 |
| 3b | Idle o SessionIntro → (LevelIntro \| Tutorial \| LevelStarting) | ver 5–7 | Plano reutilizado (`skipPlaneSelection && HasSelectedPlane`): `BeginPostPlaneFlow` directo, **sin pasar por DisablingPlanes** | 150 |
| 4 | WaitingForPlaneSelection → DisablingPlanes | `PlaneSelected` | `PlaneSelected` (descartado en cualquier otro estado). Anima planos (`DOScale`→0, `Ease.InBack`, `scaleDuration`=0.5) y publica `PlanesHidden` | 194 |
| 5 | DisablingPlanes → LevelIntro (también desde LevelTransition en niveles siguientes) | `ShowLevelIntro` | `PlanesHidden` (solo en DisablingPlanes) → `StartCurrentLevelFlow` con `runLevelIntro` y `levelIntroController`. Si no, salta a 6/7 sin pasar por LevelIntro | 339 |
| 6 | LevelIntro → Tutorial | `StartTutorial` | Callback de `ShowIntro`; nivel == `tutorialLevelIndex` y `!SkipTutorial`; llama `tutorialPanelController.ShowAndStart()` | 364 |
| 7 | LevelIntro → LevelStarting | `StartCurrentLevelGameplay` | Resto de casos (nivel normal o tutorial omitido); publica `LevelStarted` | 370 |
| 8 | LevelStarting → WaitingForDiseaseAnalysis | `AwaitDiseaseAnalysis` | `levelIndex != tutorialLevelIndex` (incluye el nivel final); arma `_waitingAnalysisToSpawnLevel` | 377 |
| 9 | LevelStarting → LevelPlaying | `SpawnedLevel` | Nivel == tutorial y tutorial omitido (caso límite); spawn directo, publica `LevelSpawned` | 382 |
| 10 | Tutorial → LevelStarting → LevelPlaying | `StartCurrentLevelGameplay`, `SpawnedLevel` | `TutorialStarted` (solo si estado == Tutorial): `StartCurrentLevelGameplay` (spawn del nivel tutorial) | 395, 399 |
| 11 | WaitingForDiseaseAnalysis → LevelPlaying | `AnalysisCompleteSpawn` | `DiseaseAnalysisCompleted` con `_waitingAnalysisToSpawnLevel`; `SpawnCurrentLevel` + `LevelSpawned` | 259 |
| 12 | (cualquiera, normalmente LevelPlaying) → WaitingForLevelCompletion | `AllPlantsSelected` | `AllPlantsSelected` (sin guarda de estado); arma `_waitingForAllPlants` | 246 |
| 13 | WaitingForLevelCompletion → LevelTransition | `LevelTransition` | `DiseaseAnalysisCompleted` con `_waitingForAllPlants` (lo publica `UIGameListener` tras `congratsDuration`=3 s); inicia corrutina con `levelTransitionDelay`=1.1 s | 268 |
| 14 | LevelTransition → LevelIntro/LevelStarting/Tutorial | (ver 5–7) | Tras `CompleteLevelAndAdvance`: `LevelCompleted`, `DespawnCurrentLevel` (encoge y destruye), `AdvanceLevelIndex`; si `newIdx < total` → `StartCurrentLevelFlow` | 430 |
| 15 | LevelTransition → AllLevelsCompleted | `AllLevelsCompleted` | `newIdx >= total`; publica `AllLevelsCompleted` **antes** de la transición y oculta el selector | 426 |
| 16 | (cualquiera) → Idle | `ReturnToMenu` | `ReturnToMenuRequested` (sin guarda): `PrepareForNextSession(0, preservePlane)`, resetea intro de sesión, oculta tutorial | 286 |

Estados declarados sin transición de entrada: `None` (solo valor inicial) y `SessionEnding` (nunca se asigna; solo lo consulta `InGameOptionsOpener`). La presentación de la enfermedad ocurre dentro de `WaitingForDiseaseAnalysis` (sin estado propio).

---

## 4. Mapa de navegación del usuario

Orden normal (todas las rutas de pantalla son paneles en mundo salvo que se indique):

| # | Pantalla / panel | Cuándo | Controlador | UI fuente | Avanza por |
|---|---|---|---|---|---|
| 1 | Menú principal: título, leaderboard, **Opciones**, **Iniciar**, **Iniciar (Omitir selección de planos)** (solo si hay plano guardado) | Al abrir y al volver | `MainMenuController`, `LeaderboardController`, `OptionsController` | `Prefabs/UI/MainMenu/MainMenuUI.prefab` (uGUI), `RowPrefab`, `EmptyLeaderboard` (sin referencias, ver manual técnico) | Botón |
| 2 | Panel Opciones (menú) | Opciones | `OptionsController` (contexto MainMenu) | `Prefabs/UI/MainMenu/Options.prefab` | Toggles: *Omitir intro*, *Omitir tutorial*, *Desactivar voces*; slider *Velocidad de voz* (0.5–3) |
| 3 | **Introducción de sesión** (4 paneles; omitible con `SkipIntro`): Welcome 8 s, Content 8 s, Steps 12 s, Ready 12 s + botón "¡Estoy listo/a!" (`waitForPlayer`) | Tras Iniciar, antes del plano | `SessionIntroController` | `UI/SessionIntro/IntroWelcome|IntroContent|IntroSteps|IntroReady|IntroReadyButton.uxml`, `SessionIntro.uss` | Temporizador; último panel por botón (`readyTimeout`=0, sin tope) |
| 4 | **Selección de plano**: planos azules MRUK con olas y texto "Mantén tu mano encima para seleccionar" | `WaitingForPlaneSelection` | `PlaneConfigurationSpawner`, `LoadingWaveController`, `ButtonPlaneLogic`, `PlayerProximityDetector` | `Prefabs/World/PlanePrefab.prefab`, `UI/PlaneSpawn/WaveBorder.uxml`, `PutHandOnPlane.uxml` | **Poke mantenido** hasta completar la barra (3 s, `loadDuration` override); soltar la reinicia |
| 5 | Planos se encogen y se despliega la isla de terreno | `DisablingPlanes` / al iniciar con "omitir plano" | `GameFlowController`, `SurfaceGroundController` | `Prefabs/World/SurfaceGround.prefab` | Automático |
| 6 | **Intro de nivel**: (a) miniguía (Tutorial / Siguiente nivel / Último nivel, `miniGuideDuration` escena=3 s) y (b) panel "Niveles" con indicadores 1–4 y botón continuar | Al empezar cada nivel | `LevelIntroController` | `UI/Tutorial/IntroPanel.uxml`, `MsgTutorialStart.uxml`, `UI/Messages/MsgNextLevel.uxml`, `MsgFinalLevel.uxml`, `ButtonContinue.uxml` | Botón (auto-avance en escena a los 60 s) |
| 7 | **Tutorial** (nivel 0; omitible con `SkipTutorial`): mensajes únicos frente al jugador: Toma una hoja → Obsérvala → Los síntomas aparecen → Diagnostica → ¡Correcto! Sigue así (+ "Hojas por diagnosticar: N") | `Tutorial` / `LevelPlaying` | `TutorialPanelController` + `PlayerFacingMessagePanel` | `UI/Tutorial/TutorialMessage.uxml/.uss` | Acciones del jugador; `observeToDiagnoseDelay`=8 s y `hintToDiagnoseDelay`=20 s (valores de escena; código 3/3). Selector bloqueado salvo en diagnosticar/práctica libre |
| 8 | **Presentación de la enfermedad** (niveles 1–2): portada → qué es → cuánto avanzó; cada uno con "Continuar"; luego queda la **ficha de consulta** | `WaitingForDiseaseAnalysis` | `DiseaseIntroController`, `DiseaseIntroStepPanel` ×3, `PlantDiseasePanelController` | `UI/DiseaseIntro/DiseaseIntroCover|Info|Severity.uxml`, `DiseaseIntroContinueButton.uxml`, `PlantDiseasePanel.uxml`, `DiseaseIntro.uss` | Botón Continuar; ficha permanece todo el nivel |
| 9 | Nivel final: sin ficha ni pistas; se publica `DiseaseAnalysisCompleted` tras `congratsDuration` (3 s) para hacer crecer las hojas | `WaitingForDiseaseAnalysis` | `UIGameListener.DelayedFinalLevelFlow` | — | Automático |
| 10 | **Jugar**: agarrar hoja (pellizco/mano o agarre de mando) → aparece selector de diagnóstico (paso 1 enfermedad, paso 2 severidad, Confirmar / Regresar / Cambiar enfermedad) | `LevelPlaying` | `DiseaseSelectionSystem`, `DiseaseSelectionView`, `BodyLeashedPanel` | `Prefabs/UI/DiseaseSeveritySelectorUI.prefab` | Confirmar |
| 11 | Feedback: ✓ "¡Correcto!" / "Incorrecto" (3 s) + sonido; acierto quema la hoja; **contador de progreso** "N de M plantas" (no en tutorial) | Tras Confirmar | `DiseaseSelectionSystem` (UIDocuments `msg-correct`/`msg-incorrect`), `UIMessagesController` | `UI/Messages/MsgCorrect|MsgIncorrect|MsgProgress.uxml` | Automático |
| 12 | Felicitación "¡Excelente trabajo!" (3 s) → hojas se encogen → siguiente nivel | `WaitingForLevelCompletion` → `LevelTransition` | `UIMessagesController.ShowCongrats`, `GameFlowController` | `UI/Messages/MsgCongrats.uxml` | Automático |
| 13 | **Fin de sesión**: métricas (tiempo total, fallos, tiempo promedio, niveles), campo de apodo (teclado Quest), botón Guardar | `AllLevelsCompleted` | `EndSessionController` | `Prefabs/UI/FinalMenu/EndSessionUI.prefab` | Guardar → "¡Guardado!" (1.2 s) → menú; fallo → "Error al guardar" y reintento |
| 14 | Vuelve el menú con leaderboard actualizado | Tras guardar | `EndSessionController.ShowMainMenu` → `LeaderboardController.Populate()` | — | — |

Rutas alternativas:
- **Omitir intro** (`GameOptions.SkipIntro`): Iniciar → (3 omitido) → 4. Aplica a ambos botones de inicio.
- **Omitir tutorial** (`SkipTutorial`): `startingLevelIndex = tutorialLevelIndex + 1` (=1); la sesión empieza en Pyricularia y el tutorial no cuenta en las métricas.
- **Omitir selección de plano**: botón 2 de inicio visible solo con `HasSelectedPlane`; salta 4 y 5 (el terreno se redespliega por `SessionStartRequested`) y va directo al intro de nivel.
- **Opciones en partida**: gesto de palma izquierda ≥1 s o ☰ izquierdo (`InGameOptionsOpener`) → `OptionsController.OpenInGame()` (panel anclado a la mano; suspende selector y narración; al cerrar restaura `PanelAvailable` previo). Bloqueado con hoja agarrada, en Idle/AllLevelsCompleted. Tecla **O** en editor.
- **Volver al menú a media partida**: botón "Regresar al menú" (Options.prefab) → `ReturnToMenuRequested` → `Idle`; se conserva el plano y se retrae el terreno; **no se guarda la sesión**. No hay pausa ni salida de la app (`Application.Quit` no aparece).
- **Hoja sana**: se puede agarrar, no suma.

---

## 5. Modelo de datos persistido

### 5.1 `SessionResult` (`S/Session/SessionMetricsTracker.cs`)

JSON con `JsonUtility` (pretty print, UTF-8). Archivo: `Application.persistentDataPath/sessions.json`, estructura `{ "sessions": [ SessionResult, ... ] }`, se **añade** en cada guardado. Ruta en Quest: `/sdcard/Android/data/<applicationIdentifier>/files/` con id `com.UnityTechnologies.com.unity.template.urpblank` (derivado; **NO VERIFICADO** en dispositivo).

| Tipo | Campo | Tipo C# | Significado |
|---|---|---|---|
| `SessionResult` | `nickname` | string | Apodo; `"Anonimo"` si se deja vacío |
| | `dateTime` | string | `DateTime.Now` formato `yyyy-MM-dd HH:mm:ss` al crear el resultado (al mostrar el panel final) |
| | `totalTimeSeconds` | float | `Time.unscaledTime` desde `StartSession()` (primer `StartSessionMetricsIfNeeded`, justo tras terminar la primera intro de nivel) hasta `EndSession()` (panel final) |
| | `totalLevels` | int | Nº de niveles **completados** registrados (`_levelMetrics.Count`); incluye el tutorial si se jugó |
| | `totalFailures` | int | Suma de `failCount` |
| | `averageTimePerLevel` | float | Suma de `timeToComplete` / nº de niveles |
| | `levels` | List<LevelMetrics> | Detalle por nivel |
| `LevelMetrics` | `levelIndex` | int | Índice base 0 (0 = tutorial) |
| | `timeToComplete` | float | s desde `LevelStarted` hasta `LevelCompleted` (incluye presentación de la enfermedad, felicitación y retardo de 1.1 s) |
| | `failCount` | int | Intentos incorrectos del nivel |
| | `attempts` | List<LevelAttempt> | Todos los intentos evaluados |
| `LevelAttempt` | `selectedDisease` | string | **`DiseaseDefinition.id`** (p. ej. `pyricularia-oryzae`, `rhynchosporium-oryzae`), no el nombre visible |
| | `selectedSeverity` | int | Severidad elegida (1–9) |
| | `wasCorrect` | bool | Resultado |

Reglas de registro: solo se cuentan intentos con sesión activa y nivel activo; el selector no publica intento para hojas ya resueltas en el nivel.

`sessions.csv` (mismo directorio, se reescribe completo en cada guardado): cabecera `nickname,dateTime,totalTimeSeconds,totalLevels,totalFailures,averageTimePerLevel`; tiempos con 2 decimales, cultura invariante; **sin** detalle por nivel ni intentos. Extracción: `adb pull`.

### 5.2 `GameOptions` (`PlayerPrefs`, prefijo `Hojas.Options.` conservado a propósito)

| Clave | Tipo | Defecto | Propiedad |
|---|---|---|---|
| `Hojas.Options.SkipIntro` | int 0/1 | 0 | `SkipIntro` |
| `Hojas.Options.SkipTutorial` | int 0/1 | 0 | `SkipTutorial` |
| `Hojas.Options.VoicesEnabled` | int 0/1 | 1 | `VoicesEnabled` (el toggle UI "Desactivar voces" guarda el inverso) |
| `Hojas.Options.VoicePitch` | float | 1.0, acotado 0.5–3 | `VoicePitch` |

### 5.3 Modelo de autoría

`DiseaseCatalog` (`ScriptableObjects/Diseases/CatalogoEnfermedades.asset`): `diseases: List<DiseaseDefinition>` (hoy: Pyricularia, Rynchosporium). `IsValid`: no vacío, sin nulos, cada enfermedad válida, ids únicos.

`DiseaseDefinition : ScriptableObject`:

| Campo | Tipo | Notas |
|---|---|---|
| `id` | string | Estable; es lo que se evalúa y se guarda en métricas. Pyricularia=`pyricularia-oryzae`, Rynchosporium=`rhynchosporium-oryzae` |
| `data` | `PanelDiseaseData` | Ver abajo |
| `severities` | `List<DiseaseSeverity>` | Lista manual; valores 1–9 sin duplicados. Pyricularia: 1–9. Rynchosporium: 1,3,5,7,9 |

`PanelDiseaseData`: `title`, `scientificName`, `category`, `description`, `severityEvolutionImage` (Texture2D; **vacío** en ambos assets, el bloque se oculta), `images[]` (carrusel), `intro` (`DiseaseIntroContent`).
`DiseaseSeverity`: `value` (`[Range(1,9)]`), `label` (opcional), `referenceImage` (opcional; solo se muestran 1,3,5,7,9).
`DiseaseIntroContent`: `coverTagline`, `coverImage`, `coverNarrationLineId`, `infoHeadline`, `infoBody`, `infoRows[]` (`DiseaseIntroRow{title,detail}`), `infoImage`, `infoNarrationLineId`, `severityHeadline`, `severityBody`, `severityRows[]`, `severityNarrationLineId`. `HasContent` decide si se muestran los 3 paneles.
`DiseaseSpot` (en `Leaf.diseaseSpots`): `disease` (DiseaseDefinition), `severity` (int; `-1` = cualquier severidad **disponible**; el inspector ofrece solo valores del modelo), `markerObject` (GameObject con UIDocument ya posicionado). Hoja sana = lista vacía; severidad de nombre `0` no es respuesta.
Evaluación: `DiseaseSelectionSystem.OnSubmit` → `DiagnosisEvaluator.MatchesAvailable(Spot(spot.disease.id, spot.severity), _disease.id, _severity, MarginOfError, _disease.AvailableSeverities)` sobre todas las manchas. `MarginOfError` serializado = **0** (`DiseaseSeveritySelectorUI.prefab:1865`) → coincidencia exacta.

---

## 6. Desfase de los manuales existentes

Rango `7dc740b` (2026-09-14) .. `a29d51c` HEAD: 11 commits (2026-10-01 a 2026-11-03), 29 archivos, +2053 −274 (incluye `Main.unity` +736). `docs/` está sin trackear (`git status`), así que no hay diff de los propios manuales.

Commits:
```
bc40051 chore: Definir mejores distancias de los paneles al usuario
6a1e74b fix(interaction): bloquear pokes desde atras y acercar el selector de diagnostico
3d015d9 feat(core): calcular posicion de paneles de guia fuera del volumen de juego
c72be53 feat(ui): feedback de poke en botones y paneles de guia fuera del area de las hojas
ead961e fix(tutorial): aclarar mensaje de practica libre y evitar superposicion con el progreso
81fba89 feat(leaves): encoger las hojas antes de destruir el nivel
c456e61 style(disease-intro): reorganizar panel de informacion en tarjetas con texto breve
c41bd44 fix(disease-panel): mostrar la imagen de severidad a tamano legible en la ficha
b0b31f6 style(disease-intro): compactar tarjetas y acortar descripciones de la ficha
d529d73 fix: Solucionar de introduccion al nivel que tenian desbordado el contenido
a29d51c Merge ... ReformDiseaseSelectionSystem
```

Cambios de código/datos relevantes: nuevos `Core/GuidancePlacement.cs`, `UI/Common/GuidancePanelPlacer.cs`, `PokeButtonFeedback.cs`, `PokeFrontSideFilter.cs`, `Tests/GuidancePlacementTests.cs`; `SceneInteractionManager.DestroyCurrentLevel` → `DespawnCurrentLevel` (corrutina) + `LeavesSpawner.ShrinkOut`; `GameFlowController.CompleteLevelAndAdvance` ahora `IEnumerator`; `BodyLeashedPanel` offset y `tiltAngle`; `PlayerFacingMessagePanel`/`UIMessagesController` con `avoidPlayVolume`/`leafHeight`/`volumeMargin`; `UIGameListener` ya no muestra contador en tutorial; `TutorialPanelController` mensaje 5 con `{0}`; `PlantDiseasePanelController` sin "Severidades disponibles", con `severity-caption`; assets de enfermedad con textos acortados; `DiseaseSeveritySelectorUI.prefab` (`_enterHoverNormal` 0.03→0.06, `_exitHoverNormal` 0.03→0.12, filtro frontal, offset); `Main.unity`; UXML/USS de DiseaseIntro y `RiceXRUI.uss`.

### 6.1 `docs/MANUAL_DE_USUARIO.md`

| Sección | Problema | Evidencia |
|---|---|---|
| Cabecera / verificación | Todo el manual se verificó contra `7dc740b`; 11 commits posteriores cambian UI e interacción | `git log 7dc740b..HEAD` |
| "Seleccionar la superficie" (paso 2) — **error previo al rango** | Dice "Toca con el dedo". El código exige **mantener el poke** hasta llenar la barra (≈3 s) y soltar la reinicia | `LoadingWaveController.StartLoading/ResetLoading`, `PlanePrefab.prefab` (`loadDuration: 3`, `OnLoadComplete → ButtonPlaneLogic.OnButtonClicked`), `UI/PlaneSpawn/PutHandOnPlane.uxml` ("Mantén tu mano encima para seleccionar") |
| "El tutorial guiado" (tabla) | Fila 5 "¡Bien hecho! / Diagnostica otra hoja por tu cuenta" ahora es "¡Correcto! Sigue así" + "Hojas por diagnosticar: N". Fila 2 ahora "Gírala y busca las manchas de la enfermedad." y fila 4 "Elige la enfermedad y la severidad en el menú, y confirma." | `Main.unity:6140-6153`, commit `ead961e` |
| "El tutorial guiado" (tiempos) | No indica tiempos; si se añaden: escena fija observar→pista 8 s y pista→diagnosticar 20 s (el código y AGENTS dicen 3 s) | `Main.unity:6155-6156` |
| "Aciertos, errores y feedback" | "El contador de progreso indica cuántas hojas llevas": en el **tutorial ya no hay contador** (lo reemplaza el texto del mensaje). En niveles de aprendizaje aparece "0 de N" tras la presentación; en el final aparece tras el primer acierto | `UIGameListener.HandleLevelStarted/HandlePlantSelected`, diff `ead961e` |
| "La ficha de consulta" y "La escala de severidad" | Dice que incluye el texto "Severidades disponibles" con la lista completa: **eliminado** de la descripción. Hoy hay rótulo "Avance de la enfermedad" (solo si hay imagen/referencias) y referencias 1,3,5,7,9. Descripciones recortadas en ambos assets | `PlantDiseasePanelController` (`_diseaseDescription.text = data.description`), `PlantDiseasePanel.uxml`, assets `Pyricularia.asset`, `Rynchosporium.asset` |
| "Completar nivel y sesión" / "Recorrido" | Falta describir: (a) la **intro de nivel** (miniguía + panel "Niveles" + Continuar) y (b) los **3 paneles de presentación de la enfermedad** con "Continuar" antes de la ficha; el recorrido salta del tutorial a "diagnosticar con la ficha". Al completar un nivel las hojas **se encogen** antes de desaparecer (nuevo) | `LevelIntroController`, `DiseaseIntroController`, `SceneInteractionManager.DespawnCurrentLevel`, `LeavesSpawner.ShrinkOut` |
| "Cómo interactuar" | Faltan: los botones tienen realce de hover/pulsado (`PokeButtonFeedback`); un poke que llega **por detrás** de un panel ya no se acepta (`PokeFrontSideFilter`); el selector de diagnóstico está más cerca y con inclinación (0.25, −0.25, 0.42 m, 20°) | commits `6a1e74b`, `c72be53`, `BodyLeashedPanel` |
| Paneles de guía (progreso, mensajes) | Hoy se reubican fuera del volumen de las hojas (detrás/encima) con plano seleccionado; el manual dice "frente a la cabeza" sin matiz | `GuidancePlacement`, `GuidancePanelPlacer`, commit `3d015d9` |
| "Opciones" (tabla) | Etiqueta real del botón: **"Regresar al menú"** (el manual alterna con «Volver al menú»). Etiquetas reales: *Omitir intro*, *Omitir tutorial*, *Desactivar voces*, *Velocidad de voz* | `Options.prefab` |
| "Escaldado" | Texto de la introducción dice "Reconoce la **escaldadura** del arroz" mientras el título es "Escaldado del arroz"; el manual usa "Escaldado" | `Rynchosporium.asset` (`infoHeadline`) |
| Figuras `09-ficha-consulta.png` y similares | Las capturas de ficha/introducción de enfermedad probablemente ya no coinciden (UXML en tarjetas) | commits `c456e61`, `b0b31f6`, `d529d73`; **NO VERIFICADO** visualmente |

Verificado sin cambio (siguen correctos): introducción 8/8/12/12 s; cuatro niveles con 2/3/3/3 hojas requeridas (`Main.unity:7631-7640`); `"Anonimo"`, "¡Guardado!", "Error al guardar"; leaderboard ascendente por tiempo; opciones y claves; ☰ izquierdo y gesto 1 s; solo `Main.unity` en build; hand-tracking LOW vs config.

### 6.2 `docs/MANUAL_TECNICO.md`

| Sección | Problema | Evidencia |
|---|---|---|
| Cabecera "Verificado contra HEAD 7dc740b" | Desactualizado: HEAD = `a29d51c`; `Main.unity` cambió +736 líneas (valores de escena citados pueden variar) | git |
| "Flujos exactos → Diagnóstico y avance" | Dice `CompleteLevelAndAdvance: ... DestroyCurrentLevel`. Ahora es `yield return DespawnCurrentLevel()` (encoge hojas `shrinkDuration` 0.45 s + `shrinkStagger` ≤0.4 s y destruye) | `GameFlowController.cs:414-417`, `SceneInteractionManager.cs:90-104` |
| Diagrama `stateDiagram` — **error previo al rango** | `SessionIntro --> DisablingPlanes: con plano reutilizado` es falso: con plano reutilizado se va a `BeginPostPlaneFlow` (→ LevelIntro / Tutorial / LevelStarting). Falta `Idle --> LevelIntro` (reutilizado, sin intro). `Tutorial --> LevelPlaying` omite el paso intermedio `LevelStarting`. `LevelStarting --> LevelPlaying` ocurre en el tutorial omitido (caso límite) | `GameFlowController.cs:148-158, 395-400` |
| Tutorial (flujo) | "OBSERVE_LEAF (3s) → REVEAL_HINT (3s)": son los defaults de código; la escena fija 8 s y 20 s | `Main.unity:6155-6156` |
| "UI Toolkit world-space" | No documenta `avoidPlayVolume` / `leafHeight` (0.9) / `volumeMargin` (0.15) (5 sitios en escena) ni `GuidancePlacement`. Medidas de paneles (393×226.9 px, escala 0.24, etc.): **NO VERIFICADO** tras los cambios de escena | `PlayerFacingMessagePanel`, `UIMessagesController`, `Main.unity` |
| "Mapa de archivos fuente" | Faltan `Core/GuidancePlacement.cs`, `UI/Common/GuidancePanelPlacer.cs`, `UI/Common/PokeButtonFeedback.cs`, `UI/Common/PokeFrontSideFilter.cs`. Fila `BodyLeashedPanel`: añadir `tiltAngle` y nuevo `bodyOffset` | git diff |
| "Tests" | Falta `GuidancePlacementTests.cs`. `DiagnosisFlowTests` contiene 2 `[UnityTest]` (el segundo prueba `BodyLeashedPanel`) | `Tests/EditMode` |
| "Escena: raíces" | Sigue siendo 16 raíces (comprobado). Faltan en inventario: 3×`PokeButtonFeedback`, 3×`PokeFrontSideFilter` en escena + 1 en el prefab del selector (`_interactorFilters`); `_enterHoverNormal`/`_exitHoverNormal` del selector cambiados | `Main.unity`, `DiseaseSeveritySelectorUI.prefab` |
| Gotcha "Mesh de `3Pyri.prefab` se llama `Pyricularia4`" | Contradice el diseño: `DiseaseModelMigration.SeverityOf` y `Validate` lanzan excepción si el mesh no parsea (`nombre de mesh inválido`), y `DiseaseModelTests` rechaza `Pyricularia3`. No se pudo resolver el nombre del sub-asset mesh sin abrir Unity: **NO VERIFICADO** | `DiseaseModelMigration.cs:112-136`, `DiseaseModelTests.cs:20-26` |
| "Pipeline de contenido" (paso 4) | Dice "Configurar `Leaf.diseaseSpots`" a mano: ya lo hace `RiceXRMigration` vía `DiseaseModelMigration.AssignDiagnosis` (severidad = prefijo del mesh, marcador = hijo `Marker` de la plantilla) | `RiceXRMigration.cs` paso 4 de `MigratePrefab` |
| Datos de enfermedad | Textos de `description`, `infoBody`, `detail` de ambos assets se acortaron; cualquier cita literal queda obsoleta | git diff de assets |

Sigue vigente (re-verificado): `MarginOfError`=0; `severityEvolutionImage` vacío en ambos assets; `DiseaseSeverityReferences` solo 1/3/5/7/9; texto fijo "Escala de referencia: 1, 3, 5, 7 y 9."; `SessionEnding` sin transición; `showMarkers` 0 y marcadores solo en tutorial; identidad Android de plantilla; 54 mp3; build solo `Main.unity`.

### 6.3 Contradicciones de `AGENTS.md` con el código (útil para redactores)

- `SceneInteractionManager`: "`DestroyCurrentLevel()`" → ahora `DespawnCurrentLevel()` (corrutina).
- `DiseaseSelectionSystem`: "Correcto → marcadores visibles + … + BurnAndDisable"; el código **no** revela marcadores al acertar: `BurnAndDisable` los oculta; `PlantSelected(true)` se publica **al terminar el feedback** (3 s), no al instante.
- Duración de intro de sesión "6/8/9 s" (flujo §6) → escena 8/8/12/12.
- Selección de plano descrita como toque → poke mantenido ≈3 s.
- Tutorial "OBSERVE (3 s) / REVEAL (3 s)" → escena 8 s / 20 s.
- §7 "Cómo agregar una hoja": mapeo `PrefabN|{hoja}|{hoja}.ext` es en realidad `nombrePrefab|nombreMesh(=nombre .mat)|archivoTextura`; el paso 5 "configurar `Leaf.diseaseSpots`" ya es automático.
- §7 "Cómo agregar una enfermedad": no basta una constante + `[MenuItem]`; `MigratePrefab` deduce el modelo con `prefabPath.Contains("/Pyricularia/") ? "Pyricularia" : "Rynchosporium"` y `DiseaseModelMigration` está acoplado a las dos enfermedades actuales (nombres de asset, `V2Paths`, niveles). Hay que editar ambos.
- Árbol de carpetas: faltan `GuidancePlacement`, `GuidancePanelPlacer`, `PokeButtonFeedback`, `PokeFrontSideFilter`, `DiseaseSeverityReferences`, `DiseaseIntroContent` aparece solo a medias; tabla de eventos omite `OnDiseaseIntroContinued`.

---

## 7. Pipeline de contenido de hojas

### 7.1 Qué hace `RiceXRMigration` (`S/Editor/RiceXRMigration.cs`), paso a paso

Entrada: `RunMigration(tag, fbxPath, oldFbxPath, matDir, texDir, prefabDir, mapping, templatePrefab)`; dos menús (Ryncho plantilla `1Ryncho`, Pyri plantilla `1Pyri`).

| Paso | Acción |
|---|---|
| 1 | `AssetDatabase.ImportAsset(fbx)`; fuerza en el `ModelImporter`: `isReadable=true`, sin animación/cámaras/luces, `materialImportMode=None` (reimporta si cambió) |
| 2 | Recorre `MeshFilter` del FBX; clave = nombre de GameObject **normalizado** (quita sufijo `.NNN` de 3 dígitos, elimina espacios, minúsculas). Dos nodos con la misma clave se pisan (gana el último) |
| 3 | Para cada mesh que no termina en `.base`: exige `isReadable` y `m.colors` (vertex color); **solo registra** min/max/avg de R (error en log si falta; no aborta) |
| 4 | Carga `Art/Textures/World/noise.png` (aborta si falta) |
| 5 | Por línea de mapeo `nombrePrefab|nombreMesh|texturaConExtensión`: busca el mesh de la hoja por clave y el `{hoja}.base` (opcional, solo warning); importa `texDir/textura`; crea/actualiza `matDir/{nombreMesh}.mat` (shader `Custom/BurnLeaf_VR`: `_BaseMap`, `_NoiseMap`, `_Cull=0`, `_NoiseTiling=0.3`, `_EdgeColorA` rojo, `_EdgeColorB` amarillo, `_EdgeIntensity=1.7`) y, si hay base, `{nombreMesh}_base.mat` (URP/Lit, `_Cull=0`, `_AlphaClip=1`, `_Cutoff=0.5`, `renderQueue=2450`) |
| 6 | Si `prefabDir/{nombrePrefab}.prefab` no existe: **copia la plantilla** (`1Ryncho.prefab` / `1Pyri.prefab`) y la reimporta; si falta la plantilla, error |
| 7 | `MigratePrefab`: (a) deduce enfermedad por ruta (`/Pyricularia/` o Rynchosporium) y carga el asset; (b) `LeafSeverity.TryParseMeshName(leafMesh.name)` → severidad; **lanza excepción** si el prefijo es inválido, no hay modelo, o `severity>0 && !disease.AllowsSeverity(severity)`; (c) borra los `MeshFilter` visuales activos previos (excepto dentro de `Marker`); (d) crea `{prefab}.base` como hijo de la raíz (fuera de `GrabHoja`) con rotación "de pie" y apoyada en y=0; (e) crea `{prefab}` bajo `GrabHoja/Visuals` con `MeshRenderer`, `BurnLeafRenderer` (con `albedo`), compensando el tilt de `Visuals`; (f) cablea `Leaf.burnLeafRenderer` y llama `DiseaseModelMigration.AssignDiagnosis` (severidad 0 ⇒ lista vacía, `showMarkers=false`, `ableToShowMarkers=false`; >0 ⇒ un `DiseaseSpot` con `markerObject` = hijo `Marker` y `showMarkers=false`); (g) añade `LeafWindController` en la raíz si falta; guarda el prefab |
| 8 | `AssetDatabase.SaveAssets()` |

Mapeos actuales: Ryncho 9 líneas, Pyri 17 líneas (coinciden con 9 y 17 prefabs en `v2/` y con 17 nodos `*.base` en `pyri_v2.fbx`). Constantes de ruta: `Art/Models/{pyri,ryncho}_v2.fbx`, `Art/Materials/Leaves/<Enf>`, `Art/Textures/Leaves/<Enf>`, `Prefabs/Leaves/<Enf>/v2`. Idempotente (reutiliza `.mat` y reconstruye hijos).

### 7.2 Qué debe hacer el autor a mano

**Blender** (según AGENTS §7, no verificable desde el repo): modelar `{hoja}` y `{hoja}.base` con mismo origen (~0.9 m); pintar viento en el vertex group `Group`; hornear a color attribute `Col` (canal R; el script de AGENTS); aplicar rotación y escala; nombrar con el **prefijo numérico = severidad 0–9** (el nombre del mesh debe cumplir `^(\d+)[^\d\s]`); exportar un FBX con todas las hojas y bases (ajustes: `colors_type SRGB`, `path_mode COPY`, `FBX_SCALE_UNITS`, ejes −Z/Y, `bake_space_transform False`) sobreescribiendo `Art/Models/<enf>_v2.fbx`. Las bases no llevan `Col`.

**Unity**:
1. Copiar la textura a `Art/Textures/Leaves/<Enf>/` (nombre y extensión exactos del mapeo; las bases usan alfa recortado, PNG con fondo transparente).
2. Añadir la línea al mapeo en `RiceXRMigration.cs` (`nombrePrefab|nombreMesh|textura`).
3. **Antes** de migrar, asegurar que la severidad (>0) esté habilitada en `DiseaseDefinition.severities`: si no, la migración lanza excepción (la migración nunca edita la lista).
4. Ejecutar el menú (o batch) → crea prefab desde plantilla, materiales y diagnóstico.
5. Ejecutar `Tools/RiceXR/Enfermedades/Validar configuración` (comprueba 1 spot válido con marcador, severidad = prefijo, catálogo y selector).
6. Añadir el prefab a `grassPrefabs` del prefab de nivel correspondiente (`Prefabs/Levels/*`; `DiseaseModelMigration.ConfigureLevel` regenera las colecciones de los cuatro niveles conocidos: `NEWPyriculariaTutorial`, `NEWRynchoTutorial`, `Mixto`, `TutorialGuiado`).
7. Ajustes visuales finos (posición del marcador, referencias de imagen de severidad en `DiseaseDefinition`) siguen siendo manuales.

### 7.3 Discrepancias entre documentos

| Tema | `AGENTS.md` §7 | `ENFERMEDADES.md` | Código |
|---|---|---|---|
| Formato del mapeo | `PrefabN|{hoja}|{hoja}.ext` | no lo detalla | `prefab|mesh(.mat)|textura.ext` (el nombre del mesh incluye sufijos como `(1)`, `G`) |
| Diagnóstico de la hoja | "Configurar `Leaf.diseaseSpots` (severidad según nombre, marcadores)" a mano | "La importación asigna el modelo y la severidad" | Automático (`AssignDiagnosis`); marcador debe existir en la plantilla |
| Severidad no habilitada | no lo menciona | "se informa como error" | `InvalidOperationException` que aborta el lote entero (no continúa con las demás hojas) |
| Nueva enfermedad | constantes + `[MenuItem]` | crear asset + catálogo + cablear | además hay lógica fija por nombre en `MigratePrefab` y `DiseaseModelMigration` |
| Selector de enfermedades | "el selector genera las opciones" | "pagina cuando hay más de cuatro" | Correcto: 4 por página (`DiseaseSelectionView`) |
| Hoja v2 nombre de nodos | mesh `{hoja}` y `{hoja}.base` | prefijo del mesh de la hoja | Correcto; el FBX real contiene además nodos `X.001/.002` (duplicados de Blender) que `Normalize` agrupa con la hoja; **NO VERIFICADO** cuál gana |
| Vertex color ausente | "debe existir" | — | Solo log de error; el prefab se genera igualmente (viento sin máscara) |
| Revisión de FBX viejos | `oldFbxPath` (`pyri.fbx`, `ryncho2.fbx`) | — | Parámetro recibido pero no usado en el flujo visible; **NO VERIFICADO** en `MigratePrefab` |

---

## 8. Configuración de build / proyecto

| Aspecto | Valor | Fuente |
|---|---|---|
| Unity | 6000.4.0f1 (revisión 8cf496087c8f) | `ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 17.4.0 | `Packages/manifest.json` |
| Paquetes clave | `com.meta.xr.sdk.all` 81.0.0, `com.unity.xr.openxr` 1.16.1, `com.unity.xr.management` 4.5.2, `com.unity.xr.interaction.toolkit` 3.4.0 (sin uso), `com.unity.xr.hands` 1.7.3 (sin uso), `com.unity.ugui` 2.0.0, `com.unity.test-framework` 1.6.0, `com.unity.timeline` 1.8.11 | `Packages/manifest.json` |
| Plugins | DOTween (`Assets/Plugins/Demigiant/DOTween`; define `DOTWEEN`) | `ProjectSettings.asset:841` |
| Loader XR activo | OpenXR (`OpenXRLoader.asset`, guid `9c93aa93…`, único en `m_Loaders` de ambas plataformas); feature `MetaXRFeature` habilitada (`m_enabled: 1`) | `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`, `OpenXR Package Settings.asset:147-149` |
| Input | `activeInputHandler: 1` (solo Input System nuevo) | `ProjectSettings.asset:971` |
| Android | min/target SDK 32/32; backend scripting IL2CPP (`scriptingBackend Android: 1`); arquitectura ARM64 (`AndroidTargetArchitectures: 2`); `bundleVersion` 0.1.0, `AndroidBundleVersionCode` 1 | `ProjectSettings.asset:177-179, 269, 862` |
| Identidad | `companyName DefaultCompany`, `productName riceXR`, `applicationIdentifier.Android com.UnityTechnologies.com.unity.template.urpblank` (plantilla); firma no configurada | `ProjectSettings.asset:15-16, 168` |
| Manifest | `Assets/Plugins/Android/AndroidManifest.xml`: dispositivos `quest2|questpro|quest3|quest3s`; `handtracking.frequency=LOW`; permisos `HAND_TRACKING`, `USE_ANCHOR_API`, `USE_SCENE`, `BOUNDARY_VISIBILITY`, `horizonos.permission.HEADSET_CAMERA`; feature passthrough requerida; `headtracking` requerida | archivo |
| Meta project config | `handTrackingSupport: 1` (manos y mandos), `handTrackingFrequency: 1` (el mapeo del enum a HIGH **NO VERIFICADO** aquí; los manuales lo dan como HIGH), `anchorSupport: 1`, `sceneSupport: 2`, `boundaryVisibilitySupport: 2`, `_insightPassthroughSupport: 2`, `requiresSystemKeyboard: 1` | `Assets/Oculus/OculusProjectConfig.asset` |
| Manos/mandos | `OVRManager.SimultaneousHandsAndControllersEnabled: 0` (excluyentes) | `Main.unity:7782` |
| Escenas en build | Solo `Assets/Scenes/Main.unity` (`enabled: 1`); `SampleScene`, `SeleccionarHoja`, `lanzar` deshabilitadas | `ProjectSettings/EditorBuildSettings.asset` |
| Raíces de `Main.unity` | 16 (igual que en `7dc740b`) | `SceneRoots` |
| Assemblies | `RiceXR.Core` (`noEngineReferences`, sin referencias) y `RiceXR.Tests.EditMode` (ver §1.12). El resto del código cae en `Assembly-CSharp` | `*.asmdef` |
| Ejecutar tests | Unity Test Runner (EditMode) o `Unity -runTests`; 2 tests entran en Play Mode | — |
| Valores de escena que difieren del código | `TutorialPanelController.observeToDiagnoseDelay` 8, `hintToDiagnoseDelay` 20; `LevelIntroController.introAutoAdvanceDelay` 60, `miniGuideDuration` 3; `UIGameListener.congratsDuration` 3 (código 2); `GameFlowController.levelTransitionDelay` 1.1; `PlanePrefab` `loadDuration` 3 | `Main.unity`, `PlanePrefab.prefab` |
| Niveles activos | 4: `TutorialGuiado` (2 hojas), `NEWPyriculariaTutorial` (3), `NEWRynchoTutorial` (3), `Mixto` (3) | `Main.unity:7628-7640` |

**NO VERIFICADO (resumen)**: ruta física de `persistentDataPath` en el casco; mapeo numérico del enum de frecuencia de hand tracking; nombre real de los sub-assets mesh dentro de los FBX; apariencia actual de las capturas en `docs/images/`; cobertura real de clips de narración respecto a cada ID; medidas en escena de los paneles de mensajes tras `+736` líneas de `Main.unity`; contenido de `GuidancePlacementTests.cs`; ningún test ni build se ejecutó en esta revisión (solo lectura).
