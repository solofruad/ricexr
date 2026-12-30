# Instalación, pruebas y compilación {#sec:compilacion}

Este capítulo reúne los requisitos del entorno, las pruebas automatizadas en el editor y el procedimiento para compilar e instalar Rice XR en un visor Meta Quest.

## Requisitos y apertura del proyecto {#sec:requisitos}

- **Editor:** Unity `6000.4.0f1` (revisión `8cf496087c8f`). Conviene no abrir el proyecto con otra versión para evitar una actualización automática de recursos.
- **Módulo de Android:** con backend de compilación IL2CPP y arquitectura ARM64.
- **Dispositivo de prueba:** Meta Quest 2, Pro, 3 o 3S con modo desarrollador habilitado.

La @tab:paquetes resume los paquetes activos en `Packages/manifest.json`. Además, el proyecto incluye el plugin **DOTween** en `Assets/Plugins/Demigiant/DOTween` (símbolo de compilación `DOTWEEN`).

Tabla: Paquetes en uso de Rice XR {#tab:paquetes compacta}

| Paquete | Versión | Uso |
|---|---|---|
| `com.meta.xr.sdk.all` | `81.0.0` | MRUK, Interaction SDK (poke, agarre, rayo y gestos) y Building Blocks |
| `com.unity.xr.openxr` | `1.16.1` | Runtime XR y loader activo |
| `com.unity.xr.management` | `4.5.2` | Gestión del loader XR por plataforma |
| `com.unity.render-pipelines.universal` | `17.4.0` | Pipeline de renderizado URP y shader de hoja |
| `com.unity.ugui` | `2.0.0` | Menú principal, Opciones, selector de diagnóstico y fin de sesión |
| `com.unity.test-framework` | `1.6.0` | Pruebas automatizadas EditMode |

La configuración de XR y entrada tiene tres ajustes clave:

- **OpenXR y seguimiento de manos:** el único loader activo es `OpenXR`, con `MetaXRFeature` habilitada y la feature `HandTracking` de Unity desactivada, porque las manos provienen del SDK de Meta. En `Assets/Oculus/OculusProjectConfig.asset`, `handTrackingSupport` está en `1` y `handTrackingFrequency` en `HIGH`; en `Main.unity`, `SimultaneousHandsAndControllersEnabled` está en `0` (manos y mandos excluyentes).
- **Sistema de entrada:** `activeInputHandler` está en `1` (solo el Input System nuevo). Las llamadas al sistema clásico (`Input.GetKey` o `Input.GetButtonDown`) no funcionan.
- **Manifiesto:** si una actualización del SDK cambia `com.oculus.handtracking.frequency` a `LOW`, debe regenerarse `Assets/Plugins/Android/AndroidManifest.xml` con `Meta > Tools > Update AndroidManifest`.

### Abrir y probar en el editor

1. Instalar Unity `6000.4.0f1` con el módulo de Android desde Unity Hub.
2. Añadir la carpeta del repositorio y abrirla; la primera apertura reconstruye `Library/`.
3. Abrir `Assets/Scenes/Main.unity`, la única escena habilitada en compilación.
4. Para recorrer el flujo completo sin visor, MRUK carga automáticamente una habitación de ejemplo en el editor y existen dos atajos de teclado compilados solo con `#if UNITY_EDITOR`: **`C`** auto-diagnostica la hoja agarrada y **`O`** abre o cierra Opciones en partida.

## Pruebas automatizadas {#sec:pruebas}

La lógica pura sin dependencias de `UnityEngine` vive en el ensamblado `RiceXR.Core` (`noEngineReferences: true`), lo que permite probarla sin cargar escena. Las pruebas residen en `Assets/Tests/EditMode/` (ensamblado `RiceXR.Tests.EditMode`), que **no referencia `Assembly-CSharp`**: los `[UnityTest]` de flujo acceden a las clases de juego por reflexión (`Type.GetType`).

Tabla: Clases de prueba EditMode {#tab:tests compacta}

| Clase | Casos | Qué comprueba |
|---|:---:|---|
| `DiagnosisEvaluatorTests` | 11 (`[Test]`) | Coincidencia exacta, margen de error, comodín (`-1`), varias manchas, vacío y nulo |
| `DiseaseModelTests` | 18 (5 `[Test]`, 13 `[TestCase]`) | `LeafSeverity` (prefijo del mesh), lista discontinua, comodín, margen y `LeafSpawnPlan` |
| `DiagnosisFlowTests` | 2 (`[UnityTest]`) | Flujo del selector, aciertos, errores, hojas sanas y anclaje de `BodyLeashedPanel` |
| `GroundMeshBuilderTests` | 7 (`[Test]`) | Validez, orientación, determinismo por semilla y muestreo de la malla del terreno |
| `GuidancePlacementTests` | 14 (3 `[Test]`, 11 `[TestCase]`) | Colocación de paneles fuera del volumen de juego y límites de distancia |
| `InGameOptionsAndFlowTests` | 4 (`[UnityTest]`) | Parada de narración en pausa, regreso al menú, botón contextual de Opciones y marcador de pista |
| `RoomAvailabilityTests` | 3 (2 `[TestCase]`, 1 `[UnityTest]`) | Origen de habitación según plataforma y cartel de aviso cuando falta habitación |

Para ejecutarlas:

- **Desde el editor:** abrir `Window > General > Test Runner`, elegir la pestaña **EditMode** y pulsar **Run All**.
- **Por línea de comandos:**

```
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults resultados.xml
```

Los siete `[UnityTest]` requieren un editor con gráficos. La interacción física con el SDK de Meta (poke, agarre y gestos) solo puede validarse con el visor puesto.

## Compilación e instalación en Meta Quest {#sec:build}

La @tab:build-config resume la configuración de compilación para Android (`ProjectSettings/ProjectSettings.asset`).

Tabla: Configuración de compilación Android {#tab:build-config compacta}

| Aspecto | Valor actual |
|---|---|
| Motor y render | Unity `6000.4.0f1` · URP `17.4.0` |
| Backend y arquitectura | IL2CPP · ARM64 |
| SDK mínimo y objetivo | API `32` / `32` |
| Versión de la aplicación | `0.1.0` (código `1`) |
| Loader XR | OpenXR con `MetaXRFeature` |
| Entrada | Solo Input System nuevo (`activeInputHandler: 1`) |
| Escena en compilación | `Assets/Scenes/Main.unity` |

El perfil adicional «Meta Quest» en `Assets/Settings/Build Profiles/` mantiene una copia propia de estos ajustes con `activeInputHandler: 2`.

> **Advertencia:** antes de distribuir la aplicación deben actualizarse los datos de identidad y la firma en `ProjectSettings/ProjectSettings.asset`. Actualmente conserva `companyName: DefaultCompany`, `productName: riceXR`, `applicationIdentifier: com.UnityTechnologies.com.unity.template.urpblank` y firma de depuración (`androidUseCustomKeystore: 0`). Cambiar el identificador de aplicación cambia también la ruta donde se guardan `sessions.json` y `sessions.csv` (@sec:datos-sesion).

### Manifiesto de Android

`Assets/Plugins/Android/AndroidManifest.xml` declara:

- Dispositivos compatibles: `quest2|questpro|quest3|quest3s`.
- Permisos: `HAND_TRACKING`, `USE_ANCHOR_API`, `USE_SCENE`, `BOUNDARY_VISIBILITY` y `horizonos.permission.HEADSET_CAMERA`.
- Características requeridas: *passthrough* y seguimiento de cabeza (*head tracking*). Seguimiento de manos opcional (`required=false`) con frecuencia `HIGH`.
- `android:allowBackup="false"` (los datos locales no se respaldan en la nube). Además, `OculusProjectConfig.asset` activa `requiresSystemKeyboard: 1` para introducir el apodo al final de la sesión.

### Generar e instalar el APK

1. Conectar el visor por USB con modo desarrollador activo y depuración autorizada.
2. En `File > Build Profiles`, elegir **Android** y confirmar que `Main.unity` esté marcada.
3. Si hubo cambios de permisos o SDK, ejecutar `Meta > Tools > Update AndroidManifest`.
4. Pulsar **Build** (genera el `.apk`) o **Build And Run**.
5. Para instalar un `.apk` ya generado: arrastrarlo a **Meta Quest Developer Hub** o ejecutar:

```
adb install -r ruta/al/archivo.apk
```

Al abrir la aplicación por primera vez, el sistema solicita los permisos de espacio (`USE_SCENE`) y de cámaras (`HEADSET_CAMERA`). Si el jugador niega el permiso de espacio o no escaneó la habitación, no se generan planos azules y aparece el aviso «No encontramos tu habitación».
