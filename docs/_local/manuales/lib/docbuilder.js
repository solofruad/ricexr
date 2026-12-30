'use strict';
/**
 * Construcción del documento Word a partir de los bloques analizados:
 * numeración global de figuras y tablas, referencias cruzadas, portada,
 * tablas de contenido precargadas y cuerpo.
 */
const fs = require('fs');
const path = require('path');
const D = require('docx');
const { plainText } = require('./inline');
const { imageInfo } = require('./imgsize');
const { renderMermaid } = require('./mermaid');

const {
  Document, Paragraph, TextRun, ImageRun, Table, TableRow, TableCell, Header, Footer, Bookmark,
  ExternalHyperlink, InternalHyperlink, ImportedXmlComponent, AlignmentType, HeadingLevel, LevelFormat,
  BorderStyle, WidthType, ShadingType, TableLayoutType, PageNumber, VerticalAlign,
  HorizontalPositionRelativeFrom, VerticalPositionRelativeFrom, TextWrappingType, TextWrappingSide,
} = D;

const GREEN = '1F5130';
const FONT = process.env.MANUAL_FONT || 'Calibri';
const BLACK_TEXT = process.env.MANUAL_BLACK_TEXT === '1';
const TEXT_ACCENT = BLACK_TEXT ? '000000' : GREEN;
const DXA_CM = 566.93;
const MAX_HEIGHT_CM = 18;
// Tamaño del código (en medios puntos) y ancho de su carácter (en DXA) en las tablas compactas.
const COMPACT_CODE = { size: 16, char: 88 };

const PAGES = {
  carta: { width: 12240, height: 15840 },
  a4: { width: 11906, height: 16838 },
};
const MARGIN = 1417;

const CALLOUTS = {
  nota: { color: '2E75B6', fill: 'EAF2FA' },
  importante: { color: 'C00000', fill: 'FBEAEA' },
  consejo: { color: '2E7D32', fill: 'EAF5EA' },
  advertencia: { color: 'C55A11', fill: 'FDF1E7' },
  aviso: { color: 'C55A11', fill: 'FDF1E7' },
  'nota-generica': { color: '7F7F7F', fill: 'F2F2F2' },
};

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const bmName = (prefix, id) => `${prefix}_${id}`.replace(/[^A-Za-z0-9_]/g, '_').slice(0, 38);

/** Recorre todos los fragmentos en línea de un bloque. */
function* tokensOf(b) {
  const walkItems = function* (items) {
    for (const it of items) {
      yield* it.tokens;
      if (it.children) yield* walkItems(it.children.items);
    }
  };
  if (b.tokens) yield* b.tokens;
  if (b.type === 'list') yield* walkItems(b.items);
  if (b.type === 'table') {
    for (const c of b.header) yield* c;
    for (const r of b.rows) for (const c of r) yield* c;
  }
  if (b.type === 'callout') {
    for (const c of b.content) {
      if (c.type === 'list') yield* walkItems(c.items);
      else yield* c.tokens;
    }
  }
}

/**
 * Primera pasada: numera encabezados, figuras y tablas y valida las referencias cruzadas.
 * @returns {Map<string,{no:number,bm:string,kind:string}>} Etiquetas por `kind:id`.
 */
function prepare(blocks) {
  const labels = new Map();
  const counters = { fig: 0, tab: 0 };
  const h = [0, 0, 0, 0];
  let auto = 0;
  let tocN = 0;
  let annex = null;
  for (const b of blocks) {
    if (b.type === 'heading') {
      // Un capítulo cuyo título empieza por "Anexo X" no consume número de capítulo:
      // su letra pasa a ser el prefijo de sus subsecciones (A.1, A.1.1).
      const annexMatch = b.level === 1 && /^Anexo\s+([A-Z])\b/.exec((b.tokens || []).map((t) => t.text || '').join(''));
      if (b.level === 1) annex = annexMatch ? annexMatch[1] : null;
      if (annexMatch) {
        for (let k = 1; k < 4; k++) h[k] = 0;
        b.number = '';
      } else {
        h[b.level - 1]++;
        for (let k = b.level; k < 4; k++) h[k] = 0;
        const parts = h.slice(0, b.level);
        if (annex) parts[0] = annex;
        b.number = b.level === 1 ? `${h[0]}.` : parts.join('.');
      }
      b.tocBm = `_Toc${100000 + ++tocN}`;
      if (b.secId) {
        const key = `sec:${b.secId}`;
        if (labels.has(key)) throw new Error(`${b.file}:${b.line + 1}: id duplicado @${key}`);
        const title = (b.tokens || []).map((t) => t.text || '').join('');
        labels.set(key, { no: b.number.replace(/\.$/, ''), bm: b.tocBm, kind: 'sec', level: b.level, annex: annexMatch ? annexMatch[1] : null, title });
      }
    } else if (b.type === 'figure' || b.type === 'mermaid' || (b.type === 'table' && b.caption)) {
      const kind = b.type === 'table' ? 'tab' : 'fig';
      b.no = ++counters[kind];
      b.id = b.id || `auto${++auto}`;
      const key = `${kind}:${b.id}`;
      if (labels.has(key)) throw new Error(`${b.file}:${b.line + 1}: id duplicado @${key}`);
      b.bm = bmName(kind, b.id);
      b.tocBm = `_Toc${100000 + ++tocN}`;
      labels.set(key, { no: b.no, bm: b.bm, kind });
    }
  }
  const errores = [];
  for (const b of blocks) {
    for (const t of tokensOf(b)) {
      if (t.t === 'ref' && !labels.has(t.kind + ':' + t.id)) errores.push(b.file + ':' + (b.line + 1) + ': referencia cruzada desconocida @' + t.kind + ':' + t.id);
    }
  }
  if (errores.length) throw new Error(errores.join('\n  '));
  return labels;
}

