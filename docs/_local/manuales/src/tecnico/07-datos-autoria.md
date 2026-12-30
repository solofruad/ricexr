# Datos de autoría {#sec:datos}

## Modelo de datos

Rice XR trabaja con dos tipos de datos:

- **Datos de autoría:** `ScriptableObject` y clases serializables de Unity que el diseñador edita en el Inspector (enfermedades, catálogo, manchas de hoja, niveles, narración).
- **Datos persistidos:** el resultado de cada sesión de juego, escrito en archivos JSON y CSV en el almacenamiento del dispositivo, y las preferencias del jugador guardadas en `PlayerPrefs`. Se documentan en la @sec:persistencia.

Los datos de autoría se documentan en este capítulo con diagramas de clases y tablas de campos, que junto con las de la @sec:persistencia forman el diccionario de datos del proyecto. Las restricciones de cada campo las imponen los atributos (`[Range]`, `[Min]`), los métodos de validación (`IsValid`) o las comparaciones del código.

## Vista general

La @fig:t09-modelo-autoria muestra las relaciones del modelo de autoría: el catálogo agrupa las enfermedades, cada enfermedad contiene sus severidades y los textos de sus paneles, y cada hoja referencia enfermedades mediante sus manchas.

```mermaid {#fig:t09-modelo-autoria caption="Modelo de autoría de enfermedades, paneles y hojas"}
%%{init: {"flowchart": {"nodeSpacing": 12, "rankSpacing": 18}}}%%
flowchart TB
    subgraph M1["Enfermedades y hojas"]
        CAT["<b>DiseaseCatalog</b><br/>diseases[]"]
        DEF["<b>DiseaseDefinition</b><br/>id, data, severities[]"]
        SEV["<b>DiseaseSeverity</b><br/>value, label, referenceImage"]
        LEAF["<b>Leaf</b><br/>diseaseSpots[]"]
        SPOT["<b>DiseaseSpot</b><br/>disease, severity, markerObject"]
        CAT -->|"1..*"| DEF
        DEF --> SEV
        LEAF -->|"0..*"| SPOT
        SPOT --> DEF
    end

    subgraph M2["Textos de paneles"]
        direction LR
        PAN["<b>PanelDiseaseData</b><br/>title, scientificName,<br/>category, description,<br/>images[], intro"]
        INC["<b>DiseaseIntroContent</b><br/>coverTagline, infoRows[],<br/>severityRows[]"]
        ROW["<b>DiseaseIntroRow</b><br/>title, detail"]
        PAN --> INC
        INC --> ROW
    end

    M1 -->|"DiseaseDefinition.data"| M2
```

`DiseaseDefinition`, `DiseaseCatalog` y `NarrationLineLibrary` son `ScriptableObject` y existen como activos en `Assets/RiceXR/ScriptableObjects/`. `PanelDiseaseData`, `DiseaseSeverity`, `DiseaseIntroContent`, `DiseaseIntroRow`, `DiseaseSpot`, `LevelConfig` y `NarrationLineEntry` son clases serializables incrustadas en los anteriores o en componentes de escena. Las referencias entre `DiseaseSpot` y `DiseaseDefinition` son referencias de activo, no identificadores textuales. El vínculo con los datos persistidos es el campo `DiseaseDefinition.id`, que se guarda en las métricas.

## DiseaseDefinition

Archivo: `UI/DiseaseSelection/DiseaseDefinition.cs`. Menú de creación: `Create > Rice XR > Enfermedad`. Hay un activo por enfermedad (Pyricularia y Rynchosporium), con los campos de la @tab:t09-diseasedefinition.

