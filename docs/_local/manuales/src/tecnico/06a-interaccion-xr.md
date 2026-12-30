# Subsistemas {#sec:subsistemas}

Los cuatro subsistemas de este capítulo son la interacción XR, UI Toolkit, la narración y la persistencia.

## Interacción XR y entorno {#sec:xr}

La detección de superficies (MRUK), la lectura de manos o mandos (Interaction SDK) y la apertura de opciones en partida dependen íntegramente del SDK de Meta.

### Entorno físico con MRUK

El Mixed Reality Utility Kit (MRUK) detecta las superficies reales del cuarto y expone la habitación y sus anchors. En el visor usa solo la habitación escaneada: `RoomSourceSelector`, en el mismo objeto que MRUK, fija el origen `Device` antes de que MRUK arranque. En el editor y en PC se conserva el origen de la escena, que recurre a habitaciones de ejemplo. El juego usa esa información para ofrecer planos interactivos sobre los que se coloca el nivel. El `PlaneConfigurationSpawner` de `Main.unity` filtra por `Labels: 904`, que corresponde a las etiquetas `TABLE`, `OTHER`, `STORAGE` y `BED`: el piso, las paredes y los sofás no se ofrecen.

#### Planos azules

`PlaneConfigurationSpawner` hereda de `AnchorPrefabSpawner` (MRUK) y está declarada en el namespace `Meta.XR.MRUtilityKit`. Su comportamiento es el siguiente:

- `CustomPrefabScaling` conserva la altura del prefab (Y = 1) y deja que X y Z coincidan con el volumen del anchor.
- `CustomPrefabAlignment` centra el plano en el volumen y lo separa de la superficie real `SeparacionVertical` (0,03 m en `Main.unity`; 0,1 m por defecto en el código).
- `SpawnForRoom(MRUKRoom)` expone la generación; la invoca `GameFlowController` en `BeginPlaneSelection()`, no antes (ver la @sec:estados).

La habitación actual se obtiene con `MRUK.Instance?.GetCurrentRoom()`. Para ocultar los planos, `GameFlowController` recorre los anchors de la habitación y localiza el plano de cada uno con `FindPlanePrefab`, que devuelve el primer hijo cuyo nombre contiene `"PlanePrefab"`.

#### Selección mantenida por poke o rayo {#sec:seleccion-plano}

El plano azul (`Prefabs/World/PlanePrefab.prefab`) no se selecciona con una pulsación rápida: el jugador debe **mantener** el poke o la selección con rayo hasta que se llene la barra de carga. En `VisualParent` conviven un `PokeInteractable` y un `RayInteractable`, cada uno con su `InteractableUnityEventWrapper` cableado a `LoadingWaveController`: `OnHoverEnter()` y `OnHoverExit()` mantienen el contador `_activeHovers` y aplican la clase USS `quest-wave-root--hover`; `StartLoading()` y `ResetLoading()` mantienen `_activeSelections` y aplican `quest-wave-root--selecting` mientras animan la barra. Al completarse (3 s en el prefab; 5 s por defecto en el código), `UnityEvent OnLoadComplete` llama a `ButtonPlaneLogic.OnButtonClicked()`.

#### Escala de los planos: lossyScale {#sec:escala-planos}

`ButtonPlaneLogic.OnButtonClicked()` publica `PlaneSelected` con la posición del visual, la rotación del propio objeto (`transform.rotation`, no la del visual) y la escala `(lossyScale.x, 1, lossyScale.y)` del visual. Debe usarse `lossyScale` y no `localScale` porque MRUK escala el objeto padre; con la escala local el área del nivel saldría errónea.

### Manos y mandos

Las manos provienen del rig del SDK de Meta; sus componentes viven en prefabs del paquete, y `Main.unity` solo contiene un `HandRef` que apunta a la mano izquierda, para el gesto que abre las opciones. **Manos y mandos son excluyentes** (la configuración se describe en la @sec:manos). El cambio de visuales entre manos y mandos lo gestiona ese rig del SDK. Tanto `RayInteractable` como `PokeInteractable` responden automáticamente al modo activo (mano o mando); en cambio, `BaseLeafDeasease.prefab` no tiene `RayInteractable` y solo admite agarre directo.

> **Nota:** antes de probar gestos conviene comprobar la frecuencia de seguimiento de manos del manifiesto (ver la @sec:manos).

#### Tabla de entradas

Cada acción del jugador llega a un componente concreto a través del SDK de Meta o del Input System (@tab:t10-entradas).

