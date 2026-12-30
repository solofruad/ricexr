# Datos {#sec:datos}

Rice XR maneja dos grupos de datos: los **datos de autoría** (recursos de Unity —*ScriptableObjects* y *prefabs*— donde el equipo define enfermedades, severidades, hojas y niveles) y los **datos persistidos** (los resultados de cada partida en `sessions.json` y `sessions.csv`, más las preferencias del jugador en `PlayerPrefs`).

## Cómo se relacionan los datos de autoría {#sec:modelo-autoria}

La @fig:modelo-autoria muestra cómo se conectan los datos de autoría. El catálogo agrupa las enfermedades disponibles; cada enfermedad define sus severidades habilitadas y los textos e imágenes de sus paneles; cada nivel agrupa un conjunto de prefabs de hoja; y cada hoja declara sus manchas apuntando al activo de la enfermedad correspondiente.

```mermaid {#fig:modelo-autoria caption="Relación entre los datos de autoría de Rice XR"}
%%{init: {"layout": "dagre", "er": {"entityPadding": 2, "diagramPadding": 6, "minEntityHeight": 16, "minEntityWidth": 55, "rankSpacing": 94, "nodeSpacing": 70}}}%%
erDiagram
    DiseaseCatalog ||--|{ DiseaseDefinition : "incluye"
    DiseaseDefinition ||--|{ DiseaseSeverity : "habilita"
    DiseaseDefinition ||--|| PanelDiseaseData : "describe"
    LevelConfig }o--|{ Leaf : "genera"
    Leaf ||--o{ DiseaseSpot : "contiene"
    DiseaseSpot }o--|| DiseaseDefinition : "referencia"
    DiseaseCatalog {
        List diseases
    }
    DiseaseDefinition {
        string id UK
        PanelDiseaseData data
        List severities
    }
    DiseaseSeverity {
        int value
        string label
        Texture2D referenceImage
    }
    PanelDiseaseData {
        string title
        string scientificName
        string category
        text description
        Texture2D[] images
        Texture2D severityEvolutionImage
        DiseaseIntroContent intro
    }
    LevelConfig {
        GameObject levelPrefab
        int plantsRequired
    }
    Leaf {
        List diseaseSpots
    }
    DiseaseSpot {
        DiseaseDefinition disease FK
        int severity
        GameObject markerObject
    }
```

Las líneas se leen por sus extremos: la barra indica uno; el círculo, que puede no haber ninguno; y las tres puntas, varios. Así, una hoja puede tener varias manchas o ninguna, y cada mancha apunta a una sola enfermedad.

En Unity, estas relaciones son referencias directas entre activos. El puente hacia los archivos de sesión es el campo `id` de `DiseaseDefinition`: las métricas guardan ese identificador estable (por ejemplo `pyricularia-oryzae`), de modo que cambiar el nombre visible de una enfermedad no altera los resultados ya registrados.

## Enfermedades y severidades {#sec:enfermedades}

El catálogo activo es `Assets/RiceXR/ScriptableObjects/Diseases/CatalogoEnfermedades.asset`. Incluye las dos enfermedades configuradas en el proyecto (@tab:enfermedades-actuales), cada una definida en su propio activo de tipo `DiseaseDefinition` dentro de la misma carpeta.

