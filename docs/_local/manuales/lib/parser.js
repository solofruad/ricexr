'use strict';
/**
 * Analizador por bloques del subconjunto de Markdown usado en los manuales.
 * Cada bloque lleva el archivo de origen (`file`) y la línea (`line`) para los mensajes de error.
 */
const fs = require('fs');
const { parseInline } = require('./inline');

const RE_FENCE = /^```\s*(\w*)\s*(.*)$/;
const RE_HEADING = /^(#{1,4})\s+(.*?)\s*#*\s*$/;
const RE_IMAGE = /^!\[(.*)\]\((.+?)\)\s*(\{[^}]*\})?\s*$/;
const RE_TABLE_CAPTION = /^Tabla:\s*(.*?)\s*(?:\{#tab:([A-Za-z0-9_-]+)(\s+compacta)?\})?\s*$/;
const RE_TABLE_SEP = /^\s*\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?\s*$/;
const RE_LIST_ITEM = /^(\s*)([-*+]|\d+[.)])\s+(.*)$/;
const RE_CALLOUT = /^\*\*(Nota|Importante|Consejo|Advertencia|Aviso):?\*\*:?\s*/i;

/** Elimina comentarios HTML fuera de bloques de código, conservando el número de líneas. */
function stripComments(text) {
  const lines = text.split(/\r?\n/);
  const out = [];
  let chunk = [];
  let inFence = false;
  const flushChunk = () => {
    if (!chunk.length) return;
    const cleaned = chunk.join('\n').replace(/<!--[\s\S]*?-->/g, (m) => m.replace(/[^\n]/g, ''));
    out.push(...cleaned.split('\n'));
    chunk = [];
  };
  for (const l of lines) {
    if (/^```/.test(l)) {
      if (!inFence) flushChunk();
      inFence = !inFence;
      out.push(l);
    } else if (inFence) out.push(l);
    else chunk.push(l);
  }
  flushChunk();
  return out;
}

/** Interpreta los atributos `{#fig:id width=14 caption="..."}`. */
function parseAttrs(s) {
  const attrs = {};
  if (!s) return attrs;
  const id = /#(?:fig|tab):([A-Za-z0-9_-]+)/.exec(s);
  if (id) attrs.id = id[1];
  const w = /width=([\d.]+)/.exec(s);
  if (w) attrs.width = parseFloat(w[1]);
  const c = /caption="([^"]*)"/.exec(s);
  if (c) attrs.caption = c[1];
  return attrs;
}

/** Divide una fila de tabla en celdas respetando `\|`. */
function splitRow(line) {
  let t = line.trim();
  if (t.startsWith('|')) t = t.slice(1);
  if (t.endsWith('|') && !t.endsWith('\\|')) t = t.slice(0, -1);
  return t.split(/(?<!\\)\|/).map((c) => c.trim().replace(/\\\|/g, '|'));
}

const isBlockStart = (l) =>
  RE_HEADING.test(l) || /^```/.test(l) || /^>/.test(l) || RE_IMAGE.test(l) || /^\s*\|/.test(l) || RE_TABLE_CAPTION.test(l);

/** Analiza un archivo .md y devuelve su lista de bloques. */
function parseFile(file) {
  const lines = stripComments(fs.readFileSync(file, 'utf8'));
  const blocks = [];
  const fail = (n, msg) => {
    throw new Error(`${file}:${n + 1}: ${msg}`);
  };
  let i = 0;
  while (i < lines.length) {
    const line = lines[i];
    if (!line.trim()) { i++; continue; }

    const fence = RE_FENCE.exec(line);
    if (fence) {
      const start = i;
      const body = [];
      i++;
      while (i < lines.length && !/^```\s*$/.test(lines[i])) body.push(lines[i++]);
      if (i >= lines.length) fail(start, 'bloque de código sin cerrar');
      i++;
      if (fence[1] === 'mermaid') {
        const a = parseAttrs(fence[2]);
        blocks.push({ type: 'mermaid', file, line: start, code: body.join('\n'), id: a.id, caption: a.caption || '', width: a.width });
      } else {
        blocks.push({ type: 'code', file, line: start, lines: body });
      }
      continue;
    }

    const h = RE_HEADING.exec(line);
    if (h) {
      const sec = /\s*\{#sec:([A-Za-z0-9_-]+)\}\s*$/.exec(h[2]);
      const htext = sec ? h[2].slice(0, sec.index) : h[2];
      blocks.push({ type: 'heading', file, line: i, level: h[1].length, tokens: parseInline(htext), secId: sec ? sec[1] : undefined });
      i++;
      continue;
    }

    const img = RE_IMAGE.exec(line);
    if (img) {
      const a = parseAttrs(img[3]);
      blocks.push({ type: 'figure', file, line: i, src: img[2], caption: img[1], id: a.id, width: a.width });
      i++;
      continue;
    }

    const cap = RE_TABLE_CAPTION.exec(line);
    if (cap) {
      let j = i + 1;
      while (j < lines.length && !lines[j].trim()) j++;
      if (j >= lines.length || !/^\s*\|/.test(lines[j])) fail(i, 'el rótulo "Tabla:" debe ir justo antes de una tabla');
      const t = parseTable(lines, j, file);
      t.block.caption = cap[1];
      t.block.id = cap[2];
      t.block.compact = !!cap[3];
      blocks.push(t.block);
      i = t.next;
      continue;
    }

    if (/^\s*\|/.test(line) && i + 1 < lines.length && RE_TABLE_SEP.test(lines[i + 1])) {
      const t = parseTable(lines, i, file);
      blocks.push(t.block);
      i = t.next;
      continue;
    }

    if (/^>/.test(line)) {
      const start = i;
      // Se conserva la sangría de cada línea: distingue los elementos de lista anidados.
      const quoted = [];
      while (i < lines.length && /^>/.test(lines[i])) quoted.push(lines[i++].replace(/^>\s?/, ''));
      blocks.push({ type: 'callout', file, line: start, ...parseCallout(quoted) });
      continue;
    }

    if (RE_LIST_ITEM.test(line)) {
      const start = i;
      const r = parseList(lines, i);
      blocks.push({ type: 'list', file, line: start, ordered: r.list.ordered, items: r.list.items });
      i = r.next;
      continue;
    }

    const start = i;
    const para = [line.trim()];
    i++;
    while (i < lines.length && lines[i].trim() && !isBlockStart(lines[i]) && !RE_LIST_ITEM.test(lines[i])) {
      para.push(lines[i].trim());
      i++;
    }
    blocks.push({ type: 'paragraph', file, line: start, tokens: parseInline(para.join(' ')) });
  }
  return blocks;
}

