# Documentación — Rice XR

Punto de entrada a la documentación del proyecto. Cada documento responde a una pregunta distinta; esta página dice cuál leer y cuándo actualizarlo.

## Documentos

| Documento | Para quién | Qué responde | Cuándo actualizarlo |
|---|---|---|---|
| [MANUAL_DE_USUARIO.md](MANUAL_DE_USUARIO.md) | Jugadores, formadores y testers | Cómo se usa la experiencia de principio a fin | Al cambiar menús, flujo de juego, controles o textos de UI |
| [MANUAL_TECNICO.md](MANUAL_TECNICO.md) | Mantenedores y desarrolladores Unity | Arquitectura, escena, niveles, datos, persistencia y build | Al cambiar escena, prefabs, scripts o configuración del proyecto |
| [OPTIONS.md](OPTIONS.md) | Quien toque el panel de opciones | Ajustes persistentes y contexto in-game | Al cambiar `GameOptions`, `OptionsController` o `OptionsContext` |
| [AGENTS.md](../AGENTS.md) | Agentes de IA y desarrolladores nuevos | Convenciones, arquitectura y trampas del proyecto | Al cambiar convenciones o reglas de trabajo |
| [ENFERMEDADES.md](../ENFERMEDADES.md) | Autores de contenido | Modelo de datos y pipeline de hojas y enfermedades | Al cambiar `DiseaseDefinition`, `RiceXRMigration` o severidades |
| [REESTRUCTURA.md](../REESTRUCTURA.md) | Quien mueva assets | Mapa de carpetas y referencias que no viajan por GUID | Al mover carpetas o assets |
| [NARRACION_PISTAS_FALTANTES.md](../NARRACION_PISTAS_FALTANTES.md) | Quien toque narración | Huecos y clips de audio pendientes | Al agregar o cablear audio |

## Rutas de lectura

**Voy a usar la experiencia o probarla.** Lee [MANUAL_DE_USUARIO.md](MANUAL_DE_USUARIO.md) completo la primera vez. Después, usa la sección de solución de problemas y las limitaciones verificadas.

**Soy desarrollador nuevo en el proyecto.** Empieza por [AGENTS.md](../AGENTS.md) para las convenciones, sigue con [MANUAL_TECNICO.md](MANUAL_TECNICO.md) para la escena y el flujo, y termina por [REESTRUCTURA.md](../REESTRUCTURA.md) para el mapa de carpetas.

**Voy a agregar hojas o enfermedades.** Lee [ENFERMEDADES.md](../ENFERMEDADES.md) y la sección de pipeline de contenido de [MANUAL_TECNICO.md](MANUAL_TECNICO.md). Después revisa la configuración de niveles en `SceneInteractionManager`.

## Convenciones de esta documentación

- **Idioma:** español, registro profesional neutro.
- **Etiquetas de evidencia.** `Comportamiento verificado` significa leído en el código o en el árbol serializado actual. `Hecho serializado` significa que el valor está en el YAML pero su intención de diseño no está confirmada. `Requisito previo` y `recomendación general` señalan condiciones externas a la aplicación, no comportamiento de la app.
- **El árbol actual manda.** Cuando un documento difiere de otro, vale lo que dice el código y la escena. `MANUAL_TECNICO.md` marca las discrepancias conocidas de forma explícita.
- **Figuras.** Viven en `docs/images/` con nombres `NN-slug.png`. Un marcador de posición se reemplaza sobrescribiendo ese mismo archivo; no se edita el Markdown.
- **Sin duplicar.** Cuando un tema ya está desarrollado en otro documento, aquí se enlaza en lugar de repetirlo.

## Versionado

- `docs/` se versiona en Git.
- `docs/_local/` está ignorado a propósito: guarda borradores, guiones de captura y material de trabajo que no debe publicarse.
- Los documentos de raíz (`AGENTS.md`, `ENFERMEDADES.md`, `REESTRUCTURA.md`, `NARRACION_PISTAS_FALTANTES.md`) se enlazan desde aquí y se versionan junto al resto.

## Estado de verificación

Los manuales se verificaron contra el árbol de trabajo el **2026-10-22**, sobre `HEAD 7dc740b` (rama `ReformDiseaseSelectionSystem`). `Assets/Scenes/Main.unity` tenía cambios locales sin commitear en ese momento, así que los valores de escena describen el árbol de trabajo y no exactamente ese commit.

Pendientes de captura: `01-menu-principal`, `02-plano-azul`, `03-terreno-isla`, `05-mensaje-tutorial`, `09-ficha-consulta`, `10-feedback-acierto`, `11-opciones`, `12-gesto-opciones`, `13-panel-fin-sesion` y `14-leaderboard`. Ya usan material real del proyecto: `04-agarre-pinza`, `06-diagnostico-enfermedad`, `07-diagnostico-severidad`, `08a-escala-pyricularia` y `08b-escala-rinchosporium`. Cada archivo pendiente muestra literalmente `PENDIENTE DE CAPTURA` hasta que se reemplace.
