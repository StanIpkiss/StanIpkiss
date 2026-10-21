# Mesure une image de référence (plan dessiné, photo aérienne) : l'eau (pixels teal sombres), la forêt (pixels
# presque noirs), et écrit analyse.json, une image de vérification (grille 100 px, masques, tracés par-dessus) et
# quatre zooms ×2 à grille 50 px pour relever les routes à la main.
#   python analyse_reference.py <image> <dossier de sortie> [<traces.py>]
# Les seuils de couleur (eau, foret) sont à adapter à l'image : regarder verif.png, et échantillonner les couleurs.
import importlib.util, json, sys
from collections import deque
from PIL import Image, ImageDraw

chemin_image, dossier_sortie = sys.argv[1], sys.argv[2]
traces = None
if len(sys.argv) > 3:
    spec = importlib.util.spec_from_file_location("traces", sys.argv[3])
    traces = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(traces)

im = Image.open(chemin_image).convert("RGB")
W, H = im.size
px = im.load()
# Hors de l'analyse : les boîtes HORS_CARTE (légende, bandeau : blanchies au dessin) et IGNORER_ANALYSE (cadres de
# libellés dans la carte : pas de l'eau, mais pas blanchies).
hors = (list(getattr(traces, "HORS_CARTE", [])) + list(getattr(traces, "IGNORER_ANALYSE", []))) if traces else []


def dans_la_carte(x, y):
    return not any(x0 <= x < x1 and y0 <= y < y1 for x0, y0, x1, y1 in hors)


PAS = 2
GW, GH = W // PAS, H // PAS


# L'eau mesurée : (22, 80, 92) à (60, 92, 102), un teal sombre. Les cadres bleu clair (106, 151, 187) et les toits
# bleu franc sont trop clairs ou trop bleus (b bien plus grand que g).
def eau(c):
    r, g, b = c
    return 75 < b < 150 and b > r + 25 and b >= g - 5 and b < g + 60


# La forêt est presque noire : (11, 22, 27) à (39, 45, 28).
def foret(c):
    r, g, b = c
    return max(r, g, b) < 70 and g >= r - 2 and g >= b - 10


masques = {"eau": eau, "foret": foret}
grilles = {nom: [[False] * GH for _ in range(GW)] for nom in masques}
for gx in range(GW):
    for gy in range(GH):
        x, y = gx * PAS, gy * PAS
        if not dans_la_carte(x, y):
            continue
        c = px[x, y]
        for nom, test in masques.items():
            if test(c):
                grilles[nom][gx][gy] = True


def composantes(grille):
    vu = [[False] * GH for _ in range(GW)]
    resultat = []
    for sx in range(GW):
        for sy in range(GH):
            if not grille[sx][sy] or vu[sx][sy]:
                continue
            file, cellules = deque([(sx, sy)]), []
            vu[sx][sy] = True
            while file:
                x, y = file.popleft()
                cellules.append((x, y))
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= nx < GW and 0 <= ny < GH and grille[nx][ny] and not vu[nx][ny]:
                        vu[nx][ny] = True
                        file.append((nx, ny))
            resultat.append(cellules)
    resultat.sort(key=len, reverse=True)
    return resultat


def boite(cellules):
    xs = [c[0] * PAS for c in cellules]
    ys = [c[1] * PAS for c in cellules]
    return (min(xs), min(ys), max(xs) + PAS, max(ys) + PAS)


analyse = {"image": [W, H], "pas": PAS}

# L'eau : la rivière est la plus grande composante, plus les morceaux coupés par les ponts, les rochers et les ombres
# (les morceaux à moins de 40 px d'elle, de proche en proche). Les étangs restent dehors.
eaux = composantes(grilles["eau"])
riviere = set(eaux[0]) if eaux else set()
restants = [comp for comp in eaux[1:] if len(comp) >= 40]
print("eau : composantes de 40 cellules ou plus :", [(len(c), boite(c)) for c in eaux[:12] if len(c) >= 40])


def proche_de_la_riviere(comp):
    for x, y in comp:
        for dx in range(-20, 21):
            for dy in range(-20, 21):
                if (x + dx, y + dy) in riviere:
                    return True
    return False


while True:
    ajoutes = [comp for comp in restants if proche_de_la_riviere(comp)]
    if not ajoutes:
        break
    for comp in ajoutes:
        riviere.update(comp)
    restants = [comp for comp in restants if comp not in ajoutes]

# Le masque de la rivière, rangée par rangée, en px : (y, x0, x1) — pour la dessiner telle quelle.
runs = []
for gy in range(GH):
    gx = 0
    while gx < GW:
        if (gx, gy) not in riviere:
            gx += 1
            continue
        debut = gx
        while gx < GW and (gx, gy) in riviere:
            gx += 1
        runs.append((gy * PAS, debut * PAS, gx * PAS - 1))
analyse["riviere_runs"] = runs
analyse["riviere_pas"] = PAS

# L'axe et la largeur par colonne, d'un bord à l'autre du masque (les trous des rochers sont ainsi bouchés), lissés et
# échantillonnés tous les 40 px.
axe = []
for gx in range(GW):
    ys = [gy for gy in range(GH) if (gx, gy) in riviere]
    if len(ys) >= 3:
        axe.append((gx * PAS, (min(ys) + max(ys)) / 2 * PAS, (max(ys) - min(ys) + 1) * PAS))