Tabla: Entradas del jugador y componentes que las reciben {#tab:t10-entradas}

| Acción | Mecanismo | Consumidor |
|---|---|---|
| Pulsar un botón de UI Toolkit | `PokeInteractable` (con `PokeFrontSideFilter`) + `RayInteractable`, ambos con `InteractableUnityEventWrapper._whenSelect` | `HandleContinueClicked`, `HandleReadyClicked` |
| Pulsar un botón del menú principal o de opciones | `RayInteractable` + `PokeInteractable` (con `PokeFrontSideFilter`) + `PointableCanvas` sobre uGUI | `MainMenuController`, `OptionsController` |
| Mantener sobre un plano | Poke o rayo mantenido (`PokeInteractable` + `RayInteractable`, ambos con `InteractableUnityEventWrapper`) | `LoadingWaveController` |
| Agarrar una hoja | Agarre directo sin rayo (`Grabbable` + `PointableUnityEventWrapper`) | `Leaf`, `GrabbableLeafListener` |
| Pulsar el selector o el panel de fin de sesión | Rayo o toque sobre uGUI (`DiseaseSeveritySelectorUI` con `PokeFrontSideFilter`; `EndSessionUI` vía `FlatUnityCanvas`) | `DiseaseSelectionView`, `EndSessionController` |
| Abrir opciones (mano, gesto menú) | Palma izquierda hacia la cara + pinza (`OVRInput.Button.Start` en `Hands`) | `InGameOptionsOpener` |
| Abrir opciones (mano, palma arriba) | Palma izquierda arriba, mano abierta, 1 s (`IActiveState`) | `InGameOptionsOpener` |
| Abrir opciones (mando) | Botón ☰ izquierdo (`ControllerButtonUsageActiveState`) | `InGameOptionsOpener` |
| Atajo C (editor) | Input System | `DiseaseSelectionSystem` |
| Atajo O (editor) | Input System | `InGameOptionsOpener` |

### Poke, rayo y agarre {#sec:poke}

Un botón de UI Toolkit es un `VisualElement` normal; la entrada llega por un `PokeInteractable` y un `RayInteractable` cableados en el Inspector (ver la @sec:botones). Dos componentes acompañan esta interacción:

- `PokeButtonFeedback` combina el estado de `PokeInteractable` y `RayInteractable` y aplica las clases USS de `RiceXRUI.uss`: `poke-hover` con progreso de acercamiento (escala hacia `hoverMinScale`, 0,94), `ray-hover` junto a `poke-hover` (escala `rayHoverScale`, 1,04 y alfa de borde `rayHoverBorderAlpha`, 0,85) y `poke-pressed` (escala `pressedScale`, 0,9). Admite audio opcional de hover y pulsación.
- `PokeFrontSideFilter` implementa `IGameObjectFilter` y solo acepta pokes por la cara frontal del panel, con una tolerancia `backTolerance` de 0,005 m. Se asigna en `_interactorFilters` del `PokeInteractable` en los tres botones de UI Toolkit de `Main.unity`, `MainMenuUI.prefab`, `Options.prefab` y `DiseaseSeveritySelectorUI.prefab`.

Las hojas (`BaseLeafDeasease.prefab`) no tienen `RayInteractable` y se agarran únicamente de cerca con el `Grabbable` del SDK. `Leaf` engancha los eventos de `PointableUnityEventWrapper` (`WhenSelect` y `WhenUnselect`) y notifica a `GrabbableLeafListener`, que publica `SelectionUpdated(Leaf, SelectionHand, Transform)` y `SelectionCleared(Leaf)`. `LeafPhysicsController` mantiene la hoja cinemática en reposo y en agarre, y la pasa a dinámica con gravedad al soltarla, con la velocidad de lanzamiento calculada por el SDK, o con velocidad cero si esa velocidad no llega en el fotograma siguiente.

### Panel de opciones en partida {#sec:opciones-partida}

`InGameOptionsOpener` decide **cuándo** se abre el panel de opciones durante una sesión; `OptionsController` expone `OpenInGame()`, `Close()` y `CurrentContext`. Existen tres disparadores:

- **Gesto de menú con mano izquierda (`OVRInput`):** palma izquierda hacia la cara y pinza, leído en `UpdateHandMenuGesture()` con `OVRInput.GetDown(OVRInput.Button.Start, OVRInput.Controller.Hands)`. `Controller.Hands` no distingue la mano: el gesto llega solo de la izquierda porque, con la mano **derecha**, el sistema de Meta lo reserva para su menú universal.
- **Palma izquierda hacia arriba (`IActiveState`):** mano izquierda abierta con palma hacia arriba, sostenida `gestureHoldSeconds` (1 s). El grafo se arma en escena con `ShapeRecognizerActiveState` y `TransformRecognizerActiveState` dentro de un `ActiveStateGroup` en AND (incluyendo `ActiveStateNot(PalmTowardsFace)` para no chocar con el gesto anterior).
- **Botón del mando (`IActiveState`):** botón de menú (☰) del mando izquierdo mediante `ControllerButtonUsageActiveState` con `MenuButton` (`OVRInput.Button.Start`). El ☰ derecho lo gestiona el sistema de Meta, no el proyecto.

La herramienta de editor `InGameOptionsSetup` (`Tools/RiceXR/Montar apertura de opciones en partida`) construye y cablea el grafo de `IActiveState` en `Main.unity`. El gesto de palma arriba es de flanco: tras dispararse debe soltarse para volver a contar.

Ante un disparador, `InGameOptionsOpener` decide entre abrir, cerrar o ignorar (@fig:t10-opener).

```mermaid {#fig:t10-opener caption="Decisión de InGameOptionsOpener al detectar un disparador"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 8, "wrappingWidth": 180, "nodeSpacing": 24, "rankSpacing": 26}}}%%
flowchart LR
    A(["Disparador activo<br/>(pinza izquierda,<br/>palma 1 s, ☰ o tecla O)"]) --> B{"¿IsOpen?"}
    B -- "Sí" --> C{"¿Contexto<br/>InGame?"}
    B -- "No" --> E{"¿FlowState<br/>permitido y sin<br/>hoja agarrada?"}
    C -- "Sí" --> CL(["Close()"])
    C -- "No" --> IG(["Se ignora"])
    E -- "No" --> IG
    E -- "Sí" --> OP(["OpenInGame()"])
```

La comprobación de sesión usa `FlowState`: el panel no se abre en `None`, `Idle`, `LevelStarting`, `AllLevelsCompleted` ni `SessionEnding`. Con una hoja agarrada se bloquea la apertura para evitar falsos positivos y evitar tapar el selector de diagnóstico.

Al alternar o al recibir `OnReturnToMenuRequested` / `OnAllLevelsCompleted`, el componente solo cierra `optionsController` si `CurrentContext == OptionsContext.InGame`, de modo que no cierra las opciones del menú principal por error. En el editor, la tecla O alterna el panel (`#if UNITY_EDITOR`).

#### Posición en partida y pausa cooperativa {#sec:pausa}

Al abrirse en partida, `OptionsController.OpenInGame()` realiza tres pasos:

1. Cambia el botón contextual a «Regresar al menú» (en `OptionsContext.MainMenu` el mismo botón muestra «Salir de la app» y ejecuta el método privado `ExitApplication()`, que en el editor detiene el modo Play con `EditorApplication.isPlaying = false` y en compilado llama a `Application.Quit()`).
2. Guarda su pose junto al menú (método privado `SaveHomePose()`) y se fija frente al jugador con el método privado `PlaceInFrontOfPlayer()` (`inGameDistance = 0,8 m`, `inGameHeightOffset = −0,1 m`, bloqueo en Y y centrado del `Canvas`).
3. Publica `GameEventBus.PublishInGameOptionsToggled(true)`.

Los sistemas suscritos a `GameEventBus.OnInGameOptionsToggled(bool)` pausan la narración, congelan corrutinas o tweens, ocultan paneles o planos azules y suspenden los botones de los paneles y el selector hasta `Close()`, que restaura la pose local y publica `OnInGameOptionsToggled(false)`.

La pausa es cooperativa: `Time.timeScale` permanece en 1, de modo que la física de una hoja ya soltada no se congela y las hojas se pueden seguir agarrando. Tampoco se detienen el crecimiento, el viento ni el quemado de las hojas, porque `LeavesSpawner`, `LeafWindController` y `BurnLeafRenderer` no escuchan el evento. El cronómetro de las métricas tampoco se detiene (ver la @sec:resultado-sesion).

### Selector de diagnóstico y paneles de guía {#sec:anclaje-selector}

`DiseaseSelectionSystem` ancla el selector con `BodyLeashedPanel` al lado opuesto de la mano que agarra. En `Main.unity` usa `bodyOffset` (0,25; −0,25; 0,5) m, `yawDeadZone` 45° y `positionDeadZone` 0,4 m; el prefab del selector define (0,25; −0,25; 0,42) m, 25° y 0,12 m, y el código, (0,25; −0,25; 0,42) m, 18° y 0,12 m. `tiltAngle` vale 20° en el prefab y en el código. Los paneles de guía se colocan fuera del volumen de las hojas mediante `GuidancePlacement` (lógica pura en `RiceXR.Core`) y su adaptador `GuidancePanelPlacer`.
