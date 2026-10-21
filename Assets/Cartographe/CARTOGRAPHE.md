# Cartographe — des cartes générées avec Claude à partir d'images de référence

Plugin autonome dans `Assets/Cartographe/` (fenêtre **Window > Cartographe**). Il ne connaît rien du jeu : il pose des
prefabs, des maquettes, des zones, des routes et des repères sous un objet racine **« Carte "nom" (Cartographe) »**, dans
**la scène de la carte** (`Assets/Cartographe/Scenes/<nom>.unity`, qu'il crée lui-même : caméra, lumière, terrain plat).

La boucle :

1. Dans la fenêtre, tu crées une carte (sa scène s'ouvre), tu décris ce que tu veux, tu ajoutes tes images de référence
   et tes retours → `Assets/Cartographe/Cartes/<nom>/demande.json`.
2. Claude lit la demande, le catalogue des prefabs et les images, décide de l'échelle d'après l'image, et écrit
   `Assets/Cartographe/Cartes/<nom>/carte.json`.
3. La fenêtre applique carte.json dans la scène de la carte (ouverte automatiquement, enregistrée après). Ctrl+Z annule.
4. Tu regardes, tu déplaces ce que tu veux à la main, tu notes ce qui ne va pas → retour à l'étape 1.

## Mode d'emploi

La fenêtre est en **étapes**, un onglet chacune : *1. Références* (ce que tu donnes), *2. Blockout* (la maquette
jouable de la carte), *3. Bâtiments* (les vrais prefabs à la place des maquettes), *4. Terrain* (relief et couches),
*5. Décor et jeu* (végétation, props, lieux, PNJ, NavMesh). On ne passe à l'étape suivante que quand la précédente te
plaît. Les retours et « Dans la scène » sont sous chaque onglet.

- **Carte** : choisis une carte ou crée-en une (un dossier par carte, une scène par carte). Tout ce que tu écris est
  gardé dans `demande.json`. « Ouvrir la scène de la carte » si tu es ailleurs ; « Retirer la carte de la scène
  ouverte » enlève une carte appliquée par erreur dans une autre scène.
- **Description** : ce que tu veux, en français, comme tu le dirais à Claude.
- **Images de référence** : des textures du projet, ou « Importer depuis le disque » (copiées dans `Assets/Cartographe/References/`).
  Chaque image a un rôle : **Plan vu du dessus** (où vont les choses), **Ambiance** (le style), **Détail d'un élément**
  (un bâtiment précis). La note dit à Claude quoi en retenir.
- **Plan vu du dessus** : rien à régler, **Claude décide de l'échelle** d'après l'image et la note dans carte.json ; le
  plan est posé au sol dans la scène à cette échelle, **sous** le blockout (2 cm au-dessus du terrain : les routes, la
  rivière et les dalles se dessinent par-dessus). Tu choisis seulement son affichage (visible, opacité, hauteur).
  « Voir la carte de dessus » cadre tout le blockout dans la vue Scene.
  L'aperçu montre l'image à l'échelle choisie, avec une barre d'échelle et une loupe autour d'un bonhomme de 1,80 m :
  clique sur la vue d'ensemble pour le poser sur une rue ou une maison et juger ; si l'échelle te paraît fausse, dis-le
  dans un retour.
- **Générer la ville depuis cette image** : la voie normale. Dans l'onglet Références, un bouton sous le plan : le
  plugin pose une grille repérée (colonnes A–J, rangées 1–n) sur l'image, demande à un **modèle de vision local**
  (Ollama, gratuit, tourne sur ta machine, rien ne sort et aucun token) le rôle de chaque case, complète l'eau et la
  forêt d'après les couleurs, demande où les routes sortent de la carte, remplit le croquis et génère la ville
  (une quinzaine de secondes). Installation une fois : ollama.com → installer → terminal :
  `ollama pull qwen3-vl:4b-instruct` ; le volet « Modèle de vision local » a un bouton « Vérifier ». Il faut une
  variante **instruct** (les variantes « thinking » monologuent et rendent du vide ; `gemma3:4b` est trop faible).
  Le croquis lu reste visible et modifiable dans l'onglet Blockout : si une case est fausse, clique-la et régénère.
  La réponse brute du modèle est dans la console (« [Cartographe] Vision locale »).
- **Générer une ville depuis un croquis** : sans image. Dans l'onglet Blockout, une grille
  grossière (10 × 7 cases) : clique les cases pour leur donner un rôle (centre-ville, résidentiel, commerces, entrée,
  ranch, forêt, parc, lac), les cases que traverse la rivière, les entrées de route sur les bords. Des exemples sont
  fournis (« Silver Creek », « Village au bord d'un lac », « Ville-rue »). Taille de la carte en trois choix, une graine
  pour les variantes, « Générer la ville » : le générateur trace la rivière, les routes depuis les entrées, le
  quadrillage du centre, les rues du résidentiel, les pistes des ranchs, puis construit le blockout. Si l'idée vient
  d'une image, Claude la traduit en croquis (une grille de lettres : quelques dizaines de tokens).
- **Depuis un plan en couleurs** (volet « avancé ») : pour un tracé précis. Dans l'onglet Références,
  « Peindre le plan en couleurs par-dessus cette image… » ouvre l'éditeur : la référence affichée, des pinceaux par
  classe (route, rue, piste, eau, centre-ville, résidentiel, zone commerciale, entrée, ranch, forêt, parc), un trait
  droit pour les routes, un rectangle pour les quartiers, une gomme, « Annuler », et deux pré-remplissages d'après les
  couleurs de l'image (eau, forêt). « Enregistrer » écrit `Cartes/<nom>/blockout.png` ; **le plugin surveille ce fichier**
  et, dès qu'il change, génère le blockout et l'applique dans la scène : routes continues (axes extraits des traits,
  bandes avec ligne jaune), surfaces reproduites telles que peintes, quartiers remplis de bâtiments-maquettes, ranchs
  avec grange, maison et silo, forêt d'arbres. **L'échelle est déduite toute seule** de l'épaisseur des traits de route
  (noir = 8 m, gris = 6 m, brun = 4 m). « Analyser (aperçu) » montre ce que le plugin comprend du plan et l'échelle ;
  « Générer le blockout » le refait à la main. Claude peut aussi écrire `blockout.png` avec ses outils
  (`Tools/Cartographe/`), mais ce n'est plus nécessaire. Le résultat est un carte.json ordinaire.
- **Retours** : sélectionne un objet dans la scène (un élément de la carte ou n'importe quoi d'autre), écris ce qui ne va
  pas, « Ajouter ». Ou active « Ctrl+clic dans la vue Scene » et clique là où il y a un problème. Coche un retour quand
  il est réglé (Claude le fait aussi avec `retoursTraites`), « Enlever les retours faits » pour nettoyer.
- **Valider un élément** : il est verrouillé, Claude ne le déplace ni ne le remplace plus. Un élément déplacé à la main
  reste là où tu l'as mis tant que Claude ne le change pas exprès.
- **Préparer la demande** : écrit `demande.json` (avec l'état réel de la scène) et `Assets/Cartographe/catalogue.json`
  (les prefabs des dossiers indiqués, avec leur emprise). Copie la phrase et donne-la à Claude.
- **La carte de Claude** : « Appliquer automatiquement » suit `carte.json` (la scène de la carte s'ouvre toute seule) ;
  « Appliquer maintenant » le fait à la main.

## Pour Claude : comment faire une carte

Lire dans l'ordre :

1. `Assets/Cartographe/Cartes/<nom>/demande.json` : `description`, `images` (les lire avec l'outil Read, elles sont dans
   le projet), `retours` (ceux avec `fait: false`), `elements` (l'état réel de la scène : ce qui est `deplace` ou
   `verrouille` a été choisi par Benjamin, on garde ses coordonnées), `affichagePlan` (à lui, ne pas y toucher).
2. `Assets/Cartographe/catalogue.json` : les prefabs disponibles, avec leur emprise (`largeur` selon x, `profondeur`
   selon z, `hauteur`) et le centre de cette emprise par rapport au pivot. Pour un bâtiment, le pivot est en général au
   sol, au milieu, la façade vers +Z.
3. Le `carte.json` précédent s'il existe : on le modifie, on ne repart pas de zéro (les ids doivent rester les mêmes).

**L'échelle, c'est Claude qui la décide**, jamais Benjamin : d'après la barre d'échelle de l'image si elle est
cohérente avec ce qui est dessiné, sinon d'après la taille des objets dessinés (une voiture ≈ 5 m, une maison ≈ 10 à
14 m, une rue à deux voies ≈ 8 m, un commerce de centre-ville ≈ 11 à 14 m de façade). Les cartes générées par IA ont
souvent une barre d'échelle fausse : les objets dessinés font foi. Le plan est centré en (0, 0) sauf raison contraire.

Puis écrire `carte.json` :

```json
{
  "version": 1,
  "nom": "silver-creek",
  "message": "Première passe : le centre-ville en maquette, la grange en vrai prefab. Dis-moi si l'échelle te va.",
  "retoursTraites": ["r1", "r2"],
  "plan": { "image": "", "centreX": 0, "centreZ": 0, "largeur": 1152, "profondeur": 768 },
  "sol": { "taille": 1700, "couleur": "#c9a66b" },
  "elements": [
    { "id": "main-street", "type": "route", "groupe": "Routes", "etiquette": "Main Street", "largeur": 8,
      "points": [ { "x": -120, "z": 0 }, { "x": 120, "z": 0 } ] },
    { "id": "grange-01", "type": "prefab", "prefab": "GrangeRouge", "groupe": "Ranch", "etiquette": "Grange",
      "x": 40, "z": -30, "angle": 180, "note": "La façade regarde le sud, vers la route." },
    { "id": "hotel", "type": "bloc", "groupe": "Ville", "etiquette": "Grand Hotel (maquette)", "forme": "cube",
      "x": 10, "z": 12, "angle": 0, "largeur": 14, "hauteur": 11, "profondeur": 15, "couleur": "#a0522d" },
    { "id": "paturage-01", "type": "zone", "groupe": "Ranch", "etiquette": "Pâturage", "couleur": "#5a8a3a",
      "points": [ { "x": 20, "z": -60 }, { "x": 80, "z": -60 }, { "x": 80, "z": -20 }, { "x": 20, "z": -20 } ] },
    { "id": "entree-ville", "type": "repere", "etiquette": "Entrée de la ville", "x": -130, "z": 0 }
  ]
}
```

- `plan` : le calage de l'image « plan » de la demande (`image` vide : celle de la demande). L'image est posée au sol,
  centrée en (centreX, centreZ), étirée à largeur × profondeur (garder les proportions de l'image). Un point de l'image
  (u, v entre 0 et 1 depuis le coin haut-gauche) est à `x = centreX + (u − 0,5) × largeur`,
  `z = centreZ + (0,5 − v) × profondeur`.
- `sol` : le terrain plat créé sous la carte, d'une seule couleur (`taille` 0 : 1,5 fois le plan, au moins 400 m).

Les champs d'un élément :

| champ | sens |
|---|---|
| `id` | unique et stable (minuscules, tirets) ; c'est lui qu'on cite dans les retours |
| `type` | `prefab`, `bloc`, `zone`, `route`, `repere` |
| `groupe` | sous-objet de rangement (facultatif) |
| `etiquette`, `note` | nom lisible ; pourquoi c'est là |
| `prefab` | nom du prefab du catalogue (sans extension), ou un chemin `Assets/…` |
| `x`, `z` | position dans la scène (m) : x vers l'est, z vers le nord |
| `y` | hauteur au-dessus du sol (0 en général) ; si `auSol: false`, hauteur absolue |
| `angle` | rotation autour de Y (degrés) : 0 façade vers le nord (+Z), 90 vers l'est, 180 vers le sud, 270 vers l'ouest |
| `echelle` | 1 par défaut, multiplie l'échelle propre du prefab |
| `forme`, `largeur`, `hauteur`, `profondeur` | bloc : `cube` (défaut), `cylindre`, `sphere` ; dimensions en m, pivot au sol au milieu |
| `couleur` | `#rrggbb` pour bloc, zone, route |
| `points` | zone : polygone simple, 3 points ou plus ; route : polyligne, 2 ou plus ; `largeur` pour la route (6 m par défaut) |
| `ligne` | route : une ligne jaune discontinue au milieu (les routes principales) |
| `lignes`, `cellule`, `origineX`, `origineZ` | masque (surface du blockout) : les cases pleines par rangée `{j, i0, i1}` (j = 0 au nord), le côté d'une case, le coin nord-ouest de la case (0, 0) |

Hauteurs au-dessus du sol, fixées par le plugin : masques à 0,03 m, routes à 0,06 m, zones à 0,10 m, blocs posés à 0 ;
le champ `y` s'y ajoute (le blockout automatique met l'eau à +0,01 et les routes-masques à +0,03). Un bloc très plat
(hauteur 0,02 à 0,05) fait une dalle **sous** les routes (parking, pavés, pelouse) ; une zone passe **au-dessus** des
routes (rivière : les ponts sont des blocs plus hauts).

Règles :

- **Les ids ne changent pas** d'une version à l'autre ; un élément retiré de la liste est enlevé de la scène.
- Un élément `verrouille` ou `deplace` dans `demande.json` : reprendre ses `x`, `z`, `angle` tels quels (sauf si un
  retour demande de le bouger). La fenêtre ne le déplacera de toute façon pas s'il est verrouillé.
- Tout est posé sur le terrain (`auSol`), inutile de calculer les hauteurs. Les zones et les routes épousent le relief.
- Ce qui n'existe pas en prefab : un `bloc` aux bonnes dimensions (maquette), avec une `etiquette` claire ; on le
  remplacera plus tard par un vrai modèle.
- Ne pas poser de prefabs de jeu (joueur, PNJ, animaux, objets à tenir) sauf demande ; viser les dossiers de décor,
  de ville, de ferme.
- Finir par `message` (ce qui a été fait, ce qu'il reste à décider) et `retoursTraites` (les ids des retours réglés).
- Un prefab introuvable devient un bloc rouge, et le bilan le dit dans la fenêtre : vérifier le nom dans le catalogue.
- Pratique : générer carte.json avec un script (Python) qui convertit des coordonnées en pixels de l'image en mètres :
  changer d'échelle ne coûte alors rien.

Limites de cette première version : terrain plat d'une seule couleur (pas de relief ni de peinture), zones = polygones
plats posés dessus, pas de modèles nouveaux (seulement les prefabs du projet et des maquettes). À faire grandir au fur
et à mesure.
