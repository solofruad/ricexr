# Visión general y stack {#sec:vision}

Rice XR es una experiencia de realidad mixta (MR) para Meta Quest centrada en el diagnóstico de enfermedades del arroz, ejecutada en una sola escena y de forma local en el visor.

## Qué hace el sistema

Rice XR usa passthrough para mostrar el entorno real y el escaneo de espacio de Meta (MRUK) para detectar superficies. El jugador elige una superficie detectada como mesa, almacenamiento, cama u «otro» (el piso no se ofrece) y sobre ella se despliega una isla de terreno con hojas de arroz. Todas las hojas de los niveles presentan enfermedad y son diagnosticables.

Al agarrar una hoja, el jugador la inspecciona y elige enfermedad y severidad en un menú flotante. Cada acierto quema la hoja y acerca al jugador al final del nivel. Al completar todos los niveles, el resultado se guarda con un apodo en un leaderboard local.

Las enfermedades modeladas son *Pyricularia oryzae* y *Rhynchosporium oryzae* (identificadores `pyricularia-oryzae` y `rhynchosporium-oryzae`). La sesión recorre cuatro niveles: un tutorial guiado y tres niveles de contenido. Los dos niveles de aprendizaje presentan la enfermedad antes de que crezcan las hojas; el nivel final no ofrece ayudas.

El proyecto funciona en una única escena, `Assets/Scenes/Main.unity`, sin cargas intermedias. Todo el recorrido (menú, introducción, selección de plano, niveles y fin de sesión) ocurre dentro de ella, coordinado por una máquina de estados.

## Contexto de uso

El jugador usa un Meta Quest (2, Pro, 3 o 3S) con manos o mandos; ambas modalidades son excluyentes.

El visor aporta el passthrough y el seguimiento; el sistema de Meta gestiona el escaneo del espacio y Rice XR lo consume mediante MRUK (@fig:t02-contexto). Los resultados se escriben en archivos locales que el desarrollador extrae con `adb pull`.

```mermaid {#fig:t02-contexto caption="Contexto del sistema y despliegue de Rice XR"}
%%{init: {"flowchart": {"nodeSpacing": 20, "rankSpacing": 30}}}%%
flowchart LR
  J["<b>Jugador</b><br/>Manos o mandos<br/>(excluyentes)"]
  subgraph Q["Meta Quest 2 / Pro / 3 / 3S (Horizon OS)"]
    direction TB
    OS["<b>Horizon OS Runtime</b><br/>Passthrough, seguimiento, Scene API"]
    APP["<b>Rice XR</b><br/>Unity 6, OpenXR, URP, Meta XR SDK 81"]
    FS[("<b>Almacenamiento Android</b><br/>sessions.json, .csv, PlayerPrefs")]
    OS -->|"Poses, passthrough,<br/>MRUK"| APP
    APP -->|"Lee y escribe"| FS
  end
  DEV["<b>Desarrollador</b><br/>Extracción manual<br/>(USB / adb pull)"]

  J <-->|"Gestos, poke, agarre<br/>Paneles, hojas, voz"| Q
  Q -->|"adb pull"| DEV
```

El flujo de datos hacia el exterior es unidireccional y manual: la aplicación escribe y el desarrollador extrae.

> **Nota:** los permisos de escena, anclajes y passthrough se declaran en `Assets/Plugins/Android/AndroidManifest.xml`. Los detalles de configuración y despliegue se tratan en el @sec:entorno y en la @sec:build.

## Stack tecnológico

Los números de versión de las tecnologías de las que depende el proyecto (@tab:t02-stack) proceden de `Packages/manifest.json` y `ProjectSettings/ProjectVersion.txt`.

Tabla: Stack tecnológico de Rice XR {#tab:t02-stack}

|Capa|Tecnología|Versión|Uso en el proyecto|
|---|---|---|---|
|Motor|Unity 6|6000.4.0f1|Editor, runtime e IL2CPP para Android|
|Render|Universal Render Pipeline|17.4.0|Materiales y shader de hoja (`Custom/BurnLeaf_VR`)|
|XR|OpenXR y XR Management|1.16.1 y 4.5.2|Loader activo con la feature `MetaXRFeature`|
|SDK de Meta|`com.meta.xr.sdk.all`|81.0.0|MRUK, Interaction SDK (poke, agarre, gestos), Building Blocks|
|UI de mundo|UI Toolkit y uGUI|Unity 6 y 2.0.0|Casi todos los paneles usan UI Toolkit; menú principal, selector y fin de sesión usan uGUI|
|Animación|DOTween|Plugin en `Assets/Plugins/Demigiant/DOTween`|Escalas, desvanecimientos y movimientos|
|Entrada|Input System|Solo el nuevo (`activeInputHandler: 1`)|Atajos de teclado del editor|
|Pruebas|Unity Test Framework|1.6.0|Pruebas EditMode (ver la @sec:pruebas)|

La @sec:paquetes detalla los paquetes del proyecto y su estado de uso.
