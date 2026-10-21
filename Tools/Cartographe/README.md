# Outils du Cartographe (pour Claude)

Ces scripts Python (Pillow, `python` sans `-I` : Pillow est dans le site utilisateur) servent à transformer les images de
référence de Benjamin en **plan en couleurs plates** (`Assets/Cartographe/Cartes/<nom>/blockout.png`), que le plugin
Unity lit tout seul pour fabriquer le blockout (fenêtre Window > Cartographe, section « Blockout automatique »).
Benjamin ne peint rien et ne saisit aucun nombre : c'est Claude qui fait la traduction.

## La chaîne, pour une carte `<nom>`

1. **Analyser la référence** (l'image avec le rôle « plan » dans `demande.json`) :
   `python Tools/Cartographe/analyse_reference.py <image> <dossier de travail> [<traces.py>]`
   → `analyse.json` (axe et largeur de la rivière mesurés sur les pixels bleu-vert, blocs de forêt sur les pixels
   sombres), `verif.png` (grille 100 px, masques, tracés par-dessus) et quatre zooms ×2 à grille 50 px
   (`zoom_no/ne/so/se.png`). Les seuils de couleur sont en tête du script : les adapter à l'image si l'eau ou la forêt
   ne sortent pas (afficher `verif.png` avec l'outil Read).
2. **Relever les tracés** dans `Tools/Cartographe/cartes/<nom>_traces.py` (modèle : `testn1_traces.py`) : en pixels de
   l'image, à l'aide des zooms. Routes (polylignes, largeur en m), surfaces des quartiers (rectangles ou polygones par
   classe), morceaux de rivière là où l'analyse ne la voit pas, échelle `S` en m/px (déduite de la taille des objets
   dessinés : voiture 5 m, maison 10–14 m, rue 8 m).
3. **Dessiner le plan en couleurs** :
   `python Tools/Cartographe/dessine_blockout.py <traces.py> <analyse.json> Assets/Cartographe/Cartes/<nom>/blockout.png`
   Les routes sont tracées à leur largeur réelle en pixels (8 m pour une route principale) : c'est ainsi que le plugin
   retrouve l'échelle. Le plugin génère et applique dès que le fichier change (fenêtre ouverte).
4. **Vérifier** : `python Tools/Cartographe/verif_carte.py <image de référence> <carte.json> Assets/Cartographe/catalogue.json <sortie.png>`
   dessine la carte appliquée par-dessus la référence (emprises du catalogue) : la regarder avant de dire « c'est fait ».

Les couleurs de la légende (celles du plugin, `GenerateurBlockout.Classes`) : noir route principale 8 m, gris `#808080`
rue 6 m, brun `#8B5A2B` piste 4 m, bleu eau, rouge centre-ville, vert `#00FF00` résidentiel, magenta zone commerciale,
orange `#FF8000` entrée de ville, jaune ranch, vert foncé `#006400` forêt, cyan parc. Tout le reste : rien (terrain).