lisse = []
for i in range(0, len(axe), 20):
    fen = axe[max(0, i - 10):i + 10]
    lisse.append((axe[i][0], sum(p[1] for p in fen) / len(fen), sum(p[2] for p in fen) / len(fen)))
analyse["riviere_axe"] = [(round(x), round(y), round(w)) for x, y, w in lisse]

# La forêt : blocs de 16 px, avec la part de pixels sombres.
BLOC = 16
blocs = []
for bx in range(0, W, BLOC):
    for by in range(0, H, BLOC):
        n = tot = 0
        for gx in range(bx // PAS, min(GW, (bx + BLOC) // PAS)):
            for gy in range(by // PAS, min(GH, (by + BLOC) // PAS)):
                tot += 1
                if grilles["foret"][gx][gy]:
                    n += 1
        if tot and n / tot >= 0.45:
            blocs.append((bx, by))
analyse["foret_blocs"] = blocs
analyse["foret_bloc"] = BLOC
with open(dossier_sortie + "\\analyse.json", "w", encoding="utf-8") as f:
    json.dump(analyse, f, ensure_ascii=False, indent=1)

# ───── L'image de vérification et les zooms ─────
verif = im.copy().convert("RGBA")
calque = Image.new("RGBA", verif.size, (0, 0, 0, 0))
d = ImageDraw.Draw(calque)
for gx, gy in riviere:
    d.rectangle([gx * PAS, gy * PAS, gx * PAS + PAS - 1, gy * PAS + PAS - 1], fill=(0, 255, 255, 110))
for bx, by in blocs:
    d.rectangle([bx, by, bx + BLOC - 1, by + BLOC - 1], fill=(0, 90, 0, 90))
verif = Image.alpha_composite(verif, calque)
d = ImageDraw.Draw(verif)
for x in range(0, W, 100):
    d.line([(x, 0), (x, H)], fill=(255, 255, 255, 120))
    d.text((x + 2, 2), str(x), fill=(255, 255, 0, 255))
for y in range(0, H, 100):
    d.line([(0, y), (W, y)], fill=(255, 255, 255, 120))
    d.text((2, y + 2), str(y), fill=(255, 255, 0, 255))
routes = list(traces.ROUTES) if traces else []
for route in routes:
    d.line(route[-1], fill=(255, 230, 0, 255), width=3)
if traces:
    for classe, forme in getattr(traces, "SURFACES", []):
        if len(forme) == 4 and not isinstance(forme[0], (tuple, list)):
            d.rectangle(list(forme), outline=(255, 255, 255, 255), width=2)
        else:
            d.polygon([tuple(p) for p in forme], outline=(255, 255, 255, 255))
if len(lisse) > 1:
    d.line([(x, y) for x, y, w in lisse], fill=(255, 40, 40, 255), width=3)
verif.convert("RGB").save(dossier_sortie + "\\verif.png")


def zoom(nom, x0, y0, x1, y1):
    morceau = im.crop((x0, y0, x1, y1)).resize(((x1 - x0) * 2, (y1 - y0) * 2), Image.LANCZOS).convert("RGBA")
    calque = Image.new("RGBA", morceau.size, (0, 0, 0, 0))
    dz = ImageDraw.Draw(calque)
    for x in range((x0 // 50) * 50, x1 + 1, 50):
        if x < x0:
            continue
        gros = x % 100 == 0
        dz.line([((x - x0) * 2, 0), ((x - x0) * 2, morceau.height)], fill=(255, 255, 255, 200 if gros else 90), width=2 if gros else 1)
        dz.text(((x - x0) * 2 + 3, 3), str(x), fill=(255, 255, 0, 255))
    for y in range((y0 // 50) * 50, y1 + 1, 50):
        if y < y0:
            continue
        gros = y % 100 == 0
        dz.line([(0, (y - y0) * 2), (morceau.width, (y - y0) * 2)], fill=(255, 255, 255, 200 if gros else 90), width=2 if gros else 1)
        dz.text((3, (y - y0) * 2 + 3), str(y), fill=(255, 255, 0, 255))
    for route in routes:
        dz.line([((x - x0) * 2, (y - y0) * 2) for x, y in route[-1]], fill=(255, 230, 0, 230), width=3)
    if len(lisse) > 1:
        dz.line([((x - x0) * 2, (y - y0) * 2) for x, y, w in lisse], fill=(255, 40, 40, 230), width=3)
    Image.alpha_composite(morceau, calque).convert("RGB").save(f"{dossier_sortie}\\zoom_{nom}.png")


mx, my = W // 2, H // 2
zoom("no", 0, 0, mx + 60, my + 40)
zoom("ne", mx - 60, 0, W, my + 40)
zoom("so", 0, my - 40, mx + 60, H)
zoom("se", mx - 60, my - 40, W, H)
print("rivière :", len(riviere), "cellules, axe de", len(lisse), "points | forêt :", len(blocs), "blocs | sortie :", dossier_sortie)
