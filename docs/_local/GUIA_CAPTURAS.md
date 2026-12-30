# Guía de captura de figuras — Rice XR

> **Archivo local.** Vive en `docs/_local/`, que está ignorado en `.gitignore`. No se commitea.
> **Objetivo:** reemplazar los marcadores de posición de `docs/images/` por capturas reales.

## Regla única

Para completar una figura, **sobrescribe el archivo con el mismo nombre** en `docs/images/`. No se edita el Markdown de `MANUAL_DE_USUARIO.md` ni de `README.md`.

## Tabla maestra

| Archivo | Qué debe mostrar | Cómo obtenerla |
|---|---|---|
| `01-menu-principal.png` | Menú principal con título, clasificación, Opciones e Iniciar. Idealmente con el botón «(Omitir selección de planos)» visible. | Ruta A (casco) |
| `02-plano-azul.png` | Plano azul interactivo sobre una superficie real, con el texto de carga visible. | Ruta A (casco) |
| `03-terreno-isla.png` | Isla de terreno desplegada con hojas crecidas encima. | Ruta A (casco) |
| `04-agarre-pinza.png` | Mano en pinza pulgar-índice sobre una hoja, base apoyada en la mesa. | **Ya disponible** — copia de `Assets/RiceXR/UI/Images/HandHolding.png` |
| `05-mensaje-tutorial.png` | Mensaje del tutorial anclado frente al jugador, con título, cuerpo e icono. | Ruta B (editor) |
| `06-diagnostico-enfermedad.png` | Selector de enfermedad con las dos opciones. | **Ya disponible** — copia de `Logs/selector-enfermedades.png` |
| `07-diagnostico-severidad.png` | Selector de severidad con una opción marcada. | **Ya disponible** — copia de `Logs/selector-severidades.png` |
| `08a-escala-pyricularia.png` | Escala de severidad de Pyricularia, 1 a 9. | **Ya disponible** — copia de `Assets/RiceXR/UI/Images/Pyri/Severity_evolution_pyri.png` |
| `08b-escala-rinchosporium.png` | Escala de severidad de Rynchosporium, 1/3/5/7/9. | **Ya disponible** — copia de `Assets/RiceXR/UI/Images/Ryncho/Severity_evolution_rynch.png` |
| `09-ficha-consulta.png` | Ficha de consulta flotando junto a las hojas, con título, nombre científico e imágenes. | Ruta B (editor) |
| `10-feedback-acierto.png` | Mensaje de acierto con la hoja quemándose o ya quemada. | Ruta A (casco) |
| `11-opciones.png` | Panel de opciones in-game anclado a la mano, con «Volver al menú» visible. | Ruta B (editor) |
| `12-gesto-opciones.png` | Mano izquierda con palma hacia arriba y dedos abiertos. | Ruta A (casco) o material promocional |
| `13-panel-fin-sesion.png` | Panel de fin con métricas y campo de apodo. | Ruta B (editor) |
| `14-leaderboard.png` | Clasificación con varias entradas ordenadas por tiempo. | Ruta B (editor) |

## Ruta A — capturas desde el casco

Sirve para todo lo que depende de passthrough, entorno real o manos reales: `01`, `02`, `03`, `10` y `12`.

1. Activa **modo desarrollador** y **depuración USB** en el casco.
2. Localiza `adb`. No está en PATH. Rutas habituales:
   - `%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe`
   - La copia que instala **Meta Quest Developer Hub**.
3. Confirma que el casco aparece:

   ```text
   adb devices
   ```

4. Captura directa a archivo:

   ```text
   adb exec-out screencap -p > docs\images\02-plano-azul.png
   ```

5. Alternativa si `screencap` no sirve: captura integrada del casco (botón Meta) y luego:

   ```text
   adb pull /sdcard/Oculus/Screenshots
   ```

⚠️ **Verifica una sola captura antes de hacer las cinco.** Según firmware y modo de passthrough, `screencap` puede devolver el feed de cámara, un frame recortado o negro. Si no captura el passthrough correctamente, usa la captura integrada del casco.

