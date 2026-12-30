## Persistencia {#sec:persistencia}

Cada sesión se guarda en archivos JSON y CSV, y las preferencias del jugador, en `PlayerPrefs`.

### Resultado de sesión {#sec:resultado-sesion}

Al terminar todos los niveles, `SessionMetricsTracker.EndSession` construye un `SessionResult`; `SessionDataSaver` lo añade a los archivos de sesiones cuando el jugador pulsa «CONTINUAR» en el panel final. Los tres tipos son clases serializables anidadas en `SessionMetricsTracker` (@fig:t09-modelo-sesion).

```mermaid {#fig:t09-modelo-sesion caption="Estructura del resultado de sesión y su archivo"}
%%{init: {"flowchart": {"nodeSpacing": 20, "rankSpacing": 30}}}%%
flowchart TB
    subgraph TOP["Archivo y resumen de sesión"]
        direction LR
        SF["<b>SessionsFile</b><br/>sessions: List&lt;SessionResult&gt;"]
        SR["<b>SessionResult</b><br/>nickname, dateTime,<br/>totalTimeSeconds, totalLevels,<br/>totalFailures, averageTimePerLevel,<br/>levels: List&lt;LevelMetrics&gt;"]
        SF -->|"1 .. 0..*"| SR
    end

    subgraph BOT["Detalle por nivel e intento"]
        direction LR
        LM["<b>LevelMetrics</b><br/>levelIndex, timeToComplete,<br/>failCount,<br/>attempts: List&lt;LevelAttempt&gt;"]
        LA["<b>LevelAttempt</b><br/>selectedDisease: string<br/>selectedSeverity: int<br/>wasCorrect: bool"]
        LM -->|"1 .. 0..*"| LA
    end

    TOP -->|"1 .. 0..*"| BOT
```

`SessionsFile` es un envoltorio privado de `SessionDataSaver`; su campo `sessions` es la raíz del JSON. Cada sesión contiene sus niveles y cada nivel, sus intentos (@tab:t09-sessionresult, @tab:t09-levelmetrics y @tab:t09-levelattempt).

