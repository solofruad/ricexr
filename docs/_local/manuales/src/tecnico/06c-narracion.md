## Narración y audio {#sec:narracion}

El sistema de narración escucha el bus de eventos de forma desacoplada: una biblioteca ScriptableObject, cuatro reglas de repetición y un reproductor con cola deciden qué audio suena.

### Componentes

La narración se reparte en cuatro piezas:

- **`GameNarrationController`** escucha el bus de eventos y los eventos C# del tutorial, traduce cada situación a un identificador de línea y aplica las reglas de repetición.
- **`NarrationLineLibrary`** (ScriptableObject) contiene las entradas `NarrationLineEntry`: identificador, descripción, bandera `enabled`, reglas y lista de clips. El menú de creación es `Create > Hojas > Narration > Line Library`.
- **`NarrationReproductor`** mantiene la cola de clips y el `AudioSource`. Respeta `GameOptions.VoicesEnabled` y `GameOptions.VoicePitch`. Su API es `Speak`, `SpeakQueued`, `Stop`, `SetPaused`, `IsPaused`, `SetVoicesEnabled` y `SetVoicePitch`. `SetPaused(true)` pausa el `AudioSource` y detiene el avance de la cola; `Stop()` limpia también el `clip` incluso si estaba pausado.
- **`GameNarrationLineIds`** (en `GameNarrationDefaults.cs`) define como constantes los identificadores (`SESSION_INTRO_WELCOME`, `TUTORIAL_BEGIN`, `PROGRESS_REMAIN_1` a `PROGRESS_REMAIN_10`, etc.).

El proyecto contiene 54 archivos `.mp3` en `Assets/Resources/Audio/Narration/Spanish/`. Cada entrada de la biblioteca puede tener varios clips. `TryGetRandomClip` hace tantos sorteos con reemplazo como clips tenga la lista y usa el primero que no sea nulo; si todos los sorteos caen en clips nulos, registra `[Narration] Audios nulos para <id>` aunque la lista tenga algún clip válido.

Una línea solo llega a `NarrationReproductor` si las opciones en partida están cerradas, las voces están habilitadas, sus reglas la admiten y se obtiene un clip (@fig:t12-flujo).

```mermaid {#fig:t12-flujo caption="Recorrido de una línea de narración"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 8, "wrappingWidth": 420}}}%%
flowchart TB
    A(["Evento de GameEventBus o TutorialPanelController"]) --> G{"¿Opciones<br/>cerradas y<br/>VoicesEnabled?"}
    G -- "Sí" --> B{"¿TryResolveLine()<br/>y CanPlay()?"}
    B -- "Sí" --> C{"¿TryGet<br/>RandomClip()?"}
    C -- "Sí" --> F(["Speak() o SpeakQueued(), y RegisterPlayed()"])
    G -- "No" --> X(["La línea se descarta"])
    B -- "No" --> X
    C -- "No" --> X
```

### Eventos que activan narración

El controlador se suscribe a los eventos de inicio de sesión, paneles de introducción de sesión y de enfermedad (y el botón de continuar de estos últimos, que corta la voz en curso), intro de nivel, tutorial (incluidos `TutorialActChanged` y `GuidedPhaseCompleted`), inicio y generación de nivel, evaluación y selección de plantas, fin de nivel, fin de sesión, resultado del guardado, opciones en partida (`OnInGameOptionsToggled`) y retorno al menú (`OnReturningToMenu` y `OnReturnToMenuRequested`). La selección de plano, el cierre de la sesión, la pausa y los paneles de introducción tienen un comportamiento propio:

- `START_SELECT_PLANE` **no** se dispara al pulsar «Iniciar»: se dispara cuando el flujo entra en `WaitingForPlaneSelection`, porque con la introducción de sesión de por medio pasan varios segundos. Se difiere un fotograma (y espera si las opciones están abiertas) porque el orden de suscripción al bus no está garantizado y `ResetSessionState()` corta la narración en curso. Si no hay habitación, `OnRoomAvailabilityChanged(false)` cancela la línea, que suena cuando la habitación aparece.
- El último nivel usa `FinalWarning` automáticamente. La felicitación final (`AllLevelsComplete`) suena en el último acierto al recibir `OnDiagnosisAttemptEvaluated`, y `HandleAllLevelsCompleted` encola `EndSessionPromptSave`. Las líneas de cierre (`LevelComplete`, `EndSessionPromptSave`, `ReturnMenu`) se encolan con `SpeakLineQueued` para no cortarse entre sí. `LevelComplete` no se narra al completar el último nivel.
- Al recibir `OnInGameOptionsToggled(true)`, el controlador llama a `narrationReproductor.SetPaused(true)` y bloquea nuevas reproducciones hasta cerrar opciones. Al recibir `OnReturnToMenuRequested`, detiene la corrutina de `START_SELECT_PLANE`, quita la pausa y limpia el estado; el audio en curso solo se detiene si había una sesión activa.
- Las líneas de los paneles de introducción llegan en el parámetro `narrationLineId` de `OnSessionIntroPanelShown` y `OnDiseaseIntroPanelShown`, de modo que el dato de cada paso (`SessionIntroStep.narrationLineId`, `DiseaseIntroContent.*NarrationLineId`) decide qué voz suena.

### Reglas de repetición {#sec:reglas-narracion}

Cada entrada de la biblioteca define sus reglas (@tab:t12-reglas). `CanPlay` las evalúa antes de reproducir y `RegisterPlayed` las anota después.

Tabla: Reglas de repetición de `NarrationLineEntry` {#tab:t12-reglas}

| Regla | Efecto | Observación |
|---|---|---|
| `enabled` | Si es falso, la línea nunca suena | Interruptor rápido |
| `oncePerSession` | Suena una vez por sesión | Sirve en cualquier momento |
| `oncePerLevel` | Suena una vez por nivel | Filtra desde el inicio del primer nivel |
| `cooldownSec` | Espera mínima entre repeticiones | Usa `Time.time` |
| `firstErrorOnly` | Solo en el primer error del nivel | Filtra desde el inicio del primer nivel |

> **Advertencia:** `_currentLevelIndex` vale −1 hasta que empieza el primer nivel de la sesión. En ese tramo (introducción de sesión, selección de plano e introducción del primer nivel), `oncePerLevel` y `firstErrorOnly` **no filtran nada** y debe usarse `oncePerSession`. Después, el índice conserva el último nivel iniciado: la presentación de la enfermedad ya cuenta como parte de su nivel, y el panel «Niveles» que la precede, como parte del anterior.

`ResetSessionState()` limpia el historial al iniciar una sesión y detiene la narración en curso.

### Narrar desde otro sistema

Para narrar desde otro sistema se publica un evento al bus y se añade el manejador en `GameNarrationController`, que es lo que hace la introducción con `OnSessionIntroPanelShown`. `SpeakLine`, `SpeakLineQueued` y `SpeakSequence` son privados: así todas las reglas de repetición se aplican en un único lugar.
