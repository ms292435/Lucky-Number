"""Génère les sprites pixel art de la bannière du haut (style casino, assorti au panneau des améliorations).

Usage : python make_banner.py <dossier de sortie> [<dossier d'aperçu> <police .ttf>]
Sprites produits (taille réelle, interface 640×360) :
  banner_bg.png       bande 640×40 : velours rouge, liserés or à rivets en haut et en bas
  action_bar.png      même bande en 470×40, pour le bandeau d'actions du bas
  counter_plate.png   écran du compteur, cadre or et fond noir (9-slice, bords 4 px), 96×30
  suits_strip.png     rangée décorative 200×28 : quatre mini-cartes (pique, cœur, carreau, trèfle)
"""
import sys
from PIL import Image, ImageDraw, ImageFont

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
GOLD = [hexc("6b4a12"), hexc("a7781e"), hexc("d9a832"), hexc("f5d66b"), hexc("fff3b8")]
VELVET = [hexc("2a0711"), hexc("43101e"), hexc("5c1729"), hexc("762036")]
IVORY = [hexc("8c826e"), hexc("c8bea6"), hexc("ece4cf"), hexc("fffaf0")]
SCREEN = [hexc("050304"), hexc("0d0709"), hexc("1a0d10")]
SUIT_RED = hexc("c42a2e")
SUIT_BLACK = hexc("1a1014")
CLEAR = (0, 0, 0, 0)


def new(w, h):
    return Image.new("RGBA", (w, h), CLEAR)


def put(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c)


def gold_trim(img, y0, w):
    """Liseré or de 4 px (contour, clair, foncé, contour) avec un rivet tous les 16 px."""
    for x in range(w):
        put(img, x, y0, OUTLINE)
        put(img, x, y0 + 1, GOLD[3])
        put(img, x, y0 + 2, GOLD[1])
        put(img, x, y0 + 3, OUTLINE)
    for x in range(8, w - 4, 16):
        put(img, x, y0 + 1, GOLD[4])
        put(img, x + 1, y0 + 1, GOLD[3])
        put(img, x, y0 + 2, GOLD[2])
        put(img, x + 1, y0 + 2, GOLD[0])


def banner_bg(w=640):
    h = 40
    img = new(w, h)
    for y in range(4, h - 4):
        for x in range(w):
            # Velours : plus clair au centre de la bande, motif de losanges très discret (moquette de casino).
            v = 0.75 - 0.55 * abs(y - h / 2) / (h / 2 - 4)
            if (x + y) % 16 == 0 or (x - y) % 16 == 0: v -= 0.18
            put(img, x, y, band(v, VELVET, x, y))
    gold_trim(img, 0, w)
    gold_trim(img, h - 4, w)
    return img


def counter_plate():
    w, h = 96, 30
    img = new(w, h)
    for y in range(h):
        for x in range(w):
            if min(x, w - 1 - x) + min(y, h - 1 - y) < 2: continue
            d = min(x, y, w - 1 - x, h - 1 - y)
            if d == 0: c = OUTLINE
            elif d == 1: c = GOLD[3] if x + y < (w + h) / 2 else GOLD[1]   # biseau éclairé en haut à gauche
            elif d == 2: c = GOLD[2]
            elif d == 3: c = OUTLINE
            elif d == 4 and y < h / 2: c = SCREEN[0]                         # ombre intérieure en haut
            else: c = SCREEN[2] if (y % 2 == 0 and d > 4) else SCREEN[1]     # lignes d'écran discrètes
            put(img, x, y, c)
    return img


SUITS = {
    "spade": ["....#....", "...###...", "..#####..", ".#######.", "#########", "#########", ".##.#.##.", "....#....", "...###..."],
    "heart": [".##...##.", "####.####", "#########", "#########", ".#######.", "..#####..", "...###...", "....#...."],
    "diamond": ["....#....", "...###...", "..#####..", ".#######.", "#########", ".#######.", "..#####..", "...###...", "....#...."],
    "club": ["...###...", "..#####..", "..#####..", "##.###.##", "#########", "##.###.##", "....#....", "...###..."],
}


