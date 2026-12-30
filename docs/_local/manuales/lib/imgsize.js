'use strict';
const fs = require('fs');

/**
 * Lee las dimensiones en píxeles de un PNG o JPG a partir de su cabecera.
 * @param {string} file Ruta del archivo.
 * @returns {{width:number,height:number,type:'png'|'jpg'}}
 */
function imageInfo(file) {
  const b = fs.readFileSync(file);
  if (b.length > 24 && b.readUInt32BE(0) === 0x89504e47) {
    return { width: b.readUInt32BE(16), height: b.readUInt32BE(20), type: 'png' };
  }
  if (b[0] === 0xff && b[1] === 0xd8) {
    let p = 2;
    while (p < b.length) {
      if (b[p] !== 0xff) { p++; continue; }
      const m = b[p + 1];
      if (m === 0xff) { p++; continue; }
      if (m >= 0xc0 && m <= 0xcf && m !== 0xc4 && m !== 0xc8 && m !== 0xcc) {
        return { height: b.readUInt16BE(p + 5), width: b.readUInt16BE(p + 7), type: 'jpg' };
      }
      p += 2 + b.readUInt16BE(p + 2);
    }
  }
  throw new Error(`Formato de imagen no soportado (solo PNG/JPG): ${file}`);
}

module.exports = { imageInfo };
