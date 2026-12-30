# Auditoría de manuales Rice XR (diciembre 2026)

Backlog de correcciones para implementar por partes. Los puntos aplicados llevan `[x]` y una línea «Corregido:».

## Regla de trabajo

**Antes de corregir cualquier punto, volver a verificarlo contra el código real**: C# en `Assets/RiceXR/Scripts`, `Assets/Scenes/Main.unity`, prefabs, `.asset`, `.uxml`/`.uss`, `ProjectSettings/` y `AndroidManifest.xml`.

- No usar `AGENTS.md`, `ENFERMEDADES.md`, `REESTRUCTURA.md` ni nada de `docs/` como evidencia. Varias afirmaciones falsas del manual vienen de ahí.
- Un comentario de código no prueba un comportamiento.
- Si un valor está serializado en escena o prefab, ese valor manda. Citar también el default del código cuando difieran.
- Los números de línea de este documento son de la auditoría y pueden haber cambiado.
- Corregir en las fuentes `src/tecnico/*.md` y `src/usuario/*.md` y regenerar con `build.js`. No editar el `.docx`.

## Alcance auditado

| Manual | Build | Fuente |
|---|---|---|
| Técnico | `out/Manual_Tecnico_RiceXR.docx` (19-dic 01:36, ~140 págs.) | `src/tecnico/` |
| Usuario | `out/Manual_de_Usuario_RiceXR_v2.docx` (18-dic 01:20, ~58 págs.) | `src/usuario/` |

`src/tecnico/11-ui-toolkit.md` se editó después del build (19-dic 23:32), pero conserva los errores de U-T11, U-T12 y U-T13.

## Prioridades

1. Manual de usuario: botones de rayo o de toque, pausa que no detiene el reloj y orden del nivel final (US-01 a US-03).
2. Corregir `AGENTS.md` y las afirmaciones técnicas que salen de ahí.
3. Diagramas: legibilidad, errores de contenido y figuras sobrantes (DG-*).
4. Quitar repeticiones del técnico y eliminar la historia y las "alternativas" de los ADR (OR-*, NV-*).
5. Estilo, marcas de IA y formato del build (ES-*, FB-*).

---

## 1. Manual de usuario

### 1.1 Afirmaciones falsas

- [x] **US-01** §4.2, Tabla 4, §6.2, Tabla 28. Dice que los botones se pulsan tocándolos con el dedo, o con el rayo del mando.
  - Real: el menú principal y el panel de opciones solo responden al rayo (mano: apuntar + pinza; mando: rayo + gatillo). `MainMenuUI.prefab` y `Options.prefab` tienen `RayInteractable` + `PointableCanvas` y ningún `PokeInteractable`, incluidos sus prefabs anidados.
  - Los «Continuar»/«CONTINUAR» de la intro, del panel «Niveles» y de la presentación son solo de toque: los 3 `PokeInteractable` de `Main.unity`, sin rayo.
  - Aceptan ambos: el selector (`DiseaseSeveritySelectorUI.prefab`) y el fin de sesión (`EndSessionUI.prefab` anida `FlatUnityCanvas` con toque y tiene rayo propio).
  - Revisar también la causa de «El botón no responde» en la Tabla 28.
  - Corregido: 04-interaccion.md, 06-menu-principal.md, 16-problemas.md, 17-glosario.md. Verificado: MainMenuUI/Options solo RayInteractable (anidados sin Poke); 3 PokeInteractable en Main.unity (HandleReadyClicked, 2 HandleContinueClicked); selector y EndSessionUI con ambos.
  - **Actualizado tras `fb4287e` (21-dic):** `MainMenuUI.prefab`, `Options.prefab` y los tres botones de UI Toolkit de `Main.unity` ahora soportan **poke y rayo** (con `PokeFrontSideFilter` en `_interactorFilters` de `PokeInteractable`). `04-interaccion.md`, `06-menu-principal.md`, `14-fin-nivel-sesion.md`, `16-problemas.md` y `17-glosario.md` reflejan este estado unificado. No revertir en fases `OR-*`/`ES-*`.
- [x] **US-02** §15.3. Dice que con las opciones abiertas «los temporizadores y animaciones se congelan… todo se reanuda donde quedó».
  - Real: el tiempo de sesión sigue corriendo (`SessionMetricsTracker` usa `Time.unscaledTime` y no escucha `OnInGameOptionsToggled`), así que la pausa se suma al tiempo de la clasificación.
  - Las hojas siguen creciendo, moviéndose y quemándose: `LeavesSpawner`, `LeafWindController` y `BurnLeafRenderer` no escuchan la pausa.
  - Corregido: 15-opciones.md, 05-mapa-navegacion.md. Verificado: SessionMetricsTracker usa Time.unscaledTime y no escucha OnInGameOptionsToggled; Leaf/Spawning no escuchan la pausa.
- [x] **US-03** §13.1. Dice que el orden es panel «Niveles» → CONTINUAR → aviso «Último nivel».
  - Real: el aviso «Último nivel» (~3 s) sale antes del panel. `LevelIntroController.ShowMiniGuide` → `ShowIntroPanelAfterMiniGuide`, con la regla `FinalLevel` en escena.
  - Corregido: 13-nivel-final.md. Verificado: ResolveMiniGuide + ShowMiniGuide(ShowIntroPanelAfterMiniGuide); regla FinalLevel (type 3, onlyFinalLevel) y miniGuideFinalLevelDocument asignado en Main.unity.
- [x] **US-04** §6.3, Tabla 6. Dice que el botón de omitir planos aparece «si ya jugó en esta habitación».
  - Real: solo mientras la app siga abierta. `SceneInteractionManager.HasSelectedPlane` vive en memoria, no en PlayerPrefs.
  - Corregido: 05-mapa-navegacion.md, 06-menu-principal.md. Verificado: SceneInteractionManager.hasBeenActivated en memoria, sin PlayerPrefs.
- [x] **US-05** §5.1. Dice «En cualquier momento… puede volver al menú», y contradice a §15.3.
  - Real: no se puede con una hoja agarrada ni en los estados `None`, `Idle`, `LevelStarting`, `AllLevelsCompleted` y `SessionEnding` (`InGameOptionsOpener.IsSessionRunning`).
  - Corregido: 05-mapa-navegacion.md. Verificado: InGameOptionsOpener.IsSessionRunning y CanOpen (hoja agarrada).
- [x] **US-06** §15.2. Dice «Cierre el panel para volver al menú».
  - Real: no hay botón de cerrar; se cierra pulsando «Opciones» otra vez (`ToggleFromMainMenu`).
  - Corregido: 15-opciones.md. Verificado: Options.prefab sin botón de cierre; MainMenuController llama ToggleFromMainMenu.
- [x] **US-07** §13.1 y §14.1. Omiten que en el nivel final también aparece «¡Excelente trabajo!» (~3 s) antes del panel de fin (`UIGameListener.HandleAllPlantsSelected`).
  - Corregido: 13-nivel-final.md, 14-fin-nivel-sesion.md. Verificado: UIGameListener.HandleAllPlantsSelected, congratsDuration: 3 en Main.unity, MsgCongrats.uxml.
- [x] **US-08** §6.3, §7.2 y Fig. 5. Dicen que, con plano reutilizado, la isla aparece después de la intro.
  - Real: se despliega al pulsar el botón, durante la intro (`SurfaceGroundController.HandleSessionStartRequested`).
  - Corregido: 06-menu-principal.md, 07-introduccion-sesion.md (la Fig. 5 no se tocó; ver UD-02). Verificado: SurfaceGroundController.HandleSessionStartRequested llama Deploy().

### 1.2 Afirmaciones incompletas

- [x] **US-09** §15.3, Tablas 4, 6 y 28. Falta el tercer disparador de las opciones: palma izquierda arriba y abierta, sostenida 1 s (`openGestureSource` cableado en escena, `gestureHoldSeconds: 1`).
  - Corregido: 15-opciones.md, 04-interaccion.md, 05-mapa-navegacion.md, 16-problemas.md. Verificado: openGestureSource cableado, gestureHoldSeconds: 1, formas OpenHand en Main.unity.
