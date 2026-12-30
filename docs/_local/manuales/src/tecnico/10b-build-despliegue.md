## Build y despliegue {#sec:build}

La compilación para Meta Quest usa Android/IL2CPP sobre ARM64. Esta sección recoge su configuración, los datos de identidad y firma, el manifiesto de Android y los comandos para instalar el APK. La extracción de sesiones se describe en la @sec:extraccion.

### Configuración de compilación

La @tab:t16-config reúne los valores de la compilación; la columna Fuente indica dónde se define cada uno.

Tabla: Configuración de compilación {#tab:t16-config}

| Aspecto | Valor | Fuente |
|---|---|---|
| Unity | 6000.4.0f1 | `ProjectVersion.txt` |
| Render pipeline | URP 17.4.0 | `manifest.json` |
| Backend de scripting | IL2CPP | `ProjectSettings.asset` |
| Arquitectura | ARM64 | `AndroidTargetArchitectures: 2` |
| SDK mínimo y objetivo | 32 / 32 | `ProjectSettings.asset` |
| Versión | 0.1.0, código 1 | `ProjectSettings.asset` |
| Loader XR | OpenXR con `MetaXRFeature` | `XRGeneralSettingsPerBuildTarget.asset` |
| Input | Solo Input System nuevo | `activeInputHandler: 1` |
| Escenas en build | Solo `Main.unity` | `EditorBuildSettings.asset` |

Estos valores son los del perfil «Android™». El perfil «Meta Quest», también en `Assets/Settings/Build Profiles/`, lleva su propia copia de los ajustes, activa los dos sistemas de entrada (`activeInputHandler: 2`) y usa solo Vulkan como API gráfica.

La escena `Main.unity` es la única habilitada en la lista de compilación. El proyecto carga todo en una sola escena, sin cargas intermedias.

### Identidad y firma {#sec:identidad}

> **Advertencia:** antes de distribuir la aplicación hay que cambiar los valores de identidad y configurar una firma propia (@tab:t16-identidad).

Tabla: Identidad de la aplicación {#tab:t16-identidad}

| Campo | Valor actual |
|---|---|
| `companyName` | `DefaultCompany` |
| `productName` | `riceXR` |
| `applicationIdentifier` (Android) | `com.UnityTechnologies.com.unity.template.urpblank` |
| Keystore | No configurado (`androidUseCustomKeystore: 0`) |

Sin keystore propio, Unity firma con la clave de depuración, válida para pruebas con `adb` pero no para publicar. Además, los datos de usuario se guardan bajo el identificador de aplicación: cambiarlo después de recoger sesiones deja los archivos previos en otra carpeta.

### AndroidManifest

El archivo `Assets/Plugins/Android/AndroidManifest.xml` declara:

- Dispositivos admitidos: `quest2|questpro|quest3|quest3s`.
- Permisos de Meta: `HAND_TRACKING`, `USE_ANCHOR_API`, `USE_SCENE`, `BOUNDARY_VISIBILITY` y `horizonos.permission.HEADSET_CAMERA`.
- Características requeridas: passthrough y head tracking.
- Seguimiento de manos opcional (`oculus.software.handtracking` con `required=false`) y `com.oculus.handtracking.frequency = HIGH`.

La frecuencia de seguimiento de manos y la forma de regenerar el manifiesto se explican en la @sec:manos.

Además de los valores descritos en la @sec:manos, la configuración del proyecto de Meta incluye `requiresSystemKeyboard: 1`. El teclado del sistema es el que usa el campo de apodo del panel de fin de sesión.

### Generar la compilación

1. Conectar el visor por USB con el modo desarrollador activado y la depuración USB autorizada.
2. En `File > Build Profiles`, seleccionar Android y comprobar que la escena `Main` está incluida.
3. Ejecutar `Meta > Tools > Update AndroidManifest` si el manifiesto no se regeneró.
4. Usar Build (para generar el `.apk`) o Build And Run.

### Instalar en el visor

Hay dos caminos:

- **adb:** con el visor conectado, `adb install -r ruta/al/archivo.apk` instala o reemplaza la aplicación. La aplicación aparece en la biblioteca del Quest, en Orígenes desconocidos.
- **Meta Quest Developer Hub:** arrastrar el `.apk` a la ventana del visor conectado o usar Device Manager para instalarlo.

Al abrir la aplicación por primera vez, el sistema solicita el permiso de espacio (`USE_SCENE`) y el de las cámaras del visor (`HEADSET_CAMERA`).

### Operación en dispositivo, permisos y riesgos de despliegue

Aspectos operativos relevantes antes de desplegar en producción o en pruebas de campo:

- **Permisos XR y escaneo previo de habitación:** los planos azules se generan sobre la habitación escaneada en Horizon OS. Si no hay ninguna, el SDK ofrece al usuario escanearla. Si el usuario cancela ese escaneo o deniega `USE_SCENE`, no se generan planos: `GameFlowController` registra `[GameFlow] No se encontró room.` y el jugador ve el cartel «No encontramos tu habitación», que le indica activar el permiso y escanearla. Sin seguimiento de manos, la aplicación se usa con los mandos.
- **Privacidad y almacenamiento local:** el manifiesto declara `android:allowBackup="false"`, por lo que los datos no se respaldan automáticamente en la nube. Sin embargo, `sessions.json` y `sessions.csv` se escriben en texto plano dentro del almacenamiento externo de la aplicación (`/sdcard/Android/data/<applicationIdentifier>/files/`), sin cifrado, y el APK actual se firma con clave de depuración (`androidUseCustomKeystore: 0`).
- **Verificaciones previas al despliegue:** las pruebas EditMode (ver la @sec:pruebas) y la compilación Android se ejecutan a mano.