Tabla: Campos de DiseaseDefinition {#tab:t09-diseasedefinition}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `id` | `string` | Identificador estable; es lo que se evalúa y se guarda en las métricas | No vacío; único en el catálogo |
| `data` | `PanelDiseaseData` | Textos e imágenes de los paneles | `data.title` no vacío |
| `severities` | `List<DiseaseSeverity>` | Severidades diagnosticables elegidas a mano | Al menos una; valores 1 a 9 sin duplicados |

`IsValid(out error)` aplica estas restricciones y `OnValidate()` emite un aviso en el editor si no se cumplen. Los miembros derivados son `DisplayName` (título, o nombre del activo si `data` es nulo), `AvailableSeverities` (valores de 1 a 9, sin duplicados, ordenados), `AllowsSeverity(value)` y `SeveritySummary`.

## DiseaseSeverity

Clase serializable anidada en `DiseaseDefinition.severities` (@tab:t09-diseaseseverity).

Tabla: Campos de DiseaseSeverity {#tab:t09-diseaseseverity}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `value` | `int` | Valor de severidad | `[Range(1, 9)]`, por defecto 1 |
| `label` | `string` | Rótulo opcional | Si se omite se muestra solo el número |
| `referenceImage` | `Texture2D` | Fotografía de referencia opcional | Solo se muestran los valores 1, 3, 5, 7 y 9 |

El valor 0 corresponde a una hoja sana y no es una respuesta diagnosticable, por lo que `IsValid` lo rechaza.

## PanelDiseaseData

Clase serializable incrustada en `DiseaseDefinition.data`. Los textos (@tab:t09-paneldiseasedata) alimentan la ficha de consulta (`PlantDiseasePanelController`) y los paneles de presentación.

Tabla: Campos de PanelDiseaseData {#tab:t09-paneldiseasedata}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `title` | `string` | Nombre visible | Obligatorio |
| `scientificName` | `string` | Nombre científico | Libre |
| `category` | `string` | Categoría | Libre |
| `description` | `string` | Descripción de la ficha | Libre |
| `severityEvolutionImage` | `Texture2D` | Imagen de avance de la enfermedad | Opcional; si falta, el bloque se oculta |
| `images` | `Texture2D[]` | Imágenes del carrusel | Opcional |
| `intro` | `DiseaseIntroContent` | Textos de los tres paneles de presentación | Si no tiene titulares, se muestra solo la ficha |

## DiseaseIntroContent y DiseaseIntroRow

Archivo: `UI/DiseaseIntro/DiseaseIntroContent.cs`. Agrupa los contenidos de los tres paneles previos al nivel; la propiedad `HasContent` es verdadera si existe al menos uno de los tres titulares (`coverTagline`, `infoHeadline`, `severityHeadline`). Cada panel tiene sus propios campos (@tab:t09-diseaseintrocontent), y las filas de detalle usan un tipo auxiliar, `DiseaseIntroRow` (@tab:t09-diseaseintrorow).

Tabla: Campos de DiseaseIntroContent {#tab:t09-diseaseintrocontent}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `coverTagline` | `string` | Frase de gancho de la portada | Panel 1 |
| `coverImage` | `Texture2D` | Imagen de portada | Vacía: se usa la primera del carrusel |
| `coverNarrationLineId` | `string` | Línea de narración del panel 1 | Vacía: sin audio |
| `infoHeadline`, `infoBody` | `string` | Titular y descripción larga | Panel 2 |
| `infoRows` | `DiseaseIntroRow[]` | Filas de detalle | Hasta 3; las vacías se ocultan |
| `infoImage` | `Texture2D` | Imagen de hoja enferma | Opcional |
| `infoNarrationLineId` | `string` | Línea de narración del panel 2 | Vacía: sin audio |
| `severityHeadline`, `severityBody` | `string` | Titular y texto sobre severidad | Panel 3 |
| `severityRows` | `DiseaseIntroRow[]` | Filas de diferencias entre niveles de daño | Sin efecto visible: `DiseaseIntroSeverity.uxml` no contiene filas |
| `severityNarrationLineId` | `string` | Línea de narración del panel 3 | Vacía: sin audio |

Tabla: Campos de DiseaseIntroRow {#tab:t09-diseaseintrorow}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `title` | `string` | Rótulo corto | Ninguna; el `[Tooltip]` sugiere dos o tres palabras |
| `detail` | `string` | Detalle | Ninguna; el `[Tooltip]` sugiere una línea |

El contenido vive dentro de `PanelDiseaseData` para mantener un único activo por enfermedad, ya cableado en `UIGameListener.diseaseDataPerLevel`.

## DiseaseCatalog

Archivo: `UI/DiseaseSelection/DiseaseCatalog.cs`. Menú: `Create > Rice XR > Catálogo de enfermedades`. El activo actual es `ScriptableObjects/Diseases/CatalogoEnfermedades.asset`, y su único campo es la lista de enfermedades (@tab:t09-diseasecatalog).

Tabla: Campos de DiseaseCatalog {#tab:t09-diseasecatalog}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `diseases` | `List<DiseaseDefinition>` | Enfermedades que ofrece el selector | No vacío; sin nulos; cada una válida; `id` únicos |

## DiseaseSpot {#sec:diseasespot}

Archivo: `Leaf/Leaf.cs`. Clase serializable en `Leaf.diseaseSpots`. Cada mancha asocia una enfermedad y una severidad con su marcador visual (@tab:t09-diseasespot).

Tabla: Campos de DiseaseSpot {#tab:t09-diseasespot}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `disease` | `DiseaseDefinition` | Modelo de la enfermedad | Debe pertenecer al catálogo para que la hoja sea diagnosticable |
| `severity` | `int` | Severidad real del ejemplar | `Leaf.IsDiagnosable` solo acepta una severidad habilitada en la enfermedad (1 a 9) o `-1`, que acepta cualquier severidad disponible; por defecto 3 |
| `markerObject` | `GameObject` | Marcador `UIDocument` ya posicionado | Opcional |

La lista vacía en `Leaf.diseaseSpots` identifica una hoja sana (`IsHealthy`). El número inicial del nombre del mesh (0 a 9) indica la severidad del ejemplar; el 0 deja la lista vacía y el selector nunca ofrece ese valor como respuesta. Los prefabs sanos (`0Pyri`, `0Ryncho` y `0Ryncho (2)`) existen en `Prefabs/Leaves/<Enfermedad>/v2/`, pero ningún prefab de nivel los incluye: `DiseaseModelMigration.Migrate` los descarta al configurar los niveles (`WithoutHealthy`).

## LevelConfig

Archivo: `Flow/SceneInteractionManager.cs` (clase anidada). Se edita en la lista `levelConfigs` de `SceneInteractionManager` (@tab:t09-levelconfig).

Tabla: Campos de LevelConfig {#tab:t09-levelconfig}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `levelPrefab` | `GameObject` | Prefab del nivel, con un `LeavesSpawner` | Los nulos se filtran al construir |
| `plantsRequired` | `int` | Hojas correctas para completar el nivel | `[Min(1)]`, por defecto 1 |

El índice 0 de la lista es el nivel tutorial (`tutorialLevelIndex` en `GameFlowController`). La lista `diseaseDataPerLevel` de `UIGameListener` debe tener el mismo orden.

## NarrationLineLibrary y NarrationLineEntry

Archivo: `Narration/NarrationLineLibrary.cs`. `NarrationLineLibrary` es un `ScriptableObject` (menú `Create > Hojas > Narration > Line Library`) con una lista privada serializada `lines` de `NarrationLineEntry`, expuesta como `Lines` e indexada por `id` (@tab:t09-narrationlineentry).

Tabla: Campos de NarrationLineEntry {#tab:t09-narrationlineentry}

| Campo | Tipo | Descripción | Restricciones |
|---|---|---|---|
| `id` | `string` | Identificador de la línea | Sin validación; debe coincidir con una constante de `GameNarrationLineIds` o con el identificador escrito en los datos de un panel |
| `description` | `string` | Texto de referencia | `[TextArea]` |
| `enabled` | `bool` | Habilita la línea | Por defecto verdadero |
| `cooldownSec` | `float` | Tiempo mínimo entre repeticiones | 0: sin enfriamiento |
| `oncePerSession` | `bool` | Solo una vez por sesión | Ninguna |
| `oncePerLevel` | `bool` | Solo una vez por nivel | Sin efecto antes del primer nivel de la sesión (ver la @sec:reglas-narracion) |
| `firstErrorOnly` | `bool` | Solo en el primer error | Sin efecto antes del primer nivel de la sesión |
| `audioClips` | `List<AudioClip>` | Clips alternativos | Ninguna |