- [x] **US-10** §1.1, §8.1 y Tabla 28. Superficies ofrecidas: `Labels: 904` = mesa, almacenamiento, cama y otros. No se ofrece sofá ni piso.
  - Cambiar «cada mueble» por «cada superficie válida».
  - Añadir la causa «no hay ninguna superficie de esos tipos» a la Tabla 28.
  - Corregido: 01-introduccion.md, 08-elegir-superficie.md, 16-problemas.md. Verificado: Labels: 904 = TABLE|OTHER|STORAGE|BED (OVRSemanticLabels.Classification).
- [x] **US-11** Tabla 4. Para elegir el plano con mandos hay que soltarlos: manos y mandos son excluyentes (`SimultaneousHandsAndControllersEnabled: 0`).
  - Verificar en el casco si la punta del mando hace toque.
  - Corregido: 04-interaccion.md. Verificado: SimultaneousHandsAndControllersEnabled: 0 en Main.unity; PlanePrefab solo tiene PokeInteractable. No verificado en el casco: si la punta del mando hace toque.
  - **Actualizado tras `fb4287e` (21-dic):** `PlanePrefab.prefab` ahora tiene tanto `PokeInteractable` como `RayInteractable` (con hold de carga en `LoadingWaveController`, cartel `PutHandOnPlane.uxml` actualizado a «Toca o apunta y mantén para seleccionar»). Actualizados `04-interaccion.md`, `05-partida.md`, `08-elegir-superficie.md`, `16-problemas.md` y `17-glosario.md`. Sigue pendiente probar físicamente en Quest la interacción combinada y el toque con punta de mando.
- [x] **US-12** §12.2 y Tabla 18. El texto real del panel 3 dice «El 0 representa una hoja sana…», pero el menú no ofrece el 0.
  - Decidir si se corrige el texto de la app (`severityBody` de los assets de enfermedad) o el manual.
  - Verificado: sin cambios en manual ni app. Texto real (Pyricularia.asset y Rynchosporium.asset, severityBody): «Compara las lesiones de la hoja con las referencias. El 0 representa una hoja sana; diagnostica las hojas enfermas.» Menú: Pyricularia 1 a 9; Rhynchosporium 1, 3, 5, 7 y 9; el 0 no se ofrece (AvailableSeverities filtra 1 a 9).
  - Corregido en la app: `severityBody` de `Pyricularia.asset` y `Rynchosporium.asset` ya no menciona el 0. El manual no citaba ese texto.
- [x] **US-13** Menores:
  - Las etiquetas reales llevan dos puntos («Tiempo Total:», «Fallos:», «Tiempo Promedio:»).
  - El título final tiene salto de línea.
  - El permiso de cámara no se menciona.
  - Al soltar el plano durante el fundido de 1 s, la carga continúa.
  - Corregido: 03-instalacion.md, 08-elegir-superficie.md, 14-fin-nivel-sesion.md. Verificado: AndroidManifest horizonos.permission.HEADSET_CAMERA y requestPassthroughCameraAccessPermissionOnStartup: 1 en Main.unity; etiquetas con ":" en EndSessionUI.prefab; EndSessionController.FillUI con "\n"; WaveBorderController.StartLoading cancela el fundido.
- [x] **US-14** El texto usa nombres comunes de las enfermedades, pero las tarjetas del juego muestran nombres científicos («NIVEL 2: Pyricularia oryzae»). Aclararlo o alinear la app.
  - Corregido: 09-niveles.md. Verificado: IntroPanel.uxml (usado en Main.unity) muestra «NIVEL 2: Pyricularia oryzae» y «NIVEL 3: Rynchosporium oryzae» (sin "h" en el título).

### 1.3 Diagramas y capturas

- [x] **UD-01** Fig. 1. Correcta, pero son cuatro cajas en cadena sin retorno al jugador. Reemplazar por una foto o ilustración del montaje, o eliminar.
  - Corregido: eliminado el diagrama `fig:u01-contexto` y su frase en `01-introduccion.md`.
- [x] **UD-02** Fig. 5. Legible (9,2 pt), pero incompleta y con errores:
  - Muestra la intro como incondicional.
  - Pone la isla después de la intro.
  - Faltan el panel «Niveles», las opciones en partida, «Regresar al menú», la vuelta del fin de sesión al menú y la omisión del tutorial.
  - Duplica la Tabla 5: decidir cuál de las dos queda.
  - Corregido: 05-partida.md. Se conserva el diagrama, partido en dos: `fig:u05-mapa` (inicio de sesión, 8,5 pt) y `fig:u05-ciclo` (ciclo de nivel, fin de sesión y opciones en partida, 8,2 pt). Se quitó la Tabla 5 (`tab:u05-pantallas`): todas sus filas ya están en las secciones del recorrido. Verificado: GameFlowController.HandleSessionStartRequested (intro condicionada a !GameOptions.SkipIntro; SkipTutorial empieza en tutorialLevelIndex + 1; runSessionIntro: 1 en Main.unity), SurfaceGroundController.HandleSessionStartRequested (Deploy al pulsar con plano reutilizado), StartCurrentLevelFlow → LevelIntroController.ShowIntro en cada nivel (runLevelIntro: 1), InGameOptionsOpener.CanOpen/IsSessionRunning, OptionsController.OnReturnToMainMenuClicked y EndSessionController.ReturnToMenuRoutine.
- [x] **UD-03** Fig. 6: la clasificación aparece vacía justo donde la señala la anotación 4. Recapturar con datos.
  - Corregido: se conserva la Fig. 6 (es la única que muestra el botón «Omitir selección de planos»); la fila 4 de `tab:u06-menu-partes` remite a `fig:u14-clasificacion`, que ya muestra la clasificación con partidas. La captura nueva del menú no aporta: no tiene ese botón y la lista está desplazada (filas 4 y 5).
- [x] **UD-04** Fig. 29: el apodo es una prueba («ddd»). Recapturar.
  - Decidido: se conserva la captura actual.
  - La captura alternativa con «Camilo» no se usa: es de una versión anterior (título en una sola línea, promedio sin unidad).
- [x] **UD-05** Figs. 19, 24 y 28 quedan a 106–125 ppp: se pixelan al imprimir. Recapturar a mayor resolución o reducir su tamaño.
  - Decidido: se conservan en la resolución actual.
- [x] **UD-06** Fig. 22: es una tira de 6 × 17,4 cm y la pista, que es lo que se explica, ocupa la parte más chica. Recortar a la pista.

### 1.4 Organización y estilo

  - Corregido: `capturas_raw/25-hoja-marcador-pista.png` recortada a 330 px de alto (original en `_completa.png`), caja 3 ajustada en `anotaciones.json` y reanotada; pasa de ~17 cm a ~10 cm de alto.
- [x] **UO-01** 17 capítulos y un anexo para ~58 páginas. El cap. 5 (Fig. 5, Tabla 5 y Tabla 6) repite los caps. 6 a 15. Propuesta:
  1. Qué es y qué necesitás.
  2. Cómo se interactúa (corregido según US-01).
  3. Una partida de punta a punta (caps. 6 a 14 como un recorrido).
  4. Opciones.
  5. Problemas, glosario y anexo.
  - Corregido: src/usuario reorganizado en 5 capítulos y el Anexo A. Caps. 2-3 y 6-14 y 16-17 pasan a secciones (`##`); 05-mapa-navegacion.md renombrado a 05-partida.md y convertido en la apertura del cap. 3; nuevo título del cap. 5 en 16-problemas.md. Actualizadas `tab:u01-alcance` y `tab:u01-capitulos` y los artículos de las referencias que ahora apuntan a secciones (01, 03, 08). Cortados los duplicados que quedaron al juntar capítulos (06, 07, 10, 14).
- [x] **UO-02** «Omitir intro/tutorial» se explica 6 veces (5.1, Tabla 6, 7.2, 9.1, 11.4, Tabla 26). Dejar una explicación y referencias.
  - Corregido: src/usuario/05, 07, 09, 11 y 15 (la explicación completa queda solo en 15-opciones.md)
- [x] **UO-03** Quitar las 6 aperturas meta («En esta introducción verá…», «Este capítulo explica…», «A continuación se definen…») y las 15 «La Tabla N resume/indica…» que no aportan.
  - Corregido: src/usuario/01, 02, 04, 05, 07, 09, 10, 11, 12, 13, 17, 18
