## UI Toolkit en el espacio {#sec:ui-toolkit}

Los paneles de UI Toolkit en espacio de mundo fallan en silencio cuando se confunden píxeles con metros, se crean `UIDocument` por código o se desactiva su `GameObject`. Las reglas siguientes cubren dimensionado, montaje, botones y USS en Unity 6.

### Papel de UI Toolkit y uGUI

La mayoría de los paneles del juego usan UI Toolkit (`UIDocument`) en espacio de mundo. UI Toolkit solo dibuja: no recibe input por sí mismo. Las excepciones son el menú principal, el panel de opciones, el selector de diagnóstico y el panel de fin de sesión, que usan uGUI (`com.unity.ugui` 2.0.0).

Los `UIDocument` de `Main.unity` y de los prefabs de UI y de planos usan el `PanelSettings` compartido (`Assets/RiceXR/UI/Shared/PanelSettings.asset`) con `pixelsPerUnit = 100`, y el tema de ejecución `RuntimeTheme.tss`. La excepción son los marcadores de hoja: `BaseLeafDeasease.prefab` usa `LeafMarkerPanelSettings.asset`. El selector de diagnóstico es mixto: su panel es uGUI, pero el prefab también tiene `UIDocument` con el `PanelSettings` compartido.

### Tamaño en el mundo

La fórmula que relaciona píxeles y metros es:

```
metros = píxeles / PanelSettings.pixelsPerUnit × escala mundial del Transform
```

Con el `PanelSettings` compartido (`pixelsPerUnit = 100`), 100 px equivalen a 1 m antes de aplicar la escala. Con `World Space Size Mode = Fixed` (valor serializado 1), el quad del panel toma el ancho y el alto **en píxeles** del `UIDocument`, y la escala del Transform lo lleva a metros. Con `Dynamic` (valor 0), el tamaño sale del layout del elemento raíz y el ancho y el alto guardados no se usan.

> **Importante:** `UIDocument.worldSpaceSize` se expresa en píxeles, no en metros. Pasarle metros produce un panel invisible.

Los paneles de `Main.unity` combinan ambos modos con distintas escalas mundiales (@tab:t11-medidas).

