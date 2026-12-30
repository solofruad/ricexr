# Recetas de mantenimiento {#sec:recetas}

Seis listas de verificación cubren las extensiones habituales del proyecto: añadir una hoja, una enfermedad, un nivel, una línea de voz, un evento del bus o un panel de UI. La cantidad de código necesaria varía: añadir una hoja requiere una sola línea, y añadir una línea de voz puede no requerir ninguna (@tab:t14-resumen).

Tabla: Tareas de mantenimiento y archivos principales {#tab:t14-resumen}

| Tarea | Archivos principales | Requiere código |
|---|---|---|
| Añadir hoja | `RiceXRMigration.cs`, `DiseaseDefinition`, prefab de nivel | Una línea |
| Añadir enfermedad | `RiceXRMigration.cs`, `DiseaseModelMigration.cs`, assets | Sí |
| Añadir nivel | Prefab de nivel, `Main.unity`, `UIGameListener` | Poco |
| Añadir línea de voz | `GameNarrationDefaults.cs`, biblioteca | Opcional |
| Añadir evento al bus | `GameEventBus.cs` | Sí |
| Añadir panel de UI | UXML, USS, script, escena | Sí |

## Añadir una hoja a una enfermedad existente {#sec:receta-hoja}

El contrato técnico del FBX y del migrador está en el @sec:contenido, y el procedimiento paso a paso en Blender, en el @sec:blender.

1. **Modelo.** Procesar la fotografía y modelar `{hoja}` y `{hoja}.base` en Blender con el origen común, la máscara `Col` y el nombre con el prefijo de severidad.
2. **Exportación.** Exportar el FBX v2 de la enfermedad sobrescribiendo `Assets/RiceXR/Art/Models/<enfermedad>_v2.fbx`.
3. **Textura.** Copiar la imagen a `Assets/RiceXR/Art/Textures/Leaves/<Enfermedad>/` con el nombre y la extensión exactos que usará el mapeo.
4. **Mapeo.** Añadir la línea al arreglo `RynchoMapping` o `PyriMapping` de `RiceXRMigration.cs` con el formato `nombrePrefab|nombreMesh|textura.ext`. El segundo campo es el nombre del mesh en el FBX y también el nombre del `.mat`; puede incluir sufijos como `(1)` o `G`.
5. **Severidad habilitada.** Antes de migrar, comprobar que el valor (si es mayor que 0) figura en `DiseaseDefinition.severities`; si no, habilitarlo. El migrador nunca edita esa lista.
6. **Migrar.** Ejecutar el menú `Tools/RiceXR/Migrar Hojas <Enfermedad> v2`. Se crean prefab, materiales y diagnóstico de la hoja nueva. El menú procesa también las demás hojas del mapeo y recalcula su posición: revisar las diferencias de los prefabs que ya existían y descartar los cambios no deseados.
7. **Validar.** Ejecutar `Tools/RiceXR/Enfermedades/Validar configuración`.
8. **Nivel.** Añadir el prefab a `grassPrefabs` del `LeavesSpawner` del prefab de nivel que corresponda en `Prefabs/Levels/`.
9. **Ajustes finos.** La posición del marcador es manual. Las imágenes de referencia de severidad vacías en `DiseaseDefinition` las rellena `DiseaseModelMigration.MigrateV2` (menús «Migrar modelo y selector» y «Reparar diagnósticos de hojas v2») con el albedo de la hoja de esa severidad; las que ya tienen imagen no se modifican.
10. **Verificación en el visor.** Comprobar el nivel en Unity y generar e instalar el APK actualizado en el Meta Quest siguiendo la @sec:build.

Ejemplo de línea de mapeo:

```csharp
"6Pyri (4)|6Pyri (4) G|6Pyri (4) G.png",
```

> **Advertencia:** una severidad mayor que 0 no habilitada en `DiseaseDefinition` lanza una `InvalidOperationException` que **aborta el lote completo**; las hojas siguientes del mapeo no se migran.

## Añadir una enfermedad nueva

Tanto `RiceXRMigration.MigratePrefab` como `DiseaseModelMigration` contienen lógica fija para las dos enfermedades actuales; añadir una nueva requiere los siguientes pasos:

1. Crear el asset `DiseaseDefinition` (menú `Create > Rice XR > Enfermedad`) en `Assets/RiceXR/ScriptableObjects/Diseases/<Nombre>.asset`, con `id` estable, `data`, textos de las introducciones y la lista manual de severidades.
2. Añadir la enfermedad a `CatalogoEnfermedades.asset` (`DiseaseCatalog.diseases`). El selector genera las opciones y las pagina de a cuatro.
3. Repetir el flujo de hoja nueva con sus propios FBX, carpetas de texturas (`Art/Textures/Leaves/<Enfermedad>/`) y materiales (`Art/Materials/Leaves/<Enfermedad>/`) y la carpeta de prefabs `Prefabs/Leaves/<Enfermedad>/v2/`, que debe incluir un prefab plantilla.
4. En `RiceXRMigration.cs`: constantes de ruta propias, un arreglo de mapeo y un método `[MenuItem]` que llame a `RunMigration` con su plantilla.
5. **Editar `MigratePrefab`:** hoy deduce el modelo con `prefabPath.Contains("/Pyricularia/") ? "Pyricularia" : "Rynchosporium"`; hay que ampliar esa condición para la enfermedad nueva.
6. **Editar `DiseaseModelMigration`:** `Migrate()` carga las dos enfermedades por nombre, las inicializa con `InitializeDisease`, recorre `V2Paths` de ambas, llama a `MigrateV2` y a `ConfigureLevel` con los cuatro niveles conocidos; todo ello debe ampliarse. También `RepairV2Leaves()` y `Validate()`, que recorren una lista fija con las dos enfermedades: sin ese cambio, `Validar configuración` termina sin errores pero no revisa las hojas nuevas. El selector no requiere cambios: toma sus opciones del catálogo en ejecución (`DiseaseSelectionView.ShowDiseases`).
7. Cablear la enfermedad en el juego: `diseaseDataPerLevel[]` de `UIGameListener` (en el mismo orden que `levelConfigs`), `GameNarrationLineIds` si la intro se narra, prefabs de nivel con `LeavesSpawner` apuntando a las hojas nuevas y `SceneInteractionManager.levelConfigs`.
8. Ejecutar la migración y `Validar configuración`.

## Añadir un nivel

1. Crear el prefab del nivel en `Assets/RiceXR/Prefabs/Levels/` con un `LeavesSpawner` cuyo `grassPrefabs` apunte a las hojas v2 y cuyo `diseaseCatalog` sea el catálogo del juego.
2. Añadir una entrada `LevelConfig` (`levelPrefab` y `plantsRequired`, mínimo 1) en `SceneInteractionManager.levelConfigs`, en `Main.unity`. El índice 0 es el tutorial.
3. Añadir en `UIGameListener.diseaseDataPerLevel[]` el `DiseaseDefinition` del nivel, en el mismo orden que `levelConfigs`.
4. Comprobar que `LevelIntroController` dispone de indicador para el nuevo número de nivel: `IntroPanel.uxml` y `LevelIntroController` definen de forma fija los indicadores `msgLevel1` a `msgLevel4`, por lo que superar cuatro niveles exige editar ambos.
5. Considerar que el último nivel (`totalLevels - 1`) se trata como nivel final: sin ficha ni pistas.
6. Comprobar que `grassPrefabs` incluye al menos una hoja diagnosticable: si no la hay, o si `diseaseCatalog` no es el del selector, `CanStartSession` impide iniciar la sesión. `plantsRequired` puede superar el número de prefabs, porque el generador repite hojas diagnosticables hasta cubrirlo.

## Añadir una línea de narración

1. Grabar o conseguir el clip `.mp3` y guardarlo en `Assets/Resources/Audio/Narration/Spanish/`.
2. Elegir el identificador, en mayúsculas. Si la línea se dispara desde código, añadirlo como constante en `GameNarrationLineIds` (`GameNarrationDefaults.cs`); si va ligada a un panel, basta con escribirlo en los datos de ese panel.
3. Crear la entrada en `NarrationLineLibrary.asset` (`Assets/RiceXR/ScriptableObjects/Narration/`): identificador, descripción, `enabled`, reglas y clips.
4. Decidir cómo se dispara:
   - Si la línea va ligada a un panel, escribir el identificador en el dato correspondiente (`narrationLineId` del paso o campo `*NarrationLineId` de `DiseaseIntroContent`).
   - Si responde a otro evento, añadir un manejador en `GameNarrationController` que llame a `SpeakLine` o `SpeakSequence`, suscrito en `OnEnable` y desuscrito en `OnDisable`.
5. Elegir las reglas: `oncePerSession` para lo que suena antes del primer nivel (introducción de sesión y selección de plano); `oncePerLevel` o `firstErrorOnly` para lo que suena dentro de un nivel, incluida la presentación de la enfermedad (ver la @sec:reglas-narracion).
6. Probar en el editor: un identificador no encontrado genera `[Narration] LineId no encontrado: <id>` y una línea sin clips genera `[Narration] Sin audios para <id>`.

El detalle está en la @sec:narracion.

## Añadir un evento al bus

1. En `GameEventBus.cs`, declarar `public static event Action<...> OnXxx;`.
2. Añadir un método `PublishXxx(...)` que registre `Debug.Log($"[GameEventBus] Xxx ...")` e invoque `OnXxx?.Invoke(...)`.
3. **Añadir `OnXxx = null;` en `ClearAllListeners()`** (ver la @sec:limpieza-bus).
4. Publicar siempre con `PublishXxx`, nunca invocando el evento directamente.
5. Suscribirse en `OnEnable()` y desuscribirse en `OnDisable()`.
6. Si el evento se publica como reacción a otro que `GameFlowController` espera, publicarlo desde una corrutina que espere al menos un fotograma (ver la @sec:eventos-sincronos).
7. Si el evento introduce un estado de flujo nuevo, añadir el valor a `FlowState` **al final** del enum, sin renumerar (ver el @sec:flujos).
8. Documentar el evento en la @tab:t05-eventos.

## Añadir un panel de UI {#sec:receta-panel}

Las reglas que sustentan cada paso se explican en la @sec:ui-toolkit.

1. Crear el UXML en `Assets/RiceXR/UI/<Feature>/` y su estilo con clases USS que consuman los `--quest-*` de `RiceXRUI.uss`. No declarar variables propias.
2. Crear el script en `Assets/RiceXR/Scripts/UI/<Feature>/`. Si el panel muestra un mensaje frente al jugador, heredar de `PlayerFacingMessagePanel`.
3. Poner el `UIDocument` en la escena con el `PanelSettings` compartido, `World Space Size Mode = Fixed`, ancho y alto **en píxeles**, y la escala del Transform que lleve el resultado a metros.
4. Añadir `BillboardUI` para que el panel mire al jugador.
5. Referenciar el documento con `[SerializeField]`; nunca crearlo por código.
6. Ocultar con `style.display` y `opacity`, nunca desactivando el GameObject; esperar un fotograma antes de leer `resolvedStyle`.
7. Si hay botones, usar `PokeInteractable` (con `PokeFrontSideFilter`) y `RayInteractable`, cada uno con su `InteractableUnityEventWrapper._whenSelect` cableado al mismo método `public void` sin parámetros, más `PokeButtonFeedback` enlazado a ambos interactables (ver la @sec:botones).
8. Para animar, usar DOTween con `DOKill()` previo y `SetLink`, y corrutinas para los temporizadores (ver la @sec:tweens).
9. Si el panel se muestra por una situación del juego, hacerlo desde `UIGameListener` o desde un controlador que escuche el bus.
10. Comprobar el tamaño con el gizmo del quad en la vista de escena antes de entrar en modo Play.
