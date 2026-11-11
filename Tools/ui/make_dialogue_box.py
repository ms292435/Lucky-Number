"""Génère la boîte de dialogue du Croupier (pixel art, assortie à la bannière et au panneau).

Usage : python make_dialogue_box.py <dossier de sortie> [<dossier d'aperçu> <police .ttf> <dossier Assets/Art>]
Sprites produits (taille réelle, interface 640×360) :
  dialogue_box.png    cadre 470×40 : écran noir aux coins arrondis, double liseré or (9-slice, bords 8 px)
  name_plate.png      étiquette 64×14 « CROUPIER » posée à cheval sur le bord haut (velours, cadre or)
  dialogue_tail.png   pointe 12×8 vers le haut, en direction du Croupier
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_banner import OUTLINE, GOLD, VELVET, IVORY, SCREEN, CLEAR, band, new, put, hexc  # noqa: E402

OUT = sys.argv[1]
INK = hexc("0b0608")


def rounded_frame(w, h, fill_fn):
    """Cadre or arrondi (contour, or clair, or foncé, contour) autour d'un écran sombre."""
    img = new(w, h)
    r = 4  # rayon des coins

    def inside(x, y, inset):
        # Rectangle aux coins coupés en arc : distance aux coins arrondie.
        x0, y0, x1, y1 = inset, inset, w - 1 - inset, h - 1 - inset
        if not (x0 <= x <= x1 and y0 <= y <= y1):
            return False
        rr = max(0, r - inset)
        for cx, cy in ((x0 + rr, y0 + rr), (x1 - rr, y0 + rr), (x0 + rr, y1 - rr), (x1 - rr, y1 - rr)):
            if (x < x0 + rr or x > x1 - rr) and (y < y0 + rr or y > y1 - rr):
                if (x - cx) ** 2 + (y - cy) ** 2 > rr * rr + rr:
                    return False
        return True

    for y in range(h):
        for x in range(w):
            if not inside(x, y, 0):
                continue
            if not inside(x, y, 1):
                c = OUTLINE
            elif not inside(x, y, 2):
                c = GOLD[3] if y < h / 2 else GOLD[2]
            elif not inside(x, y, 3):
                c = GOLD[1]
            elif not inside(x, y, 4):
                c = OUTLINE
            else:
                c = fill_fn(x, y)
            put(img, x, y, c)
    return img


def dialogue_box(w=470, h=40):
    def screen(x, y):
        # Écran noir légèrement éclairci vers le haut, comme une ardoise de croupier.
        v = 0.65 - 0.6 * (y - 4) / (h - 8)
        return band(v, SCREEN, x, y)

    img = rounded_frame(w, h, screen)
    # Fin liseré ivoire à l'intérieur, en haut : se lit comme une « fenêtre » de texte.
    for x in range(8, w - 8):
        put(img, x, 5, SCREEN[2])
    return img


def name_plate(w=64, h=14):
    def velvet(x, y):
        return band(0.85 - 0.5 * abs(y - h / 2) / (h / 2), VELVET, x, y)

    img = new(w, h)
    for y in range(h):
        for x in range(w):
            edge = x in (0, w - 1) or y in (0, h - 1)
            corner = (x in (0, w - 1)) and (y in (0, h - 1))
            if corner:
                continue
            if edge:
                c = OUTLINE
            elif x in (1, w - 2) or y in (1, h - 2):
                c = GOLD[3] if y < h / 2 else GOLD[1]
            else:
                c = velvet(x, y)
            put(img, x, y, c)
    return img


def dialogue_tail(w=18, h=13):
    """Pointe de bulle vers le Croupier. Ses 4 rangées du bas recouvrent le liseré du haut de la boîte
    (poser le sprite 4 px plus bas que le bord) : l'écran noir se prolonge dans la pointe, comme une bulle de BD."""
    img = new(w, h)
    for y in range(h):
        half = (y + 1.5) * (w / 2) / h
        for x in range(w):
            d = abs(x + 0.5 - w / 2)
            if d > half:
                continue
            if y >= h - 4:
                # Raccord avec le cadre : contour/or seulement sur les bords obliques.
                c = OUTLINE if d > half - 1 else (GOLD[3] if d > half - 2 else (GOLD[1] if d > half - 3 else SCREEN[2]))
            elif d > half - 1:
                c = OUTLINE
            elif d > half - 2:
                c = GOLD[3]
            elif d > half - 3:
                c = GOLD[1]
            else:
                c = SCREEN[2]
            put(img, x, y, c)
    return img


def build_all():
    sprites = {"dialogue_box": dialogue_box(), "name_plate": name_plate(),
               "dialogue_tail": dialogue_tail()}
    for name, img in sprites.items():
        img.save(f"{OUT}/{name}.png")
    return sprites


def preview(s, preview_dir, font_path, art):
    """Bas de l'écran (scène + boîte) en ancien et nouveau style, côte à côte, ×2."""
    f7 = ImageFont.truetype(font_path, 7)

    def scene():
        img = Image.new("RGBA", (470, 320), (0, 0, 0, 255))
        bg = Image.open(f"{art}/Decor/casino_background.png").convert("RGBA")
        img.alpha_composite(bg, (0, 0))
        cr = Image.open(f"{art}/croupier_game.png").convert("RGBA")
        cr = cr.resize((cr.width * 2, cr.height * 2), Image.NEAREST)
        table = Image.open(f"{art}/Decor/casino_table.png").convert("RGBA")
        img.alpha_composite(table, ((470 - 400) // 2, 280 - 4 - 176))
        img.alpha_composite(cr, ((470 - cr.width) // 2, 280 - 4 - 176 - 60))
        return img

    line = "WELL WELL... A PRIME NUMBER. CARE FOR A LITTLE GAME?"

    # Ancien : la même bande que la bannière.
    old = scene()
    old.alpha_composite(Image.open(f"{art}/UI/Banner/action_bar.png").convert("RGBA"), (0, 280))
    d = ImageDraw.Draw(old)
    d.fontmode = "1"
    d.text((10, 286), "CROUPIER", font=f7, fill=GOLD[3])
    d.text((10, 297), line, font=f7, fill=IVORY[2])

    # Nouveau : écran noir, étiquette, pointe vers le Croupier.
    new_ = scene()
    new_.alpha_composite(s["dialogue_box"], (0, 280))
    new_.alpha_composite(s["dialogue_tail"], ((470 - 18) // 2, 280 - 13 + 4))
    new_.alpha_composite(s["name_plate"], (10, 280 - 7))
    d = ImageDraw.Draw(new_)
    d.fontmode = "1"
    d.text((10 + 8 + 1, 280 - 7 + 4), "CROUPIER", font=f7, fill=OUTLINE)
    d.text((10 + 8, 280 - 7 + 3), "CROUPIER", font=f7, fill=GOLD[3])
    d.text((12, 280 + 15), line, font=f7, fill=IVORY[2])

    crop = (0, 120, 470, 320)
    a, b = old.crop(crop), new_.crop(crop)
    sheet = Image.new("RGBA", (470, a.height * 2 + 6), (40, 30, 40, 255))
    sheet.alpha_composite(a, (0, 0))
    sheet.alpha_composite(b, (0, a.height + 6))
    sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST).save(f"{preview_dir}/apercu_dialogue.png")


if __name__ == "__main__":
    s = build_all()
    if len(sys.argv) >= 5:
        preview(s, sys.argv[2], sys.argv[3], sys.argv[4])
    print("ok")
