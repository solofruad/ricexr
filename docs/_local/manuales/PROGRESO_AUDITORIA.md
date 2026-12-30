# Progreso de auditoría y corrección de manuales (Rice XR y RiceBack)

Bitácora de trabajo para continuidad entre sesiones o agentes.

- **Rice XR:** `C:\Users\VILL\Documents\ricexr\docs\_local\manuales\` (base de código `HEAD fb4287e`, incluye `3a73076`)
- **RiceBack:** `C:\Users\VILL\Desktop\DjangoBack\docs\_local\manuales\` (base de código `d895a36` + `docker_arroz`)

---

## Estado general por fase

| Prioridad | Fase | Estado | Resultado |
|---|---|---|---|
| P0 | 1. Sincronizar Manual de Usuario de Rice XR con `HEAD d17fa808` | **Completado** | 10 capítulos actualizados (`01`, `04–07`, `09`, `11–14`) |
| P0 | 2. Sincronizar Manual Técnico de Rice XR con `HEAD d17fa808` | **Completado** | 15 capítulos actualizados (`01`, `03–08`, `10–12`, `14–18`) |
| P0 | 3. Recompilar y verificar `.docx` de Rice XR | **Completado** | `Manual_de_Usuario_RiceXR.docx` y `Manual_Tecnico_RiceXR.docx` compilados sin errores |
| P0 | 4. Completar y compilar Manual de Usuario de RiceBack | **Completado** | 11 capítulos faltantes redactados (`03–06`, `08–12`, `90-anexo-a`, `91-anexo-b`), 5 citas corregidas en `07-monitoreo.md`, `verificar.py` en **0 errores / 0 avisos**, `Manual_de_Usuario_RiceBack.docx` compilado |
| P1 | 5. Estilo, humanizer y paridad (ronda 1) | **Completado** | Variadas las 15 aperturas repetitivas de Rice XR Usuario, añadido diagrama de contexto y tabla de alcance en Rice XR Usuario (`01`), corregida omisión de `MPO` en `08-api.md` de RiceBack, corregidos calcos («autoriza», «lógica probable», «acérquelo»), eliminadas 2 rayas `—` en `09-modelo-datos.md` y unificadas las citas `@tab:`/`@fig:` en caps. `10–19` de Rice XR Técnico |
| P1 | 6. Estilo, densidad y paridad (ronda 2) | **Completado** | Variadas las 17 aperturas repetitivas de RiceBack Técnico y las 17 de Rice XR Técnico, divididos los párrafos largos de `09-logica-negocio.md` (RiceBack), integradas de forma natural las 14 citas post-tabla mecánicas de `08-catalogo-clases.md` (Rice XR), añadida tabla de alcance y nota offline en `01-introduccion.md` (Rice XR Técnico), aclarado PNG transparente y cierre hacia APK en `13-pipeline-contenido.md`, emparejados los cuatro `_meta.json` de portada, `verificar.py` en **0 errores / 0 avisos** y recompilados los cuatro `.docx` |
| P2 | 7. Capturas reales de Rice XR y corrección de bug de tutorial | **Casi completo (12/14)** | Corregido el bug de marcadores al soltar y agarrar otra hoja en el tutorial (`Leaf.cs`, `TutorialPanelController.cs` + 4to test en `InGameOptionsAndFlowTests.cs`). Integradas 21 capturas reales en `docs/images/` y enlazadas en `src/usuario/` (0 `CAPTURA PENDIENTE`). Solo quedan pendientes `11-opciones.png` (se abre en Editor/Simulador con la tecla `O`) y `12-gesto-opciones.png`. |

---

## Detalle de cambios aplicados en esta sesión

### Rice XR — Manual de Usuario (`C:\Users\VILL\Documents\ricexr\docs\_local\manuales\src\usuario\`)
- `01-introduccion.md`: añadidos diagrama de contexto (`fig:u01-contexto`) y tabla de alcance (`tab:u01-alcance`) para paridad con RiceBack.
- `01–15`: reescritas las 15 aperturas repetitivas («Al terminar este capítulo, usted...»).
- `04-interaccion.md`: agregado el 3er disparador de opciones (palma izquierda hacia la cara + pinza), aclaración de mano derecha reservada por Meta, corrección de «acérquelo de frente» y de la descripción de `04-agarre-pinza.png`.
- `05-mapa-navegacion.md`: ruta «Salir de la app» en `fig:u05-inicio`, terreno en ruta de plano reutilizado, pausa cooperativa en opciones en partida y 3er disparador.
- `06-menu-principal.md`: documentado «Salir de la app» dentro de Opciones y reubicación automática del menú frente al jugador al volver.
- `07-introduccion-sesion.md`: anclaje siempre frente al jugador y pausa al abrir opciones.
- `09-tutorial.md`: marcadores visibles desde `REVEAL_HINT` y durante `DIAGNOSE_FIRST_LEAF`.
- `11-diagnostico.md`: eliminado el falso panel aparte `MsgProgress`; documentado el progreso dentro de `MsgCorrect` y el botón «Cambiar enfermedad».
- `12-fin-nivel-sesion.md`: corregido subtítulo «¡Encontraste todas las plantas enfermas!», felicitación final en el último acierto y reubicación del menú principal.
- `13-opciones.md`: reescritura completa con «Salir de la app» desde menú principal, **3** formas de abrir en partida, panel **fijo frente al jugador** (no en la mano), **pausa cooperativa**, aclaración mano derecha (Meta) vs mano izquierda (Rice XR), bloqueo en `LevelStarting` y marcador `<!-- CAPTURA PENDIENTE -->` para el panel con «Salir de la app».
- `14-problemas.md`: eliminada la falsa limitación «no existe pausa ni botón de salida» y añadido el gesto de menú izquierdo como alternativa.

### Rice XR — Manual Técnico (`C:\Users\VILL\Documents\ricexr\docs\_local\manuales\src\tecnico\`)
- `01-introduccion.md`: corregida referencia a «rama en la portada» y documentada la llamada **Advertencia**.
- `03-entorno-desarrollo.md` y `16-build-despliegue.md`: `AndroidManifest.xml` actualizado a `HIGH` y resuelto `handTrackingFrequency = 1`.
- `04-estructura-proyecto.md`: añadido `GameNarrationDefaults.cs` -> `GameNarrationLineIds`.
- `05-arquitectura.md`: conteo real de **26 eventos**, eliminado `OnEndPanelShown`, añadido `OnInGameOptionsToggled(bool)`, actualizados suscriptores de `OnDiagnosisAttemptEvaluated`, `OnDiseaseAnalysisCompleted` y `OnReturnToMenuRequested`, y actualizado el snippet de `PublishAnalysisNextFrame()`.
- `06-estados-y-flujos.md`: eliminado `MsgProgress` y `PublishEndPanelShown`, actualizado «Continuar», `ShowMainMenu`, limpieza en `HandleReturnToMenuRequested` y nota de pausa cooperativa + `Application.Quit()`.
- `07-navegacion-tecnica.md`: ruta «Salir de la app», eliminado `HandAnchoredPanel`/`MsgProgress.uxml`/`OnEndPanelShown`, añadidos `OnInGameOptionsToggled`, `OnReturnToMenuRequested`, 3er disparador y `LevelStarting`.
- `08-catalogo-clases.md`: eliminado `HandAnchoredPanel` y `ShowProgress`, actualizados `OptionsController`, `InGameOptionsOpener`, `MainMenuController`, `EndSessionController`, `UIGameListener`, `UIMessagesController`, `PlayerFacingMessagePanel`, `TutorialPanelController`, `SessionMetricsTracker`, `GameNarrationController` y `NarrationReproductor`; añadidos `InGameOptionsSetup` e `InGameOptionsAndFlowTests`; corregida tabla de pruebas (6 archivos, métodos y casos) y calco «autoriza».
- `09-modelo-datos.md`: reemplazadas las 2 rayas `—` en tabla por `Ninguna`.
- `10-interaccion-xr.md`: eliminada sección obsoleta de `HandAnchoredPanel`, añadida sección de posición fija + pausa cooperativa, 3 disparadores, `InGameOptionsSetup`, `LevelStarting` y manifiesto `HIGH`.
- `11-ui-toolkit.md`: corregidas medidas reales de `Main.unity` (`0,42` -> `1,13 m`, `PanelSeverity` `1,02 m`, `TutorialMessagePanel` `0,62 m`) y calco «autoriza».
- `12-narracion.md`: añadidos `SetPaused`/`IsPaused`, colas en cierre de nivel/sesión, `OnDiagnosisAttemptEvaluated`, `OnInGameOptionsToggled` y `OnReturnToMenuRequested`.
- `14-mantenimiento.md`: resueltos los 2 `NO VERIFICADO` verificables (`BuildSelector` dinámico; `msgLevel1..4` fijos en UXML).
- `15-pruebas.md`: añadido `InGameOptionsAndFlowTests`, conteo exacto de métodos y casos en los 6 archivos y corregido «lógica probable».
- `17-depuracion.md`: eliminados `[HandAnchoredPanel]` y su trampa obsoleta; actualizada limitación a pausa cooperativa + «Salir de la app».
- `18-anexo-archivos.md`: eliminado `HandAnchoredPanel.cs`, corregido `UIMessagesController` y añadidos `InGameOptionsSetup.cs` e `InGameOptionsAndFlowTests.cs`.
- `10–19`: normalizadas las citas de inicio de oración a `La @tab:` / `La @fig:` igual que caps. `01–09`.

### RiceBack — Manual de Usuario (`C:\Users\VILL\Desktop\DjangoBack\docs\_local\manuales\src\usuario\`)
- `07-monitoreo.md`: añadidas las 5 citas faltantes (`tab:u07-indicadores-partes`, `tab:u07-enfermas-partes`, `tab:u07-sanas-partes`, `tab:u07-sin-trazado-partes`, `tab:u07-menu-partes`).
- Redactados completos los **11 capítulos faltantes** con todas las capturas anotadas de `assets/capturas/manifest.json` y sus tablas de partes: `03-mapa-navegacion.md`, `04-resumen-general.md`, `05-filtros.md`, `06-finca.md`, `08-muestra.md`, `09-deteccion.md`, `10-seleccion-descargas.md`, `11-administracion.md`, `12-problemas-frecuentes.md`, `90-anexo-a-glosario.md` y `91-anexo-b-referencia-rapida.md`.
- Validado con `verificar.py`: **0 errores, 0 avisos** (14 capítulos, 78 figuras, 84 tablas).
- Compilado `out/Manual_de_Usuario_RiceBack.docx`.

### RiceBack — Manual Técnico (`C:\Users\VILL\Desktop\DjangoBack\docs\_local\manuales\src\tecnico\`)
- `08-api.md`: añadido formato `MPO` junto a JPEG y PNG para coincidir con `09-logica-negocio.md` y `apps/common/validators.py:34`.
- Recompilado `out/Manual_Tecnico_RiceBack.docx`.

---

## Próximos pasos recomendados (para continuar aquí o en otro chat)

1. **Últimas 2 capturas de Rice XR:** `11-opciones.png` (en el Editor/Simulador se abre en partida con la tecla `O` sin hoja agarrada) y `12-gesto-opciones.png` (gesto de palma izquierda); luego correr `node build.js usuario`.
2. **Limpieza previa a entrega:** decidir si se retiran o actualizan los archivos viejos `docs/MANUAL_*.md` en la raíz de ambos repositorios para evitar confusión con los `.docx` finales.
3. **Opcional (aligeramiento profundo):** si se desea acortar aún más `08-catalogo-clases.md` de Rice XR (47,6 KB), se pueden consolidar sus 12 diagramas de clases pequeños en 4–5 diagramas por subsistema.


---

## Anotación visual de capturas de Rice XR (estilo RiceBack)

- **Respaldo crudo no destructivo:** las 23 capturas reales integradas se respaldaron en `docs/_local/manuales/capturas_raw/` antes de anotar.
- **Herramienta reproducible:**
  - `docs/_local/manuales/herramientas/anotar.py`: porta el estilo visual de RiceBack (`#E00000`, círculos numerados con borde blanco y texto blanco en negrita), con reescalado Lanczos previo para que los trazos y números se vean nítidos al insertarse en Word.
  - `docs/_local/manuales/herramientas/anotaciones.json`: especificación de cajas y posiciones de círculos en píxeles de la captura cruda.
