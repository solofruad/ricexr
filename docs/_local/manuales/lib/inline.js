'use strict';
/**
 * Analizador de formato en línea del subconjunto de Markdown de los manuales.
 * Produce una lista plana de fragmentos: { t, text, bold, italic, url, kind, id }.
 * Tipos (t): 'text', 'code', 'ref' (referencia cruzada @fig:id / @tab:id).
 */

const ESCAPABLES = /[\\`*_{}\[\]()#+\-.!|@<>~]/;

/**
 * Convierte una cadena con formato Markdown en fragmentos.
 * @param {string} s Texto en línea.
 * @param {{bold?:boolean, italic?:boolean, url?:string}} st Estilo heredado.
 * @returns {Array<object>} Fragmentos.
 */
function parseInline(s, st = {}) {
  const out = [];
  let buf = '';
  const base = () => ({ bold: !!st.bold, italic: !!st.italic, url: st.url });
  const flush = () => {
    if (buf) out.push({ t: 'text', text: buf, ...base() });
    buf = '';
  };
  let i = 0;
  while (i < s.length) {
    const c = s[i];
    if (c === '\\' && i + 1 < s.length && ESCAPABLES.test(s[i + 1])) {
      buf += s[i + 1];
      i += 2;
      continue;
    }
    if (c === '`') {
      const end = s.indexOf('`', i + 1);
      if (end > i + 1) {
        flush();
        out.push({ t: 'code', text: s.slice(i + 1, end), ...base() });
        i = end + 1;
        continue;
      }
    }
    if (c === '[') {
      const m = /^\[([^\]]+)\]\(([^)\s]+)\)/.exec(s.slice(i));
      if (m) {
        flush();
        out.push(...parseInline(m[1], { ...st, url: m[2] }));
        i += m[0].length;
        continue;
      }
    }
    if (c === '@' && (i === 0 || !/[A-Za-z0-9]/.test(s[i - 1]))) {
      const m = /^@(fig|tab|sec):([A-Za-z0-9_-]+)/.exec(s.slice(i));
      if (m) {
        flush();
        out.push({ t: 'ref', kind: m[1], id: m[2], ...base() });
        i += m[0].length;
        continue;
      }
    }
    if (s.startsWith('***', i)) {
      const end = s.indexOf('***', i + 3);
      if (end > i + 3) {
        flush();
        out.push(...parseInline(s.slice(i + 3, end), { ...st, bold: true, italic: true }));
        i = end + 3;
        continue;
      }
    }
    if (s.startsWith('**', i)) {
      const end = s.indexOf('**', i + 2);
      if (end > i + 2) {
        flush();
        out.push(...parseInline(s.slice(i + 2, end), { ...st, bold: true }));
        i = end + 2;
        continue;
      }
    }
    if (c === '*' && s[i + 1] !== ' ' && s[i + 1] !== '*') {
      const end = s.indexOf('*', i + 1);
      if (end > i + 1) {
        flush();
        out.push(...parseInline(s.slice(i + 1, end), { ...st, italic: true }));
        i = end + 1;
        continue;
      }
    }
    buf += c;
    i++;
  }
  flush();
  return out;
}

/**
 * Texto plano de una lista de fragmentos; las referencias usan `resolver(kind,id)`.
 */
function plainText(tokens, resolver) {
  return tokens
    .map((t) => (t.t === 'ref' ? (resolver ? resolver(t.kind, t.id) : `@${t.kind}:${t.id}`) : t.text))
    .join('');
}

module.exports = { parseInline, plainText };
