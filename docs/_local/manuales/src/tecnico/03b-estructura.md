## Estructura del proyecto

### Árbol de carpetas

El código, el arte y la interfaz propios viven bajo `Assets/RiceXR/`; la escena, los clips de narración y las pruebas están en `Assets/Scenes`, `Assets/Resources` y `Assets/Tests`. El resto de `Assets/` corresponde a paquetes de terceros (`MetaXR`, `Oculus`, `Plugins`, `XR`, `XRI`, `TextMesh Pro`) y a ajustes del proyecto. El siguiente árbol muestra la parte propia.

```
Assets/
  Scenes/Main.unity              Única escena del juego
  Resources/Audio/Narration/     Clips de narración (54 .mp3, Spanish/)
  Tests/EditMode/                Pruebas EditMode (assembly RiceXR.Tests.EditMode)
  RiceXR/
    Art/
      Audio/                     Sonidos de acierto, error, selección
      Models/                    pyri_v2.fbx, ryncho_v2.fbx (+ versiones v1), aro.fbx
        World/                   GroundRock1/2, GroundTuft (decoración del terreno)
      Materials/
        Leaves/<Enfermedad>/     .mat de hoja y de base
        World/  UI/              Materiales de mundo y de feedback
      Textures/
        Leaves/<Enfermedad>/     Texturas de hoja
        World/                   noise.png, GroundGrass/Rock/Tuft
    Prefabs/
      Leaves/<Enfermedad>/       Hojas v1; subcarpeta v2/ con las hojas activas
      Levels/                    Prefabs de nivel (se asignan a SceneInteractionManager)
      UI/                        Selector, feedback, MainMenu/, FinalMenu/
      World/                     PlanePrefab, SurfaceGround, Marker, etc.
    ScriptableObjects/
      Diseases/                  CatalogoEnfermedades, Pyricularia, Rynchosporium
      Narration/                 NarrationLineLibrary + guion
    Scripts/
      Core/                      Lógica pura (assembly RiceXR.Core)
      Editor/                    Migradores, validadores y drawers (solo editor)
      Flow/                      GameEventBus, GameFlowController, SceneInteractionManager
      Leaf/                      Leaf, agarre, quemado, viento, física
      Spawning/                  Hojas, planos, terreno, detector de proximidad
      Session/                   Métricas, guardado, leaderboard
      Narration/                 Controlador, reproductor, biblioteca, IDs
      UI/
        Common/                  Paneles base, UIGameListener, mensajes, poke
        DiseaseIntro/            Presentación de la enfermedad y ficha de consulta
        DiseaseSelection/        Selector de diagnóstico y modelo de enfermedad
        EndSession/  LevelIntro/  SessionIntro/  Tutorial/  PlaneSpawner/
        MainMenu/  (+ Options/)
    Shaders/                     BurnLeaf_Lit.shader, LeafWind.hlsl, BurnLeaf.hlsl (sin uso)
    UI/                          UXML y USS de UI Toolkit
      Shared/                    RiceXRUI.uss, PanelSettings, RuntimeTheme, PanelSheen
      Images/  DiseaseIntro/  DiseaseSelection/  Messages/
      PlaneSpawn/  SessionIntro/  Tutorial/
```

### Reglas de organización

Tres reglas estrictas gobiernan el árbol para evitar referencias rotas al mover assets. Un archivo que las incumple está mal ubicado.

1. `Prefabs/` contiene solo `.prefab`. Los `.mat`, `.fbx`, `.uxml` e imágenes viven en sus carpetas de tipo.
2. `Scripts/` contiene solo `.cs` y `.asmdef`. Los `.asset` viven en `ScriptableObjects/`.
3. `Art/` se divide **por tipo** (audio, modelos, materiales, texturas) y luego por tema. `UI/`, `Prefabs/` y `Scripts/` se dividen **por feature**.

La razón de la división por tipo en `Art/` es que los mismos recursos (por ejemplo, las texturas de una enfermedad) los consumen herramientas distintas, mientras que los scripts, prefabs y UXML de una funcionalidad se modifican juntos.

#### Assemblies

La lógica pura sin dependencias de motor está en el assembly `RiceXR.Core` (`Assets/RiceXR/Scripts/Core/`, `noEngineReferences: true`), lo que permite probarla sin escena. Las pruebas están en `RiceXR.Tests.EditMode`. `Scripts/Editor/` no tiene `.asmdef`, por lo que compila en `Assembly-CSharp-Editor`. El resto del código cae en `Assembly-CSharp` y no declara espacio de nombres, salvo `PlaneConfigurationSpawner`, que está en `Meta.XR.MRUtilityKit`.

### Mover assets {#sec:mover-assets}

Todo asset viaja con su `.meta`. Mover un archivo sin su `.meta` genera un GUID nuevo y rompe todas las referencias de `Main.unity` y de los prefabs. Con Git se requieren dos comandos por archivo (`git mv archivo` y `git mv archivo.meta`), o bien mover desde la ventana *Project* del editor, que conserva el par.