- **Capturas procesadas:** 22/22 capturas anotadas y verificadas visualmente en `docs/images/` (`01`, `02`, `03`, `05`, `06`, `07`, `09`, `10`, `11`, `12`, `13`, `14`, `15`, `16`, `17`, `18`, `19`, `20`, `21`, `22`, `24`, `25`). Se dejó `23-feedback-incorrecto.png` sin recuadros rojos por contraste sobre fondo rojo oscuro; no se modificaron las 3 ilustraciones/escalas propias (`04`, `08a`, `08b`). **0 placeholders restantes en todo el manual.**
- **Leyendas y tablas numeradas:** actualizados los capítulos `06` a `13` de `src/usuario/` con tablas `N.º | Elemento | ...` para figuras de 3 o más zonas y referencias `(1)` / `(2)` en prosa para figuras de 2 zonas.
- **Compilación y verificación:** `node build.js all` ejecutado con éxito (`Manual_de_Usuario_RiceXR.docx` y `Manual_Tecnico_RiceXR.docx`); 31 figuras y 27 tablas verificadas sin referencias rotas ni imágenes faltantes.


---

## Commit en Rice XR y portada institucional en los 4 manuales

- **Commit en `ricexr`:** `ebcd5ed` (`fix(tutorial): mantener visible el marcador de pista al soltar y agarrar otra hoja`) sobre `Leaf.cs`, `TutorialPanelController.cs` e `InGameOptionsAndFlowTests.cs`. `Assets/Scenes/Main.unity` se dejó fuera del commit por contener ruido de layout en `MainMenuUI` y un cambio de `MenuButton._controller` hacia `SyntheticControllerInHand`.
- **Portada y encabezados actualizados** en ambos `lib/docbuilder.js` y en los 4 `_meta.json`:
  - Composición académica clásica centrada de 1 sola página (estilo NTC 1486 / Unillanos, sin cajas sombreadas ni tablas en portada): logotipo oficial de la Universidad de los Llanos arriba (`assets/logo-unillanos.png`), protagonismo visual en 38 pt para `RICE XR` / `RICEBACK`, tipo de manual en 22 pt, separador editorial fino, subtítulo, referencia sobria al proyecto de grado completo, autores (`Daniel Felipe Villegas Reyes` y `Miguel Angel Traslaviña Rodriguez`), director (`Néstor Eduardo Suat Rojas`), codirectora (`Lauren Genith Isaza Domínguez`) y pie institucional (`Universidad de los Llanos` / `Ingeniería de Sistemas` / `Versión 1.0 · Noviembre de 2026`).
  - Encabezado corrido de páginas internas con el logotipo discreto de Unillanos a la izquierda y `Rice XR | Manual ...` o `RiceBack | Manual ...` alineado a la derecha con tabulación (sin tabla).