Tabla: Campos de SessionResult {#tab:t09-sessionresult}

| Campo | Tipo | Descripción |
|---|---|---|
| `nickname` | `string` | Apodo del jugador; `"Anónimo"` si se deja vacío |
| `dateTime` | `string` | Fecha y hora local, formato `yyyy-MM-dd HH:mm:ss` |
| `totalTimeSeconds` | `float` | Segundos (`Time.unscaledTime`) desde `StartSession()` hasta `EndSession()` |
| `totalLevels` | `int` | Niveles completados registrados; incluye el tutorial si se jugó |
| `totalFailures` | `int` | Suma de `failCount` de todos los niveles |
| `averageTimePerLevel` | `float` | Suma de `timeToComplete` dividida entre el número de niveles |
| `levels` | `List<LevelMetrics>` | Detalle por nivel |

Tabla: Campos de LevelMetrics {#tab:t09-levelmetrics}

| Campo | Tipo | Descripción |
|---|---|---|
| `levelIndex` | `int` | Índice base 0; 0 es el tutorial |
| `timeToComplete` | `float` | Segundos entre `LevelStarted` y `LevelCompleted` |
| `failCount` | `int` | Intentos incorrectos del nivel |
| `attempts` | `List<LevelAttempt>` | Intentos evaluados, en orden |

Tabla: Campos de LevelAttempt {#tab:t09-levelattempt}

| Campo | Tipo | Descripción |
|---|---|---|
| `selectedDisease` | `string` | `DiseaseDefinition.id` elegido (por ejemplo `pyricularia-oryzae`), no el nombre visible |
| `selectedSeverity` | `int` | Severidad elegida |
| `wasCorrect` | `bool` | Resultado del intento |

`timeToComplete` incluye la presentación de la enfermedad, la felicitación y la pausa de transición entre niveles. Solo se registran intentos con sesión y nivel activos, y el selector no publica intentos sobre hojas ya resueltas en el nivel.

`SessionMetricsTracker` no se suscribe a `OnInGameOptionsToggled` y mide con `Time.unscaledTime`, así que `totalTimeSeconds` y `timeToComplete` siguen avanzando mientras las opciones en partida están abiertas.

### sessions.json

El archivo `sessions.json` se serializa con `JsonUtility.ToJson(file, prettyPrint: true)` en UTF-8. Cada guardado lee el archivo existente, añade la sesión y reescribe el conjunto con `File.WriteAllText` (si falta o no es legible, parte de una lista vacía).

La operación **no es atómica** (no usa un archivo `.tmp` con reemplazo): primero sobrescribe `sessions.json` y después `sessions.csv`. Si falla la escritura del CSV, `SaveSession` devuelve `false` aunque el JSON ya quedó actualizado, de modo que un reintento puede duplicar la sesión en el JSON.

Estructura ilustrativa con una sola sesión recortada:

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

`JsonUtility` guarda los números flotantes con más decimales que los del ejemplo: 98,4 s se escribe como `98.4000015258789`.

### sessions.csv

Tras cada guardado correcto, `SessionDataSaver` reescribe `sessions.csv` completo con un resumen de una fila por sesión (@tab:t09-csv). No incluye el detalle por nivel ni los intentos. Los decimales usan dos posiciones y cultura invariante (punto decimal); los textos con comas, comillas o saltos de línea se entrecomillan.

Tabla: Columnas de sessions.csv {#tab:t09-csv}

| Columna | Origen | Formato |
|---|---|---|
| `nickname` | `SessionResult.nickname` | Texto, escapado |
| `dateTime` | `SessionResult.dateTime` | Texto, escapado |
| `totalTimeSeconds` | `SessionResult.totalTimeSeconds` | Decimal, 2 posiciones |
| `totalLevels` | `SessionResult.totalLevels` | Entero |
| `totalFailures` | `SessionResult.totalFailures` | Entero |
| `averageTimePerLevel` | `SessionResult.averageTimePerLevel` | Decimal, 2 posiciones |

### Ubicación de los archivos y extracción {#sec:extraccion}

Ambos archivos se crean en `Application.persistentDataPath`, calculado con `Path.Combine` en `SessionDataSaver`. En Meta Quest (Android) corresponde normalmente a `/sdcard/Android/data/<applicationIdentifier>/files/`, con el identificador configurado `com.UnityTechnologies.com.unity.template.urpblank` (valor heredado de la plantilla).

En el editor, la ruta es la carpeta de datos persistentes de Unity para el proyecto. `SessionDataSaver.GetFilePath()` y `GetCsvFilePath()` devuelven las rutas efectivas, y el registro `[Saver]` imprime la del JSON al guardar.

Para extraer los archivos con el visor conectado por USB y la depuración habilitada:

```
adb pull /sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/sessions.json
adb pull /sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/sessions.csv
```

> **Nota:** si se cambia el identificador de aplicación antes de una compilación de distribución, la ruta de extracción cambia con él.

### Preferencias del jugador (PlayerPrefs) {#sec:playerprefs}

`GameOptions` guarda las opciones en `PlayerPrefs` (@tab:t09-playerprefs) con escritura inmediata (`PlayerPrefs.Save()`). No forman parte de los datos de una sesión.

Tabla: Claves de PlayerPrefs de GameOptions {#tab:t09-playerprefs}

| Clave | Tipo | Defecto | Significado |
|---|---|---|---|
| `Hojas.Options.SkipIntro` | `int` 0/1 | 0 | Omite la introducción de sesión |
| `Hojas.Options.SkipTutorial` | `int` 0/1 | 0 | Omite el tutorial; la sesión empieza en el nivel siguiente |
| `Hojas.Options.VoicesEnabled` | `int` 0/1 | 1 | Habilita la narración (el interruptor «Desactivar voces» guarda el inverso) |
| `Hojas.Options.VoicePitch` | `float` | 1,0 | Velocidad de voz; se acota a 0,5 a 3 al leer y al escribir |

> **Importante:** el prefijo `Hojas.Options.` no debe cambiarse: los visores ya en uso perderían las preferencias guardadas.
