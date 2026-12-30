# Sistema De Opciones

## Propósito

El sistema de opciones centraliza las preferencias que afectan a toda la aplicación y permite reutilizar el mismo panel en dos contextos:

- Menú principal: el panel aparece como una extensión lateral del menú.
- Gameplay: el panel puede abrirse desde cualquier controlador que tenga acceso a `OptionsController`.

Las opciones no forman parte de una sesión ni del progreso de los niveles. Se guardan localmente con `PlayerPrefs`.

## Archivos Relacionados

| Archivo | Responsabilidad |
| --- | --- |
| `Assets/RiceXR/Scripts/UI/MainMenu/Options/OptionsController.cs` | Control del panel, controles de UI y persistencia de preferencias. |
| `Assets/RiceXR/Scripts/UI/MainMenu/Options/InGameOptionsOpener.cs` | Decide **cuándo** se abre el panel durante una partida (gesto de mano + botón ☰). |
| `Assets/RiceXR/Scripts/UI/MainMenu/Options/HandAnchoredPanel.cs` | Ancla el panel a la mano mientras está abierto en partida y lo devuelve a su sitio al cerrarlo. |
| `Assets/RiceXR/Scripts/UI/MainMenu/MainMenuController.cs` | Conecta el botón `Opciones` del menú principal y recupera el menú al volver desde gameplay. |
| `Assets/RiceXR/Scripts/UI/DiseaseSelection/DiseaseSelectionSystem.cs` | Expone `PanelAvailable` / `SetPanelAvailability`, que el panel usa para suspender el diagnóstico. |
| `Assets/RiceXR/Scripts/Narration/NarrationReproductor.cs` | Aplica el estado de voces y la velocidad al `AudioSource` de narración. |
| `Assets/RiceXR/Scripts/Narration/GameNarrationController.cs` | Evita generar nuevas líneas de narración cuando las voces están desactivadas. |
| `Assets/RiceXR/Scripts/Flow/GameFlowController.cs` | Decide si la sesión comienza en el tutorial o en el primer nivel normal. |
| `Assets/RiceXR/Scripts/Flow/SceneInteractionManager.cs` | Permite preparar una sesión comenzando en un índice de nivel concreto. |
| `Assets/RiceXR/Prefabs/UI/MainMenu/OptionsController.prefab` | Contenedor reutilizable del panel de opciones. |
| `Assets/RiceXR/Prefabs/UI/MainMenu/Options.prefab` | Controles visuales del panel. |
| `Assets/RiceXR/Prefabs/UI/MainMenu/MainMenuUI.prefab` | Contiene el menú principal y el panel lateral de opciones. |

## Preferencias Guardadas

La clase estática `GameOptions` expone las preferencias y las guarda inmediatamente después de cada cambio.

| Propiedad | Clave de `PlayerPrefs` | Valor por defecto | Significado |
| --- | --- | --- | --- |
| `SkipIntro` | `Hojas.Options.SkipIntro` | `false` | Omite la introducción de sesión (los 4 paneles entre el menú y la selección de plano). |
| `SkipTutorial` | `Hojas.Options.SkipTutorial` | `false` | Omite el nivel tutorial al iniciar una sesión. |
| `VoicesEnabled` | `Hojas.Options.VoicesEnabled` | `true` | Permite reproducir la narración. |
| `VoicePitch` | `Hojas.Options.VoicePitch` | `1.0` | Velocidad aplicada al `AudioSource` de narración. |

`VoicePitch` se limita al intervalo `0.5` a `3.0`. El valor `1.0` representa la velocidad normal.

El prefijo de las claves sigue siendo `Hojas.` aunque la carpeta se renombrara a `RiceXR`. **No se
debe cambiar**: son claves de `PlayerPrefs` ya escritas en los cascos, y renombrarlas borraría en
silencio las preferencias de todo el mundo.

Los valores se almacenan en la ubicación de preferencias de la plataforma mediante el sistema estándar de Unity. No se escriben en `sessions.json`, porque no son métricas de la sesión.

## Controles Del Panel

`OptionsController` puede recibir referencias desde el Inspector, pero también localiza automáticamente los controles hijos por nombre. Esto permite reutilizar el prefab sin crear referencias directas a objetos de una escena concreta.

| Nombre del objeto | Componente esperado | Función |
| --- | --- | --- |
| `Tutorial` | `Toggle` | Guarda `GameOptions.SkipTutorial`. |
| `Voices` | `Toggle` | Su estado activo representa “desactivar voces”, por lo que se guarda como `!disableVoices`. |
| `Slider` | `Slider` | Cambia `GameOptions.VoicePitch`. |
| `SliderNumber` | `TextMeshProUGUI` | Muestra el valor actual del slider. |
| `ReturnToMenu` | `Button` | Solicita volver al menú cuando el contexto es in-game. |