- **Compilación y verificación visual:**
  - `Manual_de_Usuario_RiceXR.docx`, `Manual_Tecnico_RiceXR.docx`, `Manual_de_Usuario_RiceBack.docx` y `Manual_Tecnico_RiceBack.docx`: los 4 compilados con éxito (`0` errores) y portada + página 2 verificadas visualmente mediante renderizado con LibreOffice + PyMuPDF.

---

## Sincronización con commits `3a73076` y `fb4287e` (unificación poke y rayo + FIX-03)

- **Alcance verificado en código (`HEAD fb4287e`):**
  - `3a73076` (`fix(levels): excluir hojas sanas de los niveles y corregir ortografia en UI y escena`): `Mixto.prefab` sin hojas sanas, `Pyricularia.asset`/`Rynchosporium.asset` sin mención al 0, `IntroPanel.uxml` («Rhynchosporium oryzae», tildes), `MsgTutorialStart.uxml` («aprenderás») y `EndSessionController.cs` («Anónimo»).
  - `fb4287e` (`feat(xr): unificar interaccion poke y rayo con feedback visual en UI y planos`):
    - `MainMenuUI.prefab` y `Options.prefab`: `PokeInteractable` + `PokeFrontSideFilter` junto a `RayInteractable`.
    - `Main.unity` (`SessionIntroController`, `LevelIntroController`, `DiseaseIntroController`): `RayInteractable` junto a `PokeInteractable` en los tres botones de UI Toolkit (`Continuar` / `CONTINUAR`); los controladores habilitan/deshabilitan ambos.
    - `PokeButtonFeedback.cs` y `RiceXRUI.uss`: estados `poke-hover` (escala por acercamiento hacia `0,94`), `ray-hover` (`1,04`, borde `0,85`) y `poke-pressed` (`0,9`).
    - `PlanePrefab.prefab`, `WaveBorderController.cs` (`LoadingWaveController`), `RiceXRUI.uss` y `PutHandOnPlane.uxml`: soporte combinado de poke y rayo con hold de carga (3 s en prefab / 5 s en código), contadores `_activeHovers`/`_activeSelections`, clases `quest-wave-root--hover` / `quest-wave-root--selecting`, cartel «Toca o apunta y mantén para seleccionar» y `.SetLink(gameObject, LinkBehaviour.KillOnDisable)` en los cinco tweens (**`FIX-03` resuelto**).
    - `BaseLeafDeasease.prefab`: sin `RayInteractable` (solo grab directo).
