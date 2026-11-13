"""Génère le caisson de la machine à sous du mini-jeu (pixel art, assorti à la bannière et au panneau).

Usage : python make_slot_cabinet.py <dossier de sortie> <police .ttf> [<dossier d'aperçu> <dossier Assets/Art>]
Sprite produit : slot_cabinet.png, 300×148, à poser autour des rouleaux (menu « Installer le caisson de la machine à sous »).
  - trois fenêtres transparentes de 64×80, centrées à -80 / 0 / +80 px : les rouleaux se voient au travers ;
  - enseigne « 777 » à ampoules en haut, bac à pièces en bas, levier à droite.
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_banner import OUTLINE, GOLD, VELVET, SCREEN, CLEAR, band, new, put, hexc  # noqa: E402

OUT, FONT = sys.argv[1], sys.argv[2]
PREVIEW = sys.argv[3] if len(sys.argv) > 3 else None
ART = sys.argv[4] if len(sys.argv) > 4 else None

W, H = 300, 148
CX = W // 2                   # centre des rouleaux
WIN_W, WIN_H, WIN_TOP = 64, 80, 34
WIN_X = [CX - 80, CX, CX + 80]  # centres des trois fenêtres
BODY_X0, BODY_X1 = CX - 136, CX + 136
RED = [hexc("3a0a12"), hexc("5c1220"), hexc("8a1d30"), hexc("b8323f")]
CHROME = [hexc("3c3f48"), hexc("7c8090"), hexc("c4c8d4"), hexc("f2f4f8")]
BULB_ON, BULB_OFF = GOLD[4], GOLD[1]


def rect(img, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            put(img, x, y, c)


def bevel(img, x0, y0, x1, y1, light, dark):
    """Cadre de 3 px : contour, clair en haut/gauche, foncé en bas/droite."""
    for x in range(x0, x1):
        put(img, x, y0, OUTLINE); put(img, x, y1 - 1, OUTLINE)
        put(img, x, y0 + 1, light); put(img, x, y1 - 2, dark)
    for y in range(y0, y1):
        put(img, x0, y, OUTLINE); put(img, x1 - 1, y, OUTLINE)
        put(img, x0 + 1, y, light); put(img, x1 - 2, y, dark)


def cabinet():
    img = new(W, H)

    # Corps rouge laqué, coins du haut arrondis.
    r = 8
    for y in range(8, H):
        for x in range(BODY_X0, BODY_X1):
            if y < 8 + r and ((x < BODY_X0 + r and (x - BODY_X0 - r) ** 2 + (y - 8 - r) ** 2 > r * r) or
                              (x > BODY_X1 - 1 - r and (x - BODY_X1 + 1 + r) ** 2 + (y - 8 - r) ** 2 > r * r)):
                continue
            shade = 0.85 - 0.5 * abs(x - CX) / (BODY_X1 - CX) - 0.25 * (y / H)
            put(img, x, y, band(shade, RED, x, y))
    # Contour et liseré or du corps.
    for y in range(8, H):
        for x in range(BODY_X0, BODY_X1):
            if img.getpixel((x, y))[3] == 0:
                continue
            edge = any(not (0 <= x + dx < W and 0 <= y + dy < H) or img.getpixel((x + dx, y + dy))[3] == 0
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge or y == H - 1:
                put(img, x, y, OUTLINE)
    for x in range(BODY_X0 + 4, BODY_X1 - 4):
        put(img, x, 10, GOLD[3])
    for y in range(14, H - 2):
        put(img, BODY_X0 + 1, y, GOLD[2]); put(img, BODY_X1 - 2, y, GOLD[0])

    # Enseigne « 777 » à ampoules.
    mx0, mx1, my0, my1 = CX - 70, CX + 70, 2, 30
    rect(img, mx0, my0, mx1, my1, SCREEN[1])
    bevel(img, mx0, my0, mx1, my1, GOLD[3], GOLD[1])
    for i, x in enumerate(range(mx0 + 5, mx1 - 3, 6)):
        put(img, x, my0 + 3, BULB_ON if i % 2 == 0 else BULB_OFF)
        put(img, x, my1 - 4, BULB_OFF if i % 2 == 0 else BULB_ON)
    d = ImageDraw.Draw(img)
    d.fontmode = "1"
    f = ImageFont.truetype(FONT, 14)
    d.text((CX + 1, 10), "777", font=f, fill=OUTLINE, anchor="ma")
    d.text((CX, 9), "777", font=f, fill=hexc("c42a2e"), anchor="ma")

    # Fenêtres des rouleaux : biseau or, intérieur transparent.
    for wx in WIN_X:
        x0, x1 = wx - WIN_W // 2, wx + WIN_W // 2
        y0, y1 = WIN_TOP, WIN_TOP + WIN_H
        bevel(img, x0 - 4, y0 - 4, x1 + 4, y1 + 4, GOLD[3], GOLD[1])
        for y in range(y0 - 1, y1 + 1):
            for x in range(x0 - 1, x1 + 1):
                put(img, x, y, OUTLINE)
        for y in range(y0, y1):
            for x in range(x0, x1):
                img.putpixel((x, y), CLEAR)
    # Flèches de la ligne gagnante, de chaque côté.
    mid = WIN_TOP + WIN_H // 2
    for k in range(4):
        for dy in range(-k, k + 1):
            put(img, WIN_X[0] - 40 + k, mid + dy, GOLD[3])
            put(img, WIN_X[2] + 40 - k, mid + dy, GOLD[3])

    # Bac à pièces.
    ty0 = WIN_TOP + WIN_H + 10
    rect(img, CX - 44, ty0, CX + 44, ty0 + 14, SCREEN[0])
    bevel(img, CX - 46, ty0 - 2, CX + 46, ty0 + 16, GOLD[3], GOLD[1])
    for x in range(CX - 40, CX + 40, 9):           # quelques pièces dans le bac
        put(img, x, ty0 + 11, GOLD[3]); put(img, x + 1, ty0 + 11, GOLD[2])
        put(img, x, ty0 + 12, GOLD[2]); put(img, x + 1, ty0 + 12, GOLD[1])
    # Fente à pièces à gauche, petits boutons à droite.
    rect(img, BODY_X0 + 14, ty0 + 3, BODY_X0 + 30, ty0 + 6, OUTLINE)
    bevel(img, BODY_X0 + 11, ty0, BODY_X0 + 33, ty0 + 9, GOLD[2], GOLD[0])
    for i, c in enumerate((hexc("c42a2e"), GOLD[3], hexc("2aa35b"))):
        bx = BODY_X1 - 34 + i * 9
        rect(img, bx, ty0 + 2, bx + 6, ty0 + 7, c)
        for x in range(bx, bx + 6):
            put(img, x, ty0 + 7, OUTLINE)

    # Levier chromé à droite, boule rouge en haut.
    lx = BODY_X1 + 6
    rect(img, BODY_X1 - 1, 58, lx + 2, 70, CHROME[1])       # support
    bevel(img, BODY_X1 - 1, 56, lx + 3, 72, CHROME[2], CHROME[0])
    for y in range(22, 60):
        put(img, lx - 1, y, OUTLINE); put(img, lx, y, CHROME[3]); put(img, lx + 1, y, CHROME[1]); put(img, lx + 2, y, OUTLINE)
    for y in range(-6, 7):
        for x in range(-6, 7):
            dd = x * x + y * y
            if dd <= 36:
                c = OUTLINE if dd > 25 else (hexc("ff8a8a") if (x + 2) ** 2 + (y + 2) ** 2 <= 4 else hexc("c42a2e"))
                put(img, lx + 1 + x, 18 + y, c)
    return img


if __name__ == "__main__":
    cab = cabinet()
    cab.save(f"{OUT}/slot_cabinet.png")
    if PREVIEW and ART:
        # Aperçu : tapis du gros plan, rouleaux sombres avec des symboles (×3), caisson par-dessus, ×2.
        felt = Image.open(f"{ART}/Decor/table_closeup.png").convert("RGBA")
        fx, fy = felt.width // 2, felt.height // 2
        bg = felt.crop((fx - 180, fy - 120, fx + 180, fy + 140))
        cx, cy = 180, 130 - 14 + 10
        syms = ["LuckySeven", "Cherries", "Bell"]
        for i, wx in enumerate((-80, 0, 80)):
            x0, y0 = cx + wx - 32, cy - 40
            for y in range(y0, y0 + 80):
                for x in range(x0, x0 + 64):
                    bg.putpixel((x, y), (20, 20, 26, 255))
            s = Image.open(f"{ART}/PixelJackpot/Slot_Symbols/{syms[i]}.png").convert("RGBA").resize((48, 48), Image.NEAREST)
            bg.alpha_composite(s, (x0 + 8, cy - 24))
        bg.alpha_composite(cab, (cx - W // 2, cy - H // 2))
        bg.resize((bg.width * 2, bg.height * 2), Image.NEAREST).save(f"{PREVIEW}/apercu_machine_a_sous.png")
    print("ok")