**Reglas de encuadre:** 16:9, mínimo 1280 px de ancho, UI en español, sin menú del sistema ni notificaciones, sin datos personales, manos solo cuando el gesto sea el tema de la figura, iluminación consistente en toda la serie.

## Ruta B — capturas de paneles desde el editor

Sirve para paneles de UI Toolkit que no necesitan entorno real: `05-mensaje-tutorial`, `09-ficha-consulta`, `11-opciones`, `13-panel-fin-sesion` y `14-leaderboard`.

### Precedente que ya funciona en el proyecto

`Assets/RiceXR/Scripts/Editor/DiseaseModelVerification.cs` construye una escena de preview, una cámara ortográfica y una `RenderTexture` de 1024×1024, y escribe `Logs/selector-*.png` con `EncodeToPNG`. Es el patrón a copiar.

Para regenerar las dos capturas del selector (`06-diagnostico-enfermedad` y `07-diagnostico-severidad`), con el Editor cerrado:

```text
& "C:\Program Files\Unity\Hub\Editor\6000.4.0f1\Editor\Unity.exe" -batchmode -projectPath . -executeMethod DiseaseModelVerification.Run -quit
```

Después copia `Logs/selector-enfermedades.png` y `Logs/selector-severidades.png` sobre `06-diagnostico-enfermedad.png` y `07-diagnostico-severidad.png`.

### Script propuesto (no implementado)

Un `ManualScreenshots` en `Assets/RiceXR/Scripts/Editor/` con un `[MenuItem]` que:

1. Entre en Play mode y espere a que la escena esté estable.
2. Recorra los `UIDocument` objetivo (tutorial, ficha, opciones, fin de sesión, leaderboard).
3. Renderice cada panel a una `RenderTexture` del tamaño del quad.
4. Escriba `docs/images/NN-slug.png` con `EncodeToPNG`.

Notas técnicas:

- Para UI Toolkit lo fiable es renderizar el panel (`PanelSettings.targetTexture`, o el quad world-space visto por una cámara dedicada), **no** `Application.CaptureScreenshot`.
- `Application.CaptureScreenshot` solo captura la Game view y requiere que tenga el foco.
- Los paneles deben estar visibles y con el layout resuelto antes de capturar: espera al menos un frame tras mostrarlos.
- Este script **no existe todavía**; hay que implementarlo y probarlo en el Editor.

## Ruta C — herramientas que pueden manejar Unity

Ninguna captura passthrough del casco, así que la Ruta A sigue siendo obligatoria para las figuras de MR.

| Herramienta | Qué aporta |
|---|---|
| `akiojin/unity-mcp-server` | Capturas deterministas desde Game, Scene, Explorer y Window views |
| `AnkleBreaker-Studio/unity-mcp-server` | `unity_screenshot_editor_window`, más utilidades de editor |
| Coplay Unity MCP (ecosistema) | Patrón de herramienta de captura personalizada dentro del editor |
| `mcp-window-vision` | Captura de pantalla y lectura de `Editor.log` |

En esta sesión **no hay ningún MCP de Unity conectado**: `opencode.json` solo declara `blender`.

## Anotación

- Usa las flechas y manos de `Assets/RiceXR/UI/Images/` (`Arrow.svg`, `HandIcon.svg`) como superposición.
- Exporta a 1280×720 PNG.
- Coloca la anotación **fuera** de la zona que describe el pie de figura, para no tapar el elemento señalado.
- No añadas texto nuevo sobre la captura: el texto va en el pie.

## Checklist final

- [ ] Los 15 archivos existen en `docs/images/`.
- [ ] Ninguno sigue mostrando `PENDIENTE DE CAPTURA`.
- [ ] Todas las rutas `images/...` del manual resuelven.
- [ ] Los selectores se regeneraron contra el prefab actual.
- [ ] Sin HUD, notificaciones ni datos personales.
- [ ] Relación de aspecto y resolución consistentes en toda la serie.
- [ ] Iluminación y habitación consistentes entre capturas de casco.
