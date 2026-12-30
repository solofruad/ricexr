# Contenido y mantenimiento {#sec:contenido}

Este capítulo resume el flujo para convertir fotografías de hojas en prefabs jugables y reúne las recetas paso a paso para ampliar el proyecto: añadir una hoja, una enfermedad, un nivel, una narración, un evento del bus o un panel de UI Toolkit.

## De la foto a la hoja en el juego {#sec:pipeline}

El proceso tiene dos tramos (@fig:pipeline): el tramo manual en un editor de imágenes y Blender (detallado paso a paso en el @sec:blender) y el tramo automático en Unity mediante `RiceXRMigration`.

```mermaid {#fig:pipeline caption="Pipeline de contenido de una hoja, de la fotografía al nivel"}
flowchart TB
  subgraph MAN["Tramo manual (imagen y Blender)"]
    direction LR
    A["<b>A. Foto</b><br/>y recorte"]
    B["<b>B. Plano</b><br/>y silueta"]
    C["<b>C. Tallo</b><br/>y .base"]
    D["<b>D. Color Col</b><br/>y transforms"]
    E["<b>E. Nombres</b><br/>y FBX"]
    A --> B --> C --> D --> E
  end

  subgraph UNI["Tramo Unity (Editor)"]
    direction LR
    F["<b>F. Textura</b><br/>y mapeo"]
    G["<b>G. Severidad</b><br/>en asset"]
    H["<b>H. Migrar</b><br/>y validar"]
    I["<b>I. Nivel</b><br/>y Marker"]
    F --> G --> H --> I
  end

  MAN --> UNI
```

El FBX exportado desde Blender (`Assets/RiceXR/Art/Models/<enfermedad>_v2.fbx`) debe cumplir cuatro requisitos técnicos:

- **Dos meshes con origen común:** `{hoja}` (la que se arranca y quema) y `{hoja}.base` (la base que permanece plantada en el terreno), ambos con pivote en el centro inferior, rotación y escala aplicadas y altura real cercana a `0,9 m`.
- **Máscara de viento (`Col`):** el canal R del atributo de color de vértice `Col` controla el movimiento del viento (`0` fijo, `1` móvil). La base no lleva `Col`.
- **Textura con canal alfa:** para que la base recorte correctamente su silueta, la imagen debe guardarse en PNG con fondo transparente.
- **Sin materiales extraídos:** el migrador fuerza `materialImportMode = None` y crea los materiales por código.

La @tab:fbx recoge los parámetros de exportación requeridos en Blender.

