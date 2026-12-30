# Manual técnico — Rice XR

> **Audiencia:** mantenedores y desarrolladores Unity que van a trabajar sobre el repositorio sin re-descubrir la escena, los prefabs o la máquina de estados.
> **Alcance:** describe el estado actual del árbol (serializado en `Assets/Scenes/Main.unity`, prefabs y scripts), no el histórico. Cuando un valor de este documento difiere de `AGENTS.md` u otro documento, **el árbol actual manda** y la discrepancia se marca explícitamente.
> **Convención:** todas las rutas son relativas a la raíz del repositorio. "Verificado" = leído en el archivo fuente o prefab indicado; "hecho serializado" = valor presente en el YAML pero sin confirmar intención de diseño.
>
> **Verificado contra:** árbol de trabajo del 2026-10-22, con correcciones puntuales verificadas el 2026-10-23; `HEAD 7dc740b`, rama `ReformDiseaseSelectionSystem`. `Assets/Scenes/Main.unity` tenía cambios locales sin commitear en ese momento, así que los valores de escena describen el árbol de trabajo y no exactamente `7dc740b`.

Para la guía orientada al jugador, ver [MANUAL_DE_USUARIO.md](MANUAL_DE_USUARIO.md). Para decisiones de diseño ya documentadas: [AGENTS.md](../AGENTS.md), [ENFERMEDADES.md](../ENFERMEDADES.md), [REESTRUCTURA.md](../REESTRUCTURA.md) y [OPTIONS.md](OPTIONS.md).

---

## Resumen del sistema

Rice XR es una experiencia educativa de realidad mixta para Meta Quest. Sobre una superficie real detectada por **MR Utility Kit (MRUK)** el jugador agarra hojas de arroz, observa lesiones y emite un diagnóstico (enfermedad + severidad) en un panel flotante frente al jugador. Un único flujo en una única escena (`Main.unity`) encadena menú → introducción → selección de plano → tutorial → niveles de aprendizaje → nivel final → fin de sesión. No hay cargas de escena ni `Time.timeScale` manipulado.

Los ejes de diseño que conviene interiorizar antes de tocar código:

1. **Acoplamiento cero entre sistemas** vía el bus estático `GameEventBus` (`Assets/RiceXR/Scripts/Flow/GameEventBus.cs`). Nadie llama a otro sistema directamente para notificar estado.
2. **`GameFlowController` es la única fuente de verdad del estado de flujo** (`FlowState`), y solo decide transiciones; no dibuja UI ni spawnea hojas.
3. **`SceneInteractionManager` solo spawnea/destruye niveles** y cachea el transform del plano elegido.
4. **UI Toolkit dibuja; el input Meta decide.** No hay `ui:Button` ni `clicked +=`; los "botones" son `VisualElement` tocados por `PokeInteractable` + `InteractableUnityEventWrapper`.
5. **Los tiempos críticos van en corrutinas**, nunca `DOVirtual.DelayedCall` (falla en silencio en Android/IL2CPP).

---

## Configuración del proyecto

Verificado en `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json` y `ProjectSettings/ProjectSettings.asset`.

| Aspecto | Valor verificado | Notas |
|---|---|---|
| Editor Unity | `6000.4.0f1` | `ProjectVersion.txt` |
| Render pipeline | URP `17.4.0` | `com.unity.render-pipelines.universal` |
| SDK Meta | `com.meta.xr.sdk.all` `81.0.0` | interacción, MRUK, Building Blocks, audio |
| OpenXR | `1.16.1` + `com.unity.xr.management` `4.5.2` | loader OpenXR con feature Meta |
| XR Interaction Toolkit | `3.4.0` | **instalado, sin uso** (cero componentes XRI) |
| XR Hands | `1.7.3` | **instalado, sin uso** (manos vía `OVRHand` → Interaction SDK) |
| UI legacy | `com.unity.ugui` `2.0.0` | menú principal, selector de diagnóstico (uGUI) |
| UI Toolkit | incluido en Unity 6 | paneles del juego (`UIDocument`) |
| Test Framework | `1.6.0` | tests EditMode en `Assets/Tests/EditMode/` |
| DOTween | `Assets/Plugins/Demigiant/DOTween` | animaciones |
| Input | `activeInputHandler: 1` | **solo Input System nuevo**; `Input.GetKey` no funciona |

### Identidad Android (⚠️ valores de plantilla)

Verificado en `ProjectSettings/ProjectSettings.asset`:

- `companyName: DefaultCompany`
- `productName: riceXR`
- `applicationIdentifier.Android: com.UnityTechnologies.com.unity.template.urpblank`

