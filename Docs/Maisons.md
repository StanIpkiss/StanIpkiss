# Maisons et mobilier faits dans Blender : export, couleurs personnalisables

Relu le 2026-10-31. Les deux maisons (kit modulaire), les portes d'entrée, les sols, le mobilier et les luminaires sont modélisés dans
Blender par scripts (`D:\Blender\Projects\MyRanch\`, fichiers `Batiments\MaisonModulaire.blend` et `Mobilier\Mobilier.blend`) et
exportés en FBX ici. **Rien n'est encore branché dans le jeu** (construction, menu de personnalisation, prix : à décider avec Benjamin).

## Où sont les choses

| Quoi | Où |
|---|---|
| Modèles (un FBX par asset) | `Assets/Ranch/Modeles/Maisons/{PetiteMaison,GrandeMaison}/{Murs,Ouvertures,Toit,Veranda,Pierres,Sols,Cloisons}`, `Maisons/Portes/{Rustique,Sombre,Vitree,Cintree}`, `Maisons/Sols`, `Modeles/Mobilier/{Chambre,Cuisine,Rangement}`, `Mobilier/Luminaires/{Exterieur,Interieur,Chemins}` |
| Prefabs (un par modèle, même chemin) | `Assets/Ranch/Prefabs/Maisons/...`, `Assets/Ranch/Prefabs/Mobilier/...` |
| Matériaux | `Genere/Materiaux/Personnalisable/M_Ranch.mat` (shader `Ranch/Personnalisable`), `M_Ranch_Verre.mat` (`Ranch/Verre`) |
| Textures | `Genere/Textures/Personnalisable/` : `BoisFil.png`, `BoisFilLisse.png` (données, pas sRGB), `PaletteDefaut.png` (8 x 8, point) |
| Import | `Editor/Outils/ImportAssetsMaisons.cs` |
| Couleurs en jeu | `Scripts/Ferme/CouleursPersonnalisables.cs` |
| Essai | `Test/Scenarios/MaisonsImport.cs` |

106 modèles le 2026-10-31 (85 maisons, 21 mobilier). Orientation : la face avant d'une pièce (Blender -Y) regarde **+Z** dans Unity ;
origine des murs au coin bas gauche sur l'axe du mur, des meubles au sol au centre, des appliques au point de fixation, du lustre au plafond.

## Un matériau, des zones de couleur

Chaque face appartient à une **zone** et prend une **nuance** de la palette de sa zone (de la plus claire à la plus foncée) :
0 fixe (pierres, bardeaux, tôle, verre, fer : couleur des sommets), 1 murs (bardage, lambris, planchers de véranda), 2 encadrements
(poteaux, poutres, chambranles, cadres), 3 porte (cadre, planches), 4 tissu (fond, rayures, croisements de la couverture), 5 meuble,
6 métal peint (luminaires). Le FBX range : couleur des sommets (linéaire), UV0 = fil du bois, UV1 libre (lightmaps), UV2 = (zone, nuance),
UV3 = (variation de la planche, famille : 0 bois, 1 métal, 2 pierre, 4 boiserie, 5 tissu, 6 lumière). Le verre est la 2e partie du
maillage (`M_Ranch_Verre`).

`CouleursPersonnalisables` (sur la racine de chaque prefab) : une palette 8 x 8 par objet, donnée à tous ses rendus par
MaterialPropertyBlock ; `Choisir(Zone, nuances...)` change une zone sans changer de maillage. Les nuances se règlent aussi dans
l'inspecteur. Valeurs par défaut : bois délavé, porte brune, couverture verte, meubles miel. Les 7 essences de bois retenues (blanchi,
grange, vieilli, récupération, noyer foncé, clôture, délavé) et les couleurs de portes (naturel, brun, sombre, blanc) sont dans
`Commun\Scripts\palette_bois.py` et `Batiments\Scripts\portes.py` côté Blender.

## Import (`ImportAssetsMaisons`)

- 1er import seulement : pas d'animation, ni caméra ni lumière du FBX, normales importées, pas de collider, **pas d'UV de lightmap
  générées** et maillages non compressés (les zones doivent rester des entiers).
- `UCX_...` -> MeshCollider convexe sans rendu ; `_LOD0/1/2` -> LODGroup (seuils 30 %, 10 %, 2,5 % de l'écran) ;
  marqueurs `Lumiere_...` -> Light chaude (2700 K) sans ombre (intensité = watts de Blender / 15 : à régler en jeu).
- Prefab créé s'il manque (variante du modèle, `CouleursPersonnalisables` sur la racine), **jamais écrasé** ; « Ranch > Outils >
  Refaire les prefabs des maisons et du mobilier (manquants) ».

## Réexporter depuis Blender

Dans chaque .blend : `exec(open(r"D:\Blender\Projects\MyRanch\Commun\Scripts\exporter_tout.py").read())` (contrôle avant :
`audit_export.py`). Les copies de couleur (couvertures, portes, essences) ne sont pas exportées : ce sont des palettes.
Puis l'essai `MaisonsImport` (106 modèles, LOD, collisions, matériaux, zones, prefabs, rendu avant / après une palette).

## Maisons entières et vitrine (2026-10-31)

- `Prefabs/Maisons/Montees/PetiteMaison.prefab` et `GrandeMaison.prefab` : chaque maison montée comme dans Blender, faite des prefabs des
  pièces (prefabs imbriqués : un réexport d'une pièce met la maison à jour) ; origine au coin avant gauche, au sol. Créés s'ils manquent,
  jamais écrasés. La petite maison a la palette d'origine du kit sur chaque pièce (murs plus foncés que le bois délavé par défaut).
- Scène d'essai `Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity` : les deux maisons, le mobilier de la maison du joueur, des meubles et des luminaires
  posés dans la grande maison, des balises le long des chemins. Construite par « Ranch > Construire la vitrine des maisons » (ou la demande
  `Logs/Vitrine/construire.txt`), refaite à chaque fois, sans toucher la scène ouverte. Placements : Blender `Commun\Scripts\exporter_vitrine.py`
  -> `Genere/Maisons/vitrine.json`. Essai `VitrineMaisons` : vues de jour et de nuit (soleil et ambiance presque éteints).
- Les couches de salissure de Blender (`Salissure_...`) ne sont pas exportées (elles apparaissaient en grilles au sol).

## Couleurs comme dans Blender (2026-10-31)

- Dans Blender, la couleur des sommets (couche « Col », octets) est convertie DEUX fois (sRGB -> linéaire) : plus sombre et plus
  saturée que la valeur nommée (`pierre_creme` 0,93 · 0,89 · 0,76 devient 0,61 · 0,50 · 0,32). L'export FBX (LINEAR) garde ce résultat
  pour les pièces fixes ; le shader applique la même double conversion aux couleurs de la palette (zones).
- L'aperçu de Blender est en **AgX** (désature) ; Unity non : `_Saturation` du matériau = 0,66 (mesuré sur les pierres).
- Mesuré au banc (`MaisonsCouleurs`, lumière neutre) : pierre 0,63 · 0,55 · 0,44 (Blender 0,66 · 0,58 · 0,46), mur 0,34 · 0,27 · 0,22
  (Blender 0,38 · 0,28 · 0,21). Sous l'ambiance du jeu (ACES, saturation +12, ton chaud), tout est plus chaud que dans Blender.
- La vitrine a l'ambiance du jeu (profil `Ambiance.asset`, lumière ambiante en trois couleurs, post-traitement sur la caméra).

## Portes et fenêtres [E] (2026-10-31)

- **Règle de Benjamin : chaque porte et chaque fenêtre a sa propre logique** (un composant par vantail ou par châssis, son propre
  état ouvert / fermé, ses réglages) : [E] n'agit que sur celle qu'on vise ; jamais un script qui pilote toutes les ouvertures d'une maison.
- `PorteMaison` (Scripts/Ferme) sur les prefabs `Porte_*` : [E] tourne la porte autour de l'axe de ses gonds (origine du prefab) de
  `angleOuvert` (-90 : portes d'entrée et porte en planches, vers l'intérieur ; +90 : porte intérieure, vers la chambre / la salle de
  bain, comme dans Blender), en `duree` s. La rotation de départ = fermée.
- `FenetreGuillotine` sur `Fenetre_Chassis_Bas` : [E] monte le châssis bas de `course` (0,481 m) le long de son axe vertical.
- Posés par l'importeur (`AjouterMecanisme`) sur les prefabs neufs et ajoutés aux prefabs existants qui ne les ont pas ; les portes
  posées ouvertes par l'aperçu de Blender dans les maisons montées ont été remises fermées (`FermerPortesDesMaisons`).
- Pas de blocage si quelqu'un est dans le passage (la porte traverse le joueur), pas de son, pas de sauvegarde de l'état.
- Essai `MaisonsOuvertures` (vitrine) : 90° vers le bon côté, fenêtres +0,481 m, retour exact à la fermeture.

## Pas encore fait, pièges

- **Textures en cubemaps** (2026-10-31) : avec un `.meta` incomplet, Unity importait `BoisFil`, `BoisFilLisse` et `PaletteDefaut` en
  cubemaps ; `M_Ranch` n'en voulait pas (murs unis, sans fil du bois). `ImportAssetsMaisons` force Texture2D (version 4) et
  `LierTextures` repose les textures sur le matériau. Fil du bois : 4096 px, trilinéaire, anisotrope 8, compression haute qualité.
- **Pièces imbriquées tournées** (2026-10-31) : l'export Blender (« appliquer la transformation ») ajoute 90° aux maillages qui ne
  sont pas directement sous la racine (couverture et revers des lits, portes et tiroirs des armoires) : la couverture était couchée
  sous le lit. Tous nos maillages sont posés sans transformation par rapport à leur parent : l'importeur la remet à zéro. Ne pas
  passer par `bakeAxisConversion` (la racine prenait 90°, tout était couché).
- **Vitres opaques** (2026-10-31) : vider la liste des matériaux dans Blender remettait toutes les faces sur le 1er (le verre
  disparaissait dans le bois). `export_unity.py` pose les matériaux avant les numéros des faces ; l'importeur lit les matériaux du
  FBX (un sous-maillage par matériau) et les remplace par nom (`M_Ranch`, `M_Ranch_Verre`).
- Diagnostic hors mode Play : poser `Logs/Vitrine/diag.txt` -> `Logs/Vitrine/diag_resultat.txt` (UV, couleurs, textures du matériau ;
  `Editor/Outils/DiagnosticMaisons.cs`).

- Intensité des lumières : watts de Blender / 40 (`ImportAssetsMaisons`, version 2) ; /15 brûlait les murs près d'un lampadaire.
- Menu de personnalisation, prix, déblocage : à décider avec Benjamin. Le lambris intérieur et le bardage extérieur sont dans la même
  zone (un seul bois dedans et dehors) ; une zone de plus suffirait.
- Le MaterialPropertyBlock sort ces rendus du SRP Batcher (coût en draw calls à surveiller sur une grande scène).
- Générer les UV de lightmap dans l'importeur écrirait dans UV1 (libre, sans danger) ; ne jamais écrire dans UV2/UV3.