- **Capítulos actualizados:**
  - `src/usuario/`: `04-interaccion.md`, `05-partida.md`, `06-menu-principal.md`, `08-elegir-superficie.md`, `10-diagnostico.md`, `14-fin-nivel-sesion.md`, `16-problemas.md`, `17-glosario.md`.
  - `src/tecnico/`: `06-estados-y-flujos.md`, `07-navegacion-tecnica.md`, `08-catalogo-clases.md`, `10-interaccion-xr.md`, `11-ui-toolkit.md`, `14-mantenimiento.md`, `17-depuracion.md`, `18-anexo-archivos.md`, `19-anexo-glosario.md`.
- **Auditorías actualizadas:** `BACKLOG_FIXES_CODIGO.md` (`FIX-03` resuelto), `AUDITORIA_MANUALES_2026-12.md` (notas post-`fb4287e` en `US-01`, `US-11` y `T-29`, `CM-03` cerrado, nota de «Anónimo» y capturas a refrescar).
- **Salidas generadas:** `corregidos/Manual_de_Usuario_RiceXR_v2.docx` (sin sobrescribir `Manual_de_Usuario_RiceXR.docx`) y `corregidos/Manual_Tecnico_RiceXR.docx`.
- **Actualización visual posterior (Manual de Usuario `v3`):** añadidas en `src/usuario/04-interaccion.md` las figuras anotadas `34-mandos-quest.png` (controles visibles de Meta Quest 3: menú `☰`, agarre lateral y Meta `∞`, con tabla `tab:u04-mandos-partes` y aclaración de ubicación del gatillo trasero) y `35-gesto-rayo-pasos.png` (interacción con rayo en dos pasos: apuntar y confirmar con pinza). Compilado como `corregidos/Manual_de_Usuario_RiceXR_v3.docx` sin sobrescribir `v1` ni `v2`.
- **Fase DG cerrada (21-dic):** revisión contra `fb4287e` y restos corregidos en `05`, `06`, `07` y `08` de `src/tecnico/` y en `lib/mermaid.js` (detalle en §3.4 de la auditoría). Siguiente fase: `OR-*`, empezando por la estructura de `OR-05`.
- **Pendiente para próximas sesiones:**
  - Fases técnicas de estilo y formato del build (`ES-*`, `FB-*` en `AUDITORIA_MANUALES_2026-12.md`).
  - Refresco opcional de capturas: `02-plano-azul.png`, `26-plano-azul-sesion-real.png` (texto nuevo en `PutHandOnPlane.uxml` y hover/selección), `18-panel-niveles.png` (ortografía corregida en `IntroPanel.uxml`) y `21-enfermedad-avance.png` (`severityBody`).
  - Pruebas físicas en Meta Quest de poke/rayo en botones, hold de carga por rayo en planos azules y exclusión de rayo en hojas.

