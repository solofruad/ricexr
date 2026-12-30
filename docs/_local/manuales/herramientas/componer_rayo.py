"""Compone 35-gesto-rayo-pasos.png: los dos pasos del rayo con una ampliación de los dedos.

En la foto completa apenas se distingue si las yemas están separadas o juntas. Cada panel lleva
una lupa sobre las yemas y un rótulo que dice en qué estado están.

Uso: python herramientas/componer_rayo.py
"""
from __future__ import annotations

from PIL import Image, ImageDraw, ImageFont

from anotar import DIR_RAW, DIR_SALIDA

ROJO = (224, 0, 0)
BLANCO = (255, 255, 255)
TEXTO = (38, 38, 38)

PANELES = [
    ("35a-gesto-rayo-apuntar.jpg", "Dedos separados", "el rayo solo apunta"),
    ("35b-gesto-rayo-pinzar.jpg", "Dedos juntos", "se activa la pinza"),
]
RECORTE_SUPERIOR = 95      # franja negra sin contenido
CENTRO_YEMAS, RADIO_YEMAS = (522, 760), 88
CENTRO_LUPA, RADIO_LUPA = (258, 1092), 236
ALTO_ROTULO, SEPARACION = 138, 36
SUAVIZADO = 3              # los trazos se dibujan ampliados y se reducen


def _fuente(nombre: str, tam: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(rf"C:\Windows\Fonts\{nombre}", tam)


def _panel(archivo: str, numero: int, titulo: str, detalle: str) -> Image.Image:
    foto = Image.open(DIR_RAW / archivo).convert("RGB")
    ancho, alto = foto.size
    k = SUAVIZADO
    (yx, yy), (lx, ly) = CENTRO_YEMAS, CENTRO_LUPA

    lienzo = foto.resize((ancho * k, alto * k), Image.Resampling.LANCZOS)
    dib = ImageDraw.Draw(lienzo)

    # Línea entre los bordes de los dos círculos.
    dx, dy = lx - yx, ly - yy
    dist = (dx * dx + dy * dy) ** 0.5
    ux, uy = dx / dist, dy / dist
    dib.line([((yx + ux * RADIO_YEMAS) * k, (yy + uy * RADIO_YEMAS) * k),
              ((lx - ux * RADIO_LUPA) * k, (ly - uy * RADIO_LUPA) * k)], fill=ROJO, width=6 * k)
    dib.ellipse([(yx - RADIO_YEMAS) * k, (yy - RADIO_YEMAS) * k,
                 (yx + RADIO_YEMAS) * k, (yy + RADIO_YEMAS) * k], outline=ROJO, width=6 * k)

    lado = 2 * RADIO_LUPA * k
    lupa = foto.crop((yx - RADIO_YEMAS, yy - RADIO_YEMAS, yx + RADIO_YEMAS, yy + RADIO_YEMAS))
    lupa = lupa.resize((lado, lado), Image.Resampling.LANCZOS)
    mascara = Image.new("L", (lado, lado), 0)
    ImageDraw.Draw(mascara).ellipse([0, 0, lado - 1, lado - 1], fill=255)
    esquina = ((lx - RADIO_LUPA) * k, (ly - RADIO_LUPA) * k)
    lienzo.paste(lupa, esquina, mascara)
    dib.ellipse([*esquina, esquina[0] + lado, esquina[1] + lado], outline=ROJO, width=8 * k)

    # Número del paso, con el mismo estilo que anotar.py.
    r, cx, cy = 36, 50, RECORTE_SUPERIOR + 50
    dib.ellipse([(cx - r) * k, (cy - r) * k, (cx + r) * k, (cy + r) * k],
                fill=ROJO, outline=BLANCO, width=3 * k)
    dib.text((cx * k, cy * k), str(numero), font=_fuente("arialbd.ttf", 44 * k), fill=BLANCO, anchor="mm")

    foto = lienzo.resize((ancho, alto), Image.Resampling.LANCZOS).crop((0, RECORTE_SUPERIOR, ancho, alto))
    panel = Image.new("RGB", (ancho, foto.height + ALTO_ROTULO), BLANCO)
    panel.paste(foto, (0, 0))
    dib = ImageDraw.Draw(panel)
    dib.text((ancho // 2, foto.height + 42), titulo, font=_fuente("calibrib.ttf", 58), fill=TEXTO, anchor="mm")
    dib.text((ancho // 2, foto.height + 102), detalle, font=_fuente("calibri.ttf", 52), fill=TEXTO, anchor="mm")
    return panel


def main() -> None:
    paneles = [_panel(a, n, t, d) for n, (a, t, d) in enumerate(PANELES, start=1)]
    ancho = sum(p.width for p in paneles) + SEPARACION * (len(paneles) - 1)
    imagen = Image.new("RGB", (ancho, paneles[0].height), BLANCO)
    x = 0
    for p in paneles:
        imagen.paste(p, (x, 0))
        x += p.width + SEPARACION
    salida = DIR_SALIDA / "35-gesto-rayo-pasos.png"
    imagen.save(salida, format="PNG", optimize=True)
    print(f"OK {salida.name} {imagen.size}")


if __name__ == "__main__":
    main()