- [x] **UO-04** Cap. 16: la apertura y §16.1 repiten la misma frase. El glosario tiene dos frases meta.
  - Corregido: src/usuario/16, 17

---

## 2. Manual técnico

### 2.1 Afirmaciones falsas

| ID | § | Dice | Real (verificar de nuevo) | Origen probable |
|---|---|---|---|---|
| **T-01** | 2.1, 10.2, Anexo B | «una mesa o el piso» | Sin piso: `Labels: 904` en `PlaneConfigurationSpawner` (`Main.unity` ~6129) | AGENTS.md |
| **T-02** | 2.1 | «al menos una hoja… y el resto son sanas» | `LeafSpawnPlan` garantiza `plantsRequired` diagnosticables y sortea el resto del pool. Tutorial y niveles 2–3 sin sanas; solo el final las tiene | AGENTS.md |
| **T-03** | 3.7, 17.2 | El atajo C «marcado en el código como temporal» | No hay marca, solo `#if UNITY_EDITOR` | AGENTS.md |
| **T-04** | 4.4 | «Unity exige coincidencia solo para los MonoBehaviour serializados en escena» | `GrabbableLeafListener`, `ButtonPlaneLogic` y `LoadingWaveController` son MonoBehaviour serializados en prefabs. Reescribir sin inventar la regla de Unity | inferencia |
| **T-05** | 5.1, 5.2 | El orquestador «no conoce» los paneles; nadie referencia a `GameFlowController` | Llama a `SessionIntroController.ShowSequence`, `LevelIntroController.ShowIntro`, `TutorialPanelController.ShowAndStart/ResetAndHide`. `GameNarrationController` e `InGameOptionsOpener` leen `GameFlowController.Instance.CurrentState` | inferencia |
| **T-06** | 8 (intro) vs 10.2.1 | «las clases no declaran namespace» | `PlaneConfigurationSpawner` está en `Meta.XR.MRUtilityKit` (contradicción interna) | — |
| **T-07** | Tabla 11 | Hoja sana: «no suma a los aciertos» | Diagnosticarla suma un fallo (`failCount++` en `SessionMetricsTracker`) | omisión |
| **T-08** | 8.6.5.3, Fig. 13 | `ShowEndPanel()`/`ShowAnimated()` ubican el panel con `PlaceInFrontOfCamera()` | Lo llama `HandleAllLevelsCompleted`. `ShowEndPanel` llama a `EndSession("")`: la sesión se cierra al mostrar el panel, no al guardar. El apodo «Anonimo» lo asigna `OnSaveClicked` | inferencia |
| **T-09** | 11.1 | Todos los `UIDocument` comparten `PanelSettings.asset` | `BaseLeafDeasease.prefab` usa `LeafMarkerPanelSettings.asset`. El selector también tiene `UIDocument` (es mixto) | AGENTS.md |
| **T-10** | 11.2, Tabla 43, 14.6 | `MsgIntroLevel`: 760 px × 0,12 = 0,91 m; modo `Fixed` | Escala mundial 0,3 × 1 × 0,3 = 0,09. `MsgIntroLevel`, `PanelCover`, `PanelSeverity` y `TutorialMessagePanel` tienen `m_WorldSpaceSizeMode: 0` (Dynamic: el tamaño sale del layout del root). Verificar el valor numérico del enum | AGENTS.md |
| **T-11** | 11.3.1, Fig. 33 | El botón de la presentación tiene `UIDocument` anidado (`m_ParentUI`) | En ese botón `m_ParentUI = 0`. Solo están anidados el de `ReadyButton` y el de `MsgIntroLevel` | AGENTS.md |
| **T-12** | Tabla 55 vs Anexo C | Sin `Col`: «hojas sin viento» / «el viento actúa sin máscara» | Se contradicen. `LeafWind.hlsl` usa `vertexColor.r` como máscara; sin colores de vértice probablemente vale blanco y la hoja se mueve entera. Confirmar | — |
| **T-13** | 13.5, 14.1 | Las imágenes de referencia «siguen siendo manuales» | `DiseaseModelMigration.MigrateV2` rellena `referenceImage` con el albedo si está vacía | inferencia |
| **T-14** | 14.2 | `BuildSelector` y `UpdateSceneSelector` «leen el catálogo dinámicamente» | `BuildSelector` solo asigna el catálogo y `UpdateSceneSelector` no lo usa. Lo dinámico está en `DiseaseSelectionView` | inferencia |

- [x] **T-01**
  - Corregido: 02-vision-general.md, 10-interaccion-xr.md, 19-anexo-glosario.md. Verificado: `Labels: 904` (`Main.unity:6129`) = TABLE|OTHER|STORAGE|BED (`MRUKAnchor.SceneLabels` sobre `OVRSemanticLabels.Classification`).
- [x] **T-02**
  - Corregido: 02-vision-general.md, 08-catalogo-clases.md, 09-modelo-datos.md, 13-pipeline-contenido.md, 18-anexo-archivos.md, 19-anexo-glosario.md. Verificado: los 4 niveles activos solo referencian prefabs v2 con una mancha de severidad habilitada; `0Pyri`, `0Ryncho` y `0Ryncho (2)` no aparecen en `Prefabs/Levels/`; `DiseaseModelMigration.WithoutHealthy`.
- [x] **T-03**
  - Corregido: 03-entorno-desarrollo.md (nota eliminada), 17-depuracion.md. Verificado: `DiseaseSelectionSystem.cs:601`, solo `#if UNITY_EDITOR`, sin marca.
- [x] **T-04**
  - Corregido: 04-estructura-proyecto.md. Verificado: GUID de `GrabbableObjectListener.cs` en `DiseaseSeveritySelectorUI.prefab`; `ButtonLogic.cs` y `WaveBorderController.cs` en `PlanePrefab.prefab`.
- [x] **T-05**
  - Corregido: 05-arquitectura.md. Verificado: `GameFlowController.cs` llama a `ShowSequence`, `ShowIntro`, `ShowAndStart`, `ResetState` y `ResetAndHide`; `GameNarrationController.cs:249` e `InGameOptionsOpener.cs:175` leen `GameFlowController.Instance`.
- [x] **T-06**
  - Corregido: 04-estructura-proyecto.md, 08-catalogo-clases.md. Verificado: `PlaneConfigurationSpawner.cs:10` `namespace Meta.XR.MRUtilityKit`.
- [x] **T-07**
  - Corregido: 06-estados-y-flujos.md. Verificado: `OnSubmit` publica `DiagnosisAttemptEvaluated(false)` y `SessionMetricsTracker.cs:161` hace `failCount++`.
- [x] **T-08**
  - Corregido: 06-estados-y-flujos.md, 08-catalogo-clases.md. Verificado: `HandleAllLevelsCompleted` → `PlaceInFrontOfCamera` + `ShowAnimated` → `ShowEndPanel` → `EndSession("")`; `OnSaveClicked` asigna «Anónimo».
- [x] **T-09**
  - Corregido: 07-navegacion-tecnica.md, 11-ui-toolkit.md. Verificado: `LeafMarkerPanelSettings.asset` solo en `BaseLeafDeasease.prefab`; `PanelSettings.asset` en `DiseaseSeveritySelectorUI`, `PlanePrefab`, `PlaneSpawnerVisual` y `Main.unity`.
- [x] **T-10**
  - Corregido: 11-ui-toolkit.md. Verificado: `UIDocument.WorldSpaceSizeMode` Dynamic = 0, Fixed = 1 (ikdasm de `UnityEngine.UIElementsModule.dll` 6000.4.0f1); `MsgIntroLevel`, `PanelCover`, `PanelSeverity` y `TutorialMessagePanel` con `m_WorldSpaceSizeMode: 0`; escala mundial de `MsgIntroLevel` 0,3 × 0,3 = 0,09.
- [x] **T-11**
  - Corregido: 11-ui-toolkit.md (texto y nodo de la Fig. `t11-montaje`). Verificado: el `ButtonVisual` de `ContinueButton` tiene `m_ParentUI: {fileID: 0}`; solo los de `ReadyButton` (→ `PanelReady`) y `MsgIntroLevel` están anidados.
