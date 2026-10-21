# Dessine la carte (carte.json) par-dessus l'image du plan, à l'échelle du calage : chaque prefab et bloc en rectangle
# (emprise du catalogue, tourné), les routes en lignes, les zones en polygones, les repères en cercles. Pour vérifier
# soi-même que la carte respecte le plan avant de la donner à Benjamin.
import json, math, sys
from PIL import Image, ImageDraw

chemin_image, chemin_carte, chemin_catalogue, sortie = sys.argv[1:5]
im = Image.open(chemin_image).convert("RGBA")
W, H = im.size
carte = json.load(open(chemin_carte, encoding="utf-8"))
catalogue = {p["nom"]: p for p in json.load(open(chemin_catalogue, encoding="utf-8"))["prefabs"]}
plan = carte["plan"]


def vers_px(x, z):
    u = (x - plan["centreX"]) / plan["largeur"] + 0.5
    v = 0.5 - (z - plan["centreZ"]) / plan["profondeur"]
    return (u * W, v * H)


def rectangle(x, z, largeur, profondeur, angle, cx=0.0, cz=0.0):
    a = math.radians(angle)
    ca, sa = math.cos(a), math.sin(a)
    coins = []
    for lx, lz in ((-largeur / 2, -profondeur / 2), (largeur / 2, -profondeur / 2), (largeur / 2, profondeur / 2), (-largeur / 2, profondeur / 2)):
        lx, lz = lx + cx, lz + cz
        coins.append(vers_px(x + lx * ca + lz * sa, z - lx * sa + lz * ca))
    return coins


calque = Image.new("RGBA", im.size, (0, 0, 0, 0))
d = ImageDraw.Draw(calque)
couleurs = {"Centre-ville": (255, 60, 60), "Résidentiel": (120, 255, 120), "Zone commerciale": (200, 100, 255), "Entrée de ville": (255, 170, 0),
            "Quais": (80, 160, 255), "Ranch nord-ouest": (255, 255, 120), "Ranch nord-est": (255, 255, 120), "Ranch sud-est": (255, 255, 120),
            "Forêt": (0, 120, 0), "Quartiers": (255, 255, 255), "Rivière": (0, 200, 255)}
for e in carte["elements"]:
    c = couleurs.get(e.get("groupe", ""), (255, 255, 255))
    t = e["type"]
    if t == "route":
        d.line([vers_px(p["x"], p["z"]) for p in e["points"]], fill=(255, 230, 0, 230), width=max(2, int(e.get("largeur", 6) / 0.75 / 2)))
    elif t == "zone":
        d.polygon([vers_px(p["x"], p["z"]) for p in e["points"]], outline=(0, 255, 255, 255), fill=(0, 200, 255, 70))
    elif t == "bloc":
        if e.get("hauteur", 1) < 0.1:
            d.polygon(rectangle(e["x"], e["z"], e["largeur"], e["profondeur"], e.get("angle", 0)), outline=(255, 255, 255, 160))
        else:
            d.polygon(rectangle(e["x"], e["z"], e["largeur"], e["profondeur"], e.get("angle", 0)), outline=c + (255,), fill=c + (120,))
    elif t == "prefab":
        fiche = catalogue.get(e["prefab"])
        if not fiche or fiche["largeur"] <= 0:
            continue
        if e.get("groupe") == "Forêt" or fiche["nom"] in ("Arbre", "Sapin"):
            x, y = vers_px(e["x"], e["z"])
            d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(0, 160, 0, 220))
            continue
        d.polygon(rectangle(e["x"], e["z"], fiche["largeur"], fiche["profondeur"], e.get("angle", 0), fiche["centreX"], fiche["centreZ"]),
                  outline=c + (255,), fill=c + (110,))
    elif t == "repere":
        x, y = vers_px(e["x"], e["z"])
        d.ellipse([x - 7, y - 7, x + 7, y + 7], outline=(255, 255, 0, 255), width=2)
        d.text((x + 9, y - 6), e.get("etiquette", e["id"]), fill=(255, 255, 0, 255))
for x in range(0, W, 100):
    d.line([(x, 0), (x, H)], fill=(255, 255, 255, 60))
    d.text((x + 2, 2), str(x), fill=(255, 255, 0, 255))
for y in range(0, H, 100):
    d.line([(0, y), (W, y)], fill=(255, 255, 255, 60))
    d.text((2, y + 2), str(y), fill=(255, 255, 0, 255))
Image.alpha_composite(im, calque).convert("RGB").save(sortie)
print("écrit", sortie)
