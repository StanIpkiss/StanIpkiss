# Les tracés de la carte testn1 (plan « Silver Creek », version lisible, image 1536 × 1024 : Sans titre00 1.png),
# relevés sur les zooms ×2 à grille 50 px. Lu par dessine_blockout.py (et par analyse_reference.py pour vérifier).
IMG_W, IMG_H = 1536, 1024
S = 0.7   # m par pixel : commerces du centre ~18 px pour ~13 m, maisons ~20 px pour ~12 m
HORS_CARTE = [(1285, 0, 1536, 1024), (0, 0, 290, 160), (0, 830, 340, 1024)]   # légende, titre, rose des vents et échelle : blanc
IGNORER_ANALYSE = [(1028, 493, 1196, 524), (738, 156, 884, 188)]               # les cadres bleus des libellés : pas de l'eau

# (nom, largeur en m, couleur, étiquette, points px) ; la classe suit la largeur : 8 route, 6 rue, 4 piste.
ROUTES = [
    ("route-12", 8, "#3a3a3c", "Route 12 (vers la ville voisine à l'ouest, vers le sud à l'est)",
     [(-10, 516), (100, 562), (190, 620), (260, 668), (340, 718), (430, 760), (520, 790), (620, 818), (720, 840), (830, 850),
      (930, 858), (1030, 880), (1120, 925), (1200, 975), (1270, 1034)]),
    ("route-nord-sud", 8, "#3a3a3c", "Route nord-sud (vers les montagnes), pont ouest",
     [(585, -10), (598, 60), (598, 120), (590, 200), (575, 290), (555, 380), (530, 460), (510, 520), (495, 580), (488, 640),
      (482, 700), (478, 768)]),
    ("route-pont-est", 8, "#3a3a3c", "Rue du pont est, jusqu'à la Route 12",
     [(840, 300), (842, 400), (845, 500), (848, 600), (850, 660), (855, 740), (865, 790), (872, 826)]),
    ("route-est", 8, "#3a3a3c", "Route de l'est (montagnes), grand pont, retour sur la Route 12",
     [(960, 92), (1060, 100), (1150, 105), (1220, 80), (1270, 40), (1300, 10)]),
    ("route-grand-pont", 8, "#3a3a3c", "Route du grand pont est",
     [(1150, 105), (1250, 110), (1268, 200), (1258, 300), (1235, 400), (1225, 480), (1205, 560), (1165, 630), (1120, 690), (1070, 750),
      (1020, 810), (960, 852)]),
    ("rue-nord-est", 8, "#3a3a3c", "Avenue est (de la route des montagnes au quartier de la rivière)",
     [(955, -10), (962, 100), (965, 200), (960, 300), (955, 400), (950, 480)]),
    ("rue-nord-commerciale", 6, "#4a4846", "Rue nord de la zone commerciale", [(598, 90), (962, 92)]),
    ("rue-sud-commerciale", 6, "#4a4846", "Rue entre la zone commerciale et le centre-ville", [(590, 300), (1000, 302)]),
    ("rue-centre-1", 6, "#4a4846", "1st Street", [(525, 400), (840, 400)]),
    ("main-street", 8, "#3a3a3c", "Main Street", [(525, 470), (845, 470)]),
    ("rue-centre-2", 6, "#4a4846", "2nd Street", [(525, 545), (848, 545)]),
    ("rue-quai", 6, "#4a4846", "Rue des quais (bord de rivière)", [(525, 608), (850, 610), (990, 560)]),
    ("avenue-c1", 6, "#4a4846", "1st Avenue", [(605, 300), (605, 608)]),
    ("avenue-c2", 6, "#4a4846", "2nd Avenue", [(690, 300), (690, 608)]),
    ("avenue-c3", 6, "#4a4846", "3rd Avenue", [(770, 300), (770, 608)]),
    ("rue-res-1", 6, "#4a4846", "Elm Street", [(190, 265), (540, 265)]),
    ("rue-res-2", 6, "#4a4846", "Maple Street", [(165, 330), (540, 330)]),
    ("rue-res-3", 6, "#4a4846", "Pine Street", [(165, 400), (540, 400)]),
    ("rue-res-4", 6, "#4a4846", "Cedar Street", [(175, 465), (540, 465)]),
    ("avenue-r1", 6, "#4a4846", "Avenue ouest", [(220, 265), (220, 470)]),
    ("avenue-r2", 6, "#4a4846", "Avenue des Ormes", [(300, 232), (300, 500)]),
    ("avenue-r3", 6, "#4a4846", "Avenue du parc", [(380, 232), (380, 345)]),
    ("avenue-r4", 6, "#4a4846", "Oak Avenue", [(455, 232), (455, 500)]),
    ("rue-riviere-est", 6, "#4a4846", "Rue du quartier de la rivière", [(990, 335), (1120, 340), (1120, 440), (990, 440)]),
    ("piste-ranch-no", 4, "#9b7b52", "Piste du ranch nord-ouest", [(598, 120), (520, 125), (450, 140), (400, 170), (380, 200)]),
    ("piste-ranch-ne", 4, "#9b7b52", "Piste du ranch nord-est", [(1000, 302), (1040, 290), (1080, 260), (1100, 230)]),
    ("piste-ranch-se", 4, "#9b7b52", "Piste du ranch sud-est",
     [(1070, 750), (1100, 720), (1150, 700), (1200, 720), (1230, 780), (1200, 830), (1140, 845), (1090, 820)]),
]

# Les surfaces des quartiers : (classe, rectangle px (x0, y0, x1, y1) ou polygone [(x, y), …]).
SURFACES = [
    ("centre", (525, 335, 840, 612)),
    ("residentiel", (160, 232, 525, 520)),
    ("parc", (345, 345, 450, 410)),
    ("commercial", (625, 108, 945, 292)),
    ("entree", [(330, 690), (600, 700), (600, 830), (540, 802), (430, 766), (330, 700)]),
    ("entree", (855, 335, 985, 440)), ("entree", (990, 335, 1120, 440)), ("entree", (860, 440, 990, 560)),
    ("ranch", (330, 60, 505, 215)), ("ranch", (1000, 180, 1150, 330)), ("ranch", (1040, 580, 1240, 850)),
]

# La rivière : son masque mesuré, tel quel, entre x 190 et 1285 ; à l'ouest, l'eau passe sous un libellé : tracée à la main.
RIVIERE_MESUREE = True
RIVIERE_PAR_MASQUE = True
RIVIERE_MESUREE_X = (190, 1285)
RIVIERE_MANUELLE = [(-10, 580, 44), (120, 570, 44), (205, 562, 44)]
FORET_MESUREE = True