/**
 * Analiza el contenido de una llamada, ya sin el `>` inicial: párrafos y listas.
 * La etiqueta solo se reconoce cuando el primer bloque es un párrafo.
 */
function parseCallout(lines) {
  const content = [];
  let kind = 'nota-generica';
  let label = '';
  let i = 0;
  while (i < lines.length) {
    if (!lines[i].trim()) { i++; continue; }
    if (RE_LIST_ITEM.test(lines[i])) {
      const r = parseList(lines, i);
      content.push({ type: 'list', ordered: r.list.ordered, items: r.list.items });
      i = r.next;
      continue;
    }
    const para = [lines[i++].trim()];
    while (i < lines.length && lines[i].trim() && !RE_LIST_ITEM.test(lines[i])) para.push(lines[i++].trim());
    let text = para.join(' ');
    const m = content.length ? null : RE_CALLOUT.exec(text);
    if (m) {
      kind = m[1].toLowerCase();
      label = m[1][0].toUpperCase() + m[1].slice(1).toLowerCase();
      text = text.slice(m[0].length);
    }
    content.push({ type: 'paragraph', tokens: parseInline(text) });
  }
  return { kind, label, content };
}

/** Analiza una tabla con tubería comenzando en `start`. */
function parseTable(lines, start, file) {
  if (!RE_TABLE_SEP.test(lines[start + 1] || '')) {
    throw new Error(`${file}:${start + 1}: tabla sin fila separadora (|---|---|)`);
  }
  const header = splitRow(lines[start]);
  const aligns = splitRow(lines[start + 1]).map((c) => (/^:-+:$/.test(c) ? 'center' : /-:$/.test(c) ? 'right' : 'left'));
  const rows = [];
  let i = start + 2;
  while (i < lines.length && /^\s*\|/.test(lines[i])) rows.push(splitRow(lines[i++]));
  const cols = header.length;
  const norm = (r) => Array.from({ length: cols }, (_, k) => r[k] || '');
  return {
    next: i,
    block: {
      type: 'table',
      file,
      line: start,
      aligns: Array.from({ length: cols }, (_, k) => aligns[k] || 'left'),
      header: norm(header).map((c) => parseInline(c)),
      rows: rows.map((r) => norm(r).map((c) => parseInline(c))),
      plainRows: [norm(header), ...rows.map(norm)],
    },
  };
}

/** Analiza una lista (un nivel de anidación) comenzando en `start`. */
function parseList(lines, start) {
  const list = { ordered: false, items: [] };
  let i = start;
  let last = null;
  let first = true;
  while (i < lines.length) {
    const l = lines[i];
    if (!l.trim()) {
      let j = i + 1;
      while (j < lines.length && !lines[j].trim()) j++;
      if (j < lines.length && (RE_LIST_ITEM.test(lines[j]) || /^\s{2,}\S/.test(lines[j])) && !isBlockStart(lines[j].trim())) { i = j; continue; }
      break;
    }
    const m = RE_LIST_ITEM.exec(l);
    if (m) {
      const indent = m[1].replace(/\t/g, '    ').length;
      const ordered = /\d/.test(m[2]);
      if (indent < 2 || !last) {
        if (first) { list.ordered = ordered; first = false; }
        else if (ordered !== list.ordered) break;
        last = { text: m[3].trim(), children: null };
        list.items.push(last);
      } else {
        if (!last.children) last.children = { ordered, items: [] };
        last.children.items.push({ text: m[3].trim() });
      }
      i++;
      continue;
    }
    if (/^\s+\S/.test(l) || !isBlockStart(l)) {
      const target = last && last.children ? last.children.items[last.children.items.length - 1] : last;
      target.text += ' ' + l.trim();
      i++;
      continue;
    }
    break;
  }
  const conv = (it) => ({
    tokens: parseInline(it.text),
    children: it.children ? { ordered: it.children.ordered, items: it.children.items.map(conv) } : null,
  });
  list.items = list.items.map(conv);
  return { list, next: i };
}

module.exports = { parseFile };
