"""Calcula la página de cada entrada de índice (la última donde aparece su texto) y de cada marcador de un PDF."""
import json
import re
import sys

try:
    import pymupdf as fitz
except ImportError:
    import fitz


def normalizar(s):
    """Colapsa espacios y espacios duros para comparar texto."""
    return re.sub(r"\s+", " ", s.replace("\u00a0", " ")).strip()


def main():
    pdf, entradas, salida = sys.argv[1:4]
    textos = json.load(open(entradas, encoding="utf-8"))
    doc = fitz.open(pdf)
    paginas = [normalizar(p.get_text()) for p in doc]
    resultado = {}
    for t in textos:
        n = normalizar(t)
        encontrada = None
        for i, p in enumerate(paginas):
            if n in p:
                encontrada = i + 1
        if encontrada is not None:
            resultado[t] = encontrada
    # LibreOffice exporta el guion bajo de los marcadores como «5F».
    marcas = {n.replace("5F", "_"): d["page"] + 1 for n, d in doc.resolve_names().items() if d.get("page", -1) >= 0}
    json.dump({"entradas": resultado, "marcas": marcas}, open(salida, "w", encoding="utf-8"), ensure_ascii=False)


main()
