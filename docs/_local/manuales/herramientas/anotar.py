"""Anotación de capturas de Rice XR: recuadros rojos y números en círculos (Pillow).

Replica el estilo visual del manual de RiceBack (#E00000, círculos con borde blanco y
números centrados en negrita), reescalando primero las capturas pequeñas de Unity para
que los trazos y la tipografía se mantengan nítidos al insertarse en Word.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROJO = (224, 0, 0, 255)
BLANCO = (255, 255, 255, 255)
BORDE_CIRCULO = 2

_FUENTES = [
    r"C:\Windows\Fonts\arialbd.ttf",
    r"C:\Windows\Fonts\segoeuib.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
]

BASE_MANUALES = Path(__file__).resolve().parent.parent
DIR_RAW = BASE_MANUALES / "capturas_raw"
DIR_SALIDA = BASE_MANUALES.parent.parent / "images"
RUTA_SPEC = Path(__file__).resolve().parent / "anotaciones.json"
DIR_GRID = BASE_MANUALES / "_tmp_grid"


def _fuente(tam: int) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    for ruta in _FUENTES:
        if Path(ruta).exists():
            return ImageFont.truetype(ruta, tam)
    return ImageFont.load_default()


def _solapan(a: tuple[int, int, int, int], b: tuple[int, int, int, int], holgura: int = 4) -> bool:
    return not (
        a[2] + holgura <= b[0]
        or b[2] + holgura <= a[0]
        or a[3] + holgura <= b[1]
        or b[3] + holgura <= a[1]
    )


def _escala_por_defecto(w: int, h: int) -> int:
    mayor = max(w, h)
    if mayor < 550:
        return 3
    if mayor < 1100:
        return 2
    return 1


def _generar_grilla(raw: Path, salida: Path) -> None:
    """Genera una copia temporal con grilla cada 50 px para medir cajas con precisión."""
    img = Image.open(raw).convert("RGBA")
    w, h = img.size
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dib = ImageDraw.Draw(overlay)
    fuente = _fuente(11)

    paso = 50
    for x in range(0, w, paso):
        color = (0, 255, 255, 160) if x % 100 == 0 else (0, 255, 255, 75)
        dib.line([(x, 0), (x, h)], fill=color, width=1)
        if x % 100 == 0 or w < 450:
            dib.text((x + 2, 2), str(x), fill=(255, 255, 0, 230), font=fuente)
    for y in range(0, h, paso):
        color = (0, 255, 255, 160) if y % 100 == 0 else (0, 255, 255, 75)
        dib.line([(0, y), (w, y)], fill=color, width=1)
        if y % 100 == 0 or h < 450:
            dib.text((2, y + 2), str(y), fill=(255, 255, 0, 230), font=fuente)

    combinada = Image.alpha_composite(img, overlay)
    salida.parent.mkdir(parents=True, exist_ok=True)
    combinada.save(salida, format="PNG")


def anotar_imagen(raw: Path, salida: Path, spec: dict) -> list[dict]:
    """Dibuja recuadros rojos y círculos numerados según la especificación de una imagen."""
    orig = Image.open(raw)
    tiene_alfa = orig.mode in ("RGBA", "LA") or (orig.mode == "P" and "transparency" in orig.info)
    img = orig.convert("RGBA" if tiene_alfa else "RGB")
    w_raw, h_raw = img.size

    scale = int(spec.get("scale", _escala_por_defecto(w_raw, h_raw)))
    if scale > 1:
        img = img.resize((w_raw * scale, h_raw * scale), Image.Resampling.LANCZOS)

    ws, hs = img.size
    diametro = int(spec.get("diametro", max(34, min(46, round(min(ws, hs) * 0.06)))))
    grosor = int(spec.get("grosor", max(4, min(6, round(diametro * 0.11)))))
    margen = int(spec.get("margen", round(grosor * 1.2)))
    tam_fuente = int(spec.get("tam_fuente", round(diametro * 0.60)))

    rojo = ROJO if tiene_alfa else ROJO[:3]
    blanco = BLANCO if tiene_alfa else BLANCO[:3]

    dib = ImageDraw.Draw(img)
    fuente = _fuente(tam_fuente)
    circulos: list[tuple[int, int, int, int]] = []
    geometria: list[dict] = []
    r = diametro // 2

    cajas = spec.get("cajas", [])
    for n, item in enumerate(cajas, start=1):
        if isinstance(item, dict):
            x, y, w, h = item["caja"]
            pos_circulo = item.get("pos_circulo", "tl")
            numero = item.get("n", n)
        else:
            x, y, w, h = item
            pos_circulo = "tl"
            numero = n

        x0 = round(x * scale) - margen
        y0 = round(y * scale) - margen
        x1 = round((x + w) * scale) + margen
        y1 = round((y + h) * scale) + margen

        x0c = max(x0, grosor // 2)
        y0c = max(y0, grosor // 2)
        x1c = min(x1, ws - 1 - grosor // 2)
        y1c = min(y1, hs - 1 - grosor // 2)
        x1c = max(x1c, x0c + 2)
        y1c = max(y1c, y0c + 2)

        dib.rectangle([x0c, y0c, x1c, y1c], outline=rojo, width=grosor)
        geometria.append({
            "n": numero,
            "caja_px": [x0c, y0c, x1c - x0c, y1c - y0c],
            "pos_circulo": pos_circulo,
        })

    for g in geometria:
        x0, y0, bw, bh = g["caja_px"]
        x1, y1 = x0 + bw, y0 + bh
        pos = g["pos_circulo"]

        if pos == "tr":
            ancla = (x1, y0)
            pasos = [(-dx, 0) for dx in range(0, max(bw - r, 1), r + 6)] + [
                (0, dy) for dy in range(0, max(bh - r, 1), r + 6)
            ]
        elif pos == "bl":
            ancla = (x0, y1)
            pasos = [(dx, 0) for dx in range(0, max(bw - r, 1), r + 6)] + [
                (0, -dy) for dy in range(0, max(bh - r, 1), r + 6)
            ]
        elif pos == "br":
            ancla = (x1, y1)
            pasos = [(-dx, 0) for dx in range(0, max(bw - r, 1), r + 6)] + [
                (0, -dy) for dy in range(0, max(bh - r, 1), r + 6)
            ]
        else:
            ancla = (x0, y0)
            pasos = [(dx, 0) for dx in range(0, max(bw - r, 1), r + 6)] + [
                (0, dy) for dy in range(0, max(bh - r, 1), r + 6)
            ]

        cx = min(max(ancla[0], r + 1), ws - r - 1)
        cy = min(max(ancla[1], r + 1), hs - r - 1)

        elegido = None
        for dx, dy in pasos:
            px = min(max(ancla[0] + dx, r + 1), ws - r - 1)
            py = min(max(ancla[1] + dy, r + 1), hs - r - 1)
            caja_c = (px - r, py - r, px + r, py + r)
            if not any(_solapan(caja_c, c) for c in circulos):
                elegido = (px, py)
                break
        if elegido:
            cx, cy = elegido

        caja_c = (cx - r, cy - r, cx + r, cy + r)
        circulos.append(caja_c)
        dib.ellipse(caja_c, fill=rojo, outline=blanco, width=BORDE_CIRCULO)
        dib.text((cx, cy), str(g["n"]), font=fuente, fill=blanco, anchor="mm")
        g["circulo_px"] = [cx, cy]

    salida.parent.mkdir(parents=True, exist_ok=True)
    img.save(salida, format="PNG", optimize=True)
    return geometria


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Anota capturas de Rice XR desde capturas_raw/.")
    parser.add_argument("imagenes", nargs="*", help="Nombres de archivo específicos a procesar.")
    parser.add_argument("--grid", action="store_true", help="Genera grillas temporales en _tmp_grid/.")
    args = parser.parse_args(argv)

    if args.grid:
        nombres = args.imagenes or sorted(p.name for p in DIR_RAW.glob("*.png"))
        for nombre in nombres:
            raw = DIR_RAW / nombre
            if not raw.exists():
                print(f"[AVISO] No existe {raw}", file=sys.stderr)
                continue
            _generar_grilla(raw, DIR_GRID / nombre)
        print(f"Grillas generadas en {DIR_GRID}")
        return 0

    if not RUTA_SPEC.exists():
        print(f"Falta el archivo de especificación: {RUTA_SPEC}", file=sys.stderr)
        return 1

    datos = json.loads(RUTA_SPEC.read_text(encoding="utf-8"))
    imagenes_spec: dict = datos.get("imagenes", {})
    nombres = args.imagenes or list(imagenes_spec.keys())

    procesadas = 0
    for nombre in nombres:
        if nombre not in imagenes_spec:
            print(f"[AVISO] {nombre} no está en {RUTA_SPEC.name}", file=sys.stderr)
            continue
        raw = DIR_RAW / nombre
        if not raw.exists():
            print(f"[ERROR] No existe captura cruda: {raw}", file=sys.stderr)
            return 1
        geom = anotar_imagen(raw, DIR_SALIDA / nombre, imagenes_spec[nombre])
        procesadas += 1
        print(f"OK {nombre:32s} ({len(geom)} cajas)")

    print(f"\nTotal anotadas: {procesadas}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
