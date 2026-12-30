# Cómo funciona Rice XR {#sec:como-funciona}

Rice XR es una aplicación educativa de realidad mixta (combinación del entorno real captado por las cámaras del visor con objetos digitales) para Meta Quest sobre el diagnóstico de enfermedades del arroz. El jugador elige una superficie real de su habitación, sobre ella brota un terreno con hojas de arroz enfermas y debe identificar la enfermedad y la severidad de cada hoja hasta completar cuatro niveles.

Este capítulo presenta las piezas del sistema y recorre una partida de principio a fin, desde el menú principal hasta el guardado de resultados. Con él basta para entender el sistema; los capítulos siguientes amplían cada parte.

## Las piezas {#sec:piezas}

Rice XR se apoya en cuatro piezas que interactúan de forma local, sin servidor externo (@fig:piezas):

- **Jugador:** interactúa con las manos o con los mandos, de forma excluyente (una modalidad a la vez). Pulsa los paneles con toque directo (*poke*) o con rayo a distancia, y agarra las hojas solo de cerca.
- **Visor (Meta Quest 2, Pro, 3 o 3S):** entrega el *passthrough* (vista en vivo de la habitación real), el seguimiento de cabeza, manos o mandos y la geometría escaneada del cuarto mediante MRUK (*Mixed Reality Utility Kit*, kit de Meta para leer superficies reales).
- **Aplicación (Rice XR):** construida en Unity 6 (`6000.4.0f1`) con OpenXR y el SDK de Meta (`81.0.0`). Toda la experiencia corre en una única escena (`Assets/Scenes/Main.unity`), sin cargas intermedias.
- **Archivos locales:** dos archivos de resultados (`sessions.json` y `sessions.csv`) en el almacenamiento del visor y las preferencias del jugador en `PlayerPrefs`. La extracción hacia un computador es manual por USB mediante `adb pull`.

```mermaid {#fig:piezas caption="Piezas de Rice XR y cómo se comunican" width=16}
%%{init: {"layout": "dagre", "flowchart": {"curve": "linear", "minNodeWidth": 10, "padding": 6, "wrappingWidth": 120, "nodeSpacing": 18, "rankSpacing": 22}}}%%
flowchart LR
  J["<b>Jugador</b><br/>manos o<br/>mandos"]
  subgraph Q["Visor Meta Quest"]
    OS["<b>Horizon OS<br/>y MRUK</b><br/>cuarto real"]
    APP["<b>Rice XR</b><br/>Unity 6<br/>escena única"]
    FS[("<b>Archivos</b><br/>JSON, CSV<br/>PlayerPrefs")]
  end
  DEV["<b>Equipo</b><br/>USB<br/>adb pull"]
  J <--> OS
  OS --> APP
  APP --> FS
  FS --> DEV
```

## Una partida, paso a paso {#sec:partida}

La @fig:recorrido resume el recorrido completo de una partida. El tiempo avanza de arriba abajo, cada flecha representa una acción o respuesta y el tramo marcado como `loop` se repite en cada nivel. Las secciones siguientes explican cada etapa en el mismo orden.

```mermaid {#fig:recorrido caption="Recorrido completo de una partida en Rice XR" width=15}
%%{init: {"sequence": {"width": 175, "height": 34, "actorMargin": 85, "messageMargin": 20, "boxMargin": 6, "diagramMarginY": 4}}}%%
sequenceDiagram
    participant J as Jugador
    participant R as Rice XR
    participant V as Visor y archivos
    J->>R: 1. Pulsa Iniciar (ve la intro de sesión)
    R->>V: 2. Consulta la habitación escaneada
    V-->>R: superficies válidas
    J->>R: Mantiene 3 s sobre un plano azul
    R-->>J: despliega el terreno flotante
    loop niveles 1 a 4
        R-->>J: 3. Intro de nivel (y enfermedad en 2 y 3)
        R-->>J: 4. Brotan las hojas (tutorial en nivel 1)
        J->>R: 5. Agarra hoja y confirma diagnóstico
        R-->>J: quema hoja o avisa error, felicita al cerrar
    end
    J->>R: 6. Escribe apodo y pulsa CONTINUAR
    R->>V: 7. Guarda sessions.json y sessions.csv
    R-->>J: vuelve al menú con la clasificación
```

