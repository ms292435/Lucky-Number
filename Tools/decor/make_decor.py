"""Génère le décor de Lucky Number en pixel art : table de casino ovale et fond de salle."""
import math, sys
sys.path.insert(0, sys.argv[1])
from png_tool import write_png

OUT = sys.argv[2]
PREVIEW = sys.argv[3]

BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def band(value, palette, x, y):
    """Choisit un ton dans une palette (sombre -> clair) avec une trame ordonnée entre les tons."""
    v = max(0.0, min(0.999, value)) * (len(palette) - 1)
    i = int(v)
    frac = v - i
    threshold = (BAYER[y % 4][x % 4] + 0.5) / 16
    return palette[min(i + 1, len(palette) - 1)] if frac > threshold else palette[i]


OUTLINE = hexc("1a0f0a")
WOOD = [hexc("3d2010"), hexc("5e3418"), hexc("8a4b22"), hexc("b86b33"), hexc("d9965a")]
WOOD_SIDE = [hexc("24130a"), hexc("3d2010"), hexc("5e3418")]
FELT = [hexc("0a3820"), hexc("0f4f2c"), hexc("156b3b"), hexc("1d874a"), hexc("2aa35b")]
GOLD = hexc("d4ad45")
GOLD_DARK = hexc("8f6f23")
CLEAR = (0, 0, 0, 0)


