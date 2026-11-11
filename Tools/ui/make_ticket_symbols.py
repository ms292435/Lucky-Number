"""Génère les symboles cachés sous les ronds du ticket à gratter : 7 rouge et croix rouge (13×13, pixel art).

Usage : python make_ticket_symbols.py <dossier de sortie> [<dossier d'aperçu>]
Même rouge que le texte « LOTTERY » du ticket. Pour les redessiner toi-même, remplace simplement les PNG.
"""
import sys
from PIL import Image

OUT = sys.argv[1]
RED = (196, 30, 46, 255)
DARK = (110, 0, 30, 255)     # contour, proche du bordeaux du ticket
LIGHT = (240, 80, 80, 255)   # reflet

SEVEN = [
    ".............",
    ".###########.",
    ".#lllllllll#.",
    ".#rrrrrrrrr#.",
    ".######rrr##.",
    "......#rrr#..",
    ".....#rrr#...",
    ".....#rrr#...",
    "....#rrr#....",
    "....#rrr#....",
    "...#rrr#.....",
    "...#####.....",
    ".............",
]

CROSS = [
    ".............",
    ".###.....###.",
    ".#lr#...#rr#.",
    ".#rrr#.#rrr#.",
    "..#rrr#rrr#..",
    "...#rrrrr#...",
    "....#rrr#....",
    "...#rrrrr#...",
    "..#rrr#rrr#..",
    ".#rrr#.#rrr#.",
    ".#rr#...#rr#.",
    ".###.....###.",
    ".............",
]


def draw(rows):
    img = Image.new("RGBA", (13, 13), (0, 0, 0, 0))
    pal = {"#": DARK, "r": RED, "l": LIGHT}
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in pal: img.putpixel((x, y), pal[ch])
    return img


if __name__ == "__main__":
    seven, cross = draw(SEVEN), draw(CROSS)
    seven.save(f"{OUT}/ticket_seven.png")
    cross.save(f"{OUT}/ticket_cross.png")
    if len(sys.argv) >= 3:
        prev = Image.new("RGBA", (40, 17), (255, 248, 222, 255))
        prev.alpha_composite(seven, (3, 2)); prev.alpha_composite(cross, (23, 2))
        prev.resize((320, 136), Image.NEAREST).save(f"{sys.argv[2]}/apercu_symboles.png")
    print("ok")