/** Estilos de párrafo y de carácter del documento. */
function buildStyles(textW) {
  const heading = (id, name, size, before, after, extra = {}) => ({
    id, name, basedOn: 'Normal', next: 'BodyText', quickFormat: true,
    run: { font: FONT, size, bold: true, color: TEXT_ACCENT, ...(extra.run || {}) },
    paragraph: { spacing: { before, after }, keepNext: true, keepLines: true, outlineLevel: parseInt(id.slice(-1), 10) - 1, ...(extra.paragraph || {}) },
  });
  return {
    default: {
      document: {
        run: { font: FONT, size: 22, language: { value: 'es-CO' } },
        paragraph: { spacing: { line: 276, lineRule: D.LineRuleType.AUTO, after: 120 } },
      },
    },
    paragraphStyles: [
      heading('Heading1', 'heading 1', 36, 0, 280, {
        paragraph: { pageBreakBefore: true, border: { bottom: { style: BorderStyle.SINGLE, size: 8, color: GREEN, space: 4 } } },
      }),
      heading('Heading2', 'heading 2', 28, 360, 140, { run: { color: BLACK_TEXT ? '000000' : '276B3D' } }),
      heading('Heading3', 'heading 3', 24, 280, 120, { run: { color: BLACK_TEXT ? '000000' : '2F7A47' } }),
      heading('Heading4', 'heading 4', 22, 220, 100, { run: { color: BLACK_TEXT ? '000000' : '3B6B4A', italics: true } }),
      { id: 'BodyText', name: 'Body Text', basedOn: 'Normal', quickFormat: true, paragraph: { alignment: AlignmentType.JUSTIFIED } },
      { id: 'Caption', name: 'caption', basedOn: 'Normal', next: 'BodyText', quickFormat: true,
        run: { italics: true, size: 20, color: '404040' },
        paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 100, after: 200 } } },
      { id: 'TableText', name: 'Table Text', basedOn: 'Normal',
        run: { size: 20 }, paragraph: { alignment: AlignmentType.LEFT, spacing: { before: 0, after: 0, line: 252, lineRule: D.LineRuleType.AUTO } } },
      { id: 'FrontTitle', name: 'Front Title', basedOn: 'Normal', next: 'BodyText',
        run: { size: 36, bold: true, color: TEXT_ACCENT },
        paragraph: { spacing: { before: 0, after: 280 }, keepNext: true, border: { bottom: { style: BorderStyle.SINGLE, size: 8, color: GREEN, space: 4 } } } },
      ...[1, 2, 3].map((n) => ({
        id: `TOC${n}`, name: `toc ${n}`, basedOn: 'Normal', next: 'BodyText',
        run: n === 1 ? { bold: true } : {},
        paragraph: {
          alignment: AlignmentType.LEFT,
          spacing: { before: n === 1 ? 120 : 0, after: 40 },
          indent: { left: (n - 1) * 280 },
          tabStops: [{ type: D.TabStopType.RIGHT, position: textW, leader: D.LeaderType.DOT }],
        },
      })),
      { id: 'TableofFigures', name: 'table of figures', basedOn: 'Normal', next: 'BodyText',
        paragraph: {
          alignment: AlignmentType.LEFT, spacing: { before: 0, after: 60 },
          tabStops: [{ type: D.TabStopType.RIGHT, position: textW, leader: D.LeaderType.DOT }],
        } },
    ],
    characterStyles: [
      { id: 'Hyperlink', name: 'Hyperlink', run: { color: '0563C1', underline: { type: D.UnderlineType.SINGLE } } },
    ],
  };
}

/** Contexto de construcción compartido por las funciones de renderizado. */
class Ctx {
  constructor(meta, labels, textW, baseDir) {
    this.meta = meta;
    this.labels = labels;
    this.textW = textW;
    this.baseDir = baseDir;
    this.orderedRefs = 0;
    this.refs = 0;
    this.measure = false;
    this.refPages = null;
    this.numbering = [];
    this.entries = { toc: [], figs: [], tabs: [] };
  }

  /** Etiqueta textual ("Figura 2") de una referencia cruzada. */
  labelOf(kind, id) {
    const l = this.labels.get(`${kind}:${id}`);
    if (kind === 'sec') {
      if (l.annex) return `Anexo ${l.annex}`;
      return l.level === 1 ? `capítulo ${l.no}` : `sección ${l.no}`;
    }
    return `${kind === 'fig' ? 'Figura' : 'Tabla'} ${l.no}`;
  }

