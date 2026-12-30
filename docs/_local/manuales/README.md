# Generador de manuales Markdown a Word

Convierte los Markdown de `src/<manual>/` en un `.docx` con portada, tabla de contenido, índices de figuras y tablas, numeración automática y referencias cruzadas.

## Comandos

```
node build.js usuario    -> out/Manual_de_Usuario_RiceXR.docx   (src/usuario/*.md)
node build.js tecnico    -> out/Manual_Tecnico_RiceXR.docx      (src/tecnico/*.md)
node build.js all        -> ambos (omite el manual cuya carpeta no tenga .md)
node build.js _muestra   -> out/Muestra_RiceXR.docx             (documento de prueba con todas las funciones)
node build.js usuario --sin-paginas   -> no calcula números de página (más rápido)
```

Los `.md` se procesan ordenados por nombre de archivo (`01-...`, `02-...`). Cada carpeta necesita un `_meta.json`:

```json
{
  "titulo": "Manual de Usuario Rice XR",
  "subtitulo": "Guía de uso",
  "version": "1.0",
  "fecha": "Diciembre de 2026",
  "autores": ["Nombre Apellido"],
  "institucion": "Opcional",
  "pagina": "carta"
}
```

`pagina` es `carta` (por defecto) o `a4`. Márgenes de 2,5 cm.

## Versión, fecha y nombres de archivo

- `version` y `fecha` de `_meta.json` forman la última línea de la portada: «Versión 1.0 · Diciembre de 2026». `fecha` lleva el mes y el año del manual.
- Los dos manuales están en la versión 1.0. La versión solo sube después de una entrega; las compilaciones internas la conservan.
- Hay un solo archivo vigente por manual, sin sufijo: `Manual_Tecnico_RiceXR.docx` y `Manual_de_Usuario_RiceXR.docx`. No se usan sufijos como `_v2` para distinguir compilaciones; las copias anteriores van a `_respaldo/`.
- La versión de la aplicación (`bundleVersion` en `ProjectSettings/ProjectSettings.asset`) es independiente de la del manual.

## Criterio de contenido

Los manuales describen el sistema a quien los abre por primera vez. No llevan:

- ausencias que el lector no echaría en falta («no hay X», «no se usa Y»);
- resultados de comprobaciones ni recuentos que caducan («verificado en el código», «hay 15 referencias»);
- tareas pendientes ni comentarios de revisión de código: van en `BACKLOG_FIXES_CODIGO.md` o en la auditoría;
- historia del proyecto o del manual, ni justificaciones de cómo está hecho.

Un «no» se queda si describe un comportamiento, evita un error, marca un límite real o explica una figura. Lo que el lector necesita se dice en positivo.

## Convenciones de Markdown

| Elemento | Sintaxis |
|---|---|
| Encabezados | `#` capítulo (siempre en página nueva), `##`, `###`, `####`. Se numeran solos: 1., 1.1, 1.1.1 |
| Énfasis | `**negrita**`, `*cursiva*`, `` `código en línea` ``, `[texto](https://url)` |
| Listas | `- item` o `1. item`; un nivel de anidación con 2 o más espacios de sangría. Cada lista numerada reinicia en 1 |
| Código | Bloque con tres comillas invertidas (Consolas 9 pt, fondo gris) |
| Llamadas | `> **Nota:** ...`, `> **Importante:** ...`, `> **Consejo:** ...` (también Advertencia y Aviso). Admiten párrafos separados por una línea `>` y listas (`> - item`, `> 1. item`, un nivel de anidación) |
| Tablas | Tabla con tuberías `\|a\|b\|` y fila `\|---\|---\|`; `:---:` centra y `---:` alinea a la derecha |
| Anexo | Un `#` cuyo título empieza por `Anexo X` no recibe número de capítulo; sus subsecciones se numeran `X.1`, `X.1.1` |
| Rótulo de tabla | Línea `Tabla: Texto {#tab:id}` justo antes de la tabla |
| Figura | `![Rótulo](../ruta/img.png){#fig:id width=14}`; ruta relativa al `.md`, ancho en cm opcional (PNG o JPG) |
| Mermaid | Bloque de código con lenguaje `mermaid` y atributos `{#fig:id caption="Texto"}` |
| Referencia cruzada | `@fig:id` y `@tab:id` se convierten en "Figura N" / "Tabla N" |
| Comentarios | `<!-- texto -->` se ignora |

Notas:

- La numeración de figuras y tablas es global por documento y sigue el orden de aparición.
- En un aviso, la lista termina en una línea `>` vacía; sin ella, el texto siguiente continúa el último elemento:

  ```markdown
  > **Nota:** Texto previo:
  > - Primer elemento.
  >   - Elemento anidado.
  >
  > Texto posterior.
  ```

- Una referencia a un id inexistente detiene la compilación e indica archivo, línea e id.
- Los diagramas Mermaid se renderizan con `npx mmdc` (escala 2, fondo blanco) y se guardan en `diagramas/_render/` con el hash del contenido; solo se vuelven a generar si cambia el código.
- Símbolos de los diagramas de flujo (ISO 5807):

  | Símbolo | Mermaid | Uso |
  |---|---|---|
  | Óvalo | `A(["texto"])` | Inicio, fin o resultado |
  | Rectángulo | `A["texto"]` | Proceso o pantalla |
  | Rombo | `A{"¿Pregunta?"}` | Decisión, con todas sus salidas rotuladas |
  | Círculo con letra | `A1(("A"))` | Conector: el recorrido sigue en el círculo con la misma letra |

  Las máquinas de estado usan UML: estados redondeados, rombo de elección sin texto y condiciones entre corchetes.
- Si un rombo no cabe, no se cambia por otra forma: se añade `%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 8}}}%%` al diagrama. Mermaid 12 reserva 120 px por etiqueta y el rombo los suma en ancho y en alto. `nodeSpacing` y `rankSpacing` no tienen efecto con el motor por defecto (ELK).
- Sin `width`, las imágenes se ajustan al ancho del texto y su alto se limita a 18 cm. Los diagramas Mermaid usan su tamaño natural, limitado al ancho del texto.

## Campos de Word e índices

El documento usa campos reales (TOC, SEQ, REF, PAGEREF, PAGE, NUMPAGES) y pide actualizarlos al abrir (`updateFields`); Word muestra un aviso y rellena índices y números al aceptar. Como LibreOffice y otros visores no regeneran los índices, las tres listas se entregan precargadas con sus entradas.

Números de página de los índices: tras generar el `.docx`, el script lo convierte a PDF con LibreOffice, localiza la página de cada título y rótulo con PyMuPDF y vuelve a generar el archivo con esos números. Son una aproximación calculada con el maquetado de LibreOffice; Word puede paginar distinto y los corrige al actualizar campos (F9 o el aviso al abrir). Si LibreOffice o Python con `pymupdf` no están disponibles, las entradas se precargan sin número de página (aviso en consola).

Los títulos llevan el número escrito en el propio texto (no numeración de lista de Word), por lo que el índice lo muestra en cualquier visor. El rótulo "Figura N" / "Tabla N" lleva el marcador solo sobre la etiqueta y el número, que es lo que referencia `REF`.

## Estructura

- `build.js`: punto de entrada.
- `lib/parser.js`, `lib/inline.js`: análisis de bloques y de formato en línea.
- `lib/docbuilder.js`: construcción del documento.
- `lib/mermaid.js`, `lib/imgsize.js`, `lib/paginas.py`: render de diagramas, lectura de dimensiones y cálculo de páginas.
