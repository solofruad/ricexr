'use strict';
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { spawnSync } = require('child_process');

const CONFIG = {
  theme: 'base',
  themeVariables: {
    primaryColor: '#F2F2F2',
    primaryBorderColor: '#C8C8C8',
    primaryTextColor: '#262626',
    lineColor: '#5A5A5A',
    secondaryColor: '#FFFFFF',
    tertiaryColor: '#FFFFFF',
    clusterBkg: '#FFFFFF',
    clusterBorder: '#D9D9D9',
    edgeLabelBackground: '#FFFFFF',
    fontFamily: 'Calibri, Arial, sans-serif',
  },
  // White/grey boxes with a soft drop shadow instead of tinted borders.
  themeCSS: [
    '.node rect, .node polygon, .node circle, .node path, .actor, .classGroup rect, .er.entityBox { filter: drop-shadow(1px 2px 2px rgba(0,0,0,0.25)); }',
    '.cluster rect { filter: drop-shadow(0 1px 3px rgba(0,0,0,0.12)); }',
    '.edgeLabel, .edgeLabel p { background-color: #FFFFFF; color: #404040; }',
    // White halo so lifelines do not cut through sequence labels.
    '.messageText, .loopText, .loopText > tspan { paint-order: stroke; stroke: #FFFFFF !important; stroke-width: 6px !important; stroke-linejoin: round; }',
  ].join(' '),
  flowchart: { useMaxWidth: false, nodeSpacing: 32, rankSpacing: 38, htmlLabels: true },
  sequence: {
    useMaxWidth: false,
    mirrorActors: false,
    wrap: true,
    wrapPadding: 8,
    width: 162,
    height: 44,
    actorMargin: 14,
    diagramMarginX: 8,
    diagramMarginY: 10,
    messageMargin: 24,
    boxMargin: 6,
    noteMargin: 8,
  },
  class: { useMaxWidth: false, nodeSpacing: 25, rankSpacing: 35 },
  state: { useMaxWidth: false },
  er: { useMaxWidth: false },
};

/**
 * Renderiza código Mermaid a PNG (escala 2, fondo blanco) con caché por hash del contenido.
 * @param {string} code Código Mermaid.
 * @param {string} cacheDir Carpeta de caché.
 * @returns {{file:string, scale:number}} Ruta del PNG y factor de escala usado.
 */
function renderMermaid(code, cacheDir) {
  const scale = 2;
  const cfgText = JSON.stringify(CONFIG);
  const hash = crypto.createHash('sha1').update(code + cfgText + scale).digest('hex').slice(0, 16);
  fs.mkdirSync(cacheDir, { recursive: true });
  const png = path.join(cacheDir, `${hash}.png`);
  if (fs.existsSync(png)) return { file: png, scale };
  const mmd = path.join(cacheDir, `${hash}.mmd`);
  const cfg = path.join(cacheDir, 'mermaid-config.json');
  fs.writeFileSync(mmd, code, 'utf8');
  fs.writeFileSync(cfg, cfgText, 'utf8');
  const r = spawnSync(`npx mmdc -i "${mmd}" -o "${png}" -s ${scale} -b white -c "${cfg}" -q`, {
    shell: true,
    encoding: 'utf8',
    cwd: path.resolve(__dirname, '..'),
  });
  if (r.status !== 0 || !fs.existsSync(png)) {
    throw new Error(`Falló el render de Mermaid:\n${r.stdout || ''}${r.stderr || ''}\n--- código ---\n${code}`);
  }
  return { file: png, scale };
}

module.exports = { renderMermaid };
