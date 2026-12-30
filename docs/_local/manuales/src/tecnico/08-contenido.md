# Contenido: de la foto al prefab {#sec:contenido}

Este capítulo cubre el contrato técnico y la automatización en Unity para añadir hojas nuevas, desde el FBX exportado en Blender hasta el prefab jugable generado por `RiceXRMigration`. El modelado paso a paso en Blender se detalla en el @sec:blender, y los pasos en Unity para incorporar una hoja, en la @sec:receta-hoja.

## Visión general del pipeline

El proceso se divide en dos tramos. El tramo manual ocurre en un editor de imágenes y en Blender (etapas A a E); termina con un archivo FBX por enfermedad. El tramo de Unity (etapas F a I) combina configuración manual de datos/prefabs con el migrador automático de editor (@fig:t13-pipeline).

```mermaid {#fig:t13-pipeline caption="Pipeline de contenido de una hoja, de la fotografía al nivel"}
flowchart TB
  subgraph MAN["Tramo manual (imagen y Blender)"]
    direction LR
    A["<b>A. Foto</b><br/>y recorte"]
    B["<b>B. Plano</b><br/>y silueta"]
    C["<b>C. Tallo</b><br/>y .base"]
    D["<b>D. Color Col</b><br/>y transforms"]
    E["<b>E. Nombres</b><br/>y FBX v2"]
    A --> B --> C --> D --> E
  end

  subgraph UNI["Tramo Unity (Editor)"]
    direction LR
    F["<b>F. Textura</b><br/>y mapeo"]
    G["<b>G. Severidad</b><br/>en asset"]
    H["<b>H. Migrar v2</b><br/>y validar"]
    I["<b>I. Nivel</b><br/>y Marker"]
    F --> G --> H --> I
  end

  MAN --> UNI
```

Las etapas A a E son manuales y se detallan en el @sec:blender. La etapa F combina copia de archivos y edición de código, G es edición de datos, H ejecuta los menús del editor y I es cableado en el Inspector.

## Convención de nombres y severidad

El nombre de cada objeto en Blender determina qué hace Unity con él. La convención es la siguiente:

- El nombre de la hoja comienza por un dígito de 0 a 9 que es la **severidad del ejemplar fotografiado**. Por ejemplo, `9Ryncho (2)` es una hoja de severidad 9 y `0Pyri (3)` una hoja sana.
- La base lleva el mismo nombre más el sufijo `.base`.
- El nombre del mesh debe cumplir la expresión regular `^(\d+)[^\d\s]`, con un valor entre 0 y 9, y no puede terminar en `.base`; así lo implementa `LeafSeverity.TryParseMeshName` en `RiceXR.Core`.
- Severidad `0` significa hoja sana: la lista `diseaseSpots` queda vacía. Ningún nivel incluye estas hojas (ver la @sec:diseasespot). Las severidades 1 a 9 generan una mancha con ese valor.

Blender añade sufijos de 3 dígitos (`.001`) a los duplicados. El migrador los elimina al normalizar el nombre (ver la @tab:t13-migrador).

## Requisitos técnicos del FBX exportado

Para que `RiceXRMigration` procese el modelo sin errores ni artefactos visuales, el FBX (`Assets/RiceXR/Art/Models/<enfermedad>_v2.fbx`) debe cumplir:

- **Dos meshes con origen común:** `{hoja}` (se arranca y quema) y `{hoja}.base` (permanece en el suelo). Ambos deben compartir pivote en el centro inferior de la base, con rotación y escala aplicadas (`location=False, rotation=True, scale=True`) y una altura real aproximada de 0,9 m.
- **Máscara de viento (`Col`):** el shader `Custom/BurnLeaf_VR` lee el canal R del atributo de color `Col` (0 fijo, 1 móvil). La base no lleva `Col`.
- **Textura con canal alfa:** la imagen de una hoja con `.base` se guarda como PNG con fondo transparente, porque el material de la base usa recorte por alfa (`_AlphaClip = 1`, `_Cutoff = 0.5`). El migrador también acepta JPG; en ese caso el recorte no actúa y el contorno visible es el de la malla.
- **Sin extracción manual de materiales:** el migrador fuerza `materialImportMode = None` y crea los materiales por código.