Al cargar el panel se utilizan `SetIsOnWithoutNotify` y `SetValueWithoutNotify`. Así se actualiza la interfaz sin ejecutar los listeners como si se hubiera realizado una nueva interacción.

## Contextos De Apertura

El enum `OptionsContext` distingue la procedencia del panel.

### Menú Principal

El botón `Opciones` de `MainMenuController` llama a:

```csharp
optionsController.ToggleFromMainMenu();
```

El comportamiento es:

1. Si el panel está cerrado, establece el contexto `MainMenu`.
2. Activa el panel lateral.
3. Carga las preferencias actuales.
4. Oculta `ReturnToMenu`.
5. Si el panel ya está abierto, lo desactiva.

El contenido del menú principal no se oculta al abrir opciones. El prefab mantiene el menú principal y el panel de opciones como objetos separados dentro del mismo contenedor.

### Gameplay

`InGameOptionsOpener.Toggle()` llama a:

```csharp
optionsController.OpenInGame();
```

Este método:

1. Establece el contexto `InGame`.
2. Activa el panel.
3. Carga las preferencias actuales.
4. Muestra `ReturnToMenu`.
5. Ancla el panel a la mano del jugador (`HandAnchoredPanel.Attach()`).
6. Suspende el menú de diagnóstico y detiene la narración en curso.

El sistema de opciones sigue sin decidir **cuándo** abrirse: esa decisión vive en
`InGameOptionsOpener`, que es quien lee los disparadores. El panel solo sabe abrirse y cerrarse.

## Flujo Del Menú Principal

```text
MainMenuController.Start()
    |
    +-- conecta startButton
    +-- conecta OptionsButton
    +-- cierra OptionsController

OptionsButton.onClick
    |
    +-- OptionsController.ToggleFromMainMenu()
            |
            +-- contexto MainMenu
            +-- activa/desactiva el panel
            +-- sincroniza Toggle y Slider
            +-- oculta ReturnToMenu
```

Pulsar `Iniciar` cierra el panel de opciones antes de publicar `SessionStartRequested`.

## Flujo In-Game Para Regresar Al Menú

Cuando `ReturnToMenu` está visible y se pulsa:

```text
ReturnToMenu.onClick
    |
    +-- GameEventBus.PublishReturnToMenuRequested()
            |
            +-- GameFlowController reinicia el flujo
            +-- SceneInteractionManager destruye el nivel actual
            +-- SceneInteractionManager vuelve al índice 0
            +-- TutorialPanelController oculta el tutorial
    |
    +-- OptionsController.Close()
    +-- MainMenuController.ShowMainMenu()
```

El botón no publica este evento cuando el panel se abrió desde el menú principal, porque en ese contexto permanece oculto.

## Flujo De Voces

`NarrationReproductor` carga las preferencias en `Awake` y las aplica al `AudioSource` de narración.

### Voces Desactivadas

Cuando `VoicesEnabled` pasa a `false`:

1. Se detiene el clip que está sonando.
2. Se limpia la cola de narración.
3. Las llamadas posteriores a `Speak` y `SpeakQueued` no inician audio.
4. `GameNarrationController` deja de consumir líneas de narración.

Los efectos de selección de enfermedad utilizan otros audios y no se silencian con esta opción.

### Velocidad

El slider actualiza `AudioSource.pitch`. La cola también calcula la duración de espera usando el pitch actual para que el siguiente clip no empiece demasiado pronto ni demasiado tarde.

## Flujo De Omitir Tutorial

En `Main.unity`, `SceneInteractionManager.levelConfigs[0]` es el nivel tutorial (`TutorialGuiado.prefab`, una variante de `SpawnLeavesBase` con `isGrassAbleToShowMarker` en `false`). Los niveles normales comienzan en el índice `1`.

### Tutorial Activo

```text
SessionStartRequested
    |
    +-- PrepareForNextSession(0)
    +-- selección de plano
    +-- intro del nivel 0
    +-- TutorialPanelController.ShowAndStart()
    +-- LeavesSpawner.Activate() (TutorialGuiado)
    +-- guía interactiva
```

### Omitir Tutorial

```text
SessionStartRequested
    |
    +-- PrepareForNextSession(1)
    +-- selección de plano
    +-- intro del nivel 1
    +-- publicación de LevelStarted(1, ...)
    +-- análisis de enfermedad
    +-- spawn del nivel normal
```

Al saltar el tutorial no se instancia `TutorialGuiado`. Esto es importante porque esa variante tiene `isGrassAbleToShowMarker` en `false`, de modo que las hojas nacen con los marcadores ocultos hasta que `TutorialPanelController` entra en el acto de diagnóstico.