---

## Fase OR cerrada: organización del manual técnico de Rice XR (21-dic, contra `fb4287e`)

- **Estructura:** de 17 capítulos y 3 anexos a 11 y 3. Fuentes renombradas en `src/tecnico/` (`03b`, `05b`, `06a` a `06d` y `10b` son continuaciones de capítulo; los anexos son `90`, `91` y `92`). Respaldo en `_respaldo/tecnico_antes_OR/`.
- **Contenido:** una sola explicación por regla (OR-01) y referencias `@sec` en lugar de números escritos a mano. Tabla retirada: `t08-pruebas` (duplicada de `t15-tests`).
- **Correcciones con evidencia en código:**
  - El atajo C no permite «recorrer el flujo completo sin visor»: exige una hoja agarrada (`DiseaseSelectionSystem.cs:604-609`).
  - La lista de clases con `KillOnDestroy` omitía `PlantDiseasePanelController` (`PlantDiseasePanelController.cs:291`); `BurnLeafRenderer.cs:67` usa `SetLink(gameObject)` sin comportamiento explícito.
- **Comprobaciones:** 37 figuras (23 Mermaid, mínimo 8,0 pt) y 64 de las 65 tablas; ninguna referencia sin resolver en el Word; CRLF conservado; revisión visual del índice y de las páginas donde se unieron capítulos (133 páginas).
- **Backlog:** `BACKLOG_FIXES_CODIGO.md` cita la numeración nueva, sin páginas.
- **Siguiente fase:** `ES-*` (cerrada, ver abajo) y `FB-*`.