Casi todo se referencia por GUID, por lo que mover no rompe nada. La @tab:t04-rutas lista las excepciones: referencias por **ruta** que deben reescribirse a mano y que no avisan con un error claro.

Tabla: Referencias por ruta que se rompen en silencio {#tab:t04-rutas}

|Dónde|Referencia|Síntoma si se rompe|
|---|---|---|
|`Shaders/BurnLeaf_Lit.shader` (3 sitios)|`#include "Assets/RiceXR/Shaders/LeafWind.hlsl"`|El shader de hoja deja de compilar|
|`UI/**/*.uxml` y `.uss` escritos a mano|`project://database/Assets/RiceXR/...` sin `fileID` ni `guid`|El panel aparece sin estilos|
|`Scripts/Editor/RiceXRMigration.cs`, `DiseaseModelMigration.cs` y `DiseaseModelVerification.cs`|Constantes de ruta (`Assets/RiceXR/...`)|La herramienta no encuentra FBX, materiales ni prefabs|
|`Assets/Tests/EditMode/DiagnosisFlowTests.cs`, `InGameOptionsAndFlowTests.cs` y `RoomAvailabilityTests.cs`|Rutas de prefabs, UXML y `PanelSettings` (`Assets/RiceXR/...`)|La prueba falla al cargar el asset|

Las referencias de UXML que incluyen `?fileID=...&guid=...` (generadas por UI Builder) resuelven por GUID y sobreviven a un movimiento. Solo fallan las que llevan únicamente la ruta.

Dentro de `Assets/RiceXR/UI/`, mover o renombrar uno de estos archivos obliga a corregir la ruta en los que lo referencian:

- `Shared/PanelSheen.png`: `DiseaseIntro.uss`, `DiseaseMarker.uss`, `SessionIntro.uss`, `RiceXRUI.uss` y `TutorialMessage.uss`.
- `Shared/RiceXRUI.uss`: `DiseaseIntroContinueButton.uxml`, `DiseaseIntroInfo.uxml`, `MsgCongrats.uxml`, `MsgFinalLevel.uxml`, `MsgNextLevel.uxml`, `MsgTutorialStart.uxml` y `PutHandOnPlane.uxml`.
- `DiseaseIntro/DiseaseIntro.uss`: `DiseaseIntroInfo.uxml`.
- `SessionIntro/SessionIntro.uss`: `IntroReady.uxml`.
- `Tutorial/TutorialMessage.uss`: `TutorialMessage.uxml`.

> **Importante:** al mover cualquiera de los archivos de la @tab:t04-rutas debe buscarse la cadena `Assets/RiceXR/` en shaders, UXML, USS, scripts de editor y pruebas, y actualizar cada coincidencia.

### Trampas de nombres de archivo

En varios archivos el nombre no coincide con la clase que contienen (@tab:t04-nombres). Los tres primeros son `MonoBehaviour` serializados en prefabs (`GrabbableLeafListener` en `DiseaseSeveritySelectorUI.prefab`; `ButtonPlaneLogic` y `LoadingWaveController` en `PlanePrefab.prefab`) y funcionan, pero la diferencia confunde la búsqueda.

Tabla: Archivos cuyo nombre difiere de su clase {#tab:t04-nombres}

|Archivo|Clase real|
|---|---|
|`Scripts/Leaf/GrabbableObjectListener.cs`|`GrabbableLeafListener`|
|`Scripts/Spawning/ButtonLogic.cs`|`ButtonPlaneLogic`|
|`Scripts/UI/PlaneSpawner/WaveBorderController.cs`|`LoadingWaveController`|
|`Scripts/Narration/GameNarrationDefaults.cs`|`GameNarrationLineIds`|

También inducen a error las carpetas de interfaz parecidas, las dos versiones de hojas, los prefabs de nivel y el prefijo `Hojas`:

- `Scripts/UI/EndSession/` (fin de sesión) no debe confundirse con `Scripts/UI/DiseaseSelection/` (diagnóstico).
- En `Prefabs/Leaves/<Enfermedad>/` están las hojas v1 y en `<Enfermedad>/v2/` las generadas por `RiceXRMigration`. Todos los niveles activos usan las v2.
- `Prefabs/Levels/` contiene los cuatro niveles activos (`TutorialGuiado`, `NEWPyriculariaTutorial`, `NEWRynchoTutorial` y `Mixto`) y `SpawnLeavesBase.prefab`, del que los cuatro son variantes: un cambio en ese prefab se propaga a todos, salvo en los valores que cada nivel sobrescribe. El juego no usa los prefabs `OLD*`.
- Las claves de `PlayerPrefs` (`Hojas.Options.*`) y el menú `Create > Hojas > Narration > Line Library` utilizan el prefijo `Hojas` (ver la @sec:playerprefs).

### Estilos de UI Toolkit

Algunos paneles definen el estilo en línea en el atributo `style=""` de su UXML; el estándar para todo panel nuevo es usar clases USS y las variables `--quest-*` de `Assets/RiceXR/UI/Shared/RiceXRUI.uss` (ver la @sec:ui-toolkit).