El método `PrepareForNextSession(int startingLevelIndex)` limita el índice al rango válido de niveles. Cuando se regresa al menú se llama sin parámetro para volver al índice `0`.

## Integración In-Game

`InGameOptionsOpener` es quien abre el panel durante la partida. Tiene **dos disparadores**, y los
dos llegan como `IActiveState` del Interaction SDK, así que el componente no lee input a mano ni
depende de `OVRInput`:

| Disparador | Cómo se arma | Notas |
| --- | --- | --- |
| Gesto de mano | `ActiveStateGroup` en AND: `ShapeRecognizerActiveState` (mano abierta) + `TransformRecognizerActiveState` (`PalmUp`) + `ActiveStateNot(PalmTowardsFace)` | Hay que **sostenerlo** `gestureHoldSeconds` (1 s por defecto) |
| Botón del mando | `ControllerButtonUsageActiveState` con `MenuButton` sobre el `ControllerRef` izquierdo | Es el ☰ del mando izquierdo; el del derecho es el botón de Meta y lo reserva el sistema |

Como `OVRManager.SimultaneousHandsAndControllersEnabled` está desactivado, manos y mandos son
excluyentes y los dos disparadores nunca compiten.

### Por qué el gesto se sostiene

El juego se juega con las manos abiertas manipulando hojas. Sin tiempo de retención el menú saltaría
solo. Hay tres filtros:

1. **Retención**: el gesto tiene que mantenerse `gestureHoldSeconds`.
2. **Sin hoja agarrada**: `GrabbableLeafListener.ActualLeafGrabbed` tiene que ser `null`. Quien tiene una hoja en la mano está diagnosticando.
3. **Estado de flujo**: solo se abre si `GameFlowController.CurrentState` no es `None`, `Idle`, `AllLevelsCompleted` ni `SessionEnding`.

El gesto es **de flanco**: después de disparar hay que soltarlo para que vuelva a contar. Si no, con
el panel colgado de la mano, la postura natural de sujetarlo lo cerraría de inmediato.

⚠️ El gesto **no es descubrible por sí solo** — nadie adivina que hay que sostener la palma 1 s.
Si no se menciona en la introducción de sesión o en el tutorial, en la práctica solo existirá el ☰.

### Gesto reservado por el sistema

Meta reserva **palma hacia la cara + pinch** en ambas manos para el menú universal de Quest. Por eso
el grafo exige `PalmUp` (palma al techo) y además incluye un `ActiveStateNot(PalmTowardsFace)`
explícito: sin él, inclinar la muñeca dejaría una zona gris donde ambos gestos compiten.

### Colocación del panel

El panel de opciones vive colgado del menú principal, en un punto fijo del cuarto. Durante la partida
el jugador ya se movió a la mesa, así que no lo vería. `HandAnchoredPanel` lo resuelve:

- `Attach()` guarda el sitio original **una sola vez** y salta el panel a la mano de inmediato.
- El seguimiento es **perezoso**: el destino solo se recalcula cuando la mano se aleja más de `deadZone`, y el panel llega amortiguado. Sin esto, apuntarle con el rayo de la otra mano sería imposible.
- El offset se calcula en ejes del mundo, no de la mano: anclado a la mano, cualquier giro de muñeca haría orbitar el panel.
- `Detach()` lo devuelve a su sitio. Hay que llamarlo **antes** de desactivar el GameObject, o el panel se quedaría guardado en la mano — `OptionsController.Close()` ya lo hace en ese orden.

### Qué se suspende mientras el panel está abierto

La partida **no se congela**: no se toca `Time.timeScale`. Las hojas siguen ahí, el viento sigue y el
passthrough sigue. Solo se suspende lo que competiría con el panel:

- `DiseaseSelectionSystem.SetPanelAvailability(false)` — el menú de diagnóstico usa el mismo rayo y el mismo espacio.
- `NarrationReproductor.Stop()` — si no, la narración seguiría hablando sobre el menú.

Al cerrar se restaura el valor **anterior** de la disponibilidad, leído de
`DiseaseSelectionSystem.PanelAvailable`, y no un `true` fijo: durante los actos guiados del tutorial
el diagnóstico está bloqueado a propósito, y devolverlo a `true` rompería el tutorial.

### Cableado en la escena