---

## Fase ES cerrada: estilo del manual técnico de Rice XR (21-dic, contra `fb4287e`)

- **Alcance:** ES-01 a ES-05 en los 20 archivos de `src/tecnico/`. No cambian títulos, orden, identificadores, bloques de código ni diagramas. Respaldo en `_respaldo/tecnico_antes_ES/`.
- **Rótulos:** solo cambian dos, por vocabulario: `t05-adr` («… y consecuencias») y `t13-menus` («… de las herramientas de contenido»).
- **Comprobaciones:** 37 figuras (23 Mermaid, mínimo 8,0 pt), 64 tablas y 51 `#sec`, iguales a la línea base; toda figura y tabla se cita antes de aparecer; ninguna referencia sin resolver en el Word; CRLF conservado; diff completo revisado contra el respaldo; 133 páginas revisadas visualmente.
- **Única ausencia respecto al respaldo:** una de las dos menciones seguidas a `Assets/Tests/EditMode/` en el Anexo A, al fusionar las frases.
- **Corrección de contenido (aprobada por el usuario):** la tabla `t11-uss` decía que en USS «No hay `transition-*`», pero la API de Unity 6000.4.0f1 instalada expone `IStyle.transitionProperty`. Ahora dice que USS no admite `@keyframes` y que el proyecto no usa `transition-*`: ningún `.uss`, `.uxml` ni `.cs` de `Assets/RiceXR` lo declara.
- **Siguiente fase:** `FB-*`.

---

## Fase FB cerrada: formato del build de los manuales de Rice XR (21-dic, contra `fb4287e`)

- **FB-01:** los avisos admiten listas con viñetas y numeradas, con un nivel de anidación y párrafos antes y después. `parseCallout` (`lib/parser.js`) produce bloques en `content` en lugar de `paragraphs`; `tokensOf` y `calloutParagraphs` (`lib/docbuilder.js`) los recorren, de modo que una referencia desconocida dentro de la lista también detiene la compilación.
- **FB-02:** Importante = reglas que deben cumplirse; Advertencia = comportamientos o carencias que provocan fallos o impiden publicar. Uso actual en el técnico: Nota 11, Importante 9, Advertencia 4.
- **FB-03:** versión 1.0 y «Diciembre de 2026» en los dos manuales; un archivo vigente por manual, sin sufijo. Esquema en `README.md`.
- **Respaldo:** `_respaldo/antes_FB/` (fuentes, `lib/`, `build.js`, `README.md` y las salidas sin sufijo que había en `out/` y `corregidos/`).
- **Comprobaciones:** `word/document.xml` contra la línea base: en el técnico cambian la nota de «Principios», la fila «Llamadas», el aviso retipado y la fecha; en el de usuario, solo la fecha. Marcadores, ids, 37 figuras (23 Mermaid, mínimo 8,0 pt) y 64 tablas iguales; ninguna referencia sin resolver; 133 y 55 páginas revisadas en LibreOffice.
- **Sin comprobar:** el resultado en Word, que no está instalado en el equipo.
- **Finales de línea:** CRLF en los `.md` del técnico, `18-anexo-enfermedades.md` y `build.js`; LF en el resto. `grep` de Git Bash no los distingue: comprobarlos por bytes.
- **Observación sin corregir:** LibreOffice puede cortar la línea justo donde cambia el formato (referencia, código, enlace o negrita) y dejar el signo siguiente solo: 28 casos en el técnico y 2 en el de usuario. El mismo síntoma está reportado en el error 126635 de LibreOffice, abierto. Un carácter de unión U+2060 no lo evita.
- **Archivos con sufijo:** los seis `.docx` `_v2` a `_v4` de `out/` y `corregidos/` están en `_respaldo/con_sufijo/`, por decisión del usuario.

---

## Fase DF cerrada: símbolos y claridad de los diagramas de flujo de Rice XR (23-dic)