- [x] **T-12**
  - Corregido: 17-depuracion.md, 20-anexo-blender.md. Verificado: `LeafWind.hlsl` usa `saturate(vertexColor.r)` como máscara. No verificado sin casco qué valor recibe `COLOR` sin `Col`; el texto ya no afirma ninguno.
- [x] **T-13**
  - Corregido: 13-pipeline-contenido.md, 14-mantenimiento.md. Verificado: `DiseaseModelMigration.MigrateV2` rellena el `referenceImage` vacío con `BurnLeafRenderer.albedo`; lo llaman `Migrate` y `RepairV2Leaves`.
- [x] **T-14**
  - Corregido: 14-mantenimiento.md. Verificado: `BuildSelector` solo asigna `controller.catalog`; `UpdateSceneSelector` no lo usa; las opciones salen de `DiseaseSelectionView.ShowDiseases(catalog)`.

### 2.2 Valores de escena no citados

Rompen la convención declarada en §1.5. Corregir cada uno:

- [x] **T-15** `SeparacionVertical`: 0,03 en escena (~`Main.unity:6138`), 0,1 en código (§8.4.7, §10.2.1).
  - Corregido: 08-catalogo-clases.md, 10-interaccion-xr.md. Verificado: `Main.unity:6138` `SeparacionVertical: 0.03`; código `0.1f`.
- [x] **T-16** `bodyOffset`: (0,25; −0,25; 0,5) en escena (~`Main.unity:2211`), con `yawDeadZone` 45 y `positionDeadZone` 0,4. El manual cita 0,42 (§8.5.4, §10.6).
  - Corregido: 08-catalogo-clases.md, 10-interaccion-xr.md. Verificado: overrides de la instancia de `DiseaseSeveritySelectorUI` en `Main.unity:2201-2216` (`bodyOffset.z` 0.5, `yawDeadZone` 45, `positionDeadZone` 0.4); prefab (0.25; −0.25; 0.42), 25 y 0.12; código (0.25; −0.25; 0.42), 18 y 0.12.
- [x] **T-17** `totalSpawnDuration`/`growDuration`: los prefabs de nivel sobrescriben los 10 s/4 s del código (Tabla 19).
  - Corregido: 08-catalogo-clases.md. Verificado: `SpawnLeavesBase.prefab` `totalSpawnDuration: 4`, `growDuration: 1.4`; `TutorialGuiado` y `NEWPyriculariaTutorial` sobrescriben `totalSpawnDuration` a 1.

### 2.3 Afirmaciones imprecisas o incompletas

- [x] **T-18** API mal presentada:
  - Privados listados como públicos: `SaveHomePose`, `PlaceInFrontOfPlayer`, `ExitApplication` y `BuildProgressText`.
  - La Tabla 14 dice «métodos» y no lista ninguno.
  - `ClearAllListeners` no lleva el atributo `RuntimeInitializeOnLoadMethod`; lo lleva `ResetStaticListenersOnStartup`.
  - Faltan `NONE` en `TutorialGuidanceAct` y `displayName` en `SessionIntroStep`.
  - `ExitApplication` tiene una rama de editor.
  - Corregido: 06-estados-y-flujos.md, 08-catalogo-clases.md, 10-interaccion-xr.md. Verificado: `SaveHomePose`, `PlaceInFrontOfPlayer` y `ExitApplication` privados en `OptionsController` (`ExitApplication` con `#if UNITY_EDITOR` → `isPlaying = false`); `PlaceInFrontOfPlayer` privado en `MainMenuController`; `BuildProgressText` privado; el atributo está en `ResetStaticListenersOnStartup`; `TutorialGuidanceAct.NONE = 0`; `SessionIntroStep.displayName`.
- [x] **T-19** Core:
  - `LeafSeverity` acepta «09Pyri»; la regla real es el rango 0–9 más un carácter no numérico detrás.
  - `IsDiagnosable` exige además severidad habilitada o −1.
  - `MatchesAvailable` con comodín.
  - `IsCorrect` solo lo usan los tests.
  - Corregido: 08-catalogo-clases.md. Verificado: `LeafSeverity` usa `^(\d+)[^\d\s]` y rango 0-9; `Leaf.IsDiagnosable` exige `AllowsSeverity` o −1; `MatchesAvailable` toma `expectedAvailable = Severity == -1`; `IsCorrect` solo en `DiagnosisEvaluatorTests`.
- [x] **T-20** Nota de canales en §5.1:
  - Faltan los eventos estáticos de `GrabbableLeafListener`, los de `DiseaseSelectionView` y las llamadas directas de `UIGameListener`.
  - Los eventos C# de `LevelIntroController` y los `TutorialStarted`/`TutorialCompleted` de instancia no tienen oyentes, pero el manual los presenta como canal en uso.
  - Corregido: 05-arquitectura.md, 08-catalogo-clases.md. Verificado: `SelectionUpdated`/`SelectionCleared` los escuchan `TutorialPanelController` y `LeafWindController`; los eventos de `DiseaseSelectionView`, `DiseaseSelectionSystem`; ningún `+=` a `IntroPanelShown`, `IntroContinueRequested` ni a `TutorialStarted`/`TutorialCompleted` de instancia.
- [x] **T-21** Fig. 2 y §5.2: «flecha doble» aplicada a grupos enteros. `OptionsController` solo publica y `GrabbableLeafListener` solo escucha.
  - Corregido: 05-arquitectura.md (solo el texto; la Fig. `t05-componentes` queda para DG-09). Verificado: `OptionsController` solo publica; `GrabbableLeafListener` solo escucha `OnReturnToMenuRequested`.
- [x] **T-22** Comportamiento:
  - `DiseaseIntroController.ShowIntro` no llama al callback si ya hay una presentación en curso.
  - `LeafPhysicsController` tiene un respaldo si no llega `WhenThrown`.
  - `PlayerProximityDetector` escala en `Start`, no al entrar.
  - `HideAnimated` no anima.
  - La rotación que publica `ButtonPlaneLogic` es la del objeto, no la del visual.
  - Corregido: 06-estados-y-flujos.md, 08-catalogo-clases.md, 10-interaccion-xr.md. Verificado: `DiseaseIntroController.cs:148` ignora la llamada si `_sequenceRunning`; `LeafPhysicsController.ReleaseFallbackNextFrame`; `PlayerProximityDetector.Start`; `HideAnimated() => Hide()`; `ButtonPlaneLogic` publica `transform.rotation`.
- [x] **T-23** Narración:
  - El clip se sortea con reemplazo; no es «al azar entre los no nulos».
  - `OnReturnToMenuRequested` solo corta el audio si había una sesión activa.
  - `LevelComplete` no se narra en el último nivel.
  - Corregido: 12-narracion.md. Verificado: `TryGetRandomClip` (Count sorteos con `Random.Range`); `HandleReturnToMenuRequested` → `ResetSessionState(stopAudio: abortingActiveSession)`; `HandleLevelCompleted` retorna si `IsFinalLevel`.
- [x] **T-24** Flujo:
  - El «caso límite» de §6.2 no ocurre por la vía normal.
  - «Si quedan niveles vuelve a LevelIntro» solo si `runLevelIntro`.
  - §6.7 omite `sessionIntroController.ResetState()` y `ResetFlowState()`.
  - Las Figs. 5 y 6 no llegan a la intro de nivel.
  - `HasSelectedPlane` también se reinicia al iniciar sesión.
  - Falta indicar qué transición controla cada delay del tutorial.
  - Corregido: 06-estados-y-flujos.md, 08-catalogo-clases.md. Verificado: `AfterLevelIntroCompleted`; `StartCurrentLevelFlow` con `runLevelIntro`; `HandleReturnToMenuRequested` llama a `ResetFlowState` y `sessionIntroController.ResetState`; `HandleSessionStartRequested` llama a `ResetFlowState`; `observeToDiagnoseDelay` (OBSERVE_LEAF → REVEAL_HINT) y `hintToDiagnoseDelay` (REVEAL_HINT → DIAGNOSE_FIRST_LEAF), 8 y 20 en `Main.unity:6337-6338`. Las Figs. de inicio no se tocaron (DG-23).