Son valores de plantilla, **no** una identidad de distribución. No hay readiness de tienda/APK: la firma no está configurada y el id no es propio. Ver [Build y limitaciones](#build-y-limitaciones).

---

## Escena: raíces y mapa de responsabilidades

`Assets/Scenes/Main.unity` es la única escena del juego. Tiene **16 raíces**: 11 objetos con transform propio y 5 instancias de prefab (`MainMenuUI`, `DiseaseSeveritySelectorUI`, `EndSessionUI`, `SurfaceGround` y `PCM`). La siguiente tabla resume los objetos y contenedores principales; `SessionDataSaver` no es raíz, cuelga de `SessionMetricsTracker`.

| Objeto | Componentes clave | Responsabilidad |
|---|---|---|
| `[BuildingBlock] MR Utility Kit` | MRUK | escaneo de habitación, anchors y volúmenes |
| `[BuildingBlock] Camera Rig` | `OVRCameraRig` + `OVRManager` | cámara, tracking, passthrough |
| `[BuildingBlock] Passthrough` | passthrough | render del entorno real |
| `[BuildingBlock] Effect Mesh` | efecto de malla | visual de soporte |
| `Directional Light` | luz | iluminación de las hojas |
| `GameFlowController` | `GameFlowController` | máquina de estados de flujo |
| `SceneInteractionManager` | `SceneInteractionManager` | spawn/destroy de niveles, plano cacheado |
| `SessionMetricsTracker` | `SessionMetricsTracker` | métricas (singleton `DontDestroyOnLoad`) |
| `SessionDataSaver` (hijo de `SessionMetricsTracker`) | `SessionDataSaver` | persistencia JSON/CSV (singleton `DontDestroyOnLoad`) |
| `BluePlaneSpawner` | `PlaneConfigurationSpawner` | spawnea los planos azules sobre superficies MRUK |
| `GameNarrationController` | `GameNarrationController` + `NarrationReproductor` | narración por voz |
| `UIManager` | contenedor de paneles | agrupa `SessionIntroController`, `LevelIntroController`, `TutorialController`, `UIMessagesController` (GO `UIMessageController`), `DiseaseIntroController` y `PlantDiseaseController` |

Las 5 instancias de prefab en la raíz son `MainMenuUI` (menú + opciones), `DiseaseSeveritySelectorUI` (selector de diagnóstico), `EndSessionUI` (fin de sesión), `SurfaceGround` (terreno) y `PCM`; el resto de instancias de prefab cuelga de estos objetos o de los niveles.

### Cableado clave de la escena (verificado)

- `GameFlowController` resuelve sus dependencias con `FindObjectOfType` si no están asignadas (referencias a `SceneInteractionManager`, `SessionIntroController`, `LevelIntroController`, `TutorialPanelController`, `PlaneConfigurationSpawner`, `MainMenuController`).
- `SessionIntroController` declara `steps` con duraciones **8/8/12/12** segundos (el último espera al jugador) y `narrationLineId` `SESSION_INTRO_WELCOME/CONTENT/STEPS/READY`. ⚠️ Discrepa de `AGENTS.md`, que describía 6/8/9; **el valor de escena es el comportamiento actual**.
- `UIGameListener.diseaseDataPerLevel` tiene 4 entradas: `[0]=null` (tutorial), `[1]=Pyricularia`, `[2]=Rynchosporium`, `[3]=null` (nivel final). `tutorialLevelIndex: 0`, `congratsDuration: 3`.
- `PlantDiseasePanelController.carouselImages` está **serializado vacío (`[]`)** en la escena; ver la nota en [Diagnóstico: datos y evaluación](#diagnóstico-datos-y-evaluación).
- `OVRManager.SimultaneousHandsAndControllersEnabled: 0` (manos y mandos excluyentes).

---

## Niveles activos y enlace a prefabs/datos

`SceneInteractionManager.levelConfigs` (verificado en `Main.unity`) tiene **4 niveles**; `spawnParent` es el hijo `LeavesSpawnerParent`, `surfaceOffset: 0.03`.

| Índice | Prefab | `plantsRequired` | Rol | `grassCount` | `grassPrefabs.size` | `isGrassAbleToShowMarker` |
|---|---|---|---|---|---|---|
| 0 | `Prefabs/Levels/TutorialGuiado.prefab` | 2 | tutorial | 20 | 1 | 0 |
| 1 | `Prefabs/Levels/NEWPyriculariaTutorial.prefab` | 3 | Pyricularia | 40 | 16 | 1 |
| 2 | `Prefabs/Levels/NEWRynchoTutorial.prefab` | 3 | Rynchosporium | 40 | 7 | 1 |
| 3 | `Prefabs/Levels/Mixto.prefab` | 3 | final (mixto, sin ficha) | 50 | 26 | 0 |

⚠️ `isGrassAbleToShowMarker` significa **"la hoja tiene permitido mostrar marcadores"**, no que los muestre. `Prefabs/Leaves/BaseLeafDeasease.prefab` serializa `showMarkers: 0`; los 26 prefabs v2 lo dejan en 0 (18 lo serializan como override explícito y el resto lo hereda), y `Leaf.ToggleMarkers()` **no tiene llamadores**. El único código que los enciende es `TutorialPanelController.EnterAct`, en los actos `REVEAL_HINT` y `DIAGNOSE_FIRST_LEAF`, vía `SetMarkersAvailability(true)` + `SetMarkersVisibility(true)`. En la práctica los marcadores solo aparecen durante el tutorial.

Cada prefab de nivel es una **variante** del prefab base `Prefabs/Levels/SpawnLeavesBase.prefab` (se serializa como `PrefabInstance` que solo sobreescribe nombre, `grassCount`, `diseaseCatalog`, `grassPrefabs`, `isGrassAbleToShowMarker`, `totalSpawnDuration` y el transform).

### Contenido de `grassPrefabs` por nivel (verificado por GUID)

- **TutorialGuiado**: una sola hoja `3Pyri` (severidad 3).
- **NEWPyriculariaTutorial**: hojas Pyricularia de severidades 1–9 (varias variantes `(2)`/`(3)`), **sin** hoja sana `0`; declara `size = 16`.
- **NEWRynchoTutorial**: hojas Rynchosporium de severidades 1, 3, 5, 7, 9 (con variantes `(2)` de `1` y `9`), **sin** hoja sana `0`; declara `size = 7`.
- **Mixto**: 17 hojas Pyricularia + 9 hojas Rynchosporium (26 totales). Es el único nivel que incluye los prefabs de severidad `0` (hojas sanas) como distractores.

### Hechos serializados, no confirmados como bugs

1. **Rynchosporium — desajuste `grassPrefabs`:** `NEWRynchoTutorial.prefab` declara `grassPrefabs.Array.size = 7` pero serializa entradas `data[0]`…`data[8]` (9). Las entradas `data[7]` y `data[8]` (duplicados de `9Ryncho (2)` y `9Ryncho`) quedan fuera del tamaño declarado. Intención de diseño no resuelta.
2. **Pyricularia — desajuste análogo:** `NEWPyriculariaTutorial.prefab` declara `size = 16` pero serializa `data[0]`…`data[16]` (17; la extra es `9Pyri`). También sin confirmar.
3. **`carouselImages` vacío:** `PlantDiseasePanelController.carouselImages: []` en la escena, pero `Show()` lo **re-puebla en runtime** desde `DiseaseDefinition.data.images` (cada enfermedad define 4 imágenes). Es decir: el campo serializado vacío no implica carrusel vacío; ver [PlantDiseasePanelController](#ui-toolkit-world-space-y-clics).

### Prefabs de nivel retenidos (no activos)

| Prefab | Estado |
|---|---|
| `Prefabs/Levels/OLDPyriculariaTutorial.prefab` | retenido, **no** referenciado por `levelConfigs` |
| `Prefabs/Levels/OLDRynchoTutorial.prefab` | retenido, **no** referenciado por `levelConfigs` |
| `Prefabs/Levels/SpawnLeavesBase.prefab` | base/variante reutilizada por los 4 activos, no se usa como nivel directo |

---

## Spawn de hojas: quién decide cuántas y cuáles

El reparto de hojas no es aleatorio puro: hay una garantía mínima de hojas diagnosticables por nivel. La cadena completa vive en `Spawning/LeavesSpawner.cs` y `Core/LeafSpawnPlan.cs`.

1. **Filtro de elegibilidad** (`LeavesSpawner`, `SpawnRoutine`). Recorre `grassPrefabs` y descarta:
   - prefabs nulos;
   - prefabs sin ningún `Leaf` en su jerarquía;
   - prefabs que **no** son diagnosticables con el `diseaseCatalog` del nivel **y** tampoco son hojas sanas (`if (!canDiagnose && !candidate.IsHealthy) continue;`).

   El resultado son dos listas paralelas: `eligible` (prefab) y `diagnosable` (bool). Si no queda **ninguna** hoja diagnosticable, el spawner aborta con `[LeavesSpawner] El nivel no tiene hojas diagnosticables con este catálogo.`

2. **Cantidad** (`grassCount`). `ConfigureDiagnosis(required)` fija `minimumDiagnosable` al `plantsRequired` del nivel. Dentro del spawner, `grassCount = Mathf.Max(minimumDiagnosable, grassCount)` y luego `spawnCount = Mathf.Min(grassCount, spawnPositions.Count)`: nunca se generan menos hojas diagnosticables que las requeridas, y nunca más hojas que posiciones disponibles.

3. **Reparto** (`LeafSpawnPlan.Create(diagnosable, spawnCount, minimumDiagnosable, random)`). El plan es un `int[]` de índices sobre `eligible`:
   - las primeras `minimumDiagnosable` posiciones se sortean **solo entre las hojas diagnosticables** (con repetición posible);
   - el resto se sortea **entre todas las elegibles**, sanas y enfermas.

   Es decir: el nivel siempre contiene suficientes hojas diagnosticables para completarse, y las hojas sanas solo pueden aparecer como **distractores** en el relleno. `LeafSpawnPlan` es lógica pura de `RiceXR.Core` y por eso es testeable sin escena.

4. **`grassCount == -1`** (modo automático). Lo resuelve `SceneInteractionManager` **antes** de activar el spawner:

   ```csharp
   if (leafSpawner.grassCount == -1)
       leafSpawner.grassCount = Mathf.Max((int)(spawnArea.x * spawnArea.y * 0.7f), 20);
   ```

   (`Assets/RiceXR/Scripts/Flow/SceneInteractionManager.cs:165-166`). El área es `targetScale.x * targetScale.z` del plano elegido. ⚠️ El orden importa: si el `-1` llegara al spawner, su propio `Mathf.Max(minimumDiagnosable, grassCount)` lo convertiría en `minimumDiagnosable` y el nivel tendría solo las hojas requeridas. Hoy los cuatro niveles activos usan valores explícitos (20/40/40/50), así que esta ruta no se ejercita.

---

## Inventario de prefabs propios

Rutas bajo `Assets/RiceXR/Prefabs/`. "Activo" = referenciado desde `Main.unity` o desde un nivel activo; "retenido" = presente en disco pero sin referencia activa verificada.

### `Leaves/`

| Prefab | Estado |
|---|---|
| `Leaves/BaseLeafDeasease.prefab` | plantilla base de hoja (componentes `Leaf`, grab, marcadores) |
| `Leaves/Pyricularia/EJEMPLO_PREFAB.prefab` | ejemplo/referencia visual |
| `Leaves/Pyricularia/Pyricularia1..6.prefab` | v1 retenidos |
| `Leaves/Pyricularia/v2/*.prefab` (17) | **activos** (variantes del template) |
| `Leaves/Rynchosporium/Ryncho1..9.prefab` | v1 retenidos |
| `Leaves/Rynchosporium/v2/*.prefab` (9) | **activos** |

Los prefabs v2 son variantes de `BaseLeafDeasease.prefab` y sobreescriben `diseaseSpots`, `burnLeafRenderer`, `pointableWrapper` y posiciones de marcador. Las hojas sanas (`0Pyri`, `0Ryncho` y `0Ryncho (2)`) serializan `diseaseSpots.Array.size = 0`.

### `Levels/` — ver [Niveles activos](#niveles-activos-y-enlace-a-prefabsdatos).

### `UI/`

| Prefab | Rol |
|---|---|
| `UI/DiseaseSeveritySelectorUI.prefab` | selector de diagnóstico (uGUI) + `DiseaseSelectionSystem` |
| `UI/DiagnosisOption.prefab` | fila/opción del selector |
| `UI/Correct.prefab`, `UI/Wrong.prefab` | feedback; `Wrong` no tiene referencias en escena ni prefabs (verificado) |
| `UI/SelectBluePlane.prefab` | visual del plano seleccionable |
| `UI/FinalMenu/EndSessionUI.prefab` | panel de fin de sesión (uGUI) |
| `UI/MainMenu/MainMenuUI.prefab` | menú principal + contenedor de opciones |
| `UI/MainMenu/OptionsController.prefab` | contenedor reutilizable del panel de opciones |
| `UI/MainMenu/Options.prefab` | controles visuales de opciones |
| `UI/MainMenu/RowPrefab.prefab` | fila del leaderboard |
| `UI/MainMenu/EmptyLeaderboard.prefab` | estado vacío del leaderboard (sin referencias en escena ni prefabs, verificado) |

### `World/`

| Prefab | Rol |
|---|---|
| `World/PlanePrefab.prefab` | plano azul interactivo (`ButtonPlaneLogic` + poke) |
| `World/PlaneSpawnerVisual.prefab` | visual del spawner |
| `World/SurfaceGround.prefab` | terreno flotante bajo las hojas (`SurfaceGroundController`) |
| `World/PCM.prefab` | apoyo (PlayerCamera?) |
| `World/Marker.prefab` | marcador (sin referencias en escena ni prefabs, verificado) |
| `World/SpawnHojas.prefab` | sin referencias en escena ni prefabs (verificado) |

---

## Arquitectura y modelo de eventos/estado

### Bus de eventos

`GameEventBus` (`Assets/RiceXR/Scripts/Flow/GameEventBus.cs`) es estático y **síncrono**. Reglas:

- Publicar siempre con `GameEventBus.PublishXxx(...)`; nunca invocar el `event` directamente.
- Suscribirse en `OnEnable` y desuscribirse en `OnDisable`.
- Al arrancar, `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` ejecuta `ClearAllListeners()` para sobrevivir a Domain Reload desactivado.

| Evento | Firma | Publicador principal |
|---|---|---|
| `OnSessionStartRequested` | `bool skipPlaneSelection` | `MainMenuController` |
| `OnSessionIntroStarted` / `OnSessionIntroCompleted` | — | `GameFlowController` |
| `OnSessionIntroPanelShown` | `string narrationLineId` | `SessionIntroController` |
| `OnPlaneSelected` | `Vector3, Quaternion, Vector3` | `ButtonPlaneLogic` |
| `OnPlanesHidden` | — | `GameFlowController` |
| `OnLevelIntroStarted` / `OnLevelIntroCompleted` | — | `GameFlowController` |
| `OnTutorialStarted` / `OnTutorialCompleted` | — | `TutorialPanelController` |
| `OnLevelStarted` | `int idx, int total, int required` | `GameFlowController` |
| `OnLevelSpawned` | `int idx` | `GameFlowController` |
| `OnLevelCompleted` | `int idx` | `GameFlowController` |
| `OnAllLevelsCompleted` | — | `GameFlowController` |
| `OnPlantSelected` | `bool correct, int selected, int required` | `DiseaseSelectionSystem` |
| `OnDiagnosisAttemptEvaluated` | `string disease, int severity, bool correct` | `DiseaseSelectionSystem` |
| `OnAllPlantsSelected` | — | `DiseaseSelectionSystem` |
| `OnDiseaseIntroPanelShown` | `string narrationLineId` | `DiseaseIntroController` |
| `OnDiseaseIntroContinued` | — | `DiseaseIntroController` |
| `OnDiseaseAnalysisCompleted` | — | `UIGameListener` (diferido 1 frame) |
| `OnFlowStateChanged` | `FlowState prev, FlowState next, string reason` | `GameFlowController` |
| `OnSaveCompleted` | `bool ok` | `EndSessionController` |
| `OnEndPanelShown` / `OnSessionEnded` / `OnReturningToMenu` | — | `EndSessionController` |
| `OnReturnToMenuRequested` | — | `EndSessionController` / `OptionsController` |

### `FlowState` (serializado — no renumerar)

```csharp
None=0, Idle=1, WaitingForPlaneSelection=2, DisablingPlanes=3,
LevelIntro=4, Tutorial=5, LevelStarting=6, WaitingForDiseaseAnalysis=7,
LevelPlaying=8, WaitingForLevelCompletion=9, LevelTransition=10,
AllLevelsCompleted=11, SessionEnding=12, SessionIntro=13
```

⚠️ `SessionIntro = 13` está al final **a propósito** (el enum se serializa en escena; añadir siempre al final). La presentación de la enfermedad **no** tiene `FlowState` propio: ocurre dentro de `WaitingForDiseaseAnalysis`.

Transiciones realmente invocadas (todas con `TransitionTo` en `GameFlowController`):

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> SessionIntro: OnSessionStartRequested con introduccion
    Idle --> WaitingForPlaneSelection: OnSessionStartRequested sin introduccion
    SessionIntro --> WaitingForPlaneSelection: OnSessionIntroCompleted sin plano reutilizado
    SessionIntro --> DisablingPlanes: OnSessionIntroCompleted con plano reutilizado
    WaitingForPlaneSelection --> DisablingPlanes: OnPlaneSelected
    DisablingPlanes --> LevelIntro: OnPlanesHidden con intro de nivel
    DisablingPlanes --> Tutorial: OnPlanesHidden sin intro, nivel tutorial
    DisablingPlanes --> LevelStarting: OnPlanesHidden sin intro, nivel normal
    LevelIntro --> Tutorial: nivel tutorial
    LevelIntro --> LevelStarting: nivel normal
    Tutorial --> LevelPlaying: OnTutorialStarted
    LevelStarting --> WaitingForDiseaseAnalysis: requiere presentacion
    LevelStarting --> LevelPlaying: sin presentacion
    WaitingForDiseaseAnalysis --> LevelPlaying: OnDiseaseAnalysisCompleted
    LevelPlaying --> WaitingForLevelCompletion: OnAllPlantsSelected
    WaitingForLevelCompletion --> LevelTransition: OnDiseaseAnalysisCompleted
    LevelTransition --> LevelIntro: quedan niveles, con intro
    LevelTransition --> LevelStarting: quedan niveles, sin intro
    LevelTransition --> AllLevelsCompleted: sin niveles
    AllLevelsCompleted --> Idle: OnReturnToMenuRequested
```

`FlowState.None` y `FlowState.SessionEnding` están declarados pero **ninguna transición los usa**: `HandleReturnToMenuRequested` no filtra por estado y devuelve a `Idle` desde cualquier punto, así que el final de sesión ocurre en `AllLevelsCompleted` y no existe un estado `SessionEnding` en la práctica. La flecha `AnyState → Idle` se omite del diagrama por legibilidad, no porque esté restringida.

### Trampa de orden (crítica)

`PublishLevelStarted` es síncrono, así que `UIGameListener.HandleLevelStarted` corre **antes** de que `GameFlowController` termine de armar `_waitingAnalysisToSpawnLevel`. Por eso `UIGameListener` publica `DiseaseAnalysisCompleted` **siempre desde una corrutina que espera un frame** (`PublishAnalysisNextFrame`). Publicarlo síncrono pierde el evento y cuelga la sesión en `WaitingForDiseaseAnalysis`.

`OnDiseaseAnalysisCompleted` tiene **dos usos** según el flag interno armado en `GameFlowController`:
- `_waitingAnalysisToSpawnLevel` → hace crecer las hojas del nivel actual.
- `_waitingForAllPlants` → tras el mensaje de felicitación, avanza al siguiente nivel.

Cualquier publicador nuevo cae en la rama que esté armada en ese momento.

---

## Flujos exactos

### Inicio de sesión y selección de plano

```text
MainMenuController → PublishSessionStartRequested(skipPlaneSelection)
  └─ GameFlowController.HandleSessionStartRequested
       startingLevelIndex = GameOptions.SkipTutorial ? tutorialLevelIndex+1 : tutorialLevelIndex
       SceneInteractionManager.PrepareForNextSession(startingLevelIndex, reusePlane)
       ResetFlowState()
       └─ si runSessionIntro && !GameOptions.SkipIntro:
            FlowState.SessionIntro → PublishSessionIntroStarted → SessionIntroController.ShowSequence
              └─ (8s) SESSION_INTRO_WELCOME → (8s) SESSION_INTRO_CONTENT
                 → (12s) SESSION_INTRO_STEPS → (12s, espera) SESSION_INTRO_READY
                 → botón "listo" → PublishSessionIntroCompleted → ContinueAfterSessionIntro
       └─ ContinueAfterSessionIntro:
            reusePlane → BeginPostPlaneFlow
            si no → BeginPlaneSelection: FlowState.WaitingForPlaneSelection
                     + PlaneConfigurationSpawner.SpawnForRoom(room)
  └─ toque en plano → ButtonPlaneLogic.OnButtonClicked → PublishPlaneSelected(pos, rot, lossyScale)
       └─ GameFlowController.HandlePlaneSelected (solo en WaitingForPlaneSelection)
            cachea transform + SceneInteractionManager.OnAnchorButtonClicked
            FlowState.DisablingPlanes → esconde planos (DOScale→0) → PublishPlanesHidden
  └─ SurfaceGroundController (escucha FlowStateChanged → DisablingPlanes) → Deploy() del terreno
  └─ HandlePlanesHidden → BeginPostPlaneFlow → StartCurrentLevelFlow
```

### Nivel normal (aprendizaje)

```text
StartCurrentLevelFlow:
  LevelIntro (miniguía opcional + panel + botón continuar) → LevelIntroCompleted
  AfterLevelIntroCompleted (nivel ≠ tutorial):
    FlowState.LevelStarting → PublishLevelStarted(idx, total, required)
    RequiereDiseaseAnalysisBeforeSpawn(idx) [idx != tutorialLevelIndex]:
      _waitingAnalysisToSpawnLevel = true
      FlowState.WaitingForDiseaseAnalysis
      UIGameListener.HandleLevelStarted → ShowDiseasePanelForLevel:
        DiseaseIntroController.ShowIntro(data) → 3 paneles (portada → qué es → daño)
          → último "Continuar" → ShowDiseaseCard:
              PlantDiseasePanelController.Show(data) (ficha de consulta)
              PublishAnalysisNextFrame() → PublishDiseaseAnalysisCompleted (diferido)
      GameFlowController.HandleDiseaseAnalysisCompleted:
        SpawnCurrentLevel → FlowState.LevelPlaying → PublishLevelSpawned(idx)
```

### Tutorial (nivel 0)

```text
AfterLevelIntroCompleted(levelIndex == tutorialLevelIndex && !SkipTutorial):
  FlowState.Tutorial → TutorialPanelController.ShowAndStart()
    bloquea DiseaseSelectionSystem.SetPanelAvailability(false)
    PublishTutorialStarted → GameFlowController.StartCurrentLevelGameplay (spawn del nivel)
    actos: GRAB_LEAF → OBSERVE_LEAF (3s) → REVEAL_HINT (3s) → DIAGNOSE_FIRST_LEAF → FREE_PRACTICE_SECOND_LEAF → COMPLETED
  PublishTutorialCompleted al diagnosticar todas
```

### Diagnóstico y avance

```text
jugador agarra hoja → DiseaseSelectionSystem.LateUpdate muestra el panel
elige enfermedad → elige severidad → Confirmar → OnSubmit
  correcto = hay DiseaseSpot con enfermedad.id == elegida y severidad dentro de margin
  PublishDiagnosisAttemptEvaluated
  correcto: BurnAndDisable (oculta marcadores) + (al llegar a required) PublishPlantSelected(true) → PublishAllPlantsSelected
  incorrecto: feedback negativo + PublishPlantSelected(false)
PublishAllPlantsSelected → GameFlowController:
  _waitingForAllPlants = true → FlowState.WaitingForLevelCompletion
  UIGameListener muestra MsgCongrats → tras congratsDuration (3s) → PublishDiseaseAnalysisCompleted
GameFlowController.HandleDiseaseAnalysisCompleted:
  _waitingForAllPlants → FlowState.LevelTransition → corrutina levelTransitionDelay (1.1s)
    → CompleteLevelAndAdvance: PublishLevelCompleted → DestroyCurrentLevel → AdvanceLevelIndex
    → si quedan: StartCurrentLevelFlow; si no: PublishAllLevelsCompleted → FlowState.AllLevelsCompleted
```

### Fin de sesión

```text
EndSessionController (escucha OnAllLevelsCompleted) → PlaceInFrontOfCamera + ShowAnimated
  rellena métricas + campo de apodo (activa el teclado de Quest)
  "Guardar" → SessionDataSaver.SaveSession → PublishSaveCompleted(true) → PublishSessionEnded → ReturnToMenu
  ReturnToMenuRoutine (1.2s) → PublishReturnToMenuRequested → ShowMainMenu
GameFlowController.HandleReturnToMenuRequested:
  PrepareForNextSession(0, preservePlane) → ResetFlowState → FlowState.Idle
MainMenuController.ShowMainMenu → LeaderboardController.Populate
```

La ruta "Iniciar y omitir selección de planos" (`skipPlaneSelection=true`) reutiliza el transform cacheado (visible solo si `SceneInteractionManager.HasSelectedPlane`) y `SurfaceGroundController` vuelve a desplegar el terreno sobre él.

---

## Diagnóstico: datos y evaluación

### Modelo de datos (verificado en scripts y assets)

- `DiseaseDefinition : ScriptableObject` (`Assets/RiceXR/Scripts/UI/DiseaseSelection/DiseaseDefinition.cs`) con `id`, `data` (`PanelDiseaseData`) y `severities` (`List<DiseaseSeverity>`).
  - El asset conserva `m_EditorClassIdentifier: Assembly-CSharp::PanelDiseaseDataObject`, un nombre de clase **viejo**; la clase real es `DiseaseDefinition` (GUID de script `1ee1dfeaf232a5147886f2690a22d3c0`).
- `DiseaseSeverity` = `value` (1–9), `label`, `referenceImage`.
- `DiseaseSpot` (`Assets/RiceXR/Scripts/Leaf/Leaf.cs`) = `disease` + `severity` + `markerObject`.
- **Severidad `0` = hoja sana, no es opción diagnóstica.** `DiseaseDefinition.AllowsSeverity` solo acepta `1..9`; `AvailableSeverities` filtra `1..9`. Las hojas v2 con prefijo `0` (`0Pyri`, `0Ryncho…`) serializan `diseaseSpots.Array.size = 0` → `Leaf.IsHealthy == true`.
- **`severity == -1` = comodín** ("cualquier severidad disponible") en `DiseaseSpot` y en `DiagnosisEvaluator`. Es un camino soportado por código, pero los prefabs v2 actuales usan severidades explícitas.

### Severidades disponibles (verificado en los assets)

| Enfermedad | `id` | Nombre | Severidades |
|---|---|---|---|
| Pyricularia | `pyricularia-oryzae` | Añublo del arroz / *Pyricularia oryzae* | 1, 2, 3, 4, 5, 6, 7, 8, 9 |
| Rynchosporium | `rhynchosporium-oryzae` | Escaldado del arroz / *Rhynchosporium oryzae* | 1, 3, 5, 7, 9 |

`CatalogoEnfermedades.asset` (`DiseaseCatalog`) lista ambas. El `MarginOfError` del selector está serializado en **`0`** (`DiseaseSeveritySelectorUI.prefab`), así que la severidad debe coincidir **exactamente** (sin margen).

### Semántica de evaluación

`DiagnosisEvaluator` (assembly `RiceXR.Core`, `Assets/RiceXR/Scripts/Core/DiagnosisEvaluator.cs`) es lógica pura:
- `Matches(spot, disease, severity, margin)`: enfermedad debe coincidir exacto; severidad coincide si el spot es `-1` o `|selección - esperada| <= margin`.
- `MatchesAvailable(...)`: además exige que selección y severidad esperada estén dentro de `availableSeverities`.
- `IsCorrect(spots, ...)`: correcto si coincide con **alguna** de las manchas de la hoja.

`DiseaseSelectionSystem.OnSubmit` usa `DiagnosisEvaluator.MatchesAvailable` sobre todos los `diseaseSpots` de la hoja y `_disease.AvailableSeverities`.

---

## Hoja v2: jerarquía y pipeline de contenido

### Jerarquía (referencia: `Prefabs/Leaves/BaseLeafDeasease.prefab`)

```text
BaseLeafDeasease (raíz)
├── {hoja}.base      # bajo la raíz, FUERA de GrabHoja; queda pegada al arrancar/quemar
└── GrabHoja
    └── Visuals
        └── {hoja}   # la que se agarra: BurnLeafRenderer + LeafWindController
```

- La hoja usa `{hoja}.mat` (shader `Custom/BurnLeaf_VR`, viento + quemado + `_Cull=0`).
- La base usa `{hoja}_base.mat` (URP/Lit con alpha clip `_AlphaClip=1`, `_Cutoff=0.5`).
- La máscara de viento es el vertex color `Col` (canal R) del mesh de la hoja; la base no lo lleva.
- El prefab v2 (p. ej. `3Pyri.prefab`) contiene los meshes `{hoja}.base` y `{hoja}`, y sobreescribe `diseaseSpots`, `burnLeafRenderer` y `pointableWrapper`.

### Nombres y severidad

El prefijo numérico del nombre indica severidad de la foto: `9Ryncho (2)` = severidad 9, `0Pyri` = severidad 0 (hoja sana). `LeafSeverity.TryParseMeshName` (`Assets/RiceXR/Scripts/Core/LeafSeverity.cs`) parsea ese prefijo del **nombre del mesh** y excluye `*.base`. ⚠️ Algunos meshes v2 arrastran nombres históricos del FBX (p. ej. el mesh dentro de `3Pyri.prefab` se llama `Pyricularia4`), de modo que el parseo por nombre de mesh no siempre coincide con el nombre del prefab; la severidad efectiva vive en `Leaf.diseaseSpots[].severity`, no en el nombre del mesh.

### Pipeline de contenido

1. Modelar en Blender `{hoja}` y `{hoja}.base` (~0.9 m), pintar viento en el vertex group `Group`, hornear a `Col` (canal R), aplicar transforms y exportar FBX v2 a `Art/Models/<enfermedad>_v2.fbx`.
2. Copiar texturas a `Art/Textures/Leaves/<Enfermedad>/`.
3. Añadir la entrada al mapeo de `Assets/RiceXR/Scripts/Editor/RiceXRMigration.cs` y correr `Tools/RiceXR/Migrar Hojas ... v2` (o batch `-executeMethod RiceXRMigration.MigratePyri`).
4. Configurar `Leaf.diseaseSpots` y añadir el prefab a `LeavesSpawner.grassPrefabs` del nivel.

Detalle completo en [AGENTS.md §7](../AGENTS.md) y [ENFERMEDADES.md](../ENFERMEDADES.md). El mapeo de `RiceXRMigration` está **alineado** con los nombres reales de `v2/` (`0Ryncho`, `0Pyri (3)`, etc.) y es idempotente: re-correrlo actualiza los prefabs existentes sin crear un set paralelo.

---

## MRUK, interacción Meta y tracking

- **MRUK**: `MRUK.Instance?.GetCurrentRoom()`. `PlaneConfigurationSpawner` hereda `AnchorPrefabSpawner` y escala el prefab al volumen del anchor (X/Z del volumen, Y=1) con `SeparacionVertical` (0.1 m por defecto). `GameFlowController.FindPlanePrefab` localiza los planos por nombre conteniendo `"PlanePrefab"`.
- **Selección de plano**: `ButtonPlaneLogic.OnButtonClicked` (clase real en `Assets/RiceXR/Scripts/Spawning/ButtonLogic.cs`) publica posición, `transform.rotation` y `visualTransform.lossyScale` (importante: `lossyScale`, no `localScale`, porque MRUK escala el padre).
- **Agarrar hojas**: `Leaf` se conecta a `PointableUnityEventWrapper.WhenSelect/WhenUnselect`; resuelve la mano por la propiedad `Handedness` del `PointerEvent.Data` y el ancla buscando el hijo `PinchArea`. El estado global lo centraliza `GrabbableLeafListener` (`ActualLeafGrabbed`, `ActiveSelectionHand`, `ActiveSelectionAnchor`).
- **Tracking**: `handTrackingSupport: 1` (ControllersAndHands) y `handTrackingFrequency: 1` en `Assets/Oculus/OculusProjectConfig.asset`; `SimultaneousHandsAndControllersEnabled: 0` en escena (manos y mandos excluyentes). ⚠️ El `AndroidManifest.xml` commiteado dice `com.oculus.handtracking.frequency = LOW` — **discrepancia** con el config (`HIGH`); regenerar con `Meta > Tools > Update AndroidManifest` antes de probar gestos.
- **Disparador de opciones en partida**: `InGameOptionsOpener` usa dos `IActiveState` del Interaction SDK (gesto palma izquierda arriba + mano abierta sostenido 1 s, y botón ☰ del mando izquierdo). Detalle en [OPTIONS.md](OPTIONS.md).

---

## UI Toolkit world-space y clics

Reglas que rigen todos los paneles del juego (verificadas en `SessionIntroController`, `DiseaseIntroController`, `PlantDiseasePanelController`, `LevelIntroController`):

1. **El `UIDocument` se pone en la escena**, nunca se crea por código; se referencia con `[SerializeField]`.
2. **Ocultar = `display/opacity`**, nunca `SetActive(false)` del GameObject del documento (sin él, `rootVisualElement` es `null`).
3. **Animar = tween de un `float` volcado en `style.opacity`** (no hay `CanvasGroup` ni `transition-*` en USS). Esperar **un frame** tras hacer visible un panel antes de leer `resolvedStyle`/animar.
4. **El clic no es un `ui:Button`**: UI Toolkit dibuja; el toque llega por `PokeInteractable` + `InteractableUnityEventWrapper._whenSelect` cableado a un método `public void` (`HandleContinueClicked`, `HandleReadyClicked`). El `PokeInteractable` vive en el padre que se posiciona (el dibujo y la zona táctil viajan juntos; ver `DiseaseIntroController.PlaceContinueButton`).
5. **Tamaño en el mundo**: `UIDocument.worldSpaceSize` va en **píxeles** (no metros). El `PanelSettings` compartido (`UI/Shared/PanelSettings.asset`) usa `pixelsPerUnit: 100`; la escala del `Transform` lleva el quad a metros. Ejemplos verificados en escena: `PlantDiseaseController` 642×419.9 px con escala efectiva 0.18 (padre 0.3 × documento 0.6); el documento de mensajes de progreso 393×226.9 px con escala efectiva 0.24 (padre 0.3 × documento 0.8).
6. **`reveal`**: `UIRevealSequence` encadena la entrada de los elementos con clase `reveal` en el orden del UXML. No define estilos.

Los marcadores de hoja (UIDocument por hoja) usan un `PanelSettings` propio (`UI/Shared/LeafMarkerPanelSettings.asset`) y se rellenan por nombre (`disease-name`, `severity-value`, `severity-bar`) en `Leaf.ApplySpotToRoot`.

---

## Narración

- `GameNarrationController` escucha el bus y los eventos del tutorial (`TutorialActChanged`, `GuidedPhaseCompleted`); resuelve IDs contra `NarrationLineLibrary` (`Assets/RiceXR/ScriptableObjects/Narration/NarrationLineLibrary.asset`).
- Reglas por línea: `enabled`, `cooldownSec`, `oncePerSession`, `oncePerLevel`, `firstErrorOnly`; clips elegidos al azar entre `audioClips`.
- IDs en `GameNarrationDefaults.cs` (`Assets/RiceXR/Scripts/Narration/GameNarrationDefaults.cs`). Los clips viven en `Assets/Resources/Audio/Narration/Spanish/` (54 `.mp3` verificados).
- `NarrationReproductor` cola de clips, respeta `GameOptions.VoicesEnabled` y `VoicePitch` (la espera de cola se ajusta al pitch). `SpeakLine`/`SpeakSequence` son privados; para narrar desde otro sistema, publicar un evento y añadir el handler.
- `START_SELECT_PLANE` se dispara al entrar `FlowState.WaitingForPlaneSelection` (`HandleFlowStateChanged`), diferido un frame.
- ⚠️ `_currentLevelIndex` vale `-1` fuera de nivel: durante intros las reglas `oncePerLevel`/`firstErrorOnly` no filtran. Usar `oncePerSession` para líneas de intro.
- Estado de la librería: los clips de enfermedad e introducción existen en `Resources/Audio/Narration/Spanish/`. `LEVEL2_INTRO/EXPLAIN` y `LEVEL3_INTRO/EXPLAIN` siguen como defaults de intro de nivel pero están marcadas como retiradas (las reemplazan los paneles `DISEASE_INTRO_*`) y tienen `audioClips: []`; `PROGRESS_DONE` está cableada al completar nivel y también tiene `audioClips: []`, así que esas líneas quedan mudas.

---

## Opciones y persistencia

- `GameOptions` (estático) persiste en `PlayerPrefs` con prefijo `Hojas.Options.*` (se conserva a propósito; renombrar borra preferencias ya guardadas): `SkipIntro`, `SkipTutorial`, `VoicesEnabled`, `VoicePitch` (0.5–3).
- `OptionsController` reutiliza el panel en dos contextos (`OptionsContext.MainMenu` / `InGame`); localiza controles por nombre tolerando sufijos (`IntroToggle`, `VoicesToggle`, `ReturnToMenuButton`). El contexto `InGame` ancla a la mano (`HandAnchoredPanel`), muestra «Volver al menú», suspende `DiseaseSelectionSystem` y detiene narración; al cerrar restaura el valor **anterior** de `PanelAvailable`.
- `SessionMetricsTracker` mide tiempo por nivel, fallos e intentos (`OnDiagnosisAttemptEvaluated`); `SessionDataSaver` escribe `Application.persistentDataPath/sessions.json` (wrapper `{ "sessions": [...] }`, append) y sincroniza `sessions.csv`.
- `LeaderboardController` ordena por `totalTimeSeconds` **ascendente** (menor = mejor) y se rellena desde el menú y al volver de sesión.
- Detalle completo en [OPTIONS.md](OPTIONS.md).

---

## Convenciones de carpetas

`Assets/RiceXR/` se rige por tres reglas (ver [REESTRUCTURA.md](../REESTRUCTURA.md)):

1. `Prefabs/` solo `.prefab`.
2. `Scripts/` solo `.cs` y `.asmdef`; los `.asset` viven en `ScriptableObjects/`.
3. `Art/` por tipo y luego tema; `UI/`, `Prefabs/` y `Scripts/` por feature.

Referencias por **ruta** (las únicas que no viajan por GUID): `#include "Assets/RiceXR/Shaders/LeafWind.hlsl"` en `BurnLeaf_Lit.shader` (3 sitios), los `project://database/...` sin GUID en `.uxml`/`.uss` escritos a mano, y las constantes de ruta de `RiceXRMigration.cs`.

---

## Tests

EditMode en `Assets/Tests/EditMode/` (assembly `RiceXR.Tests.EditMode`, referencia `RiceXR.Core`):

| Archivo | Cubre |
|---|---|
| `DiagnosisEvaluatorTests.cs` | lógica pura `DiagnosisEvaluator` |
| `DiseaseModelTests.cs` | modelo de enfermedad/severidades |
| `DiagnosisFlowTests.cs` | entra en Play Mode (flujo de diagnóstico) |
| `GroundMeshBuilderTests.cs` | generación de malla del terreno |

Ejecutar desde Unity Test Runner o `Unity -runTests`. Patrón: extraer lógica a `RiceXR.Core` (sin `MonoBehaviour`) para testear sin escena.

---

## Debugging

- Atajos solo editor (`#if UNITY_EDITOR`): tecla **C** auto-diagnostica la hoja agarrada (`DiseaseSelectionSystem`), tecla **O** alterna el panel de opciones (`InGameOptionsOpener`). No llegan a build.
- Logs con prefijos por sistema: `[GameFlow]`, `[GameEventBus]`, `[DiseaseSelection]`, `[Tutorial]`, `[Metrics]`, `[Saver]`, `[Narration]`, `[Leaf]`, etc.
- `DiseaseModelVerification.Run` (`Assets/RiceXR/Scripts/Editor/DiseaseModelVerification.cs`) como `-executeMethod` con gráficos para capturas en `Logs/selector-*.png`.
- Revisar `Assets/Scenes/Main.unity` sin Play para confirmar paneles (el gizmo del quad muestra el tamaño en world space).

---

## Build y limitaciones

Verificado en `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/EditorBuildSettings.asset`, `Assets/Oculus/OculusProjectConfig.asset` y `Assets/Plugins/Android/AndroidManifest.xml`:

| Hecho | Valor | Implicación |
|---|---|---|
| Escenas de build | solo `Assets/Scenes/Main.unity` habilitada (`enabled: 1`); `SampleScene`, `SeleccionarHoja`, `lanzar` deshabilitadas | build = única escena |
| Identificador Android | `com.UnityTechnologies.com.unity.template.urpblank` (plantilla) | **no** listo para distribución |
| Compañía / producto | `DefaultCompany` / `riceXR` | plantilla |
| Firma | no configurada | no hay APK firmado de distribución |
| Hand tracking | config `handTrackingFrequency: 1` (HIGH) vs manifest `LOW` | regenerar manifest antes de probar gestos |
| Dispositivos soportados (manifest) | `quest2|questpro|quest3|quest3s` | — |
| SDK mín/target | 32 / 32 | — |
| Permisos manifest | passthrough, `USE_SCENE`, `USE_ANCHOR_API`, `HAND_TRACKING`, `BOUNDARY_VISIBILITY`, `HEADSET_CAMERA` | — |

**No** se debe asumir readiness de tienda ni un ID de release concreto; confirmar identidad y firma antes de cualquier distribución.

---

## Flujos de mantenimiento

- **Añadir hoja** (misma enfermedad): modelar/exportar FBX v2 → textura → entrada en `RiceXRMigration` → correr migración → configurar `Leaf.diseaseSpots` → añadir a `LeavesSpawner.grassPrefabs`. Ver [AGENTS.md §7](../AGENTS.md).
- **Añadir enfermedad**: FBX/carpetas propios → método `[MenuItem]` en `RiceXRMigration` → añadir a `CatalogoEnfermedades.diseases` → `DiseaseDefinition` + `diseaseDataPerLevel[]` → IDs de narración → prefabs de nivel + `levelConfigs`. Ver [ENFERMEDADES.md](../ENFERMEDADES.md).
- **Reordenar niveles**: mantener sincronizados `tutorialLevelIndex` en `GameFlowController`, `UIGameListener` y `GameNarrationController`.
- **Mover assets**: mover siempre el `.meta` (GUID); revisar las 3 excepciones por ruta listadas en [Convenciones](#convenciones-de-carpetas).

---

## Mapa de archivos fuente

Rutas bajo `Assets/RiceXR/Scripts/` salvo indicación.

| Carpeta / archivo | Responsabilidad |
|---|---|
| `Flow/GameEventBus.cs` | bus estático + `FlowState` |
| `Flow/GameFlowController.cs` | máquina de estados de flujo |
| `Flow/SceneInteractionManager.cs` | spawn/destroy de niveles, plano cacheado |
| `Leaf/Leaf.cs` | `DiseaseSpot`, marcadores, burn, grab |
| `Leaf/GrabbableObjectListener.cs` | singleton de agarre (`GrabbableLeafListener`) |
| `Leaf/BurnLeafRenderer.cs` | quemado de hoja (`_BurnProgress`) |
| `Leaf/LeafWindController.cs` | viento (vertex color `Col`) |
| `Leaf/LeafPhysicsController.cs` | física auxiliar de hoja |
| `Spawning/LeavesSpawner.cs` | generación/crecimiento de hojas |
| `Spawning/PlaneConfigurationSpawner.cs` | planos MRUK (`AnchorPrefabSpawner`) |
| `Spawning/ButtonLogic.cs` | `ButtonPlaneLogic` (selección de plano) |
| `Spawning/PlayerProximityDetector.cs` | aviso al acercarse al plano |
| `Spawning/SurfaceGroundController.cs` | terreno flotante |
| `Core/DiagnosisEvaluator.cs` | validación pura de diagnóstico |
| `Core/GroundMeshBuilder.cs` | malla del terreno (testeado) |
| `Core/LeafSpawnPlan.cs` | plan de spawn (hojas diagnosticables) |
| `Core/LeafSeverity.cs` | parseo de severidad desde nombre de mesh |
| `UI/Common/UIGameListener.cs` | orquesta UI por niveles |
| `UI/Common/UIMessagesController.cs` | mensajes de progreso/felicitación |
| `UI/Common/PlayerFacingMessagePanel.cs` | panel reutilizable frente al jugador |
| `UI/Common/BillboardUI.cs` | orienta hacia cámara |
| `UI/Common/UIRevealSequence.cs` | entrada escalonada `reveal` |
| `UI/DiseaseIntro/DiseaseIntroController.cs` | 3 paneles de enfermedad |
| `UI/DiseaseIntro/DiseaseIntroStepPanel.cs` | un panel (`: PlayerFacingMessagePanel`) |
| `UI/DiseaseIntro/DiseaseIntroContent.cs` | textos de los 3 paneles |
| `UI/DiseaseIntro/PlantDiseasePanelController.cs` | ficha de consulta |
| `UI/DiseaseIntro/DiseaseSeverityReferences.cs` | referencias de severidad en ficha |
| `UI/DiseaseSelection/DiseaseSelectionSystem.cs` | selector + envío de diagnóstico |
| `UI/DiseaseSelection/DiseaseSelectionView.cs` | presentación uGUI del selector |
| `UI/DiseaseSelection/DiseaseDefinition.cs` | `DiseaseDefinition`, `PanelDiseaseData`, `DiseaseSeverity` |
| `UI/DiseaseSelection/DiseaseCatalog.cs` | `DiseaseCatalog` |
| `UI/DiseaseSelection/DiagnosisOptionView.cs` | opción del selector |
| `UI/DiseaseSelection/BodyLeashedPanel.cs` | ancla el selector a la cabeza, desplazado al lado opuesto de la mano que agarra (`bodyOffset`, suavizado y dead zones) |
| `UI/EndSession/EndSessionController.cs` | panel de fin + guardado |
| `UI/LevelIntro/LevelIntroController.cs` | intro/miniguía de nivel |
| `UI/MainMenu/MainMenuController.cs` | menú principal |
| `UI/MainMenu/Options/*` | opciones (`GameOptions`, `OptionsController`, `InGameOptionsOpener`, `HandAnchoredPanel`, `OptionsContext`) |
| `UI/PlaneSpawner/WaveBorderController.cs` | `LoadingWaveController` (ondas de los planos) |
| `UI/SessionIntro/SessionIntroController.cs` | introducción de sesión |
| `UI/Tutorial/TutorialPanelController.cs` | máquina de actos del tutorial |
| `UI/Tutorial/TutorialMessage.cs` | mensaje del tutorial |
| `Session/SessionMetricsTracker.cs` | métricas |
| `Session/SessionDataSaver.cs` | JSON/CSV |
| `Session/LeaderboardController.cs` | leaderboard |
| `Narration/*` | narración |
| `Editor/RiceXRMigration.cs` | regeneración hojas v2 desde FBX |
| `Editor/DiseaseModelMigration.cs`, `DiseaseModelVerification.cs`, `DiseaseSpotDrawer.cs` | herramientas editor |
| `Shaders/BurnLeaf_Lit.shader` + `Shaders/LeafWind.hlsl` | shader de hoja (incluye por ruta) |
| `ScriptableObjects/Diseases/*.asset` | `Pyricularia`, `Rynchosporium`, `CatalogoEnfermedades` |
| `ScriptableObjects/Narration/*` | biblioteca + guion |

---

## Gotchas (etiquetados)

- ⚠️ **Orden síncrono del bus**: `DiseaseAnalysisCompleted` debe publicarse diferido un frame (ver [Trampa de orden](#trampa-de-orden-crítica)). Romper esto cuelga la sesión.
- ⚠️ **`FlowState` serializado**: no renumerar; `SessionIntro=13` al final.
- ⚠️ **`showMarkers` serializado en 0** en la plantilla de hoja y `Leaf.ToggleMarkers()` sin llamadores: los marcadores solo existen como pista del tutorial (`TutorialPanelController.EnterAct`).
- ⚠️ **`FlowState.SessionEnding` sin transiciones**: el fin de sesión ocurre en `AllLevelsCompleted`.
- ⚠️ **`severityEvolutionImage` vacío** en `Pyricularia.asset` y `Rynchosporium.asset`: `PlantDiseasePanelController` y `DiseaseIntroStepPanel` ocultan el bloque cuando es null, así que la "imagen de avance de la enfermedad" nunca se ve. `AGENTS.md` la describe como parte de la ficha; el árbol actual no la muestra.
- ⚠️ **`DiseaseSeverityReferences` solo genera columnas para 1/3/5/7/9** (`ScaleValues`), así que la ficha de Pyricularia (diagnóstico 1–9) muestra 5 de sus 9 referencias. Rynchosporium coincide porque solo usa esos valores.
- ⚠️ **`DOVirtual.DelayedCall` en IL2CPP**: usar corrutinas.
- ⚠️ **`UIDocument.worldSpaceSize` en píxeles**, no metros.
- ⚠️ **Nunca desactivar el GameObject de un `UIDocument`** (ocultar con `display/opacity`).
- ⚠️ **`HandAnchoredPanel.Detach()` antes de `SetActive(false)`** (o el panel se queda en la mano).
- ⚠️ **`lossyScale`** para el tamaño del plano (MRUK escala el padre).
- ⚠️ **Duración de intro de sesión**: 8/8/12/12 en escena; `AGENTS.md` decía 6/8/9.
- ⚠️ **`RiceXRMigration` alineado** con los nombres reales de `v2/`; re-correrlo es idempotente sobre los prefabs existentes.
- ⚠️ **`carouselImages` serializado vacío** en escena (se re-puebla en `Show()` desde `data.images`).
- ⚠️ **Desajustes `grassPrefabs`** en `NEWRynchoTutorial` (size 7 vs índices 0–8) y `NEWPyriculariaTutorial` (size 16 vs índices 0–16): hechos serializados, intención sin resolver.
- ⚠️ **Texto hardcodeado** en `DiseaseIntroController.BuildSteps`: el panel de severidad añade `"Escala de referencia: 1, 3, 5, 7 y 9."` sin consultar `AvailableSeverities` (coincide con Rynchosporium, no con el 1–9 de Pyricularia).
- ⚠️ **Prefijo `Hojas.` en `PlayerPrefs`** conservado a propósito; renombrar borra preferencias.
- ⚠️ **Identidad Android de plantilla** + manifest/config de hand tracking en desacuerdo; ver [Build y limitaciones](#build-y-limitaciones).
- ⚠️ **Nombre de clase viejo** en los `.asset` (`PanelDiseaseDataObject` → `DiseaseDefinition`); no rompe la serialización porque manda el GUID de script.

---

## Enlaces

- [MANUAL_DE_USUARIO.md](MANUAL_DE_USUARIO.md) — guía del jugador.
- [AGENTS.md](../AGENTS.md) — contexto de agentes y decisiones históricas.
- [ENFERMEDADES.md](../ENFERMEDADES.md) — configuración de enfermedades y hojas v2.
- [REESTRUCTURA.md](../REESTRUCTURA.md) — mapa de la mudanza `Hojas` → `RiceXR`.
- [OPTIONS.md](OPTIONS.md) — sistema de opciones.

- [README.md](../README.md) — título raíz.
