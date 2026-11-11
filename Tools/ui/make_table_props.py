"""Génère les accessoires pixel art posés sur le tapis : gobelets du bonneteau et bille.

Usage : python make_table_props.py <dossier de sortie> [<dossier d'aperçu>]
  cup.png    gobelet retourné 26×28 (cuivre, bague dorée)
  ball.png   bille ivoire 8×8
"""
import sys
from PIL import Image

OUT = sys.argv[1]
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def band(v, pal, x, y):
    v = max(0.0, min(0.999, v)) * (len(pal) - 1)
    i = int(v)
    return pal[min(i + 1, len(pal) - 1)] if v - i > (BAYER[y % 4][x % 4] + 0.5) / 16 else pal[i]


OUTLINE = hexc("140a06")
COPPER = [hexc("3d1a0c"), hexc("6e2f14"), hexc("a24a1f"), hexc("d4763a"), hexc("f2a66a")]
GOLD = [hexc("6b4a12"), hexc("a7781e"), hexc("d9a832"), hexc("f5d66b")]
IVORY = [hexc("8c826e"), hexc("c8bea6"), hexc("ece4cf"), hexc("fffaf0")]
CLEAR = (0, 0, 0, 0)


def cup():
    """Gobelet retourné : plus étroit en haut, bague dorée en bas, reflet à gauche."""
    w, h = 26, 28
    img = Image.new("RGBA", (w, h), CLEAR)
    top_half, bottom_half = 7, 12.5
    for y in range(h):
        t = y / (h - 1)
        half = top_half + (bottom_half - top_half) * t
        x0, x1 = round(w / 2 - half), round(w / 2 + half) - 1
        for x in range(x0, x1 + 1):
            if y == 0 or x in (x0, x1) or y == h - 1:
                c = OUTLINE
            elif y >= h - 6:                                    # bague dorée
                c = GOLD[3] if y == h - 6 else GOLD[2] if y < h - 3 else GOLD[1]
            else:
                u = (x - x0) / max(1, x1 - x0)                  # 0 à gauche, 1 à droite
                light = 0.85 - 0.75 * u
                if 0.15 < u < 0.25: light = 1.0                 # reflet vertical
                c = band(light, COPPER, x, y)
            img.putpixel((x, y), c)
    return img


def ball():
    img = Image.new("RGBA", (8, 8), CLEAR)
    rows = ["..####..", ".#3322#.", "#332211#", "#322111#", "#221110#", "#211100#", ".#1100#.", "..####.."]
    pal = {"0": IVORY[0], "1": IVORY[1], "2": IVORY[2], "3": IVORY[3], "#": OUTLINE}
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".": img.putpixel((x, y), pal[ch])
    return img


if __name__ == "__main__":
    sprites = {"cup": cup(), "ball": ball()}
    for name, img in sprites.items():
        img.save(f"{OUT}/{name}.png")
    if len(sys.argv) >= 3:
        prev = Image.new("RGBA", (90, 40), (16, 56, 34, 255))
        for i in range(3):
            prev.alpha_composite(sprites["cup"], (4 + i * 30, 4 + (0 if i != 1 else -2)))
        prev.alpha_composite(sprites["ball"], (39, 30))
        prev.resize((360, 160), Image.NEAREST).save(f"{sys.argv[2]}/apercu_gobelets.png")
    print("ok")