  /** Crea una configuración de numeración nueva para una lista ordenada. */
  newOrderedRef() {
    const reference = `num-${++this.orderedRefs}`;
    const lvl = (level, format, text) => ({
      level, format, text, alignment: AlignmentType.LEFT,
      style: { paragraph: { indent: { left: 567 * (level + 1), hanging: 340 } } },
    });
    this.numbering.push({ reference, levels: [lvl(0, LevelFormat.DECIMAL, '%1.'), lvl(1, LevelFormat.LOWER_LETTER, '%2)')] });
    return reference;
  }

  /**
   * Numeración de una lista anidada en una llamada. La sangría va en el texto del marcador y no en
   * el párrafo: así todas las filas empiezan en el mismo punto y el borde izquierdo no se corta.
   * La viñeta usa NONE porque con BULLET LibreOffice solo toma el primer carácter del texto.
   */
  newCalloutNestedRef(ordered) {
    const reference = `aviso-${this.numbering.length + 1}`;
    this.numbering.push({ reference, levels: [{
      level: 0, format: ordered ? LevelFormat.LOWER_LETTER : LevelFormat.NONE, text: `\u2003\u2002${ordered ? '%1)' : '–'}`, alignment: AlignmentType.LEFT,
    }] });
    return reference;
  }
}

/**
 * Campo complejo de Word (REF o PAGEREF) con resultado precalculado.
 * CHARFORMAT conserva el formato de `rpr` cuando Word actualiza el campo; sin él, el resultado
 * copiaría la negrilla del rótulo.
 */
function refField(instr, text, rpr) {
  const ns = 'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"';
  return [
    '<w:fldChar w:fldCharType="begin"/>',
    `<w:instrText xml:space="preserve"> ${instr} \\h \\* CHARFORMAT </w:instrText>`,
    '<w:fldChar w:fldCharType="separate"/>',
    `<w:t xml:space="preserve">${esc(text)}</w:t>`,
    '<w:fldChar w:fldCharType="end"/>',
  ].map((x) => ImportedXmlComponent.fromXmlString(`<w:r ${ns}>${rpr}${x}</w:r>`));
}

/** Formato de una referencia: aspecto de enlace, salvo en rótulos y sobre fondos de color. */
function refFormat(fmt, base) {
  const link = base.plainRefs || base.color ? '' : '<w:rStyle w:val="Hyperlink"/>';
  const color = base.color ? `<w:color w:val="${base.color}"/>` : '';
  return `<w:rPr>${link}${fmt.bold ? '<w:b/><w:bCs/>' : ''}${fmt.italics ? '<w:i/><w:iCs/>' : ''}${color}</w:rPr>`;
}

/**
 * Referencia a una figura o tabla. Si el destino no está en la misma página ni en la contigua,
 * añade su página: «, pág. N» dentro de un paréntesis y « (pág. N)» fuera.
 */
function crossRef(t, ctx, fmt, base, inParens) {
  const { bm } = ctx.labels.get(`${t.kind}:${t.id}`);
  const rpr = refFormat(fmt, base);
  const label = refField(`REF ${bm}`, ctx.labelOf(t.kind, t.id), rpr);
  if (base.plainRefs) return label;
  const mark = `cita_${++ctx.refs}`;
  const out = ctx.measure ? [new Bookmark({ id: mark, children: label })] : label;
  const from = ctx.refPages && ctx.refPages[mark];
  const to = ctx.refPages && ctx.refPages[bm];
  if (from && to && Math.abs(to - from) > 1) {
    const plain = { bold: fmt.bold, italics: fmt.italics, color: base.color };
    out.push(new TextRun({ text: inParens ? ', pág. ' : ' (pág. ', ...plain }));
    out.push(...refField(`PAGEREF ${bm}`, String(to), rpr));
    if (!inParens) out.push(new TextRun({ text: ')', ...plain }));
  }
  return out;
}

/** Convierte fragmentos en línea a elementos de párrafo de docx. */
function runs(tokens, ctx, base = {}) {
  const out = [];
  let parens = 0;
  for (const t of tokens) {
    if (t.t === 'text') parens += t.text.split('(').length - t.text.split(')').length;
    const fmt = { bold: t.bold || base.bold, italics: t.italic || base.italics, color: base.color, size: base.size };
    if (t.t === 'ref' && t.kind === 'sec') {
      out.push(new InternalHyperlink({ anchor: ctx.labels.get(`sec:${t.id}`).bm, children: [new TextRun({ text: ctx.labelOf(t.kind, t.id), style: 'Hyperlink', bold: fmt.bold, italics: fmt.italics, size: fmt.size })] }));
    } else if (t.t === 'ref') {
      out.push(...crossRef(t, ctx, fmt, base, parens > 0));
    } else if (t.url) {
      out.push(new ExternalHyperlink({ link: t.url, children: [new TextRun({ text: t.text, style: 'Hyperlink', bold: fmt.bold, italics: fmt.italics, size: fmt.size })] }));
    } else if (t.t === 'code') {
      out.push(new TextRun({ text: t.text, font: 'Consolas', size: base.codeSize || (base.size ? base.size - 2 : 20), bold: fmt.bold, italics: fmt.italics, color: base.color, shading: { type: ShadingType.CLEAR, fill: 'EDEDED', color: 'auto' } }));
    } else {
      out.push(new TextRun({ text: t.text, ...fmt }));
    }
  }
  return out;
}