La exportación desde Blender usa los parámetros vigentes de la @tab:t13-fbx; el procedimiento paso a paso para preparar la malla, hornear `Col` y exportar se encuentra en el @sec:blender.

Tabla: Opciones de exportación FBX (nombres del operador de Blender) {#tab:t13-fbx}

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

## Del FBX al prefab: el migrador

`RiceXRMigration` (en `Assets/RiceXR/Scripts/Editor/`) regenera por lote todas las hojas de una enfermedad a partir del FBX en ocho pasos (@tab:t13-migrador).

Tabla: Pasos de RiceXRMigration {#tab:t13-migrador}

| Paso | Acción |
|---|---|
| 1 | Reimporta el FBX y fuerza `isReadable`, sin animaciones, cámaras ni luces y `materialImportMode = None` |
| 2 | Indexa los meshes por nombre normalizado (sin sufijo `.NNN`, sin espacios, en minúsculas) |
| 3 | Comprueba los vertex colors de cada hoja y registra el rango del canal R; si faltan, solo escribe un error |
| 4 | Carga la textura compartida `Art/Textures/World/noise.png`; si falta, aborta |
| 5 | Por cada línea del mapeo, localiza el mesh y su `.base`, importa la textura y crea o actualiza los materiales |
| 6 | Si el prefab no existe, lo crea copiando la plantilla (`1Ryncho` o `1Pyri`) |
| 7 | Reconstruye el prefab: base, hoja, `BurnLeafRenderer`, diagnóstico y `LeafWindController` |
| 8 | Guarda los assets |

### Materiales {#sec:materiales}

- **Hoja:** `{nombreMesh}.mat` con el shader `Custom/BurnLeaf_VR`. Asigna `_BaseMap` (textura), `_NoiseMap` (ruido), doble cara (`_Cull = 0`), `_NoiseTiling = 0.3`, colores de borde rojo y amarillo e `_EdgeIntensity = 1.7`.
- **Base:** `{nombreMesh}_base.mat` con `Universal Render Pipeline/Lit`, doble cara, `_AlphaClip = 1`, `_Cutoff = 0.5` y `renderQueue = 2450`. El recorte por alfa oculta el fondo transparente de los PNG; sin él se vería el fondo de la imagen en toda la malla.

### Reconstrucción del prefab

En el paso 7 el migrador:

1. Deduce la enfermedad por la ruta del prefab (`/Pyricularia/` o, en caso contrario, Rynchosporium) y carga su `DiseaseDefinition`.
2. Obtiene la severidad del prefijo del mesh y lanza una excepción si el nombre es inválido, si no hay modelo o si la severidad es mayor que 0 y no está habilitada en `DiseaseDefinition`.
3. Elimina los meshes visuales previos que estén activos; omite los inactivos y los que están dentro de `Marker`.
4. Crea `{prefab}.base` como hijo directo de la raíz, rotada «de pie» y apoyada en y = 0.
5. Crea `{prefab}` bajo `GrabHoja/Visuals`, con `MeshRenderer` y `BurnLeafRenderer` (con la textura como `albedo`), compensando la inclinación de `Visuals`.
6. Cablea `Leaf.burnLeafRenderer` y asigna el diagnóstico con `DiseaseModelMigration.AssignDiagnosis`: severidad 0 deja la lista vacía y sin marcadores; severidad mayor que 0 crea un `DiseaseSpot` cuyo `markerObject` es el hijo `Marker` de la plantilla.
7. Añade `LeafWindController` en la raíz si falta.

Al repetir la migración, los `.mat` y los prefabs existentes se reutilizan y conservan su GUID, mientras que la base y la hoja de cada prefab se eliminan y se vuelven a crear.

> **Advertencia:** cada ejecución procesa todas las hojas del mapeo y recalcula la posición y la rotación de la base y de la hoja por separado, a partir de los límites de cada mesh. La separación vertical entre ambas no se conserva y los ajustes hechos a mano sobre esos dos objetos se pierden. Antes de migrar conviene tener el repositorio sin cambios pendientes y, al terminar, revisar en el visor de diferencias los prefabs que ya existían y descartar los cambios no deseados.

### Jerarquía resultante

```
{prefab} (raíz)                  variante de BaseLeafDeasease; LeafWindController
├── {prefab}.base                mesh de la base, URP/Lit con alpha clip
└── GrabHoja                     Leaf y Grabbable; se desactiva al diagnosticar
    ├── Visuals
    │   └── {prefab}             MeshRenderer, BurnLeafRenderer, BurnLeaf_VR
    └── Marker                   marcador UIDocument del DiseaseSpot
```

La base es hermana de `GrabHoja` y no hija porque al diagnosticar se desactiva `GrabHoja` completo: si la base viviera dentro, desaparecería junto con la hoja y se perdería el efecto de arranque. Fuera de `GrabHoja`, la base queda pegada al suelo mientras la hoja se quema.

### Menús y ejecución por lotes

Las herramientas de contenido se ejecutan desde entradas de menú o invocando sus métodos (@tab:t13-menus).

Tabla: Menús y métodos de las herramientas de contenido {#tab:t13-menus}

| Menú o método | Uso |
|---|---|
| `Tools/RiceXR/Migrar Hojas Ryncho v2` | Migra las hojas de Rynchosporium |
| `Tools/RiceXR/Migrar Hojas Pyri v2` | Migra las hojas de Pyricularia |
| `Tools/RiceXR/Enfermedades/Migrar modelo y selector` | Inicializa modelos, catálogo, niveles y selector |
| `Tools/RiceXR/Enfermedades/Reparar diagnósticos de hojas v2` | Reasigna el diagnóstico de los prefabs v2 |
| `Tools/RiceXR/Enfermedades/Validar configuración` | Comprueba spots, marcadores, catálogo y selector |
| `DiseaseModelVerification.Run` / `.MigrateAndRun` | Solo por línea de comandos; `MigrateAndRun` comprueba la idempotencia comparando el texto de los archivos antes y después |

Para el migrador de hojas existe modo por lotes:

```
Unity -batchmode -projectPath . -executeMethod RiceXRMigration.MigratePyri -quit
Unity -batchmode -projectPath . -executeMethod RiceXRMigration.MigrateRyncho -quit
```

`DiseaseModelVerification` no tiene entrada de menú; se invoca con `-executeMethod`. Sus capturas `Logs/selector-*.png` requieren gráficos, por lo que no funcionan con `-nographics`.

## Errores típicos

Los fallos más frecuentes del flujo se reconocen por un mensaje o por un síntoma visible (@tab:t13-errores).

Tabla: Errores del pipeline de contenido y su solución {#tab:t13-errores}

| Mensaje o síntoma | Solución |
|---|---|
| `No hay mesh para '...'` | El segundo campo del mapeo no coincide con el nombre del mesh en el FBX; revisar espacios y sufijos |
| `Mesh ... NO tiene vertex colors` | Hornear `Col` con el script del @sec:blender y reexportar |
| `No se encontro la textura ...` | Copiar la textura a la carpeta de la enfermedad con el nombre exacto |
| `Diagnóstico inválido para ...` | Prefijo del mesh inválido o severidad no habilitada en `DiseaseDefinition`; habilitarla y repetir |
| `La plantilla no existe` | Falta `1Ryncho.prefab` o `1Pyri.prefab` en la carpeta `v2/` |
| `No se encontro el ruido ...` | Restaurar `Art/Textures/World/noise.png` |
| Base sin recorte (se ve el fondo de la imagen) | Textura sin canal alfa; reexportar el PNG con fondo transparente |
| `No hay mesh base para '...'` | No existe el mesh `{hoja}.base`; el prefab se genera sin base. Exportar la base con el sufijo `.base` |
| Dos hojas del mapeo reciben el mismo mesh, sin mensaje de error | Dos nodos del FBX tienen la misma clave normalizada y el último reemplaza al anterior (el registro muestra dos líneas `Mesh '...' -> '<clave>'` con la misma clave); renombrar uno en Blender |