- [x] **T-25** Entorno:
  - `SimultaneousHandsAndControllersEnabled` está en el `OVRManager` de `Main.unity`, no en `OculusProjectConfig`.
  - `Scripts/Editor` compila en `Assembly-CSharp-Editor`.
  - `SampleScene`, `SeleccionarHoja` y `lanzar` son entradas huérfanas: los archivos no existen.
  - Quedan residuos `OculusLoader`/`OculusSettings` en `Assets/XR`.
  - Corregido: 03-entorno-desarrollo.md, 04-estructura-proyecto.md, 10-interaccion-xr.md, 16-build-despliegue.md. Verificado: `SimultaneousHandsAndControllersEnabled: 0` en `Main.unity:8245` y ausente en `OculusProjectConfig.asset`; `Scripts/Editor` sin `.asmdef`; los tres `.unity` no existen; `OculusLoader`/`OculusSettings` sin referencia en `XRGeneralSettingsPerBuildTarget.asset`.
- [x] **T-26** Colaboradores incompletos:
  - `SceneInteractionManager`: faltan `UIMessagesController`, `PlantDiseasePanelController` y `LevelIntroController`.
  - `GrabbableLeafListener`: faltan `LeafWindController`, `BodyLeashedPanel` y `ClearAllSelection`.
  - `Leaf`: falta `LeavesSpawner`.
  - `GameFlowController`: lista incompleta; `mainMenuController` es un campo muerto.
  - `LeaderboardController` está en `Session/`, no en `UI/MainMenu/`.
  - Corregido: 07-navegacion-tecnica.md, 08-catalogo-clases.md. Verificado: `SceneInteractionManager.Instance` en `UIMessagesController`, `PlantDiseasePanelController` y `LevelIntroController`; `GrabbableLeafListener` en `LeafWindController`, `BodyLeashedPanel` (`SelectionHand`) y `ClearAllSelection` desde `SceneInteractionManager.DestroyCurrentLeaves`; `LeavesSpawner` consulta `Leaf`; `mainMenuController` sin uso; `LeaderboardController.cs` en `Session/`.
- [x] **T-27** Contenido:
  - El migrador omite los meshes inactivos.
  - La verificación de idempotencia compara texto, no bytes.
  - Tabla 49: el mensaje real de «Hoja sin base» es `[RiceXRMigration] No hay mesh base para '...'`; «Hojas del FBX que se pisan» no produce ningún mensaje.
  - Corregido: 08-catalogo-clases.md, 13-pipeline-contenido.md. Verificado: `RiceXRMigration.cs:318` omite inactivos; `DiseaseModelVerification.cs:20-22` compara `File.ReadAllText`; `RiceXRMigration.cs:191` `LogWarning` «No hay mesh base para '...'»; `meshes[key]` reemplaza sin aviso.
- [x] **T-28** Numeración de niveles: «niveles 1 y 2» (índice desde 0) choca con el manual de usuario y con la UI («NIVEL 2»). Unificar o aclarar.
  - Corregido: 01-introduccion.md (fila «Niveles» en convenciones), 06-estados-y-flujos.md, 07-navegacion-tecnica.md, 08-catalogo-clases.md. Verificado: `IntroPanel.uxml` muestra «NIVEL 1: Tutorial», «NIVEL 2», «NIVEL 3» y «NIVEL FINAL». Queda «nivel 0» en la Fig. `t07-navegacion-nivel` (DG).
- [x] **T-29** Tablas 42, 7.3 y glosario «Poke»: no dicen que el menú y las opciones funcionan solo con rayo. «Con el dedo o el mando» no tiene base: no hay interactor de toque de mando en la escena.
  - Corregido: 07-navegacion-tecnica.md, 10-interaccion-xr.md, 19-anexo-glosario.md. Verificado: `RayInteractable` sin `PokeInteractable` en `MainMenuUI.prefab`, `Options.prefab` y sus anidados; `DiseaseSeveritySelectorUI` con ambos; `EndSessionUI` con rayo y `FlatUnityCanvas` (toque). No verificado sin casco si la punta del mando hace toque.
  - **Actualizado tras `fb4287e` (21-dic):** unificación de **poke y rayo** en `MainMenuUI.prefab`, `Options.prefab`, `PlanePrefab.prefab` y los 3 botones de UI Toolkit de `Main.unity` (con `PokeButtonFeedback`, `PokeFrontSideFilter` y `.SetLink(..., KillOnDisable)` en `LoadingWaveController`, resolviendo `FIX-03`). Las hojas (`BaseLeafDeasease.prefab`) no tienen `RayInteractable`. Actualizados `06`, `07`, `08`, `10`, `11`, `14`, `17`, `18` y `19` de `src/tecnico/`. No revertir en fases `OR-*`/`ES-*`.
- [x] **T-30** Anexo A: faltan las clases secundarias `DiseaseIntroStepView` y `LabelExtensions`.
  - Corregido: 18-anexo-archivos.md. Verificado: `DiseaseIntroStepPanel.cs:12` `DiseaseIntroStepView`; `UIMessagesController.cs:207` `LabelExtensions`.

### 2.4 Afirmaciones no verificables, historia o reglas inventadas (quitar o reformular)

- [x] **NV-01** Tabla ADR (§5.6): columnas «Alternativas» («alternativas reales descartadas»). Quitarlas o reformularlas como consecuencias técnicas.
  - Corregido: 05-arquitectura.md (columna «Alternativas» eliminada; consecuencias conservadas).
- [x] **NV-02** Historia que no aporta:
  - «la narración se añadió como un oyente más…»
  - «Ese error fue el origen del bug de los paneles gigantes…»
  - «así se colaron los paneles gigantes…»
  - «pese al cambio de nombre del proyecto»
  - «La causa de la ausencia de guarda es…»
  - Corregido: 05-arquitectura.md, 06-estados-y-flujos.md, 09-modelo-datos.md, 11-ui-toolkit.md. Verificado: `GameFlowController` no referencia la narración.
- [x] **NV-03** Tabla 55: síntomas sin base en el código, como «El menú de opciones se abre solo / retención corta» y «manifiesto regenerado con LOW».
  - Corregido: 17-depuracion.md (filas «El menú de opciones se abre solo» y «Gestos que no responden» eliminadas).
- [x] **NV-04** Recomendaciones de `[Tooltip]` presentadas como restricciones: «Dos o tres palabras», «Una línea», «se mantiene breve», severidad «1 a 9» sin `[Range]`, `id` «coincide con GameNarrationLineIds».
  - Corregido: 09-modelo-datos.md. Verificado: `DiseaseIntroRow` solo con `[Tooltip]`; `DiseaseSpot.severity` sin `[Range]`; `NarrationLineEntry.id` y `PanelDiseaseData.description` sin validación.
- [x] **NV-05** Comportamientos del sistema Meta respaldados solo por comentarios: el gesto de la mano derecha reservado y el cambio de visuales del rig. Atribuirlos al SDK.
  - Corregido: 10-interaccion-xr.md.
- [x] **NV-06** §3.2: «la cadena de manos es OVRHand → FromOVRHandDataSource → Hand» no se puede ver en el repo; vive en prefabs del SDK.
  - Corregido: 03-entorno-desarrollo.md, 10-interaccion-xr.md. Verificado: los GUID de `OVRHand` y `FromOVRHandDataSource` no aparecen en `Main.unity` ni en prefabs propios.

---

## 3. Diagramas del manual técnico

Medición: Mermaid renderiza a escala 2 con texto de 16 px, así que el tamaño impreso es 32 × (pt por px). Cuerpo 11 pt, tablas 10 pt. A 16,6 cm de ancho, un diagrama solo llega a 8 pt si mide ≤ ~940 px CSS.

### 3.1 Legibilidad

- [x] **DG-01** Menos de 6 pt: Figs. 4 (3,8), 14 (4,7), 5 (4,8), 11 (4,9), 8 (5,0), 32 (5,4), 1 (5,5) y 9 (5,7).
  - Corregido: los 23 diagramas Mermaid actuales miden entre 8,0 y 12,0 pt con `FIG_DEBUG=1` (ver tabla de medidas en el build de `corregidos/`).
