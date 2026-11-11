"""Génère le jeton 8×8 posé sur la table (un par point), version miniature de la pièce d'or (GoldCoin.png).

Usage : python make_token.py <dossier de sortie> [<dossier d'aperçu>]
Même palette que GoldCoin : contour brun, or clair, or, or moyen, or foncé, reflet crème.
"""
import sys
from PIL import Image

PALETTE = {
    ".": (0, 0, 0, 0),
    "O": (0x40, 0x25, 0x20, 255),  # contour
    "L": (0xff, 0xfb, 0xd2, 255),  # reflet
    "Y": (0xff, 0xd8, 0x48, 255),  # or
    "M": (0xe5, 0x9e, 0x2a, 255),  # or moyen (anneau)
    "D": (0xa3, 0x5a, 0x1c, 255),  # or foncé (ombre)
}

TOKEN = [
    "..OOOO..",
    ".OLLYYO.",
    "OLYMMYYO",
    "OYMYYMYO",
    "OYMYYMDO",
    "OYYMMYDO",
    ".OYDDDO.",
    "..OOOO..",
]


def build():
    img = Image.new("RGBA", (8, 8))
    for y, row in enumerate(TOKEN):
        for x, c in enumerate(row):
            img.putpixel((x, y), PALETTE[c])
    return img


if __name__ == "__main__":
    token = build()
    token.save(f"{sys.argv[1]}/token.png")
    if len(sys.argv) >= 3:
        # Aperçu : un petit tas de jetons, ×6.
        sheet = Image.new("RGBA", (64, 32), (24, 18, 30, 255))
        spots = [(4, 24), (12, 24), (20, 24), (28, 24), (8, 18), (16, 18), (24, 18), (12, 12), (20, 12), (44, 24), (52, 24), (48, 18)]
        for x, y in spots:
            sheet.alpha_composite(token, (x, y - 4))
        gold = Image.open("Assets/Art/PixelJackpot/Coins_Cash/GoldCoin.png").convert("RGBA")
        sheet.alpha_composite(gold, (44, 2))
        sheet.resize((sheet.width * 6, sheet.height * 6), Image.NEAREST).save(f"{sys.argv[2]}/apercu_jetons.png")
    print("ok")