/** Párrafos de una lista con numeración real de Word (hasta dos niveles). */
function listParagraphs(list, ctx, level = 0, ref = null) {
  const out = [];
  const reference = list.ordered ? (ref || ctx.newOrderedRef()) : 'bullets';
  list.items.forEach((it, idx) => {
    out.push(new Paragraph({
      style: 'BodyText',
      numbering: { reference, level },
      spacing: { after: it.children || idx < list.items.length - 1 ? 60 : 120 },
      children: runs(it.tokens, ctx),
    }));
    if (it.children) out.push(...listParagraphs(it.children, ctx, 1, it.children.ordered ? ctx.newOrderedRef() : null));
  });
  return out;
}

/** Bloque de código: un párrafo por línea, fuente monoespaciada, sombreado gris y borde. */
function codeParagraphs(lines) {
  const border = { style: BorderStyle.SINGLE, size: 4, color: 'D0D0D0', space: 4 };
  return lines.map((l, i) => new Paragraph({
    border: { top: border, bottom: border, left: border, right: border },
    shading: { type: ShadingType.CLEAR, fill: 'F2F2F2', color: 'auto' },
    alignment: AlignmentType.LEFT,
    keepLines: true,
    spacing: { before: i === 0 ? 120 : 0, after: i === lines.length - 1 ? 200 : 0, line: 240, lineRule: D.LineRuleType.AUTO },
    indent: { left: 120, right: 120 },
    children: [new TextRun({ text: l.replace(/\t/g, '    ') || ' ', font: 'Consolas', size: 18 })],
  }));
}

/** Filas de una llamada: una por párrafo y una por elemento de lista. */
function calloutRows(content, ctx) {
  const rows = [];
  const addList = (list, depth) => {
    const reference = depth > 1 ? ctx.newCalloutNestedRef(list.ordered) : list.ordered ? ctx.newOrderedRef() : 'bullets';
    for (const it of list.items) {
      rows.push({ tokens: it.tokens, depth, numbering: { reference, level: 0 } });
      if (it.children) addList(it.children, depth + 1);
    }
  };
  for (const c of content) {
    if (c.type === 'list') addList(c, 1);
    else rows.push({ tokens: c.tokens, depth: 0 });
  }
  return rows.length ? rows : [{ tokens: [], depth: 0 }];
}

/** Bloque de llamada (Nota / Importante / Consejo) con borde izquierdo coloreado. */
function calloutParagraphs(b, ctx) {
  const c = CALLOUTS[b.kind] || CALLOUTS['nota-generica'];
  const rows = calloutRows(b.content, ctx);
  // Word no rellena el espacio entre párrafos con borde de sangrías distintas: ahí va 0.
  const gap = (a, z) => (a.depth === z.depth ? 40 : 0);
  return rows.map((row, i) => {
    const children = [];
    if (i === 0 && b.label) children.push(new TextRun({ text: `${b.label}: `, bold: true, color: BLACK_TEXT && c.color === '2E7D32' ? '000000' : c.color }));
    children.push(...runs(row.tokens, ctx));
    return new Paragraph({
      numbering: row.numbering,
      alignment: AlignmentType.LEFT,
      border: { left: { style: BorderStyle.SINGLE, size: 24, color: c.color, space: 8 } },
      shading: { type: ShadingType.CLEAR, fill: c.fill, color: 'auto' },
      // El borde se mide desde la primera línea (left - hanging), que es 240 en todas las filas.
      indent: row.depth ? { left: 240 + 340 * row.depth, hanging: 340 * row.depth, right: 120 } : { left: 240, right: 120 },
      keepLines: true,
      spacing: { before: i === 0 ? 160 : gap(rows[i - 1], row), after: i === rows.length - 1 ? 200 : gap(row, rows[i + 1]) },
      children,
    });
  });
}

/**
 * Campo SEQ complejo en negrilla con resultado precalculado.
 * Se escribe en XML porque SimpleField no admite formato de carácter y Word
 * perdería la negrilla del número al actualizar los campos.
 */
function boldSeqField(word, no) {
  const rpr = '<w:rPr><w:b/><w:bCs/></w:rPr>';
  const ns = 'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"';
  return [
    `<w:r ${ns}>${rpr}<w:fldChar w:fldCharType="begin"/></w:r>`,
    `<w:r ${ns}>${rpr}<w:instrText xml:space="preserve"> SEQ ${word} \\* ARABIC </w:instrText></w:r>`,
    `<w:r ${ns}>${rpr}<w:fldChar w:fldCharType="separate"/></w:r>`,
    `<w:r ${ns}>${rpr}<w:t>${no}</w:t></w:r>`,
    `<w:r ${ns}>${rpr}<w:fldChar w:fldCharType="end"/></w:r>`,
  ].map((x) => ImportedXmlComponent.fromXmlString(x));
}