- [x] **DG-02** Entre 6 y 8 pt: Figs. 3 (6,0), 6 y 7 (6,2), 10 (6,3), 35 (6,6), 34 (7,1), 13 y 31 (7,9).
  - Corregido: rediseñados y divididos/agrupados hasta alcanzar ≥ 8,0 pt en las 23 figuras (`02`, `05`, `06`, `07`, `08`, `09`, `10`, `11`, `12`, `13`).
- [x] **DG-03** Tiras verticales:
  - Fig. 1 (5,2 × 18 cm) y Fig. 35 (3,6 × 18 cm): Mermaid ignora `direction LR` en un subgrafo cuando una arista lo cruza, y la flecha atraviesa el título del subgrafo.
  - Figs. 31 (4,9 cm) y 34 (7,7 cm).
  - Corregido: `02-vision-general.md` (`t02-contexto`, 16,6 × 12,1 cm), `13-pipeline-contenido.md` (`t13-pipeline` con `MAN --> UNI`, 16,6 × 6,3 cm), `09-modelo-datos.md` (`t09-modelo-sesion`, 13,0 × 17,3 cm) y `12-narracion.md` (`t12-flujo`, 9,9 × 18,0 cm).
- [x] **DG-04** Secuencias:
  - Los actores se repiten abajo.
  - Las etiquetas pisan las líneas de vida.
  - Sobra margen lateral.
  - Corregido: `lib/mermaid.js` (`mirrorActors: false`, `wrap: true`, márgenes compactos, `width: 162`, `actorMargin: 14`) y saltos `<br/>` explícitos en los participantes de las 5 secuencias (`06-estados-y-flujos.md`).

**Receta:**
- Como mucho 5 participantes por secuencia, o página apaisada.
- `mirrorActors: false` y `wrap: true` en `lib/mermaid.js`.
- Unir subgrafos entre sí (`MAN --> UNI`) en lugar de unir nodos de subgrafos distintos, o usar `flowchart LR` en la raíz.
- Partir la máquina de estados en «inicio de sesión» y «ciclo de nivel».

### 3.2 Errores de contenido

- [x] **DG-05** Fig. 23 (falsa): `DiseaseSelectionSystem ..> GrabbableLeafListener : SelectionUpdated`. No se suscribe: hace polling en `LateUpdate`. Contradice §6.6 y la Fig. 3.
  - Corregido: `08-catalogo-clases.md` (`t08-clases-selector` consolidado; se reemplazó `SelectionUpdated` por `LateUpdate`).
- [x] **DG-06** Fig. 6:
  - `Deploy` cuelga de `PlaneSelected`, pero lo dispara `OnFlowStateChanged(DisablingPlanes)`.
  - `SpawnForRoom` aparece como autollamada de `GameFlowController` (es de `PlaneConfigurationSpawner`).
  - `BeginPostPlaneFlow` llega vía `HandlePlanesHidden`.
  - Falta el encogido de 0,5 s.
  - Corregido: `06-estados-y-flujos.md` (`t06-sec-inicio`).
- [x] **DG-07** Fig. 13: orden invertido. `PlaceInFrontOfCamera` va antes de `ShowAnimated` → `ShowEndPanel` → `EndSession`.
  - Corregido: `06-estados-y-flujos.md` (`t06-sec-fin`).
- [x] **DG-08** Fig. 4:
  - Faltan Idle/SessionIntro → Tutorial/LevelStarting sin intro de nivel y LevelTransition → LevelStarting.
  - `AllPlantsSelected` aparece solo desde LevelPlaying.
  - A Idle → SessionIntro le falta la condición `sessionIntroController != null`.
  - Corregido: `06-estados-y-flujos.md` (`t06-estados-inicio` y `t06-estados-nivel`, con orden top-down acíclico y guardas explícitas).
- [x] **DG-09** Fig. 2: grupos con roles mal asignados (T-21). Faltan `LevelIntroController`, `UIMessagesController`, `PlantDiseasePanelController` e `InGameOptionsOpener`.
  - Corregido: `05-arquitectura.md` (`t05-componentes` reagrupado por rol exacto frente a `GameEventBus`, con bloque separado de clases sin bus).
- [x] **DG-10** Fig. 3: faltan las llamadas de `UIGameListener`, `DiseaseSelectionSystem → Leaf`, los eventos estáticos de `GrabbableLeafListener`, `LeaderboardController → SessionDataSaver` e `InGameOptionsOpener → GameFlowController/OptionsController`.
  - Corregido: `05-arquitectura.md` (dividido en `t05-llamadas` y `t05-canales-cs`).
- [x] **DG-11** Fig. 17: une `GameFlowController` con `MainMenuController` por un campo muerto y omite los tres controladores que sí se invocan.
  - Corregido: `08-catalogo-clases.md` (eliminada `t08-clases-flujo`; se remite a `t05-componentes` y `t05-llamadas`).
- [x] **DG-12** Fig. 19: la flecha de `SurfaceGroundController` va en sentido contrario; faltan eventos y sobra la herencia de `MonoBehaviour`.
  - Corregido: `08-catalogo-clases.md` (eliminada `t08-clases-bus`; se remite a `t05-componentes`).
- [x] **DG-13** Fig. 24: usa composición `*--` para referencias serializadas de escena (debería ser agregación). Faltan miembros relevantes.
  - Corregido: `08-catalogo-clases.md` (`t08-clases-ui` y `t08-clases-ui-orq` con `o--`, sin `MonoBehaviour`, y miembros públicos/protegidos añadidos).
- [x] **DG-14** Fig. 27 (narración) está dentro de §8.7 «Sesión y persistencia»: moverla a §8.8. Mostrar `VoicesEnabled` en lugar de `SkipIntro`.
  - Corregido: `08-catalogo-clases.md` (`t08-clases-narracion` movida a `## Narración`, con `VoicesEnabled` y `SetPaused(bool)`).
- [x] **DG-15** Fig. 1 se titula «C4 Level 1», pero mezcla despliegue y tecnologías. Renombrarla o simplificarla.
  - Corregido: `02-vision-general.md` (`t02-contexto`, renombrada a «Contexto del sistema y despliegue de Rice XR»).
- [x] **DG-16** Fig. 33: el nodo «UIDocument anidado (m_ParentUI)» es falso (T-11); falta `BillboardUI`.
  - Corregido: `11-ui-toolkit.md` (`t11-montaje` refleja `BillboardUI` en `ContinueButton` y `UIDocument` propio en el hijo `ButtonVisual` sin `m_ParentUI`).
- [x] **DG-17** Fig. 10: «FREE_PRACTICE» no es el nombre del acto, y `TutorialCompleted` solo se publica al terminar.
  - Corregido: `06-estados-y-flujos.md` (`t06-sec-tutorial` usa `FREE_PRACTICE_SECOND_LEAF` y `OnTutorialCompleted` solo al cierre).
- [x] **DG-18** Figs. 15 y 16:
  - El terreno con plano reutilizado se despliega al pulsar iniciar.
  - Las opciones en partida no solo cuelgan de «Jugar».
  - Falta «Omitir tutorial».
  - Corregido: `07-navegacion-tecnica.md` (fusionadas en `t07-navegacion` top-down 1→2→3 con `SkipIntro`, `SkipTutorial` y `Opciones en partida → Regresar al menú`).
- [x] **DG-19** Forma:
  - Participantes con nombres que no son clases: `MainMenu`, `GameFlow`, `SceneInteraction`, `SurfaceGround`, `SessionIntro`, `GrabbableListener`, `DiseaseSelection`, `PlanePrefab`.
  - Tildes faltantes: «que es», «cuanto avanzo», «felicitacion», «animacion».
  - Decimales con punto («1.1 s») frente a «1,1 s» del texto.
  - Corregido: `06-estados-y-flujos.md` (nombres reales de clase, tildes y comas decimales en las 5 secuencias; además se corrigió la flecha falsa de `DiagnosisAttemptEvaluated` hacia `GameFlowController` en `t06-sec-diagnostico`).

### 3.3 Utilidad y repetición (de 35 a ~22)

- [x] **DG-20** Eliminar:
  - Fig. 18: dos clases y una flecha.
  - Fig. 21: trivial.
  - Figs. 17 y 19: repiten las Figs. 2 y 3.
  - Fig. 20: repite relaciones de las Figs. 28 y 30.
  - Corregido: `08-catalogo-clases.md` (eliminadas las 5 figuras y actualizadas sus referencias).
