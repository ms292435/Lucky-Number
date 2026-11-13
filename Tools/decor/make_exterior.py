"""Génère la façade du casino (scène d'introduction), en pixel art provisoire, assortie au reste du décor.

Usage : python make_exterior.py <dossier de sortie> <police .ttf> [<dossier d'aperçu>] [--all]
Par défaut, seule casino_dawn.png est écrite : la façade, la porte et le panneau de l'intro ont pu être retouchés
à la main, --all les réécrit aussi.
Sprites produits (taille réelle, interface 640×360) :
  casino_exterior.png  640×360 : ciel de nuit, façade en briques bordeaux, enseigne à ampoules, auvent, trottoir
  intro_door.png       72×100  : double porte en bois à cadre doré et hublots éclairés (cliquable : entrer)
  intro_sign.png       52×70   : chevalet à ardoise « READ ME » (cliquable : l'introduction)
  casino_dawn.png      640×360 : la même façade au lever du jour (scène de fin), porte et chevalet compris,
                       enseigne, fenêtres et lanternes éteintes
"""
import random
import sys
from PIL import Image, ImageDraw, ImageFont

ALL = "--all" in sys.argv
ARGS = [a for a in sys.argv[1:] if a != "--all"]
OUT, FONT = ARGS[0], ARGS[1]
PREVIEW = ARGS[2] if len(ARGS) > 2 else None
W, H = 640, 360
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def band(v, pal, x, y):
    v = max(0.0, min(0.999, v)) * (len(pal) - 1)
    i = int(v)
    return pal[min(i + 1, len(pal) - 1)] if v - i > (BAYER[y % 4][x % 4] + 0.5) / 16 else pal[i]


OUTLINE = hexc("140a06")
SKY = [hexc("07060f"), hexc("0d0b1e"), hexc("16122e"), hexc("221a40")]
BRICK = [hexc("2a0b12"), hexc("3d1119"), hexc("521823"), hexc("68202e")]
MORTAR = hexc("1c0a0e")
STONE = [hexc("15121a"), hexc("221e28"), hexc("2f2a36"), hexc("3d3746")]
GOLD = [hexc("6b4a12"), hexc("a7781e"), hexc("d9a832"), hexc("f5d66b"), hexc("fff3b8")]
WOOD = [hexc("24130a"), hexc("3d2010"), hexc("5e3418"), hexc("8a4b22")]
VELVET = [hexc("43101e"), hexc("762036"), hexc("a33049")]
WARM = [hexc("8a4b12"), hexc("d98a2a"), hexc("ffc65a"), hexc("fff0b0")]
BULB_ON, BULB_OFF = hexc("fff3b8"), hexc("a7781e")
CHALK = [hexc("1e2a24"), hexc("26352d"), hexc("e8e4d8")]
CLEAR = (0, 0, 0, 0)
DAWN_SKY = [hexc("1c2350"), hexc("3b3a78"), hexc("8a4e86"), hexc("d9707a"), hexc("f4a35c"), hexc("ffd38a")]
GLASS = [hexc("1a1c2c"), hexc("2c3550"), hexc("5a6688")]

FACADE = (110, 52, 530, 306)   # x0, y0, x1, y1 du bâtiment
STREET_Y = 306
DOOR_POS = (284, 206)          # coin haut-gauche de la porte (72×100)
SIGN_POS = (196, 238)          # coin haut-gauche du chevalet (52×70)


