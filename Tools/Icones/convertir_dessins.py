# Convertit les dessins de Benjamin (traits noirs sur blanc) en images blanches sur fond transparent, teintables dans le jeu.
#  - Vache_Decoupe.png : le contour de la vache, l'intérieur légèrement rempli, et les traits des morceaux (dans la bête seulement).
#  - Hache.png : la hache pleine (silhouette remplie) ; Hache_Contour.png : ses traits seulement.
import sys
from collections import deque
from PIL import Image, ImageDraw

SOURCE = sys.argv[1]
SORTIE = sys.argv[2]


def masques(chemin):
    im = Image.open(chemin).convert("RGBA")
    l, h = im.size
    px = im.load()
    trait = [[0.0] * l for _ in range(h)]
    for y in range(h):
        for x in range(l):
            r, g, b, a = px[x, y]
            lum = (r * 0.299 + g * 0.587 + b * 0.114) / 255.0
            lum = lum * (a / 255.0) + (1.0 - a / 255.0)        # transparent = blanc
            trait[y][x] = max(0.0, min(1.0, (1.0 - lum) * 1.25))
    # l'extérieur : tout ce qu'on atteint depuis le bord sans traverser un trait
    dehors = [[False] * l for _ in range(h)]
    file = deque()
    for x in range(l):
        for y in (0, h - 1):
            if trait[y][x] < 0.5 and not dehors[y][x]:
                dehors[y][x] = True
                file.append((x, y))
    for y in range(h):
        for x in (0, l - 1):
            if trait[y][x] < 0.5 and not dehors[y][x]:
                dehors[y][x] = True
                file.append((x, y))
    while file:
        x, y = file.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < l and 0 <= ny < h and not dehors[ny][nx] and trait[ny][nx] < 0.5:
                dehors[ny][nx] = True
                file.append((nx, ny))
    dedans = [[(not dehors[y][x]) for x in range(l)] for y in range(h)]
    return l, h, trait, dedans


def recadrer(im, marge=6):
    boite = im.getbbox()
    if not boite:
        return im
    x0, y0, x1, y1 = boite
    return im.crop((max(0, x0 - marge), max(0, y0 - marge), min(im.width, x1 + marge), min(im.height, y1 + marge)))


def vache():
    l, h, trait, dedans = masques(SOURCE + "/11.png")
    # les traits des morceaux, à l'échelle de l'image (968 × 664) : collier, côtes, faux-filet, aloyau, cuisse ; poitrine et flanc
    lignes = Image.new("L", (l, h), 0)
    d = ImageDraw.Draw(lignes)
    epaisseur = 4
    for (a, b) in [((255, 95), (300, 420)), ((430, 90), (440, 415)), ((560, 90), (565, 415)), ((680, 95), (680, 420)),
                   ((755, 95), (800, 430)), ((280, 300), (680, 300))]:
        d.line([a, b], fill=255, width=epaisseur)
    lp = lignes.load()
    sortie = Image.new("RGBA", (l, h), (255, 255, 255, 0))
    sp = sortie.load()
    for y in range(h):
        for x in range(l):
            a = trait[y][x]
            if dedans[y][x] and a < 0.5:
                a = max(a, 0.22)                                # l'intérieur, à peine teinté
                a = max(a, lp[x, y] / 255.0 * 0.85)             # les morceaux, dans la bête seulement
            sp[x, y] = (255, 255, 255, int(a * 255))
    recadrer(sortie).save(SORTIE + "/Vache_Decoupe.png")


def hache():
    l, h, trait, dedans = masques(SOURCE + "/12.png")
    pleine = Image.new("RGBA", (l, h), (255, 255, 255, 0))
    contour = Image.new("RGBA", (l, h), (255, 255, 255, 0))
    pp, cp = pleine.load(), contour.load()
    for y in range(h):
        for x in range(l):
            a = trait[y][x]
            cp[x, y] = (255, 255, 255, int(a * 255))
            pp[x, y] = (255, 255, 255, int((1.0 if dedans[y][x] else a) * 255))
    boite = pleine.getbbox()
    marge = 6
    boite = (max(0, boite[0] - marge), max(0, boite[1] - marge), min(l, boite[2] + marge), min(h, boite[3] + marge))
    pleine.crop(boite).save(SORTIE + "/Hache.png")
    contour.crop(boite).save(SORTIE + "/Hache_Contour.png")


vache()
hache()
print("ok")