- **Símbolos:** toda decisión va en rombo (ISO 5807), con sus salidas rotuladas; inicio, fin y resultados, en óvalo. Las máquinas de estado usan UML. Convención en `README.md`.
- **Figuras rehechas:** `u05-mapa`, `u05-ciclo`, `t06-estados-inicio`, `t06-estados-nivel`, `t07-navegacion`, `t10-opener` y `t12-flujo`. **Nueva:** `u05-opciones`, separada de `u05-ciclo`.
- **Contenido comprobado contra** `GameFlowController.cs`, `InGameOptionsOpener.cs`, `GameNarrationController.cs`, `UIGameListener.cs` y `SurfaceGroundController.cs`. `t06-estados-nivel` muestra ahora el paso de `LevelIntro` a `LevelStarting`.
- **Tamaño:** `minNodeWidth` por diagrama; sin él, Mermaid 12 reserva 120 px por etiqueta y los rombos no caben a 8 pt.
- **Comprobaciones:** 26 figuras Mermaid a 8,0 pt o más, ninguna referencia sin resolver, 55 y 133 páginas. Respaldo en `_respaldo/antes_DF/`.

---

## Figuras de mandos y rayo del manual de usuario (24-dic)

- **`fig:u04-rayo`:** cada paso lleva una ampliación de las yemas y un rótulo («Dedos separados» / «Dedos juntos»). La genera `herramientas/componer_rayo.py` a partir de `35a` y `35b`; ya no está en `anotaciones.json`.
- **`fig:u04-mandos`:** imagen nueva con vista lateral, sin el título superior. El gatillo es el número 4 de la figura y de `tab:u04-mandos-partes`. Original en `capturas_raw/34-mandos-quest_original.jpg`.
- **`anotar.py`:** cada caja admite `n` para repetir el número de un control en dos vistas.
- **Comprobaciones:** 55 páginas, 38 dibujos, 30 tablas y ninguna referencia sin resolver. Respaldo en `_respaldo/antes_MG/`.

---

## Fase AC cerrada: aclaraciones que el lector no pidió (27-dic)

- **Alcance:** los 55 hallazgos del reporte del 26-dic (6 del manual de usuario y 49 del técnico) y sus 10 casos dudosos, con el criterio delegado por el usuario. Se suma uno no reportado: el salto de línea del título final en `14-fin-nivel-sesion.md`, resto de US-13.
- **Origen:** resultados de esta auditoría (T-20, T-25, T-26, NV-05, US-13 y otros) habían quedado escritos como texto del manual. El criterio para que no vuelva a pasar está en `README.md`, «Criterio de contenido».
- **Correcciones con evidencia en el proyecto:**
  - `SpawnLeavesBase.prefab` no es huérfano: los cuatro niveles activos son variantes suyas y `DiseaseModelMigration.cs:268` lo usa. Corregido en `03b-estructura.md`, `11-depuracion.md` y FIX-09. Los huérfanos son los dos prefabs `OLD*`.
  - `JsonUtility` no escribe los flotantes en notación compacta: un `sessions.json` generado en el editor guarda `98.4000015258789`. Corregido en `06d-persistencia.md`.
  - La lista de referencias por ruta sin `guid` de `03b-estructura.md` ahora es completa y está agrupada por archivo de destino (15 referencias en 14 archivos, hacia 5).
  - `SetLink(gameObject)` equivale a `KillOnDestroy` (`DOTween.XML`): `BurnLeafRenderer` entra en esa lista de `06b-ui-toolkit.md`.
  - Los 10 paneles de presentación tienen audio asignado: se quita la limitación de `16-problemas.md`.
- **Dudosos que se conservan:** la fila «Manual Técnico» del alcance y «versión de pruebas» (usuario); la fila de documentación de terceros y «Valores de escena frente a código» (técnico).
- **Títulos que cambian, con la misma numeración:** 6.3.4 «Narrar desde otro sistema», 7.1 «Modelo de datos» y 10.2.1 «Configuración de compilación». También el rótulo de `t01-convenciones`.
- **Backlog:** `BACKLOG_FIXES_CODIGO.md` ya no remite a los ítems retirados de §11.3.
- **Comprobaciones:** mismos ids, 26 diagramas Mermaid a 8,0 pt o más, 38 dibujos por manual y 30 y 64 tablas; ninguna referencia sin resolver; párrafos cambiados revisados uno por uno contra el respaldo; 55 y 133 páginas, 21 revisadas visualmente en LibreOffice; finales de línea conservados. Respaldo en `_respaldo/antes_AC/`.
- **Sin comprobar:** el resultado en Word, que no está instalado en el equipo.