def put(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height and c[3]:
        img.putpixel((x, y), c)


def rect(img, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            put(img, x, y, c)


def frame(img, x0, y0, x1, y1, light=GOLD[3], dark=GOLD[1]):
    """Cadre doré de 3 px : contour, or clair en haut/gauche, or foncé en bas/droite."""
    for x in range(x0, x1):
        put(img, x, y0, OUTLINE); put(img, x, y1 - 1, OUTLINE)
        put(img, x, y0 + 1, light); put(img, x, y1 - 2, dark)
    for y in range(y0, y1):
        put(img, x0, y, OUTLINE); put(img, x1 - 1, y, OUTLINE)
        put(img, x0 + 1, y, light); put(img, x1 - 2, y, dark)


def text(img, xy, s, size, fill, shadow=OUTLINE, anchor="la"):
    d = ImageDraw.Draw(img)
    d.fontmode = "1"
    f = ImageFont.truetype(FONT, size)
    if shadow:
        d.text((xy[0] + 1, xy[1] + 1), s, font=f, fill=shadow, anchor=anchor)
    d.text(xy, s, font=f, fill=fill, anchor=anchor)


def background(dawn=False):
    img = Image.new("RGBA", (W, H), SKY[0])
    rnd = random.Random(7)
    if dawn:
        # Aube : bleu nuit en haut, rose puis orange vers l'horizon, soleil qui se lève à droite, dernières étoiles.
        for y in range(STREET_Y):
            for x in range(W):
                img.putpixel((x, y), band((y / STREET_Y) ** 1.4, DAWN_SKY, x, y))
        for _ in range(25):
            x, y = rnd.randrange(W), rnd.randrange(60)
            img.putpixel((x, y), hexc("8f8fc0"))
        for y in range(-26, 1):
            for x in range(-26, 27):
                dd = x * x + y * y
                if dd <= 26 * 26:
                    put(img, 585 + x, STREET_Y - 1 + y, hexc("fff2c4") if dd < 22 * 22 else hexc("ffd38a"))
    else:
        # Nuit : ciel plus clair vers l'horizon, étoiles, lune.
        for y in range(STREET_Y):
            for x in range(W):
                img.putpixel((x, y), band(0.15 + 0.85 * y / STREET_Y, SKY, x, y))
        for _ in range(90):
            x, y = rnd.randrange(W), rnd.randrange(150)
            img.putpixel((x, y), hexc("cfc8e8") if rnd.random() < 0.3 else hexc("6a6290"))
        for y in range(-9, 10):
            for x in range(-9, 10):
                if x * x + y * y <= 81 and (x + 4) ** 2 + (y - 2) ** 2 > 60:
                    put(img, 580 + x, 40 + y, hexc("e8e2c8"))

    # Façade en briques.
    x0, y0, x1, y1 = FACADE
    for y in range(y0, y1):
        for x in range(x0, x1):
            row = (y - y0) // 6
            off = 0 if row % 2 == 0 else 6
            if (y - y0) % 6 == 5 or (x - x0 + off) % 12 == 11:
                c = MORTAR
            else:
                c = band(0.55 + 0.25 * ((x * 7 + row * 13) % 5) / 5 - 0.35 * (y - y0) / (y1 - y0), BRICK, x, y)
            img.putpixel((x, y), c)
    for y in range(y0, y1):                       # contours du bâtiment
        put(img, x0, y, OUTLINE); put(img, x1 - 1, y, OUTLINE)
    # Corniche dorée en haut.
    rect(img, x0 - 6, y0 - 8, x1 + 6, y0, WOOD[1])
    frame(img, x0 - 6, y0 - 8, x1 + 6, y0 + 1)

    # Enseigne à ampoules au-dessus de la porte.
    sx0, sy0, sx1, sy1 = 192, 70, 448, 118
    rect(img, sx0, sy0, sx1, sy1, VELVET[0])
    frame(img, sx0, sy0, sx1, sy1)
    for i, x in enumerate(range(sx0 + 6, sx1 - 4, 8)):
        put(img, x, sy0 + 4, BULB_OFF if dawn else (BULB_ON if i % 2 == 0 else BULB_OFF))
        put(img, x, sy1 - 5, BULB_OFF if dawn else (BULB_OFF if i % 2 == 0 else BULB_ON))
    text(img, ((sx0 + sx1) // 2, sy0 + 13), "THE CROUPIER'S 777", 14, GOLD[3], anchor="ma")
    text(img, ((sx0 + sx1) // 2, sy0 + 31), "CASINO", 7, hexc("ece4cf"), anchor="ma")

    # Fenêtres éclairées de chaque côté.
    for wx in (140, 450):
        rect(img, wx, 150, wx + 50, 230, WARM[0])
        for y in range(152, 228):
            for x in range(wx + 2, wx + 48):
                if dawn:   # vitres éteintes qui reflètent le ciel du matin
                    img.putpixel((x, y), band(0.2 + 0.7 * (1 - (y - 150) / 90) * (1 - abs(x - wx - 25) / 40), GLASS, x, y))
                else:
                    img.putpixel((x, y), band(0.35 + 0.6 * (1 - abs(x - wx - 25) / 25) * (1 - (y - 150) / 90), WARM, x, y))
        rect(img, wx + 24, 150, wx + 26, 230, WOOD[0])
        rect(img, wx, 188, wx + 50, 190, WOOD[0])
        frame(img, wx - 3, 147, wx + 53, 233)

    # Auvent de velours au-dessus de la porte, bord festonné.
    ax0, ax1, ay = 262, 378, 182
    for y in range(ay, ay + 16):
        for x in range(ax0 + (ay + 16 - y) // 3, ax1 - (ay + 16 - y) // 3):
            stripe = ((x - ax0) // 8) % 2
            img.putpixel((x, y), VELVET[2] if stripe else VELVET[1])
    for x in range(ax0 + 1, ax1 - 1):
        k = (x - ax0) % 10
        for y in range(ay + 16, ay + 16 + (3 if 2 <= k <= 7 else 1)):
            img.putpixel((x, y), VELVET[1])
    for x in range(ax0, ax1):
        put(img, x, ay - 1, OUTLINE)

    # Lanternes de part et d'autre de la porte, halo chaud au sol.
    for lx in (262, 370):
        rect(img, lx, 214, lx + 8, 228, GLASS[1] if dawn else WARM[2])
        rect(img, lx + 2, 216, lx + 6, 226, GLASS[2] if dawn else WARM[3])
        frame(img, lx - 1, 212, lx + 9, 230, GOLD[2], GOLD[0])

    # Trottoir et rue.
    for y in range(STREET_Y, H):
        for x in range(W):
            t = (y - STREET_Y) / (H - STREET_Y)
            c = band(0.7 - 0.6 * t, STONE, x, y)
            if (y - STREET_Y) % 9 == 0 or ((x + (y - STREET_Y) // 9 * 7) % 22 == 0):
                c = STONE[0]
            img.putpixel((x, y), c)
    # Lumière de la porte et des lanternes sur le trottoir.
    for y in range(STREET_Y, STREET_Y + (0 if dawn else 26)):
        for x in range(250, 390):
            if band(0.55 * (1 - abs(x - 320) / 70) * (1 - (y - STREET_Y) / 26), [hexc("000000", 0), WARM[0]], x, y)[3]:
                img.putpixel((x, y), WARM[0])
    for x in range(W):
        put(img, x, STREET_Y, OUTLINE)
    return img


def door():
    w, h = 72, 100
    img = Image.new("RGBA", (w, h), CLEAR)
    rect(img, 0, 0, w, h, WOOD[1])
    for half in (0, 1):
        x0 = 4 + half * 33
        for y in range(4, h - 2):
            for x in range(x0, x0 + 31):
                img.putpixel((x, y), band(0.35 + 0.4 * ((x - x0) / 31), WOOD, x, y))
        frame(img, x0 + 4, 30, x0 + 27, 82, GOLD[2], GOLD[0])        # panneau moulé
        for y in range(10, 24):                                        # hublot éclairé
            for x in range(x0 + 8, x0 + 23):
                if ((x - x0 - 15) / 7.5) ** 2 + ((y - 17) / 7) ** 2 <= 1:
                    img.putpixel((x, y), band(0.9 - 0.5 * (y - 10) / 14, WARM, x, y))
        put(img, x0 + (28 if half == 0 else 3), 56, GOLD[4])          # poignées
        put(img, x0 + (28 if half == 0 else 3), 57, GOLD[2])
    rect(img, 35, 2, 37, h, OUTLINE)
    frame(img, 0, 0, w, h)
    return img


def sign():
    w, h = 52, 70
    img = Image.new("RGBA", (w, h), CLEAR)
    # Pieds du chevalet.
    for y in range(40, h):
        k = (y - 40) // 5
        for x in (6 - k // 2, 7 - k // 2, w - 8 + k // 2, w - 7 + k // 2):
            put(img, x, y, WOOD[2])
    # Ardoise.
    rect(img, 2, 2, w - 2, 46, CHALK[0])
    for y in range(5, 43):
        for x in range(5, w - 5):
            img.putpixel((x, y), band(0.3 + 0.4 * (1 - y / 46), CHALK[:2], x, y))
    frame(img, 2, 2, w - 2, 46, GOLD[3], GOLD[1])
    text(img, (w // 2, 9), "READ", 7, CHALK[2], shadow=None, anchor="ma")
    text(img, (w // 2, 19), "ME", 7, CHALK[2], shadow=None, anchor="ma")
    return img


if __name__ == "__main__":
    bg, d, s = background(), door(), sign()
    if ALL:
        bg.save(f"{OUT}/casino_exterior.png")
        d.save(f"{OUT}/intro_door.png")
        s.save(f"{OUT}/intro_sign.png")
    dawn = background(dawn=True)
    dawn.alpha_composite(d, DOOR_POS)
    dawn.alpha_composite(s, SIGN_POS)
    dawn.save(f"{OUT}/casino_dawn.png")
    if PREVIEW:
        dawn.resize((W * 2, H * 2), Image.NEAREST).save(f"{PREVIEW}/apercu_aube.png")
    if PREVIEW:
        p = bg.copy()
        p.alpha_composite(d, DOOR_POS)
        p.alpha_composite(s, SIGN_POS)
        p.resize((W * 2, H * 2), Image.NEAREST).save(f"{PREVIEW}/apercu_facade.png")
    print("ok")