def make_table(W=400, H=176, ry=74, rim_x=13, rim_y=9, depth=16):
    """Table ovale vue en perspective. Par défaut la grande table du décor ; plus petite pour le jeu de dés."""
    cx, cy = W / 2 - 0.5, ry + 4
    rx = W / 2 - 3               # bord extérieur du plateau
    # rim_x, rim_y : épaisseur du rebord en bois ; depth : épaisseur visible de la table (face avant)
    px = [[CLEAR] * W for _ in range(H)]

    def inside(x, y, ax, ay):
        return ((x - cx) / ax) ** 2 + ((y - cy) / ay) ** 2 <= 1.0

    # 1) Face avant de la table (sous le plateau), ombrée de haut en bas.
    for x in range(W):
        dx = (x - cx) / rx
        if abs(dx) > 1: continue
        y_edge = cy + ry * math.sqrt(1 - dx * dx)
        for y in range(int(cy), min(H, int(y_edge + depth) + 1)):
            if inside(x, y, rx, ry): continue
            t = (y - y_edge) / depth
            side_light = 0.75 - 0.5 * abs(dx)        # plus sombre sur les côtés arrondis
            px[y][x] = band(side_light * (1 - 0.6 * t), WOOD_SIDE, x, y)

    # 2) Plateau : rebord en bois puis tapis.
    for y in range(H):
        for x in range(W):
            if not inside(x, y, rx, ry): continue
            nx, ny = (x - cx) / rx, (y - cy) / ry
            if not inside(x, y, rx - rim_x, ry - rim_y):
                # Rebord : l'avant (face au joueur et à la lampe) plus clair que l'arrière.
                light = 0.30 + 0.28 * ny - 0.08 * nx
                # Position dans l'épaisseur du rebord : 0 = bord extérieur, 1 = bord du tapis.
                inner = 1 - (math.hypot(nx, ny) - (1 - rim_x / rx)) / (rim_x / rx)
                if inner > 0.8: light += 0.45          # biseau clair côté tapis
                elif inner < 0.2: light -= 0.12        # arrondi sombre côté extérieur
                px[y][x] = band(light, WOOD, x, y)
            else:
                fx, fy = (x - cx) / (rx - rim_x), (y - cy) / (ry - rim_y)
                d = math.hypot(fx, fy)
                light = 0.78 - 0.55 * d ** 2       # centre éclairé par la lampe, bords plus sombres
                if fy < 0: light -= 0.18 * (-fy) ** 3 * 2  # ombre du rebord arrière
                px[y][x] = band(light, FELT, x, y)

    # 2b) Fine séparation sombre entre le bois et le tapis (le rebord dépasse du tapis).
    for y in range(H):
        for x in range(W):
            if not inside(x, y, rx - rim_x, ry - rim_y): continue
            if not inside(x, y - 1, rx - rim_x, ry - rim_y) or not inside(x - 1, y, rx - rim_x, ry - rim_y) \
                    or not inside(x + 1, y, rx - rim_x, ry - rim_y):
                px[y][x] = FELT[0]
            elif not inside(x, y - 2, rx - rim_x, ry - rim_y) and y < cy:
                px[y][x] = FELT[0]   # ombre plus épaisse sous le rebord arrière

    # 3) Liseré doré (ligne de mise), en pointillés réguliers.
    lx, ly = (rx - rim_x) * 0.78, (ry - rim_y) * 0.70
    steps = 900
    for i in range(steps):
        a = 2 * math.pi * i / steps
        x, y = int(round(cx + lx * math.cos(a))), int(round(cy + ly * math.sin(a)))
        if (i // 6) % 3 == 2: continue  # trous du pointillé
        px[y][x] = GOLD if math.sin(a) > -0.2 else GOLD_DARK

    # 4) Contour sombre extérieur (plateau + face avant).
    solid = [[px[y][x][3] > 0 for x in range(W)] for y in range(H)]
    for y in range(H):
        for x in range(W):
            if not solid[y][x]: continue
            for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + ox, y + oy
                if X < 0 or Y < 0 or X >= W or Y >= H or not solid[Y][X]:
                    px[y][x] = OUTLINE
                    break
    # Arête entre le plateau et la face avant.
    for x in range(W):
        dx = (x - cx) / rx
        if abs(dx) >= 1: continue
        y_edge = int(cy + ry * math.sqrt(1 - dx * dx))
        if 0 <= y_edge + 1 < H and px[y_edge + 1][x][3] > 0: px[y_edge + 1][x] = OUTLINE
    return W, H, px


WALL = [hexc("07060a"), hexc("0f0b14"), hexc("1a1220"), hexc("2a1a2c"), hexc("40263a")]
FLOOR = [hexc("060506"), hexc("0e0a0c"), hexc("1a1114"), hexc("2a1a1c")]
LAMP = [hexc("2a1a10"), hexc("6b4a1c"), hexc("c99a3a"), hexc("f2d27a")]


def make_background():
    W, H = 470, 320
    px = [[CLEAR] * W for _ in range(H)]
    floor_y = 150
    lx, ly = W / 2, 34   # lampe
    for y in range(H):
        for x in range(W):
            d = math.hypot((x - lx) / 1.6, (y - ly) * 0.9) / 260
            glow = max(0.0, 1 - d) ** 1.6
            if y < floor_y:
                # Mur : panneaux verticaux discrets, éclairés par la lampe.
                panel = 0.06 if (x // 47) % 2 == 0 else 0.0
                px[y][x] = band(glow * 0.95 + panel, WALL, x, y)
            else:
                # Sol : flaque de lumière sous la table.
                fd = math.hypot((x - W / 2) / 1.3, (y - 235) * 1.6) / 230
                px[y][x] = band(max(0.0, 1 - fd) ** 1.3 * 0.9, FLOOR, x, y)
        # Plinthe entre le mur et le sol.
    for x in range(W):
        px[floor_y][x] = OUTLINE
        px[floor_y + 1][x] = WOOD[1] if x % 2 == 0 else WOOD[0]

    # Lampe suspendue : fil + abat-jour trapézoïdal + ampoule.
    for y in range(0, 22):
        px[y][int(lx)] = OUTLINE
    for y in range(22, 36):
        t = (y - 22) / 14
        half = int(10 + 22 * t)
        for x in range(int(lx) - half, int(lx) + half + 1):
            edge = x in (int(lx) - half, int(lx) + half) or y == 22
            shade = 0.25 + 0.5 * (1 - abs(x - lx) / max(1, half)) + 0.2 * t
            px[y][x] = OUTLINE if edge else band(shade, LAMP, x, y)
    for x in range(int(lx) - 32, int(lx) + 33):
        px[36][x] = OUTLINE
    for y in range(37, 41):
        for x in range(int(lx) - 5, int(lx) + 6):
            if (x - lx) ** 2 / 25 + (y - 37) ** 2 / 16 <= 1: px[y][x] = LAMP[3]
    return W, H, px


def save(name, w, h, px, scale=2):
    write_png(f"{OUT}/{name}.png", w, h, px)
    big = [[px[y // scale][x // scale] for x in range(w * scale)] for y in range(h * scale)]
    write_png(f"{PREVIEW}/{name}_x{scale}.png", w * scale, h * scale, big)


def composite():
    """Aperçu : fond + table à l'emplacement prévu dans la scène (470×320)."""
    bw, bh, bg = make_background()
    tw, th, table = make_table()
    ox, oy = (bw - tw) // 2, bh - th - 30
    out = [row[:] for row in bg]
    for y in range(th):
        for x in range(tw):
            if table[y][x][3] > 0: out[oy + y][ox + x] = table[y][x]
    write_png(f"{PREVIEW}/decor_preview_x2.png", bw * 2, bh * 2,
              [[out[y // 2][x // 2] for x in range(bw * 2)] for y in range(bh * 2)])


if __name__ == "__main__":
    save("casino_table", *make_table())
    # Petite table du jeu de dés (zone 320×120). Tapis : centre à 52 px du haut, rayons 147×41.
    save("dice_table", *make_table(W=320, H=120, ry=48, rim_x=10, rim_y=7, depth=12))
    # Gros plan de la table pendant les mini-jeux (scène 470×280). Tapis : centre à 128 px du haut, rayons 211×113.
    save("table_closeup", *make_table(W=460, H=276, ry=124, rim_x=16, rim_y=11, depth=20))
    save("casino_background", *make_background())
    composite()
    print("ok")
