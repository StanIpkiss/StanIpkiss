# Système : les assets d'extérieur (pierres, cactus, sapins, herbe)

Relu le 2026-11-08.

| Quoi | Où |
|---|---|
| Fichier Blender | `D:\Blender\Projects\MyRanch\City\MateriauxExterieur.blend`, collection `Materiaux_Exterieur` (les essais sont à part : `Essais`, scènes Nuit, Vent, LOD) |
| Scripts Blender | `City\Scripts\` : `pierres.py`, `texture_pierre.py`, `cactus.py`, `arbres.py`, `herbes.py` ; export : `exporter_exterieur.py` |
| Modèles | `Assets/Ranch/Modeles/Exterieur/{Pierres,Cactus,Arbres,Herbe}/` (un FBX par asset) |
| Prefabs | `Assets/Ranch/Prefabs/Exterieur/{Pierres,Cactus,Arbres,Herbe}/` |
| Matériaux, textures | `Assets/Ranch/Genere/Materiaux/Exterieur/`, `Assets/Ranch/Genere/Textures/Exterieur/` |
| Import | `Assets/Ranch/Editor/Outils/ImportAssetsExterieur.cs` ; shaders `Ranch/Pierre`, `Ranch/Sapin` |

## Réexporter

Dans `MateriauxExterieur.blend` : `exec(open(r"D:\Blender\Projects\MyRanch\City\Scripts\exporter_exterieur.py", encoding="utf-8").read())`.
Toujours sur décision de Benjamin. Unity refait l'import. Prefabs et matériaux sont créés s'ils manquent, **jamais écrasés** : ses réglages restent
(« Ranch > Outils > Refaire les prefabs de l'extérieur (manquants) »). Un prefab supprimé est recréé.

## Ce que fait l'import

- LOD : pierres, cactus, sapins et couches de neige ont 3 niveaux (`_LOD0/1/2`, seuils 30 %, 10 %, 1,2 %), refaits par `pierres.py`, `cactus.py`, `arbres.py`, jamais décimés. Le nom des noeuds compte :
  `exporter_exterieur.py` écarte les objets de même nom le temps de l'export (sinon `_LOD1.001`, et Unity ne voit plus les LOD).
- Pierres : `Ranch/Pierre` (`M_Roche`), couleur des sommets x grain, relief (normal map, tangentes calculées), collider convexe sur la racine (maillage LOD2).
- Cactus : `Ranch/CouleurSommets` (`M_Cactus`), capsule.
- Sapins : `Ranch/Sapin`, un matériau et un prefab par saison (`<arbre>_Printemps/Ete/Automne/Hiver`) sur le même maillage ; l'hiver porte la couche `Neige_<arbre>`
  (`M_Sapin_Neige`). Capsule sur le tronc. `_Masque` : rouge aiguilles, vert écorce, alpha découpe ; `SapinMasque.png` vient du pack Camp.
- Herbe : le matériau `Herbe3D` du terrain (`Ranch/Herbe`), sans ombres ni collider. Rouge-vert-bleu des sommets : teinte ; alpha : hauteur (vent).
  Exportées : 3 stades x 4 saisons, `Herbe_LOD1`, `Herbe_LOD2`, `Herbe_Tapis`, et `Herbe_LOD1_Saisons`, `Herbe_LOD2_Saisons` (mêmes brins, avec leurs 4 saisons : ceux de la carte).

**Un sapin n'est jamais fusionné par le regroupement statique** (2026-11-08) : son vent (`Ventiler`, Sapin.shader) lit la position dans l'arbre ; fusionné, il n'a plus de repère et ses branches partaient à des kilomètres (grandes nappes vertes et grises en jeu, « qui vont et viennent »). `Sapin.shader` porte `"DisableBatching" = "True"`, `RendreStatique` ne met pas `BatchingStatic` sur un arbre, et « Carte : poser au sol les arbres en l'air » le retire des arbres déjà posés.

## Saisons (script `Saison`, `Scripts/Systeme`)

Réglages (2026-11-08) : section **« Saisons et vent »** de `ReglagesRanch` : jours par saison, saison de départ, durée du passage, saison montrée dans l'éditeur (hors Play, `Saison` est `[ExecuteAlways]` et la pose sur tous les shaders ; changer le réglage la montre tout de suite), vent de départ. Les champs des objets `Saison` et `Vent` ne servent que sans ces réglages ; l'horloge (`Temps`) est trouvée seule (sur la carte, elle n'était pas reliée : la saison ne changeait jamais d'elle-même).
`Saison` déduit la saison des jours écoulés (`ReglagesRanch.joursParSaison`), rien à sauvegarder, et donne `_SaisonPoids` à tous les shaders (x printemps, y été,
z automne, w hiver ; passage en douceur, `dureeTransition`). Chaque asset réagit seul : `Saison.Actuelle`, `Saison.Poids`, événement `Saison.Changee`. Sans objet `Saison` : l'été.
Posé dans la vitrine et la carte principale (essai : `saisonDeDepart` sur l'objet `Saison`).
- Sapins : prefab sans suffixe (`Sapin_Dense_Grand`), `M_Sapin_Saisons` (`_Mode` 4) ; la couche de neige (`M_Sapin_Neige_Saisons`) grandit avec l'hiver.
- Herbe : `Herbe_Courte_Rase/Moyenne/Pleine` portent leurs 4 saisons : couleur des sommets = printemps, UV0 = (été, automne), UV1 = (hiver, 0), chaque couleur rangée dans un
  nombre (sRGB, r x 65536 + g x 256 + b : maillage sans compression). `M_Herbe_Saisons` (`_AvecSaisons`) ; `Herbe3D` et le terrain ne changent pas.
- Les prefabs à suffixe (`_Hiver`...) restent, figés sur leur saison.
- Pierres : `Ranch/Pierre` lit `_SaisonPoids.w` : la neige se pose sur les facettes tournées vers le ciel (`_SeuilNeige`, `_VariationNeige`), sur toutes les pierres, sans autre modèle.
- Feuilles d'automne : `Prefabs/Exterieur/Particules/FeuillesAutomne.prefab` (losanges facettés, `ParticulesSaison`), à mettre en enfant d'un arbre, échelle 1 pour 8 m de haut.
  Pas encore de limite autour du joueur : à prévoir avant d'en poser sur toute une forêt ; ne lit pas encore le vent.

## Vent (script `Vent`, `Scripts/Meteo`)

Un seul réglage pour toute la carte : Calme, Moyen, Fort (force, vitesse, appui sur l'objet `Vent`, passage en 2 s), `Vent.Choisir(niveau)`. Il donne `_Vent` (temps accumulé, force, appui) et
`_VentDirection` à tous les shaders. `Ranch/Sapin` : tronc et branches (`Ventiler`, ombres et couche de neige comprises). `Ranch/Herbe` : seulement avec `_VentCommun` (`M_Herbe_Saisons`),
`Herbe3D` et le terrain gardent leur vent à eux. Posé dans la vitrine et la carte principale ; `PoussiereSable`, `Nuages` et les feuilles ne le lisent pas encore. Sans objet `Vent`, les arbres ne bougent pas.

## Vitrine (scène d'essai)

`Assets/Ranch/VitrineExterieur.unity`, construite par `Editor/Outils/ConstructeurVitrineExterieur.cs` (« Ranch > Construire la vitrine de l'extérieur », ou le fichier
`Logs/Vitrine/exterieur.txt`), à côté de la scène ouverte, refaite à chaque fois. Ambiance du jeu (`Ambiance.asset`). Une parcelle par saison (sol couvert d'herbe, 4 sapins, 2 pierres),
une zone de désert (toutes les pierres, des cactus, d'autres au loin pour les LOD), une lampe sur la parcelle d'été. La parcelle du milieu, devant, suit la saison. En Play, `CameraVitrine` : voler avec les touches du joueur,
Maj plus vite, Espace et Ctrl monter et descendre, B saison suivante, V vent suivant, N jour ou nuit, Échap rend la souris, clic la reprend.
La caméra part du terrain « Les quatre sols » (60 x 60 m : herbe, terre, chemin, sable, en bandes de gauche à droite) ; à sa droite, « Les sols de montagne » (éboulis, roche, neige ;
pas d'asphalte : les routes ont celui du pack). Chaque sol est aussi posé là où il va (`TerrainSol`, un terrain par endroit, données `VitrineSol<Endroit>.asset`, matériau `M_SolVitrine`) :
terre entre les parcelles, herbe sous les parcelles (l'été aussi, faute d'herbe sèche), neige en hiver avec roche et éboulis autour des deux pierres, sable au désert avec
éboulis sous la rangée de pierres et une piste (Chemin) entre les cactus. La parcelle « Suit la saison » garde son plan coloré (la caméra change sa couleur).

## Les sols

`City\Scripts\texture_sol.py` dessine chaque caillou un à un (galets facettés, 3 tailles, en amas ; 2048 px pour 6 m) : Terre, Sable, Chemin, Herbe, et depuis le 2026-11-08 Roche (plaques de ~85 cm taillées
en facettes, fentes interrompues avec du gravier), Eboulis (pierres anguleuses serrées), Neige (grandes facettes blanc-bleu, quelques pierres), Asphalte (granulats fins) ; les 8 sont copiés dans Unity
(manquent HerbeSeche et RocheRouge, les deux autres couches de la carte) ; `exporter_sol.py` copie dans `Genere/Textures/Exterieur/` les images `Sol<Nom>`, `...Relief`, `...Masque`
(bleu du masque : la hauteur). Essai seulement dans la vitrine (`Sol_<Nom>.terrainlayer`, `M_SolVitrine`, `VitrineSols.asset`) : frontières mélangées par la hauteur (`_HeightTransition`), réglage du shader de terrain d'Unity,
**limité à 4 couches**.
Carte principale (2026-11-08) : `CoucheRelief` (`ReliefCarte.cs`, liste `SolsDessines`) met le sol dessiné sur les couches Herbe, Terre, Asphalte, Roche, Neige, Sable, Eboulis
(tuile de 6 m, remise seulement au passage : un réglage de la couche ensuite reste ; sans masque : inutile sans mélange par la hauteur, la vitrine garde le sien ;
neige et asphalte importées en 1024 px, les autres en 2048) ; HerbeSeche et RocheRouge gardent leur texture faite par le code. Appliqué sans reconstruire par
« Ranch > Migrations > Sols dessinés sur la carte » (ne touche que les `.terrainlayer`, le Tutoriel en profite aussi ; couches d'avant dans `Sauvegardes/Avant-sols-dessines/`).
9 couches : pas de mélange par la hauteur (frontières en fondu), il faudra un shader de terrain à nous, qui portera aussi les saisons. Le sol Chemin n'est pas utilisé par la carte (les pistes sont sur Terre).

## Sol des saisons (shader `Ranch/Terrain`, 2026-11-08, essai dans la vitrine seulement)

`Assets/Ranch/Shaders/Terrain/` : copie du shader de terrain d'URP 17.0.4 (`SolSaisons.shader`, `...Ajout` et `...Base` pour les passes au-delà de 4 couches et le lointain,
`SolSaisonsPasses.hlsl` : chercher « Ranch » pour les changements ; à recopier à une mise à jour d'URP). Les saisons sont dans `SolSaisons.hlsl`, choisies avec Benjamin :
- herbe : le sol d'herbe prend la teinte de l'herbe 3D (`_Teinte<Saison>`, multiplicateurs ; la texture est le printemps). Il est reconnu à sa couleur (vert dominant, `_HerbeSeuil`) :
  le terrain ne dit pas quelle couche est quoi ;
- hiver : la neige (`_NeigeSol`, texture Neige) se pose d'abord au plus bas, entre les cailloux (hauteur des sols = bleu du masque, donc `_MASKMAP` et des masques), par plaques,
  puis couvre tout ; pentes raides en partie nues (`_NeigePente`) ; jamais tout blanc : quelques petits trous de terre au hasard (`_NeigeTrous`, `_NeigeTailleTrous` ; l'herbe
  y prend `_TeinteHiver`, brun d'herbe morte). Elle arrive et fond pendant le passage de saison (`dureeTransition` de `Saison`). Les autres sols ne changent pas.
- Sans objet `Saison` (et hors Play) : l'été. `_SaisonFixe` sur le matériau fige une saison.
Vitrine : `M_SolVitrine` (règle tout, suit la saison : touche B) ; `M_SolVitrine_<Saison>` sont des copies figées, refaites à chaque construction. Chaque parcelle de saison a
herbe + roche et éboulis autour de ses pierres (neige posée par le shader en hiver) ; « Suit la saison » a un terrain (herbe, piste, roche, éboulis) au lieu du plan coloré.
Tout le sol d'herbe (parcelles, « Suit la saison », bande d'herbe des quatre sols) est couvert d'herbe 3D par une instance de `HerbeDessinee` par terrain (champs `terrainVise`,
`coucheHerbe` = `Sol_Herbe` : sans couches de détails, l'herbe pleine pousse là où cette couche domine, `seuilCoucheHerbe`) ; parcelles figées : `M_Herbe_Saisons_<Saison>`
(copies du matériau du prefab, `_SaisonFixe` ajouté à `Ranch/Herbe`). En Play seulement. Les anciens carrés d'herbe de 6 m sont retirés.
Sur la carte depuis le 2026-11-08 (« Ranch > Migrations > Carte : sol des saisons et herbe 3D », `Migrations/HerbeCarte.cs`) : `Relief.mat` passe sur `Ranch/Terrain` (`MateriauRelief` : shader, `_MASKMAP`, `_NORMALMAP`, textures de neige ; les réglages faits sur le matériau sont gardés ; les terrains de fond le partagent), les couches dessinées retrouvent leur masque, importé en 1024 px. Pas de mélange par la hauteur (9 couches). Hors Play, l'herbe du sol est en été (plus jaune). Teinte d'été (`_TeinteEte`) : (2,8 ; 1,25 ; 1) depuis le 2026-11-08 (la première, (3,5 ; 0,97 ; 0,96), rendait le sol orange vif sur la carte) ; `MettreAJourTeinteEte` ne la change que si le matériau a encore l'ancienne valeur. Au loin (au-delà du `basemapDistance` des terrains), le shader de base d'URP, sans saisons : notre copie (`SolSaisonsBase.shader`) rendait le lointain tout rose sur la carte (la vitrine, trop petite, ne s'en servait jamais) ; cause non trouvée (« All subshaders removed », sans erreur dans le journal).
Herbe 3D : `SemerHerbeCarte` resème la carte d'herbe (couches de détails, que `HerbeDessinee` dessine) sur toute la zone jouable finale + `LargeurPenteBord` (le haut plateau n'en avait presque pas : semée à la construction, sur l'ancienne zone), avec `TouffesNaturelles` ; rien à moins de 1,5 m d'une route (courbe du pack), 2,5 m d'un chemin, sur le fleuve, les étangs, le désert (Sable + RocheRouge > 0,4) ; moins sur la roche ; puis `DegagerHerbe` sous ce qui est posé (arbres exclus). Broutage et repousse remis à zéro.
**Peindre l'herbe à la main** (2026-11-09) : terrain « Relief », outil « Paint Details », une des 4 sortes d'herbe ; la vue Scene suit la peinture (pendant que le terrain est sélectionné, `HerbeDessinee` refait ses plaques toutes les 0,5 s). Les retouches survivent aux semis : chaque semis garde ce qu'il a calculé (`Sauvegardes/Herbe-sans-retouches.bin`) et remet par-dessus ce qui en diffère (puis rien sur les routes) ; « Carte : oublier mes retouches d'herbe » les abandonne. Appelé aussi à la fin de « Refaire les montagnes » et « Tout refaire », après le peuplement.

## Dans la carte principale (migration `Editor/Migrations/NatureCarte.cs`)

« Ranch > Migrations > Nature : les nouveaux assets dans la carte principale », ou le fichier `Logs/Vitrine/nature.txt`. Rejouable : elle ne prend que ce qui est encore de l'ancien décor ;
le générateur, « Refaire les montagnes » et « Tout refaire » l'appellent en dernier, car leurs passes replantent de l'ancien décor. Copie de la carte d'avant : `Sauvegardes/Avant-nature-carte/`.

- `Decor/Sapin`, `Arbre` (devient un sapin), `Rocher`, `RocherRouge`, `Cactus` sont remplacés sur place : même position, rotation, parent, nom, caché s'il l'était ; le modèle dépend de la position (toujours le même au même endroit).
  Sapins : les 4 prefabs qui suivent la saison (45 % dense grand, 25 % ouvert grand, 20 % dense petit, 10 % ouvert petit). Rochers : ramenés à la largeur de l'ancien. Rochers rouges : les 2 pierres du désert.
- Restent à l'ancien modèle, faute d'asset : `Armoise`, `Buisson` (à modéliser). Le Tutoriel et les autres scènes ne changent pas.
- Objets ajoutés : `Saison` (avec `NeigeSapins`, qui éteint les couches de neige hors de l'hiver : moitié moins de rendus), `Vent`, et l'instance de `Prefabs/Exterieur/Herbe/HerbeDessinee.prefab`.

### L'herbe (`HerbeDessinee`, `Scripts/Commun`)

Le terrain d'Unity n'a pas de LOD pour ses détails : sur la carte, il ne dessine plus l'herbe (`detailObjectDistance` 0 ; pour revenir en arrière : 100 et désactiver l'objet). Ses couches restent **la donnée**
(broutage, dégagement, sauvegarde : `HerbeTerrain`, qui signale ses changements par `CasesChangees`). Le script lit ces couches et pose des plaques en quinconce (0,68 m), par carrés de 16 m autour de la caméra :
vraie plaque jusqu'à 8 m (`Herbe_Courte_Rase/Moyenne/Pleine` selon la repousse, `HerbeTerrain.PartRepoussee`), `Herbe_LOD1_Saisons` (280 tris) jusqu'à 25 m, `Herbe_LOD2_Saisons` (60 tris) jusqu'à `distanceMax` (100 m),
puis la plaque s'abaisse sur `fondu` (`_HerbeFondu`, dans `Ranch/Herbe`) et le sol prend le relais. Couverture : `touffesPourTapisComplet` touffes par case, moins = clairsemé ; rien sur la couche `Sable`.
Tout se règle sur le prefab ; en Play, ses champs « Mesure » donnent plaques, triangles et appels de dessin. Hors Play, l'herbe est aussi dessinée dans la vue Scene autour de sa caméra (depuis le 2026-11-08 : `[ExecuteAlways]`, `RenderPipelineManager.beginCameraRendering`, case `visibleDansEditeur` pour l'éteindre ; après une retouche du terrain à la main, désactiver puis réactiver l'objet pour la reposer). Pas quand un prefab est ouvert (2026-11-10 : l'herbe de la carte s'affichait dans le prefab du boucher).

**Sapins en arbres du terrain (2026-11-10, codé, pas encore lancé)** : le Play mettait longtemps (mesuré : 6,1 s pour recharger la carte, 65 Mo,
~11 000 sapins-objets de ~30 objets chacun). « Ranch > Carte > Sapins : passer en arbres du terrain » (`SapinsEnArbresTerrain.cs`) : copie de la
scène et des données des terrains dans `Sauvegardes/Sapins-avant-terrain_<date>/` ; un prefab par sorte (`Prefabs/Exterieur/Arbres/Terrain/<sapin>_Terrain` :
même sapin, couche de neige rangée dans ses LOD, sans collider) ; chaque sapin actif, droit (< 3°), posé sur un terrain et hors d'un autre prefab
devient un arbre de ce terrain (position, rotation Y, échelle) ; collisions = vraies capsules sous « Arbres du terrain (collisions) » (carrés de 64 m),
PAS celles du terrain (bêtes, employés, poules… ignorent le `TerrainCollider` : ils prendraient les troncs pour du sol) ; relevé `sapins.json`.
« Sapins : remettre en objets » refait les sapins depuis le dernier relevé et retire ce qui a été ajouté. Après le passage, NatureCarte,
SapinsSurLesRoutes, « poser au sol »… ne voient plus ces sapins (les remettre en objets d'abord) ; `CarteFeuillesAutomne` lit aussi les arbres du terrain.
`Sapin.shader` : `SansNeigeHorsHiver` replie la couche de neige (mode 3, suit l'hiver) hors de l'hiver dès les sommets (sur le terrain, `NeigeSapins`
ne peut pas l'éteindre).

**Sapins sur les routes (2026-11-10)** : NatureCarte avait changé en sapins aussi les petits arbres ronds de rue de Beckwood (groupe
« Mobilier » : 2nd Street, avenues) et les arbres de jardin des maisons (« Lot » du « Quartier résidentiel ») ; Benjamin : « les sapins
sur les routes faut les supp », puis « ils sont toujours devant ou à côté des maisons ». « Ranch > Migrations > Carte : supprimer
les sapins sur les routes et trottoirs » (`SapinsSurLesRoutes.cs`) SUPPRIME les sapins du groupe « Mobilier », ceux des jardins et ceux dont le pied
repose sur une voie (collider sous le tronc nommé route, rue, ruelle, trottoir, street, avenue, chaussée, jonction, passage, parking,
carrefour, ou l'un de ses parents) ; copie de la scène avant, Ctrl+Z, compte dans la console. NatureCarte ne change plus les arbres de
rue (« Mobilier ») ni de jardin en sapins. Le parc (« Parc ») est gardé. La commande refait ensuite la carte des feuilles mortes
(`CarteFeuillesAutomne`) : sinon le tapis d'automne restait là où étaient les arbres (Benjamin). Pour la refaire seule (après des arbres
supprimés ou déplacés à la main) : « Ranch > Migrations > Carte : refaire les feuilles mortes autour des arbres ». Ctrl+Z remet les
arbres mais pas les feuilles : relancer ce menu après.

Optimisations sans effet visible (relu le 2026-11-08) : seuls les carrés qui peuvent entrer dans `distanceMax` (depuis la case de l'œil ou une voisine : portée + 1,5 case) sont posés, et oubliés une case plus loin
(~210 carrés au lieu de 289) ; chaque carré garde le poids de la couche `Sable` de sa zone (les cartes de sol ne changent pas en jeu : relues si la zone ou le terrain change) ; pour les carrés à moins de 25 m,
chaque plaque hors d'un frustum élargi de 25 % (marge = taille du maillage + vent du shader) n'est pas envoyée (les champs « Mesure » comptent donc moins de plaques). `TerrainJeu.Principal` ne cherche
« Relief » que toutes les 2 s en jeu tant qu'il ne l'a pas trouvé.

### Les arbres en peuplements (`Editor/Migrations/PeuplementArbres.cs`, 2026-11-08)

« Ranch > Migrations > Carte : peupler les arbres (vallée de l'ouest et montagnes) » ; appelée aussi par « Refaire les montagnes » et « Tout refaire », juste avant `PoserArbresAuSol`.
Sur le terrain du jeu tel qu'il est (`TerrainJeu.Principal`, « Relief ») :
- **Les anciens arbres qui ne vont pas sont cachés** (`SetActive(false)` + suffixe « (peuplement) »), partout : pente > 60 %, roche nue (couche Roche + RocheRouge > 0,4 ET pente > 40 %),
  dans un pré, une cour, un lieu ou un étang, à moins de 3 m d'une route ou d'un chemin, un des deux troncs à moins de 1,2 m ; dans la vallée de l'ouest (zone jouable, flanc, + 30 m), tous.
  Les arbres posés par les lieux (sous « Lieux », hors « Décor de la vallée » : jardins, rues, parc) ne sont pas jugés sur les lieux, les cours ni les routes.
- **Plantés** sous « Peuplement » (racine de la scène, un groupe par région : Plateau, Collines, Flanc, Prairie, Montagnes, Étangs, Brise-vent ; statique), avec les 4 sapins qui suivent la saison :
  une case de 7 m par arbre possible (`DensiteCoeur` 200/ha), un masque de bruit à deux échelles (150 et 40 m, lisière fondue) dont le seuil est pris **par région** sur son sol libre
  (couverture visée : plateau 30 %, collines 40 %, flanc 35 %, prairie 12 %, montagnes 65 %), multipliée par une note d'aptitude : pente (1 jusqu'à 35 %, 0,4 à 60 %, 0 à 70 %), roche nue, désert (Sable + RocheRouge > 0,3),
  versant nord x 1,5 / sud x 0,5, creux x 1,5 / crête x 0,6 (écart au relief lissé sur ~50 m), altitude (forêt jusqu'à 150 m, petits arbres épars jusqu'à 165 m, rien au-dessus).
  Montagnes jusqu'à `DistanceMaxMontagnes` (350 m) de la zone jouable, fondues sur 60 m et avant le bord du terrain (les terrains « Fond » n'ont pas d'arbres).
  Au cœur : `Sapin_Dense_Grand` (70 %) ou `Ouvert_Grand`, échelle 1,1 à 1,6 ; en lisière : `Ouvert_Grand`, `Ouvert_Petit`, `Dense_Petit`, 0,8 à 1,1. Écart 2,5 m x échelle entre troncs (anciens arbres et rochers compris).
  Distances : routes 4 m depuis la chaussée puis de plus en plus d'arbres jusqu'à 10 m ; chemins 4 puis 8 m ; prés, cours, lieux, terrains, étangs 4 m. Pas d'arbre seul : un groupe de moins de 5 (anciens compris) est retiré.
  Étangs : un arc de 90 à 180°, ou deux de 90 à 120° face à face, à 4-24 m de la rive, jamais une couronne. Brise-vent : 8 à 20 arbres le long des côtés ouest et nord de chaque cour (`CoursVallee`), à 6-10 m.
- Plafond `MaxArbresPeuplement` (9000) : au-delà, une part égale est gardée partout (avertissement dans la console). Bilan dans la console : arbres par région, surfaces, densité, cachés par raison.
- Estimé hors d'Unity (relief `Relief-sans-retouches.bin`, peinture du sol estimée) : ~4 900 arbres (plateau ~340, collines ~130, flanc ~160, prairie ~150, montagnes ~4 100, dont ~40 en arcs autour des étangs) + les brise-vent ;
  ~2 900 anciens cachés (vallée 1 390, roche 680, pente 410, doublons 380, prés 19, voies 25). Plafond non atteint.
- **La peinture des montagnes met de la roche partout au-dessus de 50 à 110 m** (`PeindreMontagnes`), même à plat : la forêt y pousse sur la couche Roche (seule la roche nue, pente > 40 %, l'empêche).
  À faire : un sol de forêt (herbe sèche, terre) peint sous les peuplements.
- Réglages : en tête de `PeuplementArbres.cs` (constantes commentées). Rejouable (déterministe : le hasard vient de la position).
  Annuler : supprimer le groupe « Peuplement », puis « Ranch > Migrations > Carte : remettre les arbres cachés par le peuplement ».
  Le groupe n'est pas recalé quand le sol bouge (retouches, « revenir au terrain d'avant ») : relancer la passe, ou « Carte : poser au sol les arbres en l'air ».

### Affleurements rocheux (`Editor/Migrations/AffleurementsRocheux.cs`, 2026-11-08)

Benjamin : « rendre les montagnes plus jolies, avec des pierres en relief » (le flanc du haut plateau et les montagnes : de grandes pentes lisses, toutes en couche Roche).
« Ranch > Migrations > Carte : affleurements rocheux (montagnes et flanc du plateau) » ; appelée aussi par « Refaire les montagnes » et « Tout refaire », juste après `PeuplerArbres`, avant `SemerHerbeCarte` (l'herbe est enlevée sous les pierres).
Code écrit sans Unity, pas encore lancé.
- **Les pierres**, sous « Affleurements » (racine de la scène ; « Flanc du plateau », « Montagnes », puis un objet « Affleurement n » par groupe ; statique) : des groupes de 3 à 9 `Rocher_*`.
  Gris (`GrisBloc`, `GrisDalles`, `Pointu`, `Amas`, `GrosRond`, `Rond`) ; ceux du désert (`DesertPile`, `DesertPlateau`, `GrandBanc`, `Strates`) là où la couche RocheRouge pèse plus de 0,4.
  La plus grosse fait 2 à 6 « pierres ordinaires » de 2 m (4 à 12 m de large, plus souvent petite), les autres 20 à 55 % d'elle, contre une pierre du groupe, surtout vers l'aval.
  Enfoncées de 30 à 55 % de leur hauteur (plus si le bord aval flotterait, 85 % au plus), penchées de 35 à 70 % de la pente, tournées au hasard.
- **Où** : le flanc du haut plateau (`MonteePlateauOuest` entre 0,03 et 0,97) et les montagnes jusqu'à 450 m de la zone jouable (fondu sur 40 m, rien à moins de 15 m du bord du terrain : pas sur les « Fond »), toutes altitudes (neige du shader).
  Pentes de 30 à 80 % (jusqu'à 85 % en baissant) et crêtes (3 m au-dessus du relief lissé) ; 5 fois moins sous 25 %, rien sous 10 % hors crête. Espacés de 40 à 90 m (bruit de 250 m ; plus sur les replats).
  À 8 m au moins des routes et chemins, 10 m des prés, cours, lieux, grands terrains, étangs, 12 m du fleuve, 4 m d'un arbre du « Peuplement » ; ni sur un autre rocher.
- **La peinture** (terrain « Relief », couches lues par leur nom) : une coulée d'Eboulis sous chaque groupe vers l'aval (2 à 3 fois son diamètre, contour irrégulier, arrêtée avant une voie ; prend roche, herbe sèche et herbe) ;
  et dans la même région (montagnes : à partir de 20 m de la zone, là où `PeindreMontagnes` a mis sa roche), seule la Roche change : herbe sèche par plaques sous 45 % (presque partout sur les replats),
  éboulis dans les creux en pente et par plaques (bruit de 35 m), roche nue au-dessus de 55 %. Jamais sur Terre, Asphalte, Sable, Neige, RocheRouge, au-dessus de 160 m, sur les voies, prés, lieux, étangs.
  Le sol d'avant est gardé dans `Sauvegardes/Relief-affleurements-sol.bin` avec l'empreinte du sol peint : rejouée seule, la passe repart de lui (aucun cumul) ; si le sol a été repeint entre-temps (« Refaire les montagnes »), le sol actuel devient le sol d'avant. `Relief.asset` est partagé avec le Tutoriel : il voit la même peinture.
- Plafond `MaxPierresAffleurements` (1500) : au-delà, les groupes s'écartent partout (avertissement dans la console). Bilan dans la console : groupes, pierres, hectares repeints, coulées.
- Estimé hors d'Unity (relief `Relief-sans-retouches.bin`, forêt et peinture estimées) : ~290 groupes, ~1 500 pierres (flanc ~13 groupes, montagnes ~275), voisin le plus proche à 65 m (médiane) ;
  ~45 ha de roche repeints (sur ~170), ~9 ha de coulées ; ~110 ha restent en roche nue (pentes > 55 %) : pour en casser plus, monter `PenteRocheNueAffleurement`.
- Réglages : en tête du fichier (constantes commentées). Le groupe n'est pas recalé quand le sol bouge : relancer la passe. Annuler les pierres : supprimer « Affleurements » (la peinture reste jusqu'à « Refaire les montagnes »).

## Pas encore fait

- RocheRouge garde l'ancienne texture. HerbeSeche (la prairie dorée) est dessinée depuis le 2026-11-08 (`texture_sol.py`, brins dorés, plus clairsemée que l'Herbe), branchée dans `SolsDessines` et `exporter_sol.py`. Elle suit les saisons par ses propres teintes (`_TeinteSeche<Saison>` : olive au printemps, dorée en été, plus brune en automne) : pas reconnaissable à sa couleur (trop proche du sable), elle est marquée par `diffuseRemapMax.w = 0,5` sur sa couche (posé par `CoucheRelief`), un réglage du terrain qui ne joue qu'à 4 couches au plus sans mélange par la hauteur ; `PoidsHerbeSeche` dans `SolSaisons.hlsl`. Pas au loin (shader de base d'URP). Automne : vert profond (0,5 ; 0,95 ; 0,7) depuis le 2026-11-08 (Benjamin : « pas jaune, vert »).
- Feuilles mortes en automne (2026-11-08) : texture `Feuilles` de `texture_sol.py` (petites feuilles plates orange, rouges, brunes, ocre ; `SolFeuilles.png`) ; `CarteFeuillesAutomne` (HerbeCarte.cs) écrit `Genere/Carte/FeuillesAutomne.png` (1024 px, une tache de `RayonFeuilles` 6 m x l'échelle autour de chaque arbre actif) et la pose sur le matériau du terrain (`_FeuillesCarte`, `_FeuillesSol`, `_FeuillesZone`) ; le shader pose le tapis en automne, par plaques (`_FeuillesForce`, `_FeuillesTaille`), la neige le couvre en hiver. Refaite par « Carte : sol des saisons et herbe 3D » et à la fin des passes : après avoir déplacé des arbres à la main, relancer le menu.
- Une seule herbe (la courte) : les 4 sortes du terrain donnent la même plaque ; pas de hautes herbes ni d'herbe sèche, et rien sur le sable. Reste les autres familles.
- Après remplacement, les trous d'herbe sous les pierres restent ceux des anciennes (`DegagerHerbe` non rejoué : il écrit dans `Relief.asset`, partagé avec le Tutoriel).
- Faces cachées des pierres non retirées (LOD0).
- Premières plaques d'herbe (`Herbe_Courte_B/C`, `Herbe_Moyenne_*`, `Herbe_Haute_*`) non refaites, non exportées.