- [x] **DG-21** Fusionar las Figs. 28–30 en un modelo de autoría coherente. La Fig. 30 junta hoja, un `LevelConfig` suelto y narración.
  - Corregido: `09-modelo-datos.md` (fusionadas en `t09-modelo-autoria`, con arista etiquetada `DiseaseDefinition.data`).
- [x] **DG-22** Fusionar las Figs. 15 y 16, o dejar solo la Tabla 12.
  - Corregido: `07-navegacion-tecnica.md` (fusionadas en `t07-navegacion`).
- [x] **DG-23** Reducir las 10 secuencias a 5, una por flujo. Hoy cada flujo está cortado a la mitad (la Fig. 7 termina en «Continuar x3» y la Fig. 8 empieza en «callback de fin»).
  - Corregido: `06-estados-y-flujos.md` (5 secuencias completas con máximo 5 participantes).
- [x] **DG-24** Mantener y pulir las Figs. 22, 25, 26, 31, 32 y 34.
  - Corregido: `08-catalogo-clases.md` (`t08-clases-selector`, `t08-clases-ui-orq`, `t08-clases-sesion`), `09-modelo-datos.md` (`t09-modelo-sesion`), `10-interaccion-xr.md` (`t10-opener`) y `12-narracion.md` (`t12-flujo`). Total: de 35 a 23 diagramas Mermaid.

### 3.4 Revisión de cierre (21-dic, contra `fb4287e`)

- [x] **DG-04** Las líneas de vida cruzaban las etiquetas: halo blanco en `lib/mermaid.js` (`.messageText`, `.loopText`).
- [x] **DG-08** El texto citaba una flecha y una nota que `t06-estados-nivel` no tiene: reescrito en `06-estados-y-flujos.md`.
- [x] **DG-10** Faltaban `TutorialPanelController → DiseaseSelectionSystem/GrabbableLeafListener/Leaf`, `MainMenuController → DiseaseSelectionSystem (catalog)` y `SceneInteractionManager → DiseaseSelectionSystem (Hide, HideAnimated)`: añadidas en `t05-llamadas` y `t05-canales-cs`.
- [x] **DG-13** `diseaseDataPerLevel` es `[SerializeField] private`: corregida la visibilidad en `t08-clases-ui-orq`.
- [x] **DG-17** El tutorial lo cierra el último `OnPlantSelected(true)`, no `OnAllPlantsSelected` (`HandleAllPlantsSelected` sale por `_tutorialFullyCompleted`): corregida `t06-sec-tutorial` y añadida la explicación.
- [x] **DG-18** «Tutorial» sin salida y «Opciones en partida» aislado: rehecha `t07-navegacion`.
- [x] **DG-19** Aclarado en `06-estados-y-flujos.md` el significado de una flecha `«bus»` que vuelve a su emisor.
- Medidas con `FIG_DEBUG=1`: las 23 figuras quedan en 8,0 pt o más.

---

## 4. Organización del manual técnico

- [x] **OR-01** Una sola ubicación por regla. Hoy se repiten:

  | Regla | Dónde aparece |
  |---|---|
  | Diferir un frame la publicación | 5.4, 5.6, 6.4, 7.3, 8.2.1, 8.6.1.7, 14.5 |
  | Domain Reload y limpieza del bus | caps. 3, 5, 8, 14, 17 |
  | XRI sin uso, `DOVirtual.DelayedCall`, métricas que no se pausan, planos solo en `BeginPlaneSelection`, frecuencia HIGH, pruebas por reflexión | 4 capítulos cada una |

  Corregido: cada regla se explica solo en su lugar (bus y Domain Reload, cap. 4; planos, cap. 5; `SetLink` y corrutinas, sección «Tweens y temporizadores»; XRI y `HIGH`, cap. 3; reflexión, cap. 10; métricas, «Resultado de sesión»). El resto son referencias `@sec`.

- [x] **OR-02** Secciones duplicadas:
  - 12.5 ≈ 14.4 y 13.5 ≈ 14.1.
  - 1.6 ≈ 9.1 y 3.2–3.4 ≈ 10.1.
  - 17.2 ≈ 3.7 y Tabla 27 ≈ Tabla 51.
  - El Anexo A repite el «Archivo:» de cada ficha del cap. 8.
  - La Tabla 7 aparece tres veces.
  - La 17.4 recapitula ADR, 6.8 y 12.6.

  Corregido: fusionadas las recetas de hoja y de narración; retirados el apartado de base de datos del cap. 1, el principio del SDK, los atajos duplicados, la extracción de sesiones, la tabla `t08-pruebas` y las líneas «Archivo:» de las fichas. La lista de archivos con nombre distinto queda solo en `t04-nombres`.

- [x] **OR-03** El cap. 8 mezcla la referencia de clases con la justificación («Intención de diseño»). Mover las justificaciones a la arquitectura.
  Corregido: eliminados los bloques «Intención de diseño». Lo único que no estaba escrito en otro capítulo pasó a «Esperas que respetan la pausa cooperativa» (cap. 4).
- [x] **OR-04** Mover §12.6 («Pistas pendientes», una foto del estado) a la deuda técnica.
  Corregido: «Pistas pendientes» integrada en el ítem «Clips pendientes» de la deuda técnica (cap. 11).
- [x] **OR-05** Estructura propuesta:
  1. Introducción.
  2. Visión y stack.
  3. Entorno y estructura.
  4. Arquitectura (bus, orquestador y canales reales).
  5. Flujos (estados, secuencias y Tabla 12).
  6. Subsistemas: XR, UI Toolkit, narración y persistencia.
  7. Datos de autoría.
  8. Contenido.
  9. Recetas de mantenimiento únicas.
  10. Pruebas, build, depuración y una sola lista de deuda técnica.

  Anexos: fichas de clases, Blender y glosario.

  Corregido: aplicado el índice aprobado de 11 capítulos y anexos A (clases y archivos), B (glosario) y C (Blender).

## 5. Estilo y marcas de IA

- [x] **ES-01** Técnico: 43 «La Tabla N resume/recoge…», 15 «La Figura N muestra…» y 5 citas puestas después de la tabla. Quitar las que no aportan.
  Corregido: de 46 frases «La @tab:…» quedan 4 y de 25 «La @fig:…», 11, porque explican cómo leer la tabla o figura, su origen o su alcance. Las 14 tablas citadas después de aparecer se citan antes, y las fichas del Anexo A usan la misma forma («Miembros: @tab:…» en la viñeta «Base»).
- [x] **ES-02** Conectores forzados que además dicen algo falso:
  - «Con la configuración de la Tabla 23, el componente escucha…»: la tabla no decide qué escucha.
  - «La secuencia de la Tabla 24 recorre…»: la Tabla 24 no es una secuencia.
  - «Con los métodos de la Tabla 25…», «Junto a los miembros de la Tabla 17…», «Dentro de los miembros de la Tabla 19…»

  Corregido: los siete conectores del Anexo A se reescribieron con el sujeto real.
- [x] **ES-03** Quitar los 5 párrafos sueltos «Intención de diseño.» y las 7 antesalas: «Tres observaciones sobre la tabla:», «Dos aspectos merecen atención.», «Puntos de diseño:», «Algunos casos requieren atención:», «Observaciones sobre las transiciones:», «Aclaraciones sobre la figura:», «Otras confusiones frecuentes:».
  Corregido: las antesalas (también «Detalles por clase:») se sustituyeron por frases que dicen de qué trata la lista. Los bloques «Intención de diseño» se habían retirado en la fase OR.
- [x] **ES-04** Registro: el técnico se declara impersonal, pero trata de usted en §16.2 y en el Anexo C («Cambie…», «recórtelas y rótelas»), mezclado con infinitivos. Unificarlo.
  Corregido: «Cambie…» y «recórtelas y rótelas» pasaron a la forma impersonal; la búsqueda de otros imperativos no dio más casos.
- [x] **ES-05** Vocabulario: «frame» (4) frente a «fotograma» (11), «hooks» frente a «ganchos», «spawnear», «trade-offs». Elegir una forma y sostenerla.
  Corregido: fotograma, puntos de extensión, generar/generación/retirada, consecuencias, desvanecimiento, herramientas y visor. Cambian también los rótulos de `t05-adr` y `t13-menus`.