### Menú principal e introducción de sesión

Al abrir Rice XR aparece el menú principal con la tabla de clasificación (*leaderboard*, ordenada por menor tiempo total), el botón «Iniciar», el botón «Opciones» y —cuando ya hubo una superficie elegida en la misma ejecución— el botón «Iniciar (Omitir selección de planos)».

Antes de arrancar la partida, la aplicación comprueba que todos los niveles compartan el catálogo de enfermedades vigente y tengan al menos una hoja diagnosticable; si algo falla, no inicia la sesión.

Salvo que en Opciones esté activado «Omitir intro», se reproduce la **introducción de sesión**: cuatro paneles narrados frente al jugador. Los tres primeros avanzan solos (8 s, 8 s y 12 s) y el cuarto espera a que el jugador pulse «Continuar».

**En el código:**

- `MainMenuController.cs`: controla el panel del menú, pide a `LeaderboardController` llenar la clasificación y muestra u oculta el botón de omitir planos según si `SceneInteractionManager` conserva una superficie previa. Al iniciar, valida con `SceneInteractionManager` que todos los niveles sean diagnosticables con el catálogo vigente, cierra Opciones, publica la solicitud de inicio en el bus y encoge el panel.
- `SessionIntroController.cs`: ubica los paneles de bienvenida frente a la cámara, recorre en orden los pasos configurados con entrada escalonada, publica la línea de narración de cada panel en el bus, espera su duración o la pulsación de «Continuar» y avisa al orquestador al terminar.

### Elegir superficie

Si la partida no reutiliza la superficie anterior, Rice XR consulta la habitación actual en MRUK y coloca **planos azules** interactivos sobre cuatro tipos de superficie real: mesas, muebles de almacenamiento, camas y superficies clasificadas como «otro» (el piso, las paredes y los sofás no se ofrecen).

En el visor solo se usa la habitación real escaneada. Si falta el permiso de espacio o el cuarto no está escaneado, no aparecen planos y se muestra el aviso «No encontramos tu habitación» mientras la aplicación vuelve a comprobar cada 0,5 s. En el editor de PC se usa una habitación de ejemplo para poder probar sin visor.

Para evitar selecciones accidentales, el jugador debe mantener el toque o el rayo sobre el plano azul elegido durante 3 segundos hasta llenar la barra de carga. Al completarse, los planos azules se encogen y se despliega sobre la superficie elegida un **terreno** flotante con aspecto de isla de pasto, que permanece activo durante todos los niveles.

**En el código:**

- `RoomSourceSelector.cs`: se ejecuta antes que MRUK para forzar el uso de la habitación real en el visor (Android) y conservar el origen del Inspector en el editor.
- `PlaneConfigurationSpawner.cs`: hereda de `AnchorPrefabSpawner` para crear los planos azules sobre las superficies filtradas, ajustarlos al volumen detectado y elevarlos sobre la superficie.
- `RoomNoticeController.cs`: escucha la disponibilidad de habitación que publica `GameFlowController` cada 0,5 s para mostrar el aviso «No encontramos tu habitación» y retirarlo al encontrar cuarto o volver al menú.
- `WaveBorderController.cs` (`LoadingWaveController`) y `ButtonLogic.cs` (`ButtonPlaneLogic`): animan las ondas y la barra de carga del plano azul y, al llenarse, publican en el bus su posición, rotación y tamaño mundial.
- `SurfaceGroundController.cs`: genera la malla del terreno flotante con `GroundMeshBuilder` sobre el plano guardado en `SceneInteractionManager`, anima la isla y sus decoraciones y la recoge al volver al menú.