def mini_card(suit, color):
    w, h = 18, 24
    img = new(w, h)
    for y in range(h):
        for x in range(w):
            if (x in (0, w - 1)) and (y in (0, h - 1)): continue
            edge = x in (0, w - 1) or y in (0, h - 1)
            shade = IVORY[1] if (x == w - 2 or y == h - 2) else IVORY[3] if (x == 1 or y == 1) else IVORY[2]
            put(img, x, y, OUTLINE if edge else shade)
    pattern = SUITS[suit]
    ox, oy = (w - 9) // 2, (h - len(pattern)) // 2
    for j, row in enumerate(pattern):
        for i, ch in enumerate(row):
            if ch == "#": put(img, ox + i, oy + j, color)
    return img


def suits_strip():
    w, h = 200, 28
    img = new(w, h)
    cards = [("spade", SUIT_BLACK), ("heart", SUIT_RED), ("diamond", SUIT_RED), ("club", SUIT_BLACK)]
    gap = 10
    total = 4 * 18 + 3 * gap
    x0 = (w - total) // 2
    mid = h // 2
    # Filets dorés de part et d'autre, style Art déco.
    for x in list(range(2, x0 - 4)) + list(range(x0 + total + 4, w - 2)):
        put(img, x, mid - 2, OUTLINE)
        put(img, x, mid - 1, GOLD[3])
        put(img, x, mid, GOLD[1])
        put(img, x, mid + 1, OUTLINE)
    for i, (suit, color) in enumerate(cards):
        img.alpha_composite(mini_card(suit, color), (x0 + i * (18 + gap), 2))
        if i < 3:  # petit losange or entre deux cartes
            cx = x0 + i * (18 + gap) + 18 + gap // 2 - 1
            for dy in range(-2, 3):
                for dx in range(-2, 3):
                    if abs(dx) + abs(dy) <= 2:
                        put(img, cx + dx, mid + dy, OUTLINE if abs(dx) + abs(dy) == 2 else GOLD[3] if dy < 0 else GOLD[2])
    return img


def build_all():
    sprites = {"banner_bg": banner_bg(), "action_bar": banner_bg(470), "counter_plate": counter_plate(), "suits_strip": suits_strip()}
    for name, img in sprites.items():
        img.save(f"{OUT}/{name}.png")
    return sprites


def preview(sprites, preview_dir, font_path):
    """Aperçu de la bannière avec le compteur et le titre (×2)."""
    img = sprites["banner_bg"].copy()
    img.alpha_composite(sprites["counter_plate"], (8, 5))
    img.alpha_composite(sprites["suits_strip"], ((470 - 200) // 2 + 40, 6))
    f14, f7 = ImageFont.truetype(font_path, 14), ImageFont.truetype(font_path, 7)
    d = ImageDraw.Draw(img)
    d.fontmode = "1"
    d.text((17, 12), "123", font=f14, fill=GOLD[3])
    d.text((57, 19), "/ 777", font=f7, fill=IVORY[2])
    d.text((640 - 6 + 1, 7), "THE CROUPIER'S", font=f7, fill=OUTLINE, anchor="ra")
    d.text((640 - 6, 6), "THE CROUPIER'S", font=f7, fill=GOLD[3], anchor="ra")
    d.text((640 - 6 + 1, 17), "777", font=f14, fill=OUTLINE, anchor="ra")
    d.text((640 - 6, 16), "777", font=f14, fill=GOLD[3], anchor="ra")
    img.resize((img.width * 2, img.height * 2), Image.NEAREST).save(f"{preview_dir}/apercu_banniere.png")


if __name__ == "__main__":
    s = build_all()
    if len(sys.argv) >= 4:
        preview(s, sys.argv[2], sys.argv[3])
    print("ok")