Tabla: Enfermedades configuradas en el catálogo {#tab:enfermedades-actuales compacta}

| Activo | Identificador | Nombre visible | Nombre científico | Severidades habilitadas |
|---|---|---|---|---|
| `Pyricularia.asset` | `pyricularia-oryzae` | Añublo del arroz | *Pyricularia oryzae* | 1, 2, 3, 4, 5, 6, 7, 8, 9 |
| `Rynchosporium.asset` | `rhynchosporium-oryzae` | Escaldado del arroz | *Rhynchosporium oryzae* | 1, 3, 5, 7, 9 |

La @tab:campos-enfermedad reúne los campos editables de cada enfermedad, sus severidades y el contenido de los paneles de presentación y consulta.

Tabla: Campos de autoría de una enfermedad {#tab:campos-enfermedad compacta}

| Estructura y campo | Tipo | Uso y restricciones |
|---|---|---|
| `DiseaseDefinition.id` | `string` | Identificador estable que se evalúa y se guarda en las métricas; obligatorio y único en el catálogo |
| `DiseaseDefinition.data` | `PanelDiseaseData` | Textos e imágenes de la presentación y la ficha de consulta |
| `DiseaseDefinition.severities` | `List<DiseaseSeverity>` | Severidades diagnosticables elegidas a mano; al menos una, sin duplicados |
| `DiseaseSeverity.value` | `int` | Valor de `1` a `9` (defecto `1`); `0` corresponde a hoja sana y no se admite como respuesta |
| `DiseaseSeverity.label` | `string` | Rótulo opcional; si queda vacío se muestra solo el número |
| `DiseaseSeverity.referenceImage` | `Texture2D` | Fotografía de referencia opcional; el panel de escala visual solo muestra los valores `1`, `3`, `5`, `7` y `9` con imagen asignada |
| `PanelDiseaseData.title` | `string` | Nombre visible en paneles y selector; obligatorio |
| `PanelDiseaseData.scientificName` | `string` | Nombre científico (texto libre) |
| `PanelDiseaseData.category` | `string` | Categoría de la enfermedad (texto libre) |
| `PanelDiseaseData.description` | `string` | Descripción mostrada en la ficha de consulta |
| `PanelDiseaseData.images` | `Texture2D[]` | Imágenes opcionales del carrusel de la ficha |
| `PanelDiseaseData.severityEvolutionImage` | `Texture2D` | Imagen opcional de avance de la enfermedad; si falta, se oculta el bloque |
| `PanelDiseaseData.intro` | `DiseaseIntroContent` | Textos, imágenes opcionales (si falta `coverImage`, usa la primera de `images`), hasta tres filas `infoRows` (`title` y `detail`) y tres identificadores de narración para los paneles previos al nivel; si los tres titulares están vacíos, el nivel abre directamente la ficha |

El catálogo se considera válido cuando contiene al menos una enfermedad, ninguna es nula, todas cumplen sus restricciones y no repiten `id`.

*En el código: `DiseaseCatalog.cs`, `DiseaseDefinition.cs`, `DiseaseIntroContent.cs` y `DiseaseSeverityReferences.cs`.*

## Hojas y manchas {#sec:hojas}

Cada prefab de hoja contiene una lista `diseaseSpots` donde cada mancha (`DiseaseSpot`) agrupa tres datos:

- **`disease` (`DiseaseDefinition`):** la enfermedad esperada. Debe pertenecer al catálogo activo para que la hoja sea diagnosticable.
- **`severity` (`int`):** la severidad real del ejemplar (`1` a `9`), o `-1` como comodín (acepta cualquier severidad habilitada en esa enfermedad y muestra `—` en el marcador).
- **`markerObject` (`GameObject`, opcional):** el panel `UIDocument` posicionado sobre la hoja para mostrar la enfermedad y la severidad como apoyo.

Tres reglas explican el comportamiento de las hojas en el juego:

- **Convención de severidad en el nombre de la malla:** el dígito inicial del nombre del mesh indica la severidad del ejemplar fotografiado (de `0` a `9`), por ejemplo `3Pyri` (severidad 3) o `9Ryncho` (severidad 9).
- **Hojas sanas (severidad `0`):** tienen la lista `diseaseSpots` vacía. Existen tres prefabs sanos (`0Pyri`, `0Ryncho` y `0Ryncho (2)`), pero ningún nivel los incluye: todas las hojas de los niveles están enfermas. Si se añadiera una hoja sana a un nivel, intentar diagnosticarla sumaría un fallo porque el selector no ofrece el valor `0`.
- **Regla de evaluación:** un diagnóstico acierta si coincide con **al menos una** mancha de la hoja: `id` de enfermedad exacto y severidad dentro del margen `MarginOfError` (fijado en `0` en el prefab del selector, es decir, coincidencia exacta) o comodín `-1`. Además, tanto la severidad elegida como la esperada (salvo `-1`) deben estar habilitadas en la enfermedad.

*En el código: `Leaf.cs`, `DiagnosisEvaluator.cs` y `LeafSeverity.cs`.*

## Niveles {#sec:niveles}

La lista `levelConfigs` de `SceneInteractionManager` (en `Main.unity`) define los niveles en orden. Cada entrada (`LevelConfig`) indica su `levelPrefab` —que incluye el componente generador de hojas— y `plantsRequired` (cantidad de aciertos necesarios, mínimo `1`). En paralelo, la lista `diseaseDataPerLevel` de `UIGameListener` debe llevar el mismo orden para indicar qué enfermedad se presenta antes de cada nivel.

El código numera los niveles desde `0` y la interfaz los muestra de `1` a `4`. El índice `0` es el tutorial y el último (`totalLevels - 1`) actúa siempre como nivel final, sin presentación ni ficha de consulta. La @tab:niveles resume la configuración actual de `Main.unity`.

Tabla: Niveles configurados en Main.unity {#tab:niveles compacta}

| Nivel (índice) | Prefab | Hojas req. | Hojas generadas | Prefabs de hoja | Ayudas |
|---|---|:---:|:---:|---|---|
| Nivel 1 (0) | `TutorialGuiado.prefab` | 2 | 20 | 1 (`3Pyri`) | Tutorial guiado; marcador revelado en la pista |
| Nivel 2 (1) | `NEWPyriculariaTutorial.prefab` | 3 | 40 | 16 de *Pyricularia* (sev. 1–9) | Presentación y ficha (`Pyricularia.asset`); marcador al agarrar |
| Nivel 3 (2) | `NEWRynchoTutorial.prefab` | 3 | 40 | 7 de *Rhynchosporium* (sev. 1, 3, 5, 7, 9) | Presentación y ficha (`Rynchosporium.asset`); marcador al agarrar |
| Nivel 4 (3) | `Mixto.prefab` | 3 | 50 | 23 (16 *Pyricularia* + 7 *Rhynchosporium*) | Nivel final: sin presentación, sin ficha ni marcadores |

La generación de hojas sigue dos reglas:

- **Cantidad de hojas:** en los cuatro niveles está fijada manualmente (`grassCount`). Si en un nivel se deja en `-1`, la cantidad se calcula según el área del plano azul como `max(entero(ancho × fondo × 0,7), 20)`.
- **Garantía de completabilidad:** antes de arrancar una partida se comprueba que cada nivel use el mismo `DiseaseCatalog` que el selector y tenga al menos una hoja diagnosticable. Al instanciar el nivel, el plan de reparto garantiza al menos `plantsRequired` hojas diagnosticables, repitiendo prefabs si es necesario.

*En el código: `SceneInteractionManager.cs`, `LeavesSpawner.cs`, `LeafSpawnPlan.cs` y `UIGameListener.cs`.*

## Qué guarda una sesión {#sec:datos-sesion}

El cronómetro de métricas arranca al cerrarse la introducción del primer nivel y se detiene al aparecer el panel de fin de sesión, antes de que el jugador escriba su apodo. Los datos solo se escriben en disco cuando pulsa «CONTINUAR»; si abandona la partida desde Opciones, se descartan.

La @fig:modelo-sesion muestra la estructura jerárquica que se serializa en el archivo de sesiones: una raíz `SessionsFile` contiene una lista de sesiones (`SessionResult`), cada sesión contiene sus niveles (`LevelMetrics`) y cada nivel registra sus intentos en orden (`LevelAttempt`).

```mermaid {#fig:modelo-sesion caption="Estructura del archivo de sesiones y sus métricas"}
%%{init: {"layout": "dagre", "er": {"entityPadding": 4, "diagramPadding": 8, "minEntityHeight": 18, "minEntityWidth": 58, "rankSpacing": 94, "nodeSpacing": 60}}}%%
erDiagram
    direction TB
    SessionsFile ||--o{ SessionResult : "sessions"
    SessionResult ||--o{ LevelMetrics : "levels"
    LevelMetrics ||--o{ LevelAttempt : "attempts"
    SessionsFile {
        List sessions
    }
    SessionResult {
        string nickname
        string dateTime
        float totalTimeSeconds
        int totalLevels
        int totalFailures
        float averageTimePerLevel
        List levels
    }
    LevelMetrics {
        int levelIndex
        float timeToComplete
        int failCount
        List attempts
    }
    LevelAttempt {
        string selectedDisease
        int selectedSeverity
        bool wasCorrect
    }
```

Las tablas @tab:sessionresult y @tab:levelmetrics detallan el significado de cada campo.

Tabla: Campos de SessionResult {#tab:sessionresult}

| Campo | Tipo | Significado |
|---|---|---|
| `nickname` | `string` | Apodo escrito por el jugador; `Anónimo` si se deja vacío |
| `dateTime` | `string` | Fecha y hora local con formato `yyyy-MM-dd HH:mm:ss` |
| `totalTimeSeconds` | `float` | Segundos (`Time.unscaledTime`) desde el inicio de métricas hasta el panel final |
| `totalLevels` | `int` | Niveles completados; incluye el tutorial si se jugó |
| `totalFailures` | `int` | Suma de `failCount` de todos los niveles |
| `averageTimePerLevel` | `float` | Suma de `timeToComplete` dividida entre el número de niveles |
| `levels` | `List<LevelMetrics>` | Detalle de cada nivel completado |

Tabla: Campos de LevelMetrics y LevelAttempt {#tab:levelmetrics}

| Estructura y campo | Tipo | Significado |
|---|---|---|
| `LevelMetrics.levelIndex` | `int` | Índice del nivel en base `0` (`0` es el tutorial) |
| `LevelMetrics.timeToComplete` | `float` | Segundos entre el inicio y el fin del nivel |
| `LevelMetrics.failCount` | `int` | Intentos incorrectos registrados en el nivel |
| `LevelMetrics.attempts` | `List<LevelAttempt>` | Lista ordenada de intentos evaluados |
| `LevelAttempt.selectedDisease` | `string` | `DiseaseDefinition.id` elegido (no el nombre visible) |
| `LevelAttempt.selectedSeverity` | `int` | Severidad elegida |
| `LevelAttempt.wasCorrect` | `bool` | `true` si el intento acertó; `false` si falló |

> **Nota:** conviene tener en cuenta cuatro detalles al analizar los tiempos y fallos:
> - `timeToComplete` incluye la presentación de la enfermedad, la felicitación y la pausa de transición entre niveles.
> - Abrir Opciones en partida **no** detiene el cronómetro de métricas (`Time.unscaledTime` sigue avanzando), de modo que ese tiempo se suma a `totalTimeSeconds` y `timeToComplete`.
> - Volver a diagnosticar una hoja ya resuelta en el mismo nivel no genera un intento nuevo.
> - La tabla de clasificación lee `sessions.json` y ordena las sesiones por `totalTimeSeconds` ascendente (menor tiempo primero).

### Formato de sessions.json

El archivo `sessions.json` se escribe en UTF-8 con `JsonUtility.ToJson(..., prettyPrint: true)`. La raíz es un objeto con la lista `sessions`, a la que se añade cada nueva partida:

```json
{
    "sessions": [
        {
            "nickname": "Ana",
            "dateTime": "2026-11-05 10:42:17",
            "totalTimeSeconds": 412.5,
            "totalLevels": 4,
            "totalFailures": 2,
            "averageTimePerLevel": 103.1,
            "levels": [
                {
                    "levelIndex": 0,
                    "timeToComplete": 95.3,
                    "failCount": 1,
                    "attempts": [
                        {
                            "selectedDisease": "pyricularia-oryzae",
                            "selectedSeverity": 3,
                            "wasCorrect": false
                        }
                    ]
                }
            ]
        }
    ]
}
```

Dos comportamientos propios del guardado afectan al análisis y a la recuperación ante fallos:

- `JsonUtility` serializa los números `float` con precisión completa, por lo que en un archivo real `98,4` segundos se escriben como `98.4000015258789`.
- Cada guardado lee el archivo existente, añade la sesión y sobrescribe `sessions.json` y después `sessions.csv` directamente (sin archivo temporal atómico). Si falla la escritura del CSV tras actualizar el JSON, el guardado devuelve error y un reintento puede duplicar la sesión en `sessions.json`.

### Formato de sessions.csv

Tras cada guardado exitoso, `sessions.csv` se reescribe completo con una fila de resumen por sesión (sin el detalle por nivel ni los intentos). Los decimales usan dos posiciones y punto decimal, y los textos con comas, comillas o saltos de línea se entrecomillan (@tab:csv).

Tabla: Columnas de sessions.csv {#tab:csv}

| Columna | Origen | Formato |
|---|---|---|
| `nickname` | `SessionResult.nickname` | Texto escapado |
| `dateTime` | `SessionResult.dateTime` | Texto escapado |
| `totalTimeSeconds` | `SessionResult.totalTimeSeconds` | Decimal con 2 posiciones |
| `totalLevels` | `SessionResult.totalLevels` | Entero |
| `totalFailures` | `SessionResult.totalFailures` | Entero |
| `averageTimePerLevel` | `SessionResult.averageTimePerLevel` | Decimal con 2 posiciones |

### Ubicación y extracción por USB

Ambos archivos se guardan en `Application.persistentDataPath`. En Meta Quest corresponde a `/sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/` (si se cambia el identificador de aplicación en `ProjectSettings/ProjectSettings.asset`, la ruta cambia con él).

Con el visor conectado por USB y la depuración autorizada, se extraen así:

```
adb pull /sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/sessions.json
adb pull /sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/sessions.csv
```

### Preferencias del jugador (PlayerPrefs)

Las opciones del menú se guardan de inmediato en `PlayerPrefs` y son independientes de los archivos de sesión (@tab:playerprefs).

Tabla: Claves de PlayerPrefs de las opciones {#tab:playerprefs}

| Clave | Tipo | Defecto | Efecto |
|---|:---:|:---:|---|
| `Hojas.Options.SkipIntro` | `int` 0/1 | `0` | Omite la introducción de sesión |
| `Hojas.Options.SkipTutorial` | `int` 0/1 | `0` | Omite el tutorial; la sesión empieza en el nivel 2 |
| `Hojas.Options.VoicesEnabled` | `int` 0/1 | `1` | Habilita la narración (el interruptor «Desactivar voces» guarda el valor inverso) |
| `Hojas.Options.VoicePitch` | `float` | `1,0` | Velocidad de voz, acotada entre `0,5` y `3,0` al leer y al escribir |

> **Importante:** no debe cambiarse el prefijo `Hojas.Options.`, porque los visores ya en uso perderían las preferencias guardadas.

*En el código: `SessionMetricsTracker.cs`, `SessionDataSaver.cs`, `LeaderboardController.cs` y `GameOptions.cs`.*