/** Rótulo numerado ("Figura N." en negrilla + texto) con campo SEQ y marcadores. */
function captionParagraph(b, ctx, kind, keepNext) {
  const word = kind === 'fig' ? 'Figura' : 'Tabla';
  const text = b.caption;
  const entry = { text: `${word} ${b.no}. ${plainText(text ? require('./inline').parseInline(text) : [], (k, id) => ctx.labelOf(k, id))}`, bm: b.tocBm };
  (kind === 'fig' ? ctx.entries.figs : ctx.entries.tabs).push(entry);
  return new Paragraph({
    style: 'Caption',
    keepNext,
    children: [new Bookmark({
      id: b.tocBm,
      children: [
        new Bookmark({ id: b.bm, children: [new TextRun({ text: `${word} `, bold: true }), ...boldSeqField(word, b.no)] }),
        new TextRun({ text: '.', bold: true }),
        ...runs(require('./inline').parseInline(` ${text}`), ctx, { plainRefs: true }),
      ],
    })],
  });
}

/** Figura (imagen centrada + rótulo) a partir de un archivo de imagen. */
function figureParagraphs(b, ctx, file, naturalScale) {
  const info = imageInfo(file);
  const maxCm = ctx.textW / DXA_CM;
  let wCm = b.width || (naturalScale ? (info.width / naturalScale) * 2.54 / 96 : maxCm);
  wCm = Math.min(wCm, maxCm);
  let hCm = (wCm * info.height) / info.width;
  if (hCm > MAX_HEIGHT_CM) {
    wCm *= MAX_HEIGHT_CM / hCm;
    hCm = MAX_HEIGHT_CM;
  }
  const px = (cm) => Math.round((cm * 96) / 2.54);
  if (process.env.FIG_DEBUG && naturalScale) {
    const nat = (info.width / naturalScale) * 2.54 / 96;
    console.log(`FIG ${b.id} natural=${nat.toFixed(1)}cm shown=${wCm.toFixed(1)}x${hCm.toFixed(1)} font=${(12 * wCm / nat).toFixed(1)}pt`);
  }
  return [
    new Paragraph({
      alignment: AlignmentType.CENTER,
      keepNext: true,
      spacing: { before: 160, after: 0, line: 240, lineRule: D.LineRuleType.AUTO },
      children: [new ImageRun({
        type: info.type,
        data: fs.readFileSync(file),
        transformation: { width: px(wCm), height: px(hCm) },
        altText: { name: b.bm, title: `Figura ${b.no}`, description: b.caption },
      })],
    }),
    captionParagraph(b, ctx, 'fig', false),
  ];
}

/**
 * Anchos de una tabla compacta: cada columna recibe lo que necesita su palabra más larga, medida
 * con la fuente de cada fragmento, y el resto se reparte según el contenido.
 */
function compactWidths(b, total) {
  const rows = [b.header, ...b.rows];
  const min = b.header.map((_, j) => Math.max(...rows.map((r) => Math.max(0, ...r[j].flatMap((t) =>
    (t.text || '').split(/\s+|(?<=\/)/).map((w) => w.length * (t.t === 'code' ? COMPACT_CODE.char : 118)))))) + 230);
  const free = total - min.reduce((x, y) => x + y, 0);
  if (free < 0) return null;
  const load = b.header.map((_, j) => rows.reduce((x, r) => x + r[j].reduce((y, t) => y + (t.text || '').length, 0), 0));
  const sum = load.reduce((x, y) => x + y, 0);
  const w = min.map((m, j) => m + Math.floor((free * load[j]) / sum));
  w[w.length - 1] += total - w.reduce((x, y) => x + y, 0);
  return w;
}

/** Anchos de columna en DXA proporcionales al contenido, sumando exactamente `total` y sin partir la palabra más larga. */
function columnWidths(plainRows, total) {
  const cols = plainRows[0].length;
  const raw = [];
  const mins = [];
  for (let j = 0; j < cols; j++) {
    const cells = plainRows.map((r) => r[j] || '');
    const lens = cells.map((c) => c.length);
    const max = Math.min(Math.max(...lens), 50);
    const avg = lens.reduce((x, y) => x + y, 0) / lens.length;
    raw.push(Math.max(6, (max + Math.min(avg, 40)) / 2));
    const longest = Math.max(...cells.map((c) => Math.max(...c.split(/\s+/).map((w) => w.length), 0)));
    mins.push(Math.min(Math.max(700, longest * 115 + 220), Math.round(total * 0.4)));
  }
  if (mins.reduce((x, y) => x + y, 0) > total) {
    // Los mínimos no caben: las columnas que necesitan poco conservan lo suyo y las demás se reparten el resto.
    const fixed = new Array(cols).fill(false);
    let free = total;
    let open = cols;
    for (let guard = 0; guard < cols; guard++) {
      const share = free / open;
      let changed = false;
      for (let j = 0; j < cols; j++) {
        if (!fixed[j] && mins[j] <= share) { fixed[j] = true; free -= mins[j]; open--; changed = true; }
      }
      if (!changed || open === 0) break;
    }
    if (open > 0) {
      const needSum = mins.reduce((x, m, j) => x + (fixed[j] ? 0 : m), 0);
      for (let j = 0; j < cols; j++) {
        if (!fixed[j]) mins[j] = Math.max(900, Math.floor((free * mins[j]) / needSum));
      }
    }
  }
  const sum = raw.reduce((x, y) => x + y, 0);
  const w = raw.map((r, j) => Math.max(mins[j], Math.round((total * r) / sum)));
  let excess = w.reduce((x, y) => x + y, 0) - total;
  for (let guard = 0; excess > 0 && guard < 20; guard++) {
    const room = w.reduce((x, v, j) => x + Math.max(0, v - mins[j]), 0);
    if (room <= 0) break;
    const cut = Math.min(excess, room);
    w.forEach((v, j) => { w[j] -= Math.floor((cut * Math.max(0, v - mins[j])) / room); });
    excess = w.reduce((x, y) => x + y, 0) - total;
  }
  w[w.length - 1] += total - w.reduce((x, y) => x + y, 0);
  return w;
}