1. GameObject `OptionsGesture` bajo `[BuildingBlock] OVRInteractionComprehensive → OVRHands → HandFeaturesLeft`, con `FingerFeatureStateProvider` + `TransformFeatureStateProvider` (ambos sobre el `HandRef` izquierdo), los dos recognizers, el `ActiveStateNot` y el `ActiveStateGroup` en AND.
2. Asset `ShapeRecognizer` (`Assets > Create > Meta > Interaction > SDK > Pose Detection > Shape`) en `Assets/RiceXR/ScriptableObjects/`, con los cinco dedos en `Curl = Open` y `Flexion = Open`.
3. `ControllerButtonUsageActiveState` con el `ControllerRef` izquierdo y `MenuButton`.
4. `InGameOptionsOpener` en un GameObject propio, con las tres referencias.
5. `HandAnchoredPanel` en el GameObject `OptionsController` de `MainMenuUI.prefab`, con `handAnchor` apuntando al transform de la mano izquierda.

En el editor hay un atajo `#if UNITY_EDITOR`: la tecla **O** alterna el panel sin gestos ni casco,
igual que la tecla **C** de `DiseaseSelectionSystem`.

### Notas

El objeto que contiene `OptionsController` debe estar activo en la jerarquía. En `MainMenuUI.prefab`
lo está: `Menu` y `OptionsController` son **hermanos** bajo la raíz, y `MainMenuController` solo
desactiva `Menu`. La raíz nunca se desactiva, así que el panel de opciones sigue siendo alcanzable
durante toda la partida.

No se debe usar `ToggleFromMainMenu()` para abrir las opciones durante gameplay, porque ese método
oculta `ReturnToMenu`, marca el contexto como `MainMenu` y suelta el panel de la mano.

## Comprobaciones Al Modificar El Sistema

- Mantener sincronizados `tutorialLevelIndex` en `GameFlowController`, `UIGameListener` y `GameNarrationController`.
- Si se cambia el orden de `levelConfigs`, revisar qué prefab ocupa el índice tutorial.
- Si se renombran controles del prefab, actualizar `ResolveReferences()`.
- Si se cambia el rango de velocidad, actualizar la validación de `GameOptions.VoicePitch` y el slider.
- El botón `ReturnToMenu` debe permanecer desactivado por defecto en el prefab.
- Probar tanto una sesión con tutorial como una sesión con tutorial omitido.
- Si se toca `Close()`, mantener el orden: `Detach()` **antes** del `SetActive(false)`.
- Si se añade otro sistema que bloquee el menú de diagnóstico, seguir leyendo `PanelAvailable` antes de bloquearlo en vez de asumir `true`.
- Las claves de `PlayerPrefs` conservan el prefijo `Hojas.`; renombrarlas borra las preferencias guardadas en los cascos.

## Prueba Manual

1. Abrir el menú principal y pulsar `Opciones`.
2. Confirmar que el panel aparece a la derecha sin ocultar el menú.
3. Cambiar cada opción y cerrar el panel.
4. Volver a abrirlo y comprobar que conserva los valores.
5. Iniciar una sesión con `Omitir tutorial` desactivado y confirmar que aparece el tutorial.
6. Activar `Omitir tutorial` y comenzar otra sesión.
7. Confirmar que el primer nivel cargado es el índice `1` y que aparece el selector de enfermedad.
8. Abrir opciones con `OpenInGame()` y comprobar que aparece `ReturnToMenu`.
9. Desactivar voces durante una frase y confirmar que se detiene el audio pendiente.

### Del disparador in-game

En el editor, con la tecla **O**:

10. En pleno nivel, abrir el panel y confirmar que `ReturnToMenu` está **visible**.
11. Con el panel abierto, agarrar una hoja: el menú de diagnóstico **no** debe aparecer.
12. Cerrar el panel y volver a agarrar la hoja: el menú de diagnóstico **sí** debe aparecer.
13. Pulsar `Volver al menú`: el nivel se destruye, vuelve el menú principal y `FlowState` pasa a `Idle`.
14. Volver a iniciar sesión: debe verse el botón «Iniciar y omitir selección de planos» (el plano se conservó).
15. Abrir opciones desde el menú principal y confirmar que el panel vuelve a su sitio fijo y que `ReturnToMenu` está **oculto**.
16. Durante los actos guiados del tutorial, abrir y cerrar el panel: el menú de diagnóstico debe seguir **bloqueado** después de cerrar.
17. Estando en el menú principal (`FlowState.Idle`), pulsar la tecla: el panel **no** debe abrirse en contexto in-game.

En el casco:

18. Con **mandos**: el ☰ izquierdo abre y cierra. Grip, gatillo y joystick no deben disparar nada.
19. Con **manos**: palma izquierda al techo, dedos extendidos, sostener 1 s → abre. El panel sigue la mano con retardo y se puede apuntar con la derecha.
20. Girar la palma hacia la cara y hacer pinch → debe salir el menú universal de Quest, **no** el panel de opciones.
21. Jugar un nivel entero sin invocar el gesto a propósito y confirmar que no se abre solo ni una vez.
