# Entorno y estructura del proyecto {#sec:entorno}

Rice XR depende de una versión fija de Unity, de OpenXR con el SDK de Meta y de un flujo de prueba en editor que compensa la ausencia de habitación MRUK real. El contenido propio se agrupa bajo `Assets/RiceXR/` con reglas de carpetas fijas.

## Requisitos de Unity

- **Editor:** Unity 6000.4.0f1 (revisión `8cf496087c8f`), según `ProjectSettings/ProjectVersion.txt`. Abrir el proyecto con otra versión provoca una actualización automática de assets y debe evitarse.
- **Módulo de Android** con backend de scripting IL2CPP y arquitectura ARM64, necesario para compilar la aplicación (ver la @sec:build).
- **Render pipeline:** URP 17.4.0.
- **Dispositivo de prueba:** Meta Quest 2, Pro, 3 o 3S en modo desarrollador. Los dispositivos admitidos se declaran en el manifiesto de Android.

## Paquetes {#sec:paquetes}

Las versiones de los paquetes que condicionan el desarrollo (@tab:t03-paquetes) proceden de `Packages/manifest.json`.

Tabla: Paquetes relevantes del proyecto {#tab:t03-paquetes}

|Paquete|Versión|Estado|Función|
|---|---|---|---|
|`com.meta.xr.sdk.all`|81.0.0|En uso|MRUK, Interaction SDK, Building Blocks, audio|
|`com.unity.xr.openxr`|1.16.1|En uso|Runtime XR; loader activo|
|`com.unity.xr.management`|4.5.2|En uso|Selección del loader por plataforma|
|`com.unity.render-pipelines.universal`|17.4.0|En uso|URP|
|`com.unity.ugui`|2.0.0|En uso|Menú principal, selector de diagnóstico, fin de sesión|
|`com.unity.test-framework`|1.6.0|En uso|Pruebas EditMode|
|`com.unity.xr.interaction.toolkit`|3.4.0|**Sin uso**|Ningún componente XRI en escena ni en prefabs|
|`com.unity.xr.hands`|1.7.3|**Sin uso**|Las manos llegan desde el SDK de Meta|

> **Importante:** `com.unity.xr.interaction.toolkit` y `com.unity.xr.hands` están instalados pero no se usan. Toda la interacción (poke, agarre, rayo de UI, seguimiento de manos y gestos) pasa por el Interaction SDK de Meta. Agregar componentes de XRI a la escena mezclaría dos sistemas de interacción incompatibles.

Además, DOTween se incluye como plugin en `Assets/Plugins/Demigiant/DOTween` y define el símbolo de compilación `DOTWEEN`.

## OpenXR y Meta

El loader XR activo es **OpenXR**, único en la lista de loaders de ambas plataformas (`Assets/XR/XRGeneralSettingsPerBuildTarget.asset`). En `OpenXR Package Settings.asset`, la feature `MetaXRFeature` está habilitada y la feature `HandTracking` de Unity, desactivada: el seguimiento de manos procede del SDK de Meta.

## Input System

`activeInputHandler: 1` indica que solo está activo el Input System nuevo. Las llamadas a `Input.GetKey` o `Input.GetButtonDown` no funcionan. Para leer entradas existen tres caminos, en este orden de preferencia:

1. Un `IActiveState` del Interaction SDK, que es lo que hace `InGameOptionsOpener`.
2. `UnityEngine.InputSystem`, que se usa en los atajos de editor.
3. `OVRInput`.

## Seguimiento de manos y mandos {#sec:manos}

La configuración del proyecto Meta está en `Assets/Oculus/OculusProjectConfig.asset`:

- `handTrackingSupport: 1` (manos y mandos admitidos). El `OVRManager` de `Main.unity` tiene `SimultaneousHandsAndControllersEnabled: 0`, así que las dos modalidades son excluyentes: el jugador usa una u otra.
- `handTrackingFrequency: 1` (`HIGH` en `OVRProjectConfig.HandTrackingFrequency`). El `AndroidManifest.xml` versionado declara `com.oculus.handtracking.frequency = HIGH`.
- `anchorSupport: 1`, `sceneSupport: 2`, `boundaryVisibilitySupport: 2` y soporte de passthrough, necesarios para MRUK.

> **Importante:** tras modificar la configuración de Meta o reimportar el manifiesto, verificar que `Assets/Plugins/Android/AndroidManifest.xml` conserve `com.oculus.handtracking.frequency = HIGH`. Si vuelve a `LOW`, regenerarlo con `Meta > Tools > Update AndroidManifest`.

## Abrir el proyecto

1. Instalar Unity 6000.4.0f1 con el módulo de Android desde Unity Hub.
2. Agregar la carpeta del repositorio en Unity Hub y abrirla con esa versión. La primera apertura reimporta `Library/`, lo que puede tardar varios minutos.
3. Abrir la escena `Assets/Scenes/Main.unity`. Es la única escena habilitada en el build (`ProjectSettings/EditorBuildSettings.asset`).
4. Para un compilado de dispositivo, seguir la @sec:build.

## Probar en el editor {#sec:atajos}

El flujo completo depende de MRUK para obtener la habitación (`MRUK.Instance?.GetCurrentRoom()`). En `Main.unity`, MRUK usa `DataSource: 2` (`DeviceWithPrefabFallback`): si el dispositivo no entrega una habitación, como ocurre en el editor sin visor, carga al azar una de las habitaciones de ejemplo de `RoomPrefabs` y los planos azules se generan sobre ella. Ese respaldo solo actúa en el editor y en PC: en el visor, `RoomSourceSelector` cambia el origen a `Device` para usar únicamente la habitación escaneada.

Para recorrer el flujo en el editor existen dos atajos de teclado (@tab:t03-atajos), compilados únicamente con `#if UNITY_EDITOR`; no llegan a la build.

Tabla: Atajos de teclado solo para editor {#tab:t03-atajos}

|Tecla|Clase|Efecto|
|---|---|---|
|**C**|`DiseaseSelectionSystem`|Diagnostica correctamente la hoja agarrada, si es diagnosticable|
|**O**|`InGameOptionsOpener`|Abre o cierra el panel de opciones en partida|

### Domain Reload

`GameEventBus` declara eventos estáticos, que deben limpiarse al arrancar cuando el *Domain Reload* está desactivado (opción *Enter Play Mode Options*). La @sec:limpieza-bus describe el mecanismo y la regla para los campos estáticos nuevos.
