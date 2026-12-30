'use strict';
/**
 * Generador de manuales .docx desde Markdown.
 * Uso: node build.js usuario | tecnico | all | <carpeta en src/> [--sin-paginas]
 */
const fs = require('fs');
const os = require('os');
const path = require('path');
const { spawnSync } = require('child_process');
const { Packer } = require('docx');
const { parseFile } = require('./lib/parser');
const { buildDocument } = require('./lib/docbuilder');

const ROOT = __dirname;
const SOFFICE = 'C:/Program Files/LibreOffice/program/soffice.exe';
const NOMBRES = {
  usuario: 'Manual_de_Usuario_RiceXR.docx',
  tecnico: 'Manual_Tecnico_RiceXR.docx',
};

/**
 * Convierte el DOCX a PDF con LibreOffice y devuelve la página de cada entrada de índice y de cada marcador.
 * El perfil propio permite compilar con LibreOffice abierto y los dos manuales a la vez.
 */
function calcularPaginas(docx, entradas) {
  if (!fs.existsSync(SOFFICE)) return null;
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'ricexr-man-'));
  const r = spawnSync(SOFFICE, [`-env:UserInstallation=file:///${path.join(tmp, 'perfil').replace(/\\/g, '/')}`, '--headless', '--convert-to',
    'pdf:writer_pdf_Export:{"ExportBookmarksToPDFDestination":{"type":"boolean","value":"true"}}', '--outdir', tmp, docx], { encoding: 'utf8' });
  const pdf = path.join(tmp, path.basename(docx).replace(/\.docx$/, '.pdf'));
  if (r.status !== 0 || !fs.existsSync(pdf)) return null;
  const inJson = path.join(tmp, 'entradas.json');
  const outJson = path.join(tmp, 'paginas.json');
  fs.writeFileSync(inJson, JSON.stringify(entradas), 'utf8');
  const p = spawnSync('python', ['-I', path.join(ROOT, 'lib', 'paginas.py'), pdf, inJson, outJson], { encoding: 'utf8' });
  if (p.status !== 0 || !fs.existsSync(outJson)) return null;
  const obj = JSON.parse(fs.readFileSync(outJson, 'utf8'));
  fs.rmSync(tmp, { recursive: true, force: true });
  return { pages: new Map(Object.entries(obj.entradas)), refPages: obj.marcas };
}

/** Genera un manual. Devuelve la ruta del .docx o null si no hay fuentes. */
async function buildManual(name, conPaginas) {
  const dir = path.join(ROOT, 'src', name);
  if (!fs.existsSync(dir)) throw new Error(`No existe la carpeta ${dir}`);
  const metaFile = path.join(dir, '_meta.json');
  if (!fs.existsSync(metaFile)) throw new Error(`Falta ${metaFile}`);
  const meta = JSON.parse(fs.readFileSync(metaFile, 'utf8'));
  const mds = fs.readdirSync(dir).filter((f) => f.toLowerCase().endsWith('.md')).sort();
  if (!mds.length) return null;
  const blocks = mds.flatMap((f) => parseFile(path.join(dir, f)));

  // MANUAL_OUT_DIR cambia la carpeta de salida (relativa a este directorio); por defecto, out/.
  const outDir = path.join(ROOT, process.env.MANUAL_OUT_DIR || 'out');
  fs.mkdirSync(outDir, { recursive: true });
  // MANUAL_OUT_NAME lets you write a different file when the usual one is open in Word.
  const outFile = path.join(outDir, process.env.MANUAL_OUT_NAME || NOMBRES[name] || `${name.replace(/^_/, '').replace(/^./, (c) => c.toUpperCase())}_RiceXR.docx`);
  const escribir = async (opts) => {
    const r = buildDocument(meta, blocks, opts);
    fs.writeFileSync(outFile, await Packer.toBuffer(r.doc));
    return r.entries;
  };
  const entries = await escribir({ measure: conPaginas });
  if (conPaginas) {
    // Escribir las páginas puede mover el texto: se repite hasta que la medición no cambia.
    let medida = null;
    for (let i = 0, previa = ''; i < 5; i++) {
      medida = calcularPaginas(outFile, entries);
      if (!medida) break;
      const actual = JSON.stringify([[...medida.pages], medida.refPages]);
      if (actual === previa) break;
      previa = actual;
      if (i === 4) console.warn('Aviso: la paginación no se estabilizó; revise las páginas de las citas.');
      await escribir({ ...medida, measure: true });
    }
    if (medida) {
      await escribir(medida);
    } else {
      await escribir({});
      console.warn('Aviso: no se pudieron calcular los números de página; los índices quedan sin ellos hasta actualizar campos en Word.');
    }
  }
  return outFile;
}

async function main() {
  const args = process.argv.slice(2);
  const conPaginas = !args.includes('--sin-paginas');
  const target = args.find((a) => !a.startsWith('--'));
  if (!target) {
    console.error('Uso: node build.js usuario | tecnico | all | <carpeta> [--sin-paginas]');
    process.exit(2);
  }
  const names = target === 'all' ? ['usuario', 'tecnico'] : [target];
  let fallo = false;
  for (const n of names) {
    try {
      const f = await buildManual(n, conPaginas);
      if (f) console.log(`OK ${n}: ${f}`);
      else console.warn(`Omitido ${n}: src/${n} no tiene archivos .md`);
    } catch (e) {
      console.error(`ERROR ${n}: ${e.message}`);
      fallo = true;
    }
  }
  process.exit(fallo ? 1 : 0);
}

main();