Ejemplos de reescritura:

- «Intención de diseño. El borrado automático de suscriptores protege…» → «El bus se vacía al arrancar porque, con Domain Reload desactivado, los eventos estáticos conservarían los suscriptores de la ejecución anterior.»
- «Con la configuración de la Tabla 23, el componente escucha LevelStarted…» → «UIGameListener escucha LevelStarted…»

## 6. Formato del build

- [x] **FB-01** Dos listas dentro de las notas de §5.1 y §7.3 salen aplanadas en un solo párrafo («- A - B - C»). Revisar cómo `lib/parser.js`/`docbuilder.js` tratan las listas dentro de avisos. En el v4 no pasaba.
  - Corregido: `lib/parser.js` y `lib/docbuilder.js` reconocen listas con viñetas y numeradas dentro de los avisos, con un nivel de anidación. Quedaba un solo caso, la nota de «Principios» (`04-arquitectura.md`), que ahora muestra cuatro viñetas. Caso de prueba en `src/_muestra/02-pruebas.md` y sintaxis en `README.md`.
- [x] **FB-02** La Tabla 2 declara avisos «Consejo» que nunca se usan, y define «Importante» y «Advertencia» igual.
  - Corregido: la fila «Llamadas» de `t01-convenciones` declara solo Nota, Importante y Advertencia, con definiciones distintas. El aviso sobre `OnDiseaseAnalysisCompleted` (`11-depuracion.md`) pasa de Advertencia a Importante. El manual de usuario declara los tres tipos que usa; sin cambios.
- [x] **FB-03** Ambas portadas dicen «Versión 1.0 · Noviembre de 2026», pero los builds son de diciembre y los archivos van de `_v2` a `_v4`. Definir un esquema de versión.
  - Corregido: los dos manuales quedan en «Versión 1.0 · Diciembre de 2026», con un solo archivo vigente por manual y sin sufijo. La versión solo sube después de una entrega. Esquema en `README.md`.

## 7. Contradicciones entre manuales (resolver al corregir)

- [x] **CM-01** Superficie: el técnico incluye el piso; el de usuario dice que no se ofrece. Acierta el de usuario (T-01).
  - Corregido con T-01.
- [x] **CM-02** Pausa: el técnico dice que el reloj sigue corriendo (correcto); el de usuario dice que todo se congela (US-02).
  - Corregido: 05-arquitectura.md, 17-depuracion.md (el técnico ya decía que el reloj sigue; ahora añade que las hojas siguen creciendo, moviéndose y quemándose). Verificado: ningún script de `Leaf/` ni `Spawning/` se suscribe a `OnInGameOptionsToggled`.
- [x] **CM-03** Disparadores de las opciones: 3 en el técnico, 2 en el de usuario (US-09).
  - Verificado: el técnico (§7, §8, §10) y el de usuario (`15-opciones.md`, tras US-09) describen los mismos 3 disparadores; `InGameOptionsOpener` + `openGestureSource` y `gestureHoldSeconds: 1` en `Main.unity`. Sin cambios.
- [x] **CM-04** Numeración de niveles: desde 0 en el técnico, de 1 a 4 en el de usuario, «NIVEL 2/3/FINAL» en la UI (T-28).
  - Corregido con T-28.
- [x] **CM-05** (cambio en la app: `Mixto.prefab` ya no incluye `0Pyri`, `0Ryncho` ni `0Ryncho (2)`; no hay hojas sanas en ningún nivel. El manual de usuario ya se ajustó; el técnico debe decir que no hay hojas sanas) Hojas sanas: «el resto son sanas» (técnico) frente a «solo en el nivel final» (usuario). Acierta el de usuario (T-02).
  - Corregido con T-02.

## 8. Fuente de los errores: `AGENTS.md`

- [x] **AG-01** Corregir en `AGENTS.md`:
  - `MsgIntroLevel` 760 px × 0,12 = 0,91 m.
  - Botón de continuar «anidado con `m_ParentUI`» como regla general.
  - «todos comparten el mismo PanelSettings».
  - Atajo C «marcado para eliminar».
  - «superficie real (mesa, piso)».
  - «La primera hoja (o más) de cada nivel está enferma; el resto son sanas».
  - Tamaño y escala de `TutorialMessagePanel`.

  Verificar cada uno contra la escena antes de editarlo.
  - Corregido: AGENTS.md. Además de la lista: la frecuencia del manifiesto (decía LOW; `AndroidManifest.xml:16` declara HIGH), los modos de tamaño de `PanelCover`/`PanelInfo`/`PanelSeverity` y la mención de hojas sanas como distractor.

## 9. Bugs de la app vistos de paso (fuera del manual)

- [x] **AP-01** Las tarjetas de nivel (`IntroPanel.uxml`) dicen «Rynchosporium oryzae» (sin h) y «observacion», «diagnostico» (sin tilde).
  - Corregido el título del nivel 3 a «Rhynchosporium oryzae»; quitada la nota de la errata en `09-niveles.md`.
  - Corregidas las tildes de `IntroPanel.uxml` («observación», «diagnóstico», «guía») y de `MsgTutorialStart.uxml` («aprenderás»). También «Anónimo» en `EndSessionController`.
- [x] **AP-02** El `severityBody` de los assets de enfermedad menciona la severidad 0, que el menú no ofrece.
- [ ] **AP-03** `GameFlowController.mainMenuController` es un campo muerto: se resuelve y no se usa.
- [ ] **AP-04** Eventos C# sin oyentes: `LevelIntroController.IntroPanelShown`/`IntroContinueRequested` y `TutorialPanelController.TutorialStarted`/`TutorialCompleted` (de instancia).
- [ ] **AP-05** Entradas huérfanas en `EditorBuildSettings`: `SampleScene`, `SeleccionarHoja` y `lanzar`.

AP-03 a AP-05 van contra la regla de `AGENTS.md` de borrar lo que deja de usarse.

## Lo que está verificado como correcto (no tocar)

- **Técnico**:
  - Tabla 8, con los 26 eventos, sus publicadores y oyentes, exacta.
  - `ClearAllListeners`, el fragmento de `PublishAnalysisNextFrame` y los 3 sitios de publicación.
  - Los valores de `FlowState` y el comportamiento de `TransitionTo`.
  - Persistencia, CSV y PlayerPrefs.
  - Build y manifiesto.
  - Las 6 clases de prueba con sus conteos.
  - Los pasos y materiales del migrador.
  - Los 54 `.mp3`, las 50 constantes de narración y las 5 entradas sin audio.
  - Las 15 referencias `project://` sin GUID.
  - El Anexo A con sus 66 + 6 archivos.
- **Usuario**:
  - Tiempos de la intro (8/8/12 s), plano 3 s, panel «Niveles» 60 s y tutorial 8/20 s.
  - Textos del tutorial y de la Tabla 18.
  - Severidades por enfermedad.
  - Hojas a acertar por nivel (2/3/3/3).
  - Pistas solo en los niveles 2 y 3.
  - La clasificación ascendente. El apodo vacío ahora se guarda como «Anónimo» (con tilde) en código (`3a73076`) y en ambos manuales.
  - Ya no hay hojas sanas en el nivel final: se retiraron de `Mixto.prefab` (`3a73076`).

## Capturas pendientes de refresco (post-`3a73076` y `fb4287e`)

- `02-plano-azul.png` y `26-plano-azul-sesion-real.png` (anotaciones en `herramientas/anotaciones.json`): refrescar si se desea mostrar el nuevo texto de `PutHandOnPlane.uxml` («Toca o apunta y mantén para seleccionar») y los estados visuales de hover/selección (`quest-wave-root--hover` / `quest-wave-root--selecting`).
- `18-panel-niveles.png`: capturada antes de `3a73076` (puede mostrar la ortografía previa en `IntroPanel.uxml`: «Rynchosporium», «observacion», «diagnostico», «guia»).
- `21-enfermedad-avance.png`: verificar si se desea refrescar tras la corrección de `severityBody` en `Pyricularia.asset` y `Rynchosporium.asset` (`3a73076`).