Tabla: Ejemplos de dimensionado en `Main.unity` {#tab:t11-medidas}

| Panel | Modo | Escala mundial | Ancho en el mundo |
|---|---|---|---|
| `PlantDiseaseController` | `Fixed`, 642 px | 0,3 × 0,6 = 0,18 | 1,16 m |
| `PanelInfo` | `Fixed`, 900 px | 0,3 × 0,42 = 0,126 | 1,13 m |
| `RoomNoticePanel` | `Fixed`, 660 px | 0,3 × 0,5 = 0,15 | 0,99 m |
| `MsgIntroLevel` | `Dynamic` | 0,3 × 0,3 = 0,09 | Según el layout |
| `PanelCover`, `PanelSeverity` | `Dynamic` | 0,3 × 0,42 = 0,126 | Según el layout |
| `TutorialMessagePanel` | `Dynamic` | 0,3 × 0,5 = 0,15 | Según el layout |

El gizmo del quad en la vista de escena muestra el resultado sin entrar en modo Play, y es la forma más rápida de comprobar un tamaño.

### El documento se pone en la escena

Ningún panel crea su `UIDocument` por código. Cada uno se configura a mano en la escena (UXML, `PanelSettings` compartido y tamaño) y se referencia con `[SerializeField]`. El botón del último panel de la introducción de sesión no tiene esa referencia: `SessionIntroController` lo localiza por el nombre de su elemento raíz. Crear el documento en ejecución esconde el tamaño dentro del código y deja el GameObject invisible en el editor.

`PlayerFacingMessagePanel` aplica esta regla con `[RequireComponent(typeof(UIDocument), typeof(BillboardUI))]` y un campo `document` (con respaldo al `UIDocument` del propio GameObject).

#### Montaje de un panel

`DiseaseIntroController` referencia en `Main.unity` los tres paneles de presentación de enfermedad y su botón de continuar (@fig:t11-montaje).

```mermaid {#fig:t11-montaje caption="Montaje en escena de la presentación de enfermedad"}
flowchart TD
    A["DiseaseIntroController"] -->|"referencia"| B["PanelCover"]
    A -->|"referencia"| C["PanelInfo"]
    A -->|"referencia"| D["PanelSeverity"]
    A -->|"referencia"| E["ContinueButton"]
    B -->|"componentes"| F["DiseaseIntroStepPanel<br/>UIDocument + BillboardUI"]
    C -->|"componentes"| F
    D -->|"componentes"| F
    E -->|"componentes"| G["BillboardUI + PokeInteractable + RayInteractable<br/>InteractableUnityEventWrapper (×2)<br/>PokeButtonFeedback + PokeFrontSideFilter"]
    E -->|"hijo ButtonVisual"| V["UIDocument propio<br/>(sortingOrder: 1, sin m_ParentUI)"]
    G -->|"UnityEvent _whenSelect"| H["HandleContinueClicked()"]
```

Cada panel lleva `DiseaseIntroStepPanel`, un `UIDocument` con su UXML (`DiseaseIntroCover`, `DiseaseIntroInfo` o `DiseaseIntroSeverity`), `localScale` de 0,42 bajo `UIManager` (0,3) y un `BillboardUI`.

El botón tiene su propio `UIDocument` (`sortingOrder: 1`) sin documento padre: su `m_ParentUI` está vacío. Solo dos botones de `Main.unity` tienen el documento anidado al de su panel mediante `m_ParentUI`: el de `ReadyButton` (introducción de sesión) y el de `MsgIntroLevel` (panel «Niveles»). El controlador se asigna después en `UIGameListener.diseaseIntroController`.

El montaje del mensaje del tutorial es análogo: un hijo `TutorialMessagePanel` de `TutorialController` con `PlayerFacingMessagePanel`, `UIDocument` (`TutorialMessage.uxml`, modo `Dynamic`), `localScale` de 0,5 bajo `UIManager` (0,3) y `BillboardUI`, asignado en `TutorialPanelController.messagePanel`.

### Botones con poke y rayo {#sec:botones}

Un botón es un `VisualElement` normal, no un `ui:Button`. La entrada llega así:

1. Un `PokeInteractable` (con `PokeFrontSideFilter` en `_interactorFilters`) y un `RayInteractable` del SDK de Meta se colocan sobre el panel.
2. Dos `InteractableUnityEventWrapper` convierten `_whenSelect` de cada interactable en un evento de Unity.
3. Ambos eventos se cablean en el Inspector al mismo método `public void` sin parámetros: `LevelIntroController.HandleContinueClicked`, `SessionIntroController.HandleReadyClicked` o `DiseaseIntroController.HandleContinueClicked`. Los tres controladores habilitan y deshabilitan conjuntamente ambos interactables.

`PokeButtonFeedback` traduce los estados combinados a clases USS de `RiceXRUI.uss` (`poke-hover`, `ray-hover` y `poke-pressed`), y los planos azules usan `.quest-wave-root--hover` y `.quest-wave-root--selecting` desde `LoadingWaveController` (ver la @sec:xr).

Las cuatro pantallas en uGUI (`MainMenuUI.prefab`, `Options.prefab`, `DiseaseSeveritySelectorUI.prefab` y `EndSessionUI.prefab`) usan componentes nativos de uGUI y aceptan rayo y toque (`RayInteractable` + `PokeInteractable` + `PointableCanvas`; en `EndSessionUI.prefab` el toque llega mediante el prefab anidado `FlatUnityCanvas`).

### Ocultar y animar {#sec:ocultar}

Las reglas para mostrar y ocultar paneles son estrictas:

- **Nunca desactivar el GameObject** del `UIDocument`: sin él, `rootVisualElement` es `null`. Se oculta con `style.display = None` y `opacity`.
- **No hay `CanvasGroup`.** Se anima una `float` local y se vuelca en `element.style.opacity`.
- **Esperar un fotograma** tras hacer visible un panel antes de leer `resolvedStyle` o animar, porque el layout aún no está resuelto.
- Los elementos se buscan por nombre con `Q<Label>("...")`. `rootVisualElement` puede no estar listo en `Start()`; por eso `PlayerFacingMessagePanel` cachea los elementos de forma perezosa (`EnsureElements`) y se deja oculto en `Start()`, no en `Awake()`, porque `rootVisualElement` no existe hasta el `OnEnable` del `UIDocument`.
- `Start`, `OnDisable` y `OnDestroy` de `PlayerFacingMessagePanel` son `protected virtual`: si una subclase declarara los suyos privados, Unity despacharía solo esos y el desvanecimiento de la base quedaría vivo.

#### Clase reveal

La clase `reveal` no define estilos. `UIRevealSequence` la busca al mostrar un panel y encadena la entrada de cada elemento (aparece y sube) **en el orden en que están escritos en el UXML**. Mover un elemento en el UXML cambia cuándo entra.

> **Nota:** `SessionIntroController` aplica la entrada escalonada con sus propios métodos, `PrepareReveals()` y `RunStaggeredReveal()` (`Assets/RiceXR/Scripts/UI/SessionIntro/SessionIntroController.cs`): un cambio en `UIRevealSequence` no lo afecta.

### Tweens y temporizadores {#sec:tweens}

Antes de crear un tween se cancela el anterior: con `DOKill()` si anima un `Transform`, o con `Kill()` sobre la referencia guardada si anima un valor. Todo tween nuevo se vincula además con `SetLink` para que no actúe sobre un objeto destruido. El comportamiento del vínculo depende del ciclo de vida:

- `LinkBehaviour.KillOnDestroy` en objetos que se destruyen o se ocultan desactivándose temporalmente (`GameFlowController`, `LeavesSpawner`, `SurfaceGroundController`, `BurnLeafRenderer`, `PlayerFacingMessagePanel` y `PlantDiseasePanelController`).
- `LinkBehaviour.KillOnDisable` cuando la animación debe detenerse al deshabilitar el componente (`UIRevealSequence`, `DiseaseSelectionSystem`, `DiseaseIntroController`, `SessionIntroController` y `LoadingWaveController`).

`UIMessagesController`, `LevelIntroController`, `MainMenuController`, `EndSessionController` y el carrusel de `PlantDiseasePanelController` no usan `SetLink` y dependen solo de la cancelación explícita.

Los temporizadores y retardos se implementan con corrutinas y no con `DOVirtual.DelayedCall`, que falla de forma silenciosa en Android con IL2CPP.

### Posición de los paneles de guía

`PlayerFacingMessagePanel` ancla el mensaje frente a la cabeza (billboard con bloqueo en Y, distancia de 1,2 m por defecto en el código y de 1 m en el mensaje del tutorial de `Main.unity`) y, con `avoidPlayVolume` activo, lo reubica fuera del volumen de las hojas (detrás del borde lejano o encima) mediante `GuidancePanelPlacer`. Los parámetros `leafHeight` (0,9) y `volumeMargin` (0,15) definen el volumen que se evita. `Show(title, body, iconElementName)` vuelve a anclar en cada llamada. Los tres paneles de presentación de la enfermedad comparten un punto que calcula `DiseaseIntroController`, a 0,7 m de la cabeza en `Main.unity` (1,2 m por defecto en el código). Las subclases disponen de los puntos de extensión `ResolvePlacementPosition()`, `Root` y `ApplyExtraContent()`.

### Reglas de USS en Unity 6

Las reglas de estilo responden a lo que admite el USS de Unity 6 y a las convenciones del proyecto (@tab:t11-uss).

Tabla: Limitaciones de USS y alternativas {#tab:t11-uss}

| Limitación | Alternativa |
|---|---|
| No existe `linear-gradient()` | `PanelSheen.png` estirado más un `border-top` de 1 px |
| USS no admite `@keyframes` | Animación con DOTween desde C#, también en lugar de `transition-*` |
| No se modula la alpha de una `var()` | Escribir el `rgba()` a mano |
| Tres juegos de variables casi idénticos | Usar solo los `--quest-*` de `RiceXRUI.uss` |

Los paneles nuevos consumen solo los tokens `--quest-*` de `Assets/RiceXR/UI/Shared/RiceXRUI.uss`; los juegos `--c-*` pertenecen a `SessionIntro.uss` y `TutorialMessage.uss`. Para paneles nuevos se usan siempre clases USS y variables `:root` en lugar de estilos en línea.

> **Advertencia:** las referencias `project://database/` escritas a mano en UXML y USS pueden romperse sin error al mover archivos (ver la @sec:mover-assets).