/** Tabla Word con encabezado repetible, anchos DXA y sombreado CLEAR. */
function tableBlock(b, ctx) {
  const widths = (b.compact && compactWidths(b, ctx.textW)) || columnWidths(b.plainRows, ctx.textW);
  const cellBase = b.compact ? { codeSize: COMPACT_CODE.size } : {};
  const line = { style: BorderStyle.SINGLE, size: 4, color: 'BFBFBF' };
  const borders = { top: line, bottom: line, left: line, right: line };
  const align = (a) => (a === 'center' ? AlignmentType.CENTER : a === 'right' ? AlignmentType.RIGHT : AlignmentType.LEFT);
  const mk = (cells, header, rowIdx) => new TableRow({
    tableHeader: header,
    cantSplit: true,
    children: cells.map((tokens, j) => new TableCell({
      width: { size: widths[j], type: WidthType.DXA },
      borders,
      margins: { top: 60, bottom: 60, left: 100, right: 100 },
      verticalAlign: VerticalAlign.CENTER,
      shading: header
        ? { type: ShadingType.CLEAR, fill: GREEN, color: 'auto' }
        : { type: ShadingType.CLEAR, fill: rowIdx % 2 ? 'F3F8F4' : 'FFFFFF', color: 'auto' },
      children: [new Paragraph({
        style: 'TableText',
        alignment: header ? AlignmentType.LEFT : align(b.aligns[j]),
        keepNext: header,
        children: runs(tokens, ctx, header ? { bold: true, color: 'FFFFFF' } : cellBase),
      })],
    })),
  });
  const out = [];
  if (b.caption) out.push(captionParagraph(b, ctx, 'tab', true));
  out.push(new Table({
    width: { size: ctx.textW, type: WidthType.DXA },
    columnWidths: widths,
    layout: TableLayoutType.FIXED,
    rows: [mk(b.header, true, 0), ...b.rows.map((r, i) => mk(r, false, i))],
  }));
  out.push(new Paragraph({ spacing: { before: 0, after: 120, line: 120, lineRule: D.LineRuleType.EXACT }, children: [] }));
  return out;
}

/** Lista de entradas de TOC como XML crudo (campo complejo con entradas precargadas). */
function tocField(instr, entries, styleFor, pages, textW) {
  if (!entries.length) return [];
  const fld = (type) => `<w:r><w:fldChar w:fldCharType="${type}"/></w:r>`;
  const paras = entries.map((e, i) => {
    const pageRef = pages && pages.get(e.text) != null
      ? `<w:r><w:tab/></w:r>${fld('begin')}<w:r><w:instrText xml:space="preserve"> PAGEREF ${e.bm} \\h </w:instrText></w:r>${fld('separate')}<w:r><w:t>${pages.get(e.text)}</w:t></w:r>${fld('end')}`
      : '';
    const head = i === 0 ? `${fld('begin')}<w:r><w:instrText xml:space="preserve"> ${esc(instr)} </w:instrText></w:r>${fld('separate')}` : '';
    return `<w:p><w:pPr><w:pStyle w:val="${styleFor(e)}"/></w:pPr>${head}<w:hyperlink w:anchor="${e.bm}" w:history="1"><w:r><w:t xml:space="preserve">${esc(e.text)}</w:t></w:r>${pageRef}</w:hyperlink></w:p>`;
  });
  paras.push(`<w:p><w:pPr><w:pStyle w:val="BodyText"/></w:pPr>${fld('end')}</w:p>`);
  return paras.map((x) => ImportedXmlComponent.fromXmlString(x));
}

/** Carga el logotipo institucional desde `meta.logo` si existe. */
function loadLogo(meta) {
  if (!meta.logo) return null;
  const file = path.resolve(__dirname, '..', meta.logo);
  if (!fs.existsSync(file)) return null;
  const info = imageInfo(file);
  return { data: fs.readFileSync(file), width: info.width, height: info.height, type: info.type };
}