### Niveles y tutorial guiado

Una partida completa recorre cuatro niveles (cuya configuración exacta está en la sección de niveles del @sec:datos). Antes de cada nivel aparece el panel de **introducción de nivel** («Niveles»), que resalta el nivel actual y espera a que el jugador pulse «CONTINUAR» (o avanza solo tras 60 s). En el nivel final aparece previamente una miniguía de aviso. Al cerrarse la introducción del primer nivel comienza el cronómetro de la partida.

- **Nivel 1 (tutorial guiado):** las hojas brotan mientras un panel frontal guía al jugador en cinco pasos: agarrar una hoja, observarla (8 s), ver revelarse el **marcador** sobre la hoja (20 s), diagnosticar la primera hoja —momento en que se habilita el **selector de diagnóstico**— y diagnosticar una segunda por su cuenta. Si el jugador suelta la hoja durante la fase guiada, el panel vuelve al paso de agarrar y retoma donde iba al sujetarla de nuevo. Si en Opciones está activo «Omitir tutorial», la sesión empieza directamente en el nivel 2.
- **Niveles 2 y 3 (aprendizaje):** antes de que broten las hojas, tres paneles forman la **presentación de la enfermedad** del nivel (portada, descripción y escala de daño), avanzando con «CONTINUAR». Al terminar, queda visible una **ficha de consulta** durante todo el nivel, brotan las hojas y, al agarrar cada una, su marcador muestra la enfermedad y la severidad como apoyo.
- **Nivel 4 (evaluación final):** mezcla hojas de ambas enfermedades sin presentación previa, sin ficha de consulta y sin marcadores.

**En el código:**

- `GameFlowController.cs`: coordina la progresión de niveles y decide si arrancar en el nivel 1 o en el 2 según «Omitir tutorial». Inicia el cronómetro en `SessionMetricsTracker` al cerrarse la primera introducción de nivel, lanza el tutorial en el nivel 1 o espera la presentación en los niveles siguientes, y ordena a `SceneInteractionManager` instanciar y retirar cada nivel.
- `LevelIntroController.cs`: evalúa las reglas de miniguía (como el aviso previo del nivel final), resalta el nivel activo en el panel «Niveles», espera «CONTINUAR» o el autoavance configurado y devuelve el control al orquestador al cerrarse.
- `TutorialPanelController.cs`: ejecuta la máquina de actos del nivel 1: publica el inicio del tutorial para que broten las hojas, bloquea el selector de diagnóstico hasta el cuarto acto, controla los temporizadores de observación y pista, revela los marcadores en la hoja guiada, guarda el acto actual si el jugador la suelta para retomarlo al agarrarla de nuevo y actualiza el panel frontal de mensajes.
- `DiseaseIntroController.cs`: lanzado por `UIGameListener` en los niveles 2 y 3, arma y presenta los tres paneles de la enfermedad (portada, información y escala de daño), publica la narración de cada panel, avanza con «CONTINUAR» y avisa al terminar para mostrar la ficha de consulta (`PlantDiseasePanelController`) y habilitar el brote de hojas.

### Diagnóstico de una hoja

Las hojas se agarran únicamente de cerca, con la mano o el mando (no admiten rayo). Al sujetar una hoja, el selector de diagnóstico aparece flotando al lado opuesto de la mano que la sostiene y sigue al jugador con una zona muerta para no desplazarse con giros pequeños de cabeza.

El diagnóstico se realiza en dos pasos: primero se elige la enfermedad y luego la severidad, y se pulsa «Confirmar». La @fig:diagnostico muestra qué ocurre al confirmar.

