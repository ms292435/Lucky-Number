"""Lit un PNG (stdlib seulement), l'agrandit et analyse la grille de cases."""
import struct, sys, zlib


def read_png(path):
    data = open(path, "rb").read()
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    pos, idat, palette, trns = 8, b"", None, None
    while pos < len(data):
        length, ctype = struct.unpack(">I4s", data[pos:pos + 8])
        chunk = data[pos + 8:pos + 8 + length]
        if ctype == b"IHDR":
            w, h, depth, color, _, _, interlace = struct.unpack(">IIBBBBB", chunk)
        elif ctype == b"PLTE":
            palette = [tuple(chunk[i:i + 3]) for i in range(0, len(chunk), 3)]
        elif ctype == b"tRNS":
            trns = chunk
        elif ctype == b"IDAT":
            idat += chunk
        pos += 12 + length
    assert depth == 8 and interlace == 0, (depth, interlace)
    channels = {6: 4, 2: 3, 3: 1, 0: 1, 4: 2}[color]
    raw = zlib.decompress(idat)
    stride = w * channels
    rows, prev = [], bytearray(stride)
    i = 0
    for _ in range(h):
        f = raw[i]; i += 1
        line = bytearray(raw[i:i + stride]); i += stride
        for x in range(stride):
            a = line[x - channels] if x >= channels else 0
            b = prev[x]
            c = prev[x - channels] if x >= channels else 0
            if f == 1: line[x] = (line[x] + a) & 255
            elif f == 2: line[x] = (line[x] + b) & 255
            elif f == 3: line[x] = (line[x] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c; pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        rows.append(line); prev = line
    px = []
    for line in rows:
        r = []
        for x in range(w):
            v = line[x * channels:(x + 1) * channels]
            if color == 6: r.append(tuple(v))
            elif color == 2: r.append((*v, 255))
            elif color == 3:
                idx = v[0]
                alpha = trns[idx] if trns and idx < len(trns) else 255
                r.append((*palette[idx], alpha))
            elif color == 0: r.append((v[0], v[0], v[0], 255))
            elif color == 4: r.append((v[0], v[0], v[0], v[1]))
        px.append(r)
    return w, h, px


def write_png(path, w, h, px):
    raw = b"".join(b"\x00" + bytes(c for p in row for c in p) for row in px)
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    out = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    out += chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b"")
    open(path, "wb").write(out)


if __name__ == "__main__":
    src, dst, scale = sys.argv[1], sys.argv[2], int(sys.argv[3])
    w, h, px = read_png(src)
    big = [[px[y // scale][x // scale] for x in range(w * scale)] for y in range(h * scale)]
    # Lignes de grille rouges toutes les 16 px pour repérer les cases.
    for y in range(h * scale):
        for x in range(w * scale):
            if (x % (16 * scale) == 0) or (y % (16 * scale) == 0):
                big[y][x] = (255, 0, 0, 255)
    write_png(dst, w * scale, h * scale, big)
    # Couverture opaque par case 16x16 et boîte englobante par case.
    for cy in range(h // 16):
        cells = []
        for cx in range(w // 16):
            xs = [x for y in range(cy * 16, cy * 16 + 16) for x in range(cx * 16, cx * 16 + 16) if px[y][x][3] > 0]
            ys = [y for y in range(cy * 16, cy * 16 + 16) for x in range(cx * 16, cx * 16 + 16) if px[y][x][3] > 0]
            cells.append(f"{len(xs):3d}" + (f"[{min(xs)-cx*16},{min(ys)-cy*16}-{max(xs)-cx*16},{max(ys)-cy*16}]" if xs else "[-]"))
        print(f"row {cy:2d}: " + "  ".join(cells))
