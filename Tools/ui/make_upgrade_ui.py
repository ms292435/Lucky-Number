"""Génère les sprites pixel art du panneau des améliorations (style casino).

Usage : python make_upgrade_ui.py <dossier de sortie> [<dossier d'aperçu> <police .ttf> <dossier Pixel Jackpot>]
Sprites produits (taille réelle, à afficher ×1 dans l'interface 640×360) :
  panel_frame.png         cadre bois + liseré or + tapis vert (9-slice, bords 10 px)
  sign_a/b.png            enseigne lumineuse 162×26, deux états d'ampoules pour le clignotement
  row_plate.png           plaque bordeaux à liseré or (9-slice, bords 6 px)
  icon_slot.png           cadre carré à liseré or qui accueille l'icône (24×24)
  plaque_gold/_hover/_pressed/_dark/_max.png   plaques du prix (34×14, 9-slice, bords 3 px)
  pip_on/off.png          lumières de niveau (5×5)
La police Solidus est dessinée sur une grille de 7 px : l'utiliser en taille 7 ou 14.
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
WOOD = [hexc("2a140a"), hexc("43200f"), hexc("5e3418"), hexc("7d4620")]
FELT = [hexc("071f12"), hexc("0b2b19"), hexc("103822"), hexc("164a2d")]
BURGUNDY = [hexc("2a0711"), hexc("43101e"), hexc("5c1729"), hexc("762036")]
RED = [hexc("5e0f14"), hexc("8f161d"), hexc("c42a2e")]
DARK = [hexc("1c1014"), hexc("2b1a1f"), hexc("3a262b")]
GREEN = [hexc("0d3b22"), hexc("17603a"), hexc("23824f")]
IVORY = hexc("ece4cf")
BULB_ON = [hexc("c99a3a"), hexc("f5d66b"), hexc("fff8d0")]
BULB_OFF = [hexc("3a2a14"), hexc("5a4220")]
CLEAR = (0, 0, 0, 0)


def new(w, h):
    return Image.new("RGBA", (w, h), CLEAR)


def put(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c)


def frame(w, h, layers, fill_fn, cut=2):
    """Cadre rectangulaire aux coins coupés : layers = couleurs (ou fonctions) de l'extérieur vers l'intérieur."""
    img = new(w, h)
    n = len(layers)
    for y in range(h):
        for x in range(w):
            if min(x, w - 1 - x) + min(y, h - 1 - y) < cut: continue
            d = min(x, y, w - 1 - x, h - 1 - y)
            if d < n:
                c = layers[d]
                put(img, x, y, c(x, y) if callable(c) else c)
            else:
                put(img, x, y, fill_fn(x, y))
    return img


def panel_frame():
    w, h = 32, 32
    def wood(x, y): return band(0.25 + 0.5 * ((x * 7 + y * 3) % 11) / 11, WOOD, x, y)
    def felt(x, y): return band(0.55 - 0.35 * (abs(x - w / 2) / (w / 2)) ** 2, FELT, x, y)
    return frame(w, h, [OUTLINE, wood, wood, wood, wood, GOLD[1], GOLD[3], GOLD[1], OUTLINE, FELT[0]], felt)


def row_plate():
    w, h = 24, 24
    def fill(x, y): return BURGUNDY[2] if y < h * 0.4 else BURGUNDY[1]
    return frame(w, h, [OUTLINE, GOLD[2], GOLD[3], OUTLINE, BURGUNDY[0], BURGUNDY[1]], fill)


def icon_slot():
    """Petite vitrine : liseré or biseauté, fond tapis sombre légèrement éclairé en haut."""
    w = h = 24
    def fill(x, y): return FELT[2] if y < 8 else FELT[1]
    def bevel(x, y): return GOLD[3] if x + y < w else GOLD[1]   # haut-gauche clair, bas-droite sombre
    return frame(w, h, [OUTLINE, bevel, GOLD[2], OUTLINE, FELT[0]], fill)


def plaque(pal, highlight, border=GOLD):
    """Plaque du prix : contour, biseau clair en haut, sombre en bas, centre en deux tons."""
    w, h = 34, 14
    def fill(x, y): return pal[2] if y < h / 2 else pal[1]
    def bevel(x, y):
        if y <= 1: return highlight
        if y >= h - 2: return pal[0]
        return border[2]
    return frame(w, h, [OUTLINE, bevel], fill)


def pip(lit):
    img = new(5, 5)
    for y in range(5):
        for x in range(5):
            if x in (0, 4) and y in (0, 4): continue
            edge = x in (0, 4) or y in (0, 4)
            if lit: c = OUTLINE if edge else (BULB_ON[2] if (x, y) == (1, 1) else BULB_ON[1] if x + y < 5 else BULB_ON[0])
            else: c = OUTLINE if edge else BULB_OFF[1] if (x, y) == (1, 1) else BULB_OFF[0]
            put(img, x, y, c)
    return img


def sign(phase):
    """Enseigne : plaque rouge sombre, cadre or, ampoules qui alternent selon la phase."""
    w, h = 162, 26
    def fill(x, y): return band(0.7 - 0.5 * abs(y - h / 2) / (h / 2), RED, x, y)
    img = frame(w, h, [OUTLINE, GOLD[2], GOLD[3], GOLD[1], OUTLINE], fill)
    pts = [(x, 2) for x in range(6, w - 5, 6)] + [(x, h - 3) for x in range(6, w - 5, 6)]
    pts += [(2, y) for y in range(8, h - 7, 6)] + [(w - 3, y) for y in range(8, h - 7, 6)]
    for i, (x, y) in enumerate(pts):
        pal = BULB_ON if (i + phase) % 2 == 0 else BULB_OFF
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if abs(dx) + abs(dy) == 2: continue
                put(img, x + dx, y + dy, pal[-1] if (dx, dy) == (0, 0) else pal[0])
    return img


def build_all():
    sprites = {
        "panel_frame": panel_frame(),
        "row_plate": row_plate(),
        "sign_a": sign(0),
        "sign_b": sign(1),
        "icon_slot": icon_slot(),
        "plaque_gold": plaque(GOLD[1:4], GOLD[4]),
        "plaque_hover": plaque(GOLD[2:5], IVORY),
        "plaque_pressed": plaque(GOLD[0:3], GOLD[3]),
        "plaque_dark": plaque(DARK, DARK[2], border=[None, None, GOLD[0]]),
        "plaque_max": plaque(GREEN, GREEN[2], border=[None, None, GOLD[2]]),
        "pip_on": pip(True),
        "pip_off": pip(False),
    }
    for name, img in sprites.items():
        img.save(f"{OUT}/{name}.png")
    return sprites


def nine(img, w, h, b):
    """Étire une image 9-slice à la taille voulue (pour l'aperçu)."""
    out = new(w, h)
    sw, sh = img.size
    xs = [(0, b, 0, b), (b, sw - b, b, w - b), (sw - b, sw, w - b, w)]
    ys = [(0, b, 0, b), (b, sh - b, b, h - b), (sh - b, sh, h - b, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            out.paste(img.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))
    return out


def preview(sprites, preview_dir, font_path, icons_dir):
    """Aperçu du panneau complet (170×320, agrandi ×3) avec la vraie police et les vraies icônes."""
    W, H = 170, 320
    img = nine(sprites["panel_frame"], W, H, 10)
    img.alpha_composite(sprites["sign_a"], (4, 3))
    f14, f7 = ImageFont.truetype(font_path, 14), ImageFont.truetype(font_path, 7)
    d = ImageDraw.Draw(img)
    d.fontmode = "1"
    d.text((W // 2 + 1, 17), "UPGRADES", font=f14, fill=OUTLINE, anchor="mm")
    d.text((W // 2, 16), "UPGRADES", font=f14, fill=GOLD[3], anchor="mm")
    rows = [("BIGGER STEPS", "Jackpot_Bonus/MultiplierX2", 1, 4, "3 PER COUNT", "77", "gold"),
            ("SPEED", "Lucky_Charms/Star", 0, 4, "EVERY 0.8 S", "17", "gold"),
            ("FOCUS", "Lucky_Charms/Horseshoe", 2, 5, "1 IN 40 COUNTS", "87", "dark"),
            ("SORE LOSER", "Lucky_Charms/Heart", 0, 5, "LOSE 18 PERCENT", "17", "gold"),
            ("SMART SCRATCHER", "Jackpot_Bonus/ScratchCard", 0, 3, "TICKETS 3 CHEAPER", "37", "dark"),
            ("BRIBE", "Coins_Cash/MoneyBag", 0, 3, "SKIP A GAME FOR 77", "47", "gold"),
            ("LUCKY SEVENS", "Slot_Symbols/LuckySeven", 3, 3, "BONUS 3 ON SEVENS", "MAX", "max")]
    text_color = {"gold": OUTLINE, "dark": hexc("8c7e6a"), "max": GOLD[3]}
    for i, (name, icon, lvl, mx, eff, price, state) in enumerate(rows):
        y = 32 + i * 40
        img.alpha_composite(nine(sprites["row_plate"], 162, 38, 6), (4, y))
        img.alpha_composite(sprites["icon_slot"], (9, y + 7))
        img.alpha_composite(Image.open(f"{icons_dir}/{icon}.png").convert("RGBA"), (13, y + 11))
        d.text((39, y + 4), name, font=f7, fill=OUTLINE)
        d.text((38, y + 3), name, font=f7, fill=GOLD[3])
        for p in range(mx):
            img.alpha_composite(sprites["pip_on" if p < lvl else "pip_off"], (38 + p * 7, y + 15))
        img.alpha_composite(sprites[f"plaque_{state}"], (4 + 162 - 5 - 34, y + 12))
        d.text((4 + 162 - 5 - 17, y + 19), price, font=f7, fill=text_color[state], anchor="mm")
        d.text((38, y + 25), eff, font=f7, fill=IVORY)
    img.resize((W * 3, H * 3), Image.NEAREST).save(f"{preview_dir}/apercu_ameliorations.png")


if __name__ == "__main__":
    s = build_all()
    if len(sys.argv) >= 5:
        preview(s, sys.argv[2], sys.argv[3], sys.argv[4])
    print("ok")