```mermaid {#fig:diagnostico caption="Qué ocurre cuando el jugador confirma un diagnóstico"}
%%{init: {"layout": "dagre", "flowchart": {"minNodeWidth": 10, "padding": 6, "wrappingWidth": 150, "nodeSpacing": 20, "rankSpacing": 22}}}%%
flowchart TB
  I(["Confirma diagnóstico"]) --> Q1{"¿Hoja ya<br/>resuelta?"}
  Q1 -->|"Sí"| X(["Se ignora"])
  Q1 -->|"No"| E["Evalúa enfermedad y severidad"]
  E --> Q2{"¿Coincide?"}
  Q2 -->|"No"| ER["Aviso de error y suma fallo"]
  ER --> S(["Sigue el nivel"])
  Q2 -->|"Sí"| OK["Quema hoja y muestra progreso"]
  OK --> Q3{"¿Completó<br/>el nivel?"}
  Q3 -->|"No"| S
  Q3 -->|"Sí"| F(["Felicitación y retira hojas"])
```

- **Acierto:** suena la confirmación, la hoja se quema y se desactiva (su base queda plantada en el terreno), se muestra el aviso de acierto con el progreso del nivel durante 3 s y el intento queda registrado. Una hoja ya resuelta se ignora el resto del nivel para no distorsionar las métricas.
- **Error:** suena el aviso de error, se suma un fallo en las métricas y el jugador puede intentarlo de nuevo.
- **Fin de nivel:** al completar las hojas requeridas aparece el mensaje de felicitación durante 3 s, las hojas restantes se encogen y se destruyen, y tras una pausa de transición (1,1 s) arranca el siguiente nivel.

**En el código:**

- `Leaf.cs`: representa cada hoja en la escena; almacena sus manchas, rellena y muestra u oculta sus marcadores, escucha el agarre y la suelta del Interaction SDK para registrar la hoja activa en `GrabbableLeafListener` y, tras un acierto, delega el quemado a `BurnLeafRenderer` antes de desactivarse dejando la base plantada en el terreno.
- `DiseaseSelectionSystem.cs`: vigila la hoja agarrada en `GrabbableLeafListener`, ancla el selector flotante al lado opuesto de esa mano mediante `BodyLeashedPanel` y gestiona los dos pasos de elección en `DiseaseSelectionView`. Al confirmar, ignora hojas ya resueltas, consulta a `DiagnosisEvaluator`, reproduce el sonido correspondiente, registra el intento en el bus, dispara el quemado si hubo acierto, muestra el aviso con el progreso del nivel y avisa cuando se completan todas las hojas requeridas.
- `DiagnosisEvaluator.cs`: contiene la lógica pura (en `RiceXR.Core`, sin dependencias de Unity) que comprueba si enfermedad y severidad coinciden con alguna mancha, validando las severidades habilitadas, el margen de error y el comodín `-1`.
- `UIGameListener.cs`: al completarse todas las hojas requeridas del nivel, muestra el mensaje de felicitación durante 3 s mediante `UIMessagesController` y libera la transición para que `GameFlowController` y `SceneInteractionManager` retiren las hojas restantes y pasen al siguiente nivel.

### Opciones durante la partida

Mientras no haya una hoja agarrada y fuera de los estados de inicio y cierre, el jugador puede abrir el panel de Opciones con tres disparadores: el botón ☰ del mando izquierdo, palma izquierda hacia la cara con pinza, o palma izquierda abierta hacia arriba durante 1 s.

Al abrirse se aplica una pausa cooperativa: se ocultan los paneles activos y se detienen la narración y los temporizadores del flujo, pero el tiempo del motor (`Time.timeScale`) no se detiene para mantener fluido el seguimiento de cabeza y manos. Desde ahí el jugador puede ajustar las voces o pulsar «Regresar al menú» para abandonar la partida sin guardarla, conservando la superficie elegida.

**En el código:**

- `InGameOptionsOpener.cs`: comprueba en cada fotograma los tres disparadores (botón ☰ del mando izquierdo, gesto del sistema de mano izquierda mediante `OVRInput` y palma izquierda abierta hacia arriba sostenida 1 s con rearme al soltar), exige una partida en curso sin ninguna hoja agarrada antes de abrir y cierra el panel automáticamente si la partida termina o vuelve al menú.
- `OptionsController.cs`: coloca el panel frente al jugador en partida, cambia el botón contextual a «Regresar al menú» y publica la pausa cooperativa en el bus para ocultar paneles y pausar narración y temporizadores sin detener `Time.timeScale`. Guarda los cambios de voz en `GameOptions` y, al salir, cierra sin reanudar, publica la salida en el bus y reabre el menú.