/** Portada académica centrada (estilo NTC 1486 / Unillanos) a partir de los metadatos del manual. */
function coverChildren(meta, textW, logo) {
  const px = (cm) => Math.round((cm * 96) / 2.54);
  const c = [];

  if (logo) {
    const wCm = 6.2;
    const hCm = (wCm * logo.height) / logo.width;
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 240, after: 1100 },
      children: [new ImageRun({
        type: logo.type,
        data: logo.data,
        transformation: { width: px(wCm), height: px(hCm) },
        altText: { name: 'logo_institucional', title: meta.institucion || 'Logo', description: meta.institucion || 'Logo institucional' },
      })],
    }));
  } else if (meta.institucion) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 400, after: 1000 },
      children: [new TextRun({ text: meta.institucion.toUpperCase(), size: 28, bold: true, color: TEXT_ACCENT })],
    }));
  }

  if (meta.sistema) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: 120 },
      children: [new TextRun({ text: meta.sistema.toUpperCase(), size: 76, bold: true, color: TEXT_ACCENT })],
    }));
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: 200 },
      children: [new TextRun({ text: meta.titulo, size: 44, bold: true, color: '222222' })],
    }));
  } else {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 600, after: 200 },
      children: [new TextRun({ text: meta.titulo, size: 60, bold: true, color: TEXT_ACCENT })],
    }));
  }

  if (meta.subtitulo) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 40, after: 860 },
      children: [new TextRun({ text: meta.subtitulo, size: 25, color: '555555' })],
    }));
  }

  if (meta.proyecto) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: 80 },
      children: [new TextRun({ text: 'Documento anexo al proyecto de grado:', size: 20, italics: true, color: '666666' })],
    }));
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      indent: { left: 480, right: 480 },
      spacing: { before: 0, after: 920, line: 276, lineRule: D.LineRuleType.AUTO },
      children: [new TextRun({ text: meta.proyecto, size: 22, color: '333333' })],
    }));
  }

  if (meta.autores && meta.autores.length) {
    meta.autores.forEach((a, idx) => {
      c.push(new Paragraph({
        alignment: AlignmentType.CENTER,
        spacing: { before: 0, after: idx === meta.autores.length - 1 ? 420 : 40 },
        children: [new TextRun({ text: a, size: 24, bold: true, color: '1F1F1F' })],
      }));
    });
  }

  if (meta.director) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: meta.codirectora ? 60 : 1000 },
      children: [
        new TextRun({ text: 'Director: ', size: 22, bold: true, color: '333333' }),
        new TextRun({ text: meta.director, size: 22, color: '333333' }),
      ],
    }));
  }

  if (meta.codirectora) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: 1000 },
      children: [
        new TextRun({ text: 'Codirectora: ', size: 22, bold: true, color: '333333' }),
        new TextRun({ text: meta.codirectora, size: 22, color: '333333' }),
      ],
    }));
  }

  if (meta.institucion) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: 40 },
      children: [new TextRun({ text: meta.institucion, size: 22, bold: true, color: '222222' })],
    }));
  }

  if (meta.programa) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: 60 },
      children: [new TextRun({ text: meta.programa, size: 22, color: '333333' })],
    }));
  }

  const metaLine = [meta.version ? `Versión ${meta.version}` : '', meta.fecha || ''].filter(Boolean).join(' · ');
  if (metaLine) {
    c.push(new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 0, after: 0 },
      children: [new TextRun({ text: metaLine, size: 20, color: '666666' })],
    }));
  }

  return c;
}

/**
 * Construye el documento.
 * @param {object} meta Metadatos de `_meta.json`.
 * @param {Array<object>} blocks Bloques de todos los .md en orden.
 * @param {{pages?:Map<string,number>, refPages?:Object<string,number>, measure?:boolean}} opts Páginas conocidas
 *   de los índices y de las citas; `measure` marca cada cita para poder localizarla en el PDF.
 * @returns {{doc:Document, entries:Array<string>}} Documento y textos de las entradas de índice.
 */