---

## Comentarios del manual de usuario (29-dic)

- **Alcance:** los 14 comentarios de Word de la copia de `out/`. Detalle y pendientes en `odd/tasks/manual-usuario-comentarios-29dic.md`.
- **Capturas:** `13` y `25` son nuevas; `21` se inserta sin anotar y ya no está en `anotaciones.json`.
- **Comprobaciones:** 54 páginas, ninguna referencia sin resolver. Respaldo en `_respaldo/antes_CU/`, con el Word comentado.

---

## Fase VR cerrada: veracidad del manual técnico contra el código (29-dic, contra `fb4287e`)

- **Origen:** contraste de los 20 archivos de `src/tecnico` con C#, `Main.unity`, prefabs, UXML/USS, `ProjectSettings`, el SDK de Meta y los FBX. Los comentarios del código y los `.md` no contaron como evidencia.
- **Correcciones:** 17 afirmaciones falsas o engañosas y las imprecisiones menores, en 16 archivos. Detalle en `odd/tasks/manual-tecnico-veracidad.md`.
- **Afirmaciones que venían de comentarios o de `AGENTS.md`:** «`FlowState` se serializa en la escena», «el selector sigue la hoja» y el origen de la regla de `oncePerLevel`. `AGENTS.md` las conserva.
- **Descartado tras comprobarlo:** `burnDuration = 4` en 12 prefabs v2 de Pyricularia apunta al componente `Leaf`, que no tiene ese campo: el quemado dura 1,5 s. `EndSessionUI.prefab` sí admite toque, porque `FlatUnityCanvas` incluye un `PokeInteractable`.
- **Defectos de código:** FIX-11, FIX-12 y FIX-13 en `BACKLOG_FIXES_CODIGO.md`.
- **Manual de usuario:** sin cambios. `02-requisitos.md:19`, `03-instalacion.md:22`, `08-elegir-superficie.md:15` y `16-problemas.md:13` dependen de FIX-11.
- **Comprobaciones:** títulos, ids y bloques de código iguales al respaldo; 38 dibujos y 64 tablas; ninguna referencia sin resolver; 135 páginas; figuras 4, 8 y 11 rehechas a 8,0 pt o más; páginas cambiadas revisadas en LibreOffice.
- **Publicación:** `corregidos/` primero; `out/`, con la fase HR.
- **Sin comprobar:** el resultado en Word y el comportamiento en el visor. Que `DOVirtual.DelayedCall` falle en Android con IL2CPP solo lo respaldan comentarios del código.
- **Respaldo:** `_respaldo/antes_VR/`.

---

## Fase HR cerrada: habitación real en el visor y cartel al jugador (29-dic, `089b7da`)

- **Código:** FIX-11. En Android, MRUK usa solo la habitación escaneada; en el editor y en PC conserva las habitaciones de ejemplo. Sin habitación aparece el cartel «No encontramos tu habitación».
- **Manual de usuario:** sección nueva en `08-elegir-superficie.md` con la figura `38-cartel-sin-habitacion.png`, dos filas en `16-problemas.md` y el aviso de `02-requisitos.md`. `03-instalacion.md` no cambia.
- **Manual técnico:** §3.7, §4.2, §4.3, §5.2, §5.8, §5.9, §6.1 a §6.3, §10.1, §10.2.6, §11.3 y anexo A (fichas A.4.12 y A.4.13). El bus pasa a 27 eventos.
- **Captura:** generada en el editor a partir de `Main.unity`; no es del visor.
- **Comprobaciones:** en `Main.unity`, con habitación de ejemplo hay 7 planos y ningún cartel; con el origen `Device` y sin habitación aparece el cartel y no hay planos; si la habitación llega después, se generan los planos y el cartel se retira. EditMode: 55 de 59 en verde; las 4 que fallan (`AnclajeCorporal…`, `DiagnosticoReal…`, `OptionsController_CambiaBoton…` y `OptionsInGame_RegresarAlMenu…`) fallan igual sin el cambio.
- **Documentos:** 135 y 53 páginas; ninguna referencia sin resolver. `out/` y `corregidos/` idénticos.
- **Sin comprobar:** el recorrido en el Quest negando el permiso y el resultado en Word.
- **Respaldo:** `_respaldo/antes_HR/`.