### Final de la partida y guardado

Al completar el cuarto nivel aparece el panel de fin de sesión frente al jugador. En ese momento se cierra la medición de tiempo y se muestran el tiempo total, el total de fallos, el promedio por nivel y el detalle de cada nivel.

El jugador puede escribir un apodo con el teclado del sistema del visor (si lo deja vacío se guarda como `Anónimo`) y pulsar «CONTINUAR». Rice XR guarda la sesión en `sessions.json`, actualiza `sessions.csv`, recoge el terreno y, tras unos 2 segundos, regresa al menú principal con la tabla de clasificación actualizada. Si falla el guardado, el panel permanece abierto para reintentar y avisa por voz si las voces están activas.

**En el código:**

- `EndSessionController.cs`: al completarse el último nivel, coloca el panel final frente a la cámara, cierra las métricas con `SessionMetricsTracker`, rellena el resumen y activa el campo de apodo para abrir el teclado virtual. Al pulsar «CONTINUAR», usa `Anónimo` si quedó vacío, guarda, publica el resultado y, si tuvo éxito, espera 1,2 s, encoge el panel, pide volver al menú (recogiendo el terreno) y reabre el menú principal.
- `SessionMetricsTracker.cs`: escucha el inicio de nivel, cada intento evaluado y el cierre de nivel para medir tiempos con `Time.unscaledTime` y contar fallos; al finalizar entrega el objeto `SessionResult` con totales, promedio y detalle por nivel, o descarta los datos si se abandona la partida antes de terminar.
- `SessionDataSaver.cs`: lee las sesiones acumuladas en `sessions.json` dentro de `Application.persistentDataPath`, añade la nueva sesión, reescribe el archivo JSON y regenera el resumen tabular en `sessions.csv`; devuelve error si falla la escritura para permitir reintentar sin cerrar el panel.

## Dónde está cada parte del proyecto {#sec:donde}

El contenido propio vive dentro de `Assets/RiceXR/`, salvo la escena, los audios de narración y las pruebas (@tab:donde).

Tabla: Ubicación de las partes principales del proyecto {#tab:donde}

| Carpeta o archivo | Qué contiene |
|---|---|
| `Assets/Scenes/Main.unity` | Única escena del juego |
| `Assets/RiceXR/Scripts/Flow/` | Bus de eventos, máquina de estados y gestión de niveles |
| `Assets/RiceXR/Scripts/Core/` | Lógica pura sin dependencias de Unity (evaluación, severidad, reparto, terreno y colocación) |
| `Assets/RiceXR/Scripts/Leaf/` y `Spawning/` | Hojas, agarre, viento, quemado, planos azules, terreno y generación de hojas |
| `Assets/RiceXR/Scripts/UI/` | Menú, opciones, introducciones, tutorial, selector de diagnóstico, avisos y fin de sesión |
| `Assets/RiceXR/Scripts/Narration/` | Controlador, reproductor y biblioteca de narración; los `.mp3` están en `Assets/Resources/Audio/Narration/` |
| `Assets/RiceXR/Scripts/Session/` | Métricas de sesión, guardado en JSON/CSV y tabla de clasificación |
| `Assets/RiceXR/ScriptableObjects/` | Catálogo de enfermedades, definiciones de enfermedad y biblioteca de narración |
| `Assets/RiceXR/Prefabs/`, `Art/`, `Shaders/` y `UI/` | Prefabs, modelos 3D, materiales, texturas, shader de hoja y paneles UXML/USS |
| `Assets/Tests/EditMode/` | Pruebas EditMode de la lógica pura y flujos de editor |