Tabla: Opciones de exportación FBX en Blender {#tab:fbx compacta}

| Parámetro | Valor |
|---|---|
| `colors_type` | `SRGB` |
| `prioritize_active_color` | `True` |
| `path_mode` | `COPY` |
| `embed_textures` | `True` |
| `apply_scale_options` | `FBX_SCALE_UNITS` |
| `apply_unit_scale` | `True` |
| `use_space_transform` | `True` |
| `bake_space_transform` | `False` |
| `axis_forward` | `-Z` |
| `axis_up` | `Y` |
| `use_triangles` | `False` |
| `mesh_smooth_type` | `OFF` |

### Qué hace el migrador de hojas

`RiceXRMigration` reimporta el FBX (`isReadable = true`, sin animaciones ni cámaras y sin materiales), indexa los meshes por nombre normalizado, comprueba la presencia de `Col` en las hojas, carga `Art/Textures/World/noise.png` y genera los dos materiales:

- **Hoja (`{mesh}.mat`):** shader `Custom/BurnLeaf_VR`, doble cara, textura de hoja y mapa de ruido para el quemado y el viento.
- **Base (`{mesh}_base.mat`):** `URP/Lit`, doble cara, recorte por alfa (`_AlphaClip = 1`, `_Cutoff = 0.5`) y `renderQueue = 2450`.

Si el prefab no existe todavía, lo clona desde la plantilla (`1Ryncho` o `1Pyri`), arma la jerarquía con `{prefab}.base` fuera de `GrabHoja` (para que quede en el suelo cuando la hoja se desactiva al diagnosticar) y `{prefab}` bajo `GrabHoja/Visuals` con `BurnLeafRenderer` y `LeafWindController`, y asigna el diagnóstico mediante `DiseaseModelMigration.AssignDiagnosis`.

> **Advertencia:** cada ejecución del migrador procesa todo el mapeo y recalcula la posición y la rotación de la base y de la hoja por separado según los límites de cada mesh. Tras ejecutarlo, conviene revisar las diferencias en los prefabs que ya existían y descartar cualquier desplazamiento no deseado.

La @tab:herramientas-editor lista los menús y métodos por lotes disponibles en Unity.

Tabla: Herramientas de contenido en el editor {#tab:herramientas-editor compacta}

| Menú o método | Uso |
|---|---|
| `Tools/RiceXR/Migrar Hojas Ryncho v2` | Regenera las hojas de *Rhynchosporium* (`-executeMethod RiceXRMigration.MigrateRyncho`) |
| `Tools/RiceXR/Migrar Hojas Pyri v2` | Regenera las hojas de *Pyricularia* (`-executeMethod RiceXRMigration.MigratePyri`) |
| `Tools/RiceXR/Enfermedades/Migrar modelo y selector` | Inicializa modelos, catálogo, niveles y selector |
| `Tools/RiceXR/Enfermedades/Reparar diagnósticos de hojas v2` | Reasigna el diagnóstico en los prefabs de hoja |
| `Tools/RiceXR/Enfermedades/Validar configuración` | Comprueba catálogo, manchas, marcadores y selector |
| `DiseaseModelVerification.Run` / `.MigrateAndRun` | Solo por línea de comandos (requiere gráficos para capturas) |

### Regla al mover assets

Todo archivo en Unity debe moverse junto con su `.meta` (`git mv archivo` y `git mv archivo.meta`, o desde la ventana *Project*). Casi todo se enlaza por GUID, pero las referencias de la @tab:rutas-silenciosas usan rutas fijas y se rompen sin un error claro si se mueven.

Tabla: Referencias por ruta que se rompen en silencio {#tab:rutas-silenciosas compacta}

| Dónde | Referencia | Síntoma si se rompe |
|---|---|---|
| `Shaders/BurnLeaf_Lit.shader` (3 sitios) | `#include "Assets/RiceXR/Shaders/LeafWind.hlsl"` | El shader de hoja deja de compilar |
| `UI/**/*.uxml` y `.uss` (15 sitios) | `project://database/Assets/RiceXR/...` sin `guid=` | El panel aparece sin estilos |
| `Scripts/Editor/RiceXRMigration.cs`, `DiseaseModelMigration.cs`, `DiseaseModelVerification.cs` | Constantes de ruta | La herramienta no encuentra FBX, materiales o prefabs |
| `Assets/Tests/EditMode/DiagnosisFlowTests.cs`, `InGameOptionsAndFlowTests.cs`, `RoomAvailabilityTests.cs` | Rutas de prefabs, UXML y `PanelSettings` | La prueba falla al cargar el asset |

*En el código: `RiceXRMigration.cs`, `DiseaseModelMigration.cs` y `DiseaseModelVerification.cs`.*

## Recetas de mantenimiento {#sec:recetas}

### Añadir una hoja a una enfermedad existente

1. Preparar la foto, modelar `{hoja}` y `{hoja}.base` en Blender con origen común, máscara `Col` y prefijo de severidad (@sec:blender), y sobrescribir `Assets/RiceXR/Art/Models/<enfermedad>_v2.fbx`.
2. Copiar la textura a `Assets/RiceXR/Art/Textures/Leaves/<Enfermedad>/` con el nombre exacto.
3. Añadir la entrada `nombrePrefab|nombreMesh|textura.ext` a `PyriMapping` o `RynchoMapping` en `RiceXRMigration.cs`. Por ejemplo: `"6Pyri (4)|6Pyri (4) G|6Pyri (4) G.png"`.
4. Si la severidad es mayor que `0`, comprobar que ya esté habilitada en el activo `DiseaseDefinition` correspondiente; de lo contrario la migración aborta todo el lote.
5. Ejecutar `Tools/RiceXR/Migrar Hojas <Enfermedad> v2` y revisar las diferencias en prefabs previos.
6. Ejecutar `Tools/RiceXR/Enfermedades/Validar configuración`.
7. Agregar el prefab a `grassPrefabs` del nivel correspondiente y ajustar a mano la posición de su `Marker`.

### Añadir una enfermedad nueva

1. Crear el activo `DiseaseDefinition` (`Create > Rice XR > Enfermedad`) en `Assets/RiceXR/ScriptableObjects/Diseases/` con `id` estable, textos y severidades habilitadas.
2. Añadirla a `CatalogoEnfermedades.asset`. El selector pagina automáticamente de cuatro en cuatro.
3. Crear sus carpetas propias de texturas, materiales y prefabs `v2/` (con un prefab plantilla) y exportar su FBX.
4. En `RiceXRMigration.cs`, añadir constantes de ruta, su mapeo y su `[MenuItem]`, y ampliar la condición fija de `MigratePrefab` (actualmente distingue `/Pyricularia/` frente a `Rynchosporium`).
5. Ampliar `DiseaseModelMigration.cs` (`Migrate`, `RepairV2Leaves` y `Validate`), que recorren de forma fija las dos enfermedades actuales.
6. Conectar la enfermedad en `UIGameListener.diseaseDataPerLevel[]`, en los prefabs de nivel, en `SceneInteractionManager.levelConfigs` y en `GameNarrationLineIds` si lleva narración propia.
7. Ejecutar la migración y `Validar configuración`.

### Añadir un nivel

1. Crear el prefab del nivel en `Assets/RiceXR/Prefabs/Levels/` con un `LeavesSpawner` que apunte al `DiseaseCatalog` del selector e incluya al menos una hoja diagnosticable.
2. Añadir la entrada `LevelConfig` (`levelPrefab` y `plantsRequired`) en `SceneInteractionManager.levelConfigs` dentro de `Main.unity`.
3. Añadir el `DiseaseDefinition` en la misma posición de `UIGameListener.diseaseDataPerLevel[]`.
4. Ajustar `IntroPanel.uxml` y `LevelIntroController.cs` si se superan cuatro niveles, ya que hoy solo existen los indicadores `msgLevel1` a `msgLevel4`. Tener presente que el último índice se trata siempre como nivel final (sin presentación ni ficha).

### Añadir una línea de narración

1. Guardar el archivo `.mp3` en `Assets/Resources/Audio/Narration/Spanish/`.
2. Definir el identificador en mayúsculas: en `GameNarrationLineIds` (`GameNarrationDefaults.cs`) si se dispara desde código, o directamente en el campo del panel si va ligada a uno.
3. Crear la entrada en `Assets/RiceXR/ScriptableObjects/Narration/NarrationLineLibrary.asset` con sus clips y reglas (`oncePerSession` antes del primer nivel; `oncePerLevel` o `firstErrorOnly` dentro de un nivel).
4. Si responde a un evento nuevo, añadir el manejador correspondiente en `GameNarrationController.cs`.

### Añadir un evento al bus

1. Declarar `public static event Action<...> OnXxx;` y su método `PublishXxx(...)` en `GameEventBus.cs`.
2. Añadir `OnXxx = null;` en `ClearAllListeners()`.
3. Suscribirse en `OnEnable()` y desuscribirse en `OnDisable()`.
4. Si se emite como reacción a otro evento que `GameFlowController` espera, publicarlo desde una corrutina tras `yield return null`.
5. Si requiere un estado nuevo, añadirlo **al final** de `FlowState`, sin renumerar.

### Añadir un panel de UI Toolkit

1. Crear el `.uxml` y `.uss` en `Assets/RiceXR/UI/<Feature>/` usando únicamente las variables `--quest-*` de `RiceXRUI.uss`.
2. Crear el script en `Assets/RiceXR/Scripts/UI/<Feature>/` (heredando de `PlayerFacingMessagePanel` si es un mensaje frontal).
3. Colocar el `UIDocument` en escena con `PanelSettings.asset`, modo `Fixed` en píxeles, escala del `Transform` en metros y `BillboardUI`; referenciarlo por `[SerializeField]`.
4. Ocultarlo con `style.display` y `opacity`, esperar un fotograma antes de animar, y si incluye botones, montar `PokeInteractable` (con `PokeFrontSideFilter`), `RayInteractable` y sus dos `InteractableUnityEventWrapper`.
