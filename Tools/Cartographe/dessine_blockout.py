# Dessine le plan en couleurs plates d'une carte (blockout.png) à partir des tracés relevés (module <nom>_traces.py)
# et de l'analyse de la référence (analyse.json : rivière mesurée, blocs de forêt). Le plugin Unity en fait le blockout.
#   python dessine_blockout.py <traces.py> <analyse.json> <sortie.png>
import importlib.util, json, sys
from PIL import Image, ImageDraw

chemin_traces, chemin_analyse, sortie = sys.argv[1:4]
spec = importlib.util.spec_from_file_location("traces", chemin_traces)
traces = importlib.util.module_from_spec(spec)
spec.loader.exec_module(traces)
analyse = json.load(open(chemin_analyse, encoding="utf-8"))

# Les couleurs de la légende du plugin (GenerateurBlockout.Classes).
COULEURS = {"route": (0, 0, 0), "rue": (128, 128, 128), "piste": (139, 90, 43), "eau": (0, 0, 255), "centre": (255, 0, 0),
            "residentiel": (0, 255, 0), "commercial": (255, 0, 255), "entree": (255, 128, 0), "ranch": (255, 255, 0),
            "foret": (0, 100, 0), "parc": (0, 255, 255)}
W, H, S = traces.IMG_W, traces.IMG_H, traces.S
im = Image.new("RGB", (W, H), (255, 255, 255))
d = ImageDraw.Draw(im)

# La forêt d'abord (mesurée, puis les taches dessinées), les quartiers par-dessus, l'eau, puis les routes.
if getattr(traces, "FORET_MESUREE", True):
    bloc = analyse["foret_bloc"]
    for bx, by in analyse["foret_blocs"]:
        d.rectangle([bx, by, bx + bloc - 1, by + bloc - 1], fill=COULEURS["foret"])
for classe, forme in getattr(traces, "SURFACES", []):
    if len(forme) == 4 and not isinstance(forme[0], (tuple, list)):
        d.rectangle(list(forme), fill=COULEURS[classe])
    else:
        d.polygon([tuple(p) for p in forme], fill=COULEURS[classe])
axe = list(getattr(traces, "RIVIERE_MANUELLE", []))
if getattr(traces, "RIVIERE_MESUREE", True):
    x0, x1 = getattr(traces, "RIVIERE_MESUREE_X", (0, W))
    if getattr(traces, "RIVIERE_PAR_MASQUE", False) and analyse.get("riviere_runs"):
        # Le masque mesuré, tel quel (rangée par rangée), dans l'intervalle de x demandé ; la bande lissée de l'axe
        # est tracée par-dessus pour boucher les trous des rochers et des rapides.
        pas = analyse.get("riviere_pas", 2)
        for y, xa, xb in analyse["riviere_runs"]:
            xa, xb = max(xa, x0), min(xb, x1)
            if xb >= xa:
                d.rectangle([xa, y, xb, y + pas - 1], fill=COULEURS["eau"])
    axe += [(x, y, w) for x, y, w in analyse["riviere_axe"] if x0 <= x <= x1 and w >= 8]
axe.sort()
for (xa, ya, wa), (xb, yb, wb) in zip(axe, axe[1:]):
    d.line([(xa, ya), (xb, yb)], fill=COULEURS["eau"], width=max(2, int((wa + wb) / 2)))
    d.ellipse([xa - wa / 2, ya - wa / 2, xa + wa / 2, ya + wa / 2], fill=COULEURS["eau"])
for route in traces.ROUTES:
    largeur, points = route[1], route[-1]
    classe = "route" if largeur >= 8 else "rue" if largeur >= 6 else "piste"
    d.line(points, fill=COULEURS[classe], width=max(3, round(largeur / S)), joint="curve")
# Ce qui n'est pas la carte (légende, bandeau) reste blanc.
for boite in getattr(traces, "HORS_CARTE", []):
    d.rectangle(list(boite), fill=(255, 255, 255))
im.save(sortie)
print("écrit", sortie, f"({W} × {H} px, {S} m/px → {W * S:.0f} × {H * S:.0f} m)")