function buildDocument(meta, blocks, opts = {}) {
  const labels = prepare(blocks);
  const size = PAGES[(meta.pagina || 'carta').toLowerCase()];
  if (!size) throw new Error(`_meta.json: "pagina" debe ser "carta" o "a4" (recibido "${meta.pagina}")`);
  const textW = size.width - 2 * MARGIN;
  const ctx = new Ctx(meta, labels, textW);
  ctx.measure = !!opts.measure;
  ctx.refPages = opts.refPages || null;

  const body = [];
  for (const b of blocks) {
    switch (b.type) {
      case 'heading': {
        const text = `${b.number ? `${b.number} ` : ''}${plainText(b.tokens, (k, id) => ctx.labelOf(k, id))}`;
        if (b.level <= 3) ctx.entries.toc.push({ text, bm: b.tocBm, level: b.level });
        body.push(new Paragraph({
          heading: [HeadingLevel.HEADING_1, HeadingLevel.HEADING_2, HeadingLevel.HEADING_3, HeadingLevel.HEADING_4][b.level - 1],
          children: [new Bookmark({ id: b.tocBm, children: [...(b.number ? [new TextRun(`${b.number} `)] : []), ...runs(b.tokens, ctx)] })],
        }));
        break;
      }
      case 'paragraph':
        body.push(new Paragraph({ style: 'BodyText', children: runs(b.tokens, ctx) }));
        break;
      case 'list':
        body.push(...listParagraphs(b, ctx));
        break;
      case 'code':
        body.push(...codeParagraphs(b.lines));
        break;
      case 'callout':
        body.push(...calloutParagraphs(b, ctx));
        break;
      case 'table':
        body.push(...tableBlock(b, ctx));
        break;
      case 'figure': {
        const file = path.resolve(path.dirname(b.file), b.src);
        if (!fs.existsSync(file)) throw new Error(`${b.file}:${b.line + 1}: imagen no encontrada: ${b.src}`);
        body.push(...figureParagraphs(b, ctx, file, 0));
        break;
      }
      case 'mermaid': {
        const r = renderMermaid(b.code, path.resolve(__dirname, '..', 'diagramas', '_render'));
        body.push(...figureParagraphs(b, ctx, r.file, r.scale));
        break;
      }
    }
  }

  const front = [];
  const frontTitle = (text, pageBreak) => new Paragraph({ style: 'FrontTitle', pageBreakBefore: pageBreak, children: [new TextRun(text)] });
  front.push(frontTitle('Tabla de contenido', false));
  front.push(...tocField('TOC \\o "1-3" \\h \\z \\u', ctx.entries.toc, (e) => `TOC${e.level}`, opts.pages, textW));
  // `indicesSeguidos` en `_meta.json` coloca el índice de figuras a continuación de la tabla de contenido.
  let firstList = !meta.indicesSeguidos;
  if (ctx.entries.figs.length) {
    front.push(frontTitle('Índice de figuras', !meta.indicesSeguidos));
    front.push(...tocField('TOC \\h \\z \\c "Figura"', ctx.entries.figs, () => 'TableofFigures', opts.pages, textW));
    firstList = false;
  }
  if (ctx.entries.tabs.length) {
    front.push(frontTitle('Índice de tablas', firstList));
    front.push(...tocField('TOC \\h \\z \\c "Tabla"', ctx.entries.tabs, () => 'TableofFigures', opts.pages, textW));
  }

  const pageProps = {
    page: { size: { width: size.width, height: size.height }, margin: { top: MARGIN, bottom: MARGIN, left: MARGIN, right: MARGIN, header: 708, footer: 708 } },
  };
  const grey = { size: 18, color: '7F7F7F' };
  const logo = loadLogo(meta);
  const px = (cm) => Math.round((cm * 96) / 2.54);
  const docTitle = meta.sistema ? `${meta.sistema}: ${meta.titulo}` : meta.titulo;
  const headerChildren = [];
  if (logo) {
    headerChildren.push(new ImageRun({
      type: logo.type,
      data: logo.data,
      transformation: { width: 131, height: 52 },
      floating: {
        horizontalPosition: { relative: HorizontalPositionRelativeFrom.COLUMN, offset: -38100 },
        verticalPosition: { relative: VerticalPositionRelativeFrom.PARAGRAPH, offset: -209550 },
        wrap: { type: TextWrappingType.THROUGH, side: TextWrappingSide.BOTH_SIDES },
        allowOverlap: true,
        behindDocument: false,
        margins: { top: 0, bottom: 0, left: 115200, right: 115200 },
      },
      altText: { name: 'logo_encabezado', title: meta.institucion || 'Logo', description: meta.institucion || 'Logo institucional' },
    }));
    headerChildren.push(new TextRun({ text: '\t', size: 18 }));
  }
  if (meta.sistema) {
    headerChildren.push(new TextRun({ text: meta.sistema, size: 18, bold: true, color: TEXT_ACCENT }));
    headerChildren.push(new TextRun({ text: `  |  ${meta.titulo}`, size: 18, color: '666666' }));
  } else {
    headerChildren.push(new TextRun({ text: meta.titulo, ...grey }));
  }
  const doc = new Document({
    creator: (meta.autores || []).join(', ') || 'Rice XR',
    title: docTitle,
    description: meta.subtitulo || '',
    features: { updateFields: true },
    styles: buildStyles(textW),
    numbering: {
      config: [
        {
          reference: 'bullets',
          levels: [0, 1].map((level) => ({
            level, format: LevelFormat.BULLET, text: level === 0 ? '•' : '–', alignment: AlignmentType.LEFT,
            style: { paragraph: { indent: { left: 567 * (level + 1), hanging: 340 } } },
          })),
        },
        ...ctx.numbering,
      ],
    },
    sections: [
      { properties: pageProps, children: coverChildren(meta, textW, logo) },
      {
        properties: pageProps,
        headers: {
          default: new Header({
            children: [new Paragraph({
              alignment: logo ? AlignmentType.LEFT : AlignmentType.RIGHT,
              tabStops: logo ? [{ type: D.TabStopType.RIGHT, position: textW }] : [],
              border: { bottom: { style: BorderStyle.SINGLE, size: 4, color: 'BFBFBF', space: 6 } },
              spacing: { before: 0, after: 80 },
              children: headerChildren,
            })],
          }),
        },
        footers: {
          default: new Footer({
            children: [new Paragraph({
              alignment: AlignmentType.CENTER,
              children: [new TextRun({ children: ['Página ', PageNumber.CURRENT, ' de ', PageNumber.TOTAL_PAGES], ...grey })],
            })],
          }),
        },
        children: [...front, ...body],
      },
    ],
  });
  const entries = [...ctx.entries.toc, ...ctx.entries.figs, ...ctx.entries.tabs].map((e) => e.text);
  return { doc, entries };
}

module.exports = { buildDocument };
