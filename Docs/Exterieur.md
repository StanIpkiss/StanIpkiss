# Système : les assets d'extérieur (pierres, cactus, sapins, herbe, sols, saisons, vent)

Relu le 2026-12-09 (niveaux de détail des sapins repoussés, marge avant de simplifier) ; 2026-12-08 (arbres de la zone en série ; forêt des collines : essai des faux sapins et de la canopée ; le reste relu le 2026-11-12).

| Quoi | Où |
|---|---|
| Fichier Blender | `D:\Blender\Projects\MyRanch\City\MateriauxExterieur.blend`, collection `Materiaux_Exterieur` (essais à part : `Essais`, scènes Nuit, Vent, LOD) |
| Scripts Blender | `City\Scripts\` : `pierres.py`, `texture_pierre.py`, `cactus.py`, `arbres.py`, `herbes.py`, `texture_sol.py` ; export : `exporter_exterieur.py`, `exporter_sol.py` |
| Modèles / prefabs | `Assets/Ranch/Modeles/Exterieur/{Pierres,Cactus,Arbres,Herbe}/`, `Assets/Ranch/Prefabs/Exterieur/{Pierres,Cactus,Arbres,Herbe,Particules}/` |
| Matériaux, textures | `Assets/Ranch/Genere/Materiaux/Exterieur/`, `Assets/Ranch/Genere/Textures/Exterieur/` |
| Import | `Editor/Outils/ImportAssetsExterieur.cs` ; shaders `Ranch/Pierre`, `Ranch/Sapin`, `Ranch/Herbe`, `Ranch/Terrain` |
| Passes sur la carte | `Assets/Ranch/Editor/Carte/` (NatureCarte, HerbeCarte, PeuplementArbres, AffleurementsRocheux, ArbresAuSol, SapinsSurLesRoutes, SapinsEnArbresTerrain, ArbresHorsDuDesert, ValleeOuest…) + `Editor/ReliefCarte.cs` ; menus « Ranch > Carte > … » |

## Décisions de Benjamin (style)

- Couleurs sourdes, pas flashy (cactus vert-gris). Pierres : blocs taillés par plans, fentes ; la « grande pointe » est refusée.
- Sapins : 4 arbres du pack Camp, couleurs par les propriétés du matériau, pas par les rampes.
- Herbe en **plaques d'environ 1 m**, pas en touffes.
- Automne de l'herbe sèche : « pas jaune, vert » → vert profond (0,5 ; 0,95 ; 0,7).
- Teinte d'été du sol d'herbe `_TeinteEte` = (2,8 ; 1,25 ; 1) : l'ancienne (3,5 ; 0,97 ; 0,96) rendait le sol orange vif ; `MettreAJourTeinteEte` ne la change que si le matériau a encore l'ancienne valeur.
- « Les sapins sur les routes faut les supp », « ils sont toujours devant ou à côté des maisons » : pas de sapin en rue ni en jardin (voir plus bas). Le parc (« Parc ») garde ses arbres.
- Ses retouches à la main (relief sculpté, herbe peinte) survivent à toute passe (voir « Herbe »).
- Export Blender → Unity seulement sur sa décision.

## Réexporter

Dans `MateriauxExterieur.blend` : `exec(open(r"D:\Blender\Projects\MyRanch\City\Scripts\exporter_exterieur.py", encoding="utf-8").read())`. Unity refait l'import.
Prefabs et matériaux créés s'ils manquent, **jamais écrasés** (« Ranch > Outils > Refaire les prefabs de l'extérieur (manquants) ») ; un prefab supprimé est recréé.

## Ce que fait l'import

- LOD : pierres, cactus, sapins et couches de neige ont 3 niveaux (`_LOD0/1/2`, seuils 30 %, 10 %, 1,2 %), faits par les scripts Blender, jamais décimés.
  Piège : le nom des noeuds compte ; `exporter_exterieur.py` écarte les objets de même nom pendant l'export (sinon `_LOD1.001` et Unity ne voit plus les LOD).
- Pierres : `Ranch/Pierre` (`M_Roche`), couleur des sommets x grain, normal map (tangentes calculées), collider convexe sur la racine (maillage LOD2).
- Cactus : `Ranch/CouleurSommets` (`M_Cactus`), capsule.
- Sapins : `Ranch/Sapin`, un matériau et un prefab par saison (`<arbre>_Printemps/Ete/Automne/Hiver`) sur le même maillage ; l'hiver porte la couche `Neige_<arbre>` (`M_Sapin_Neige`). Capsule sur le tronc.
  `_Masque` : rouge aiguilles, vert écorce, alpha découpe (`SapinMasque.png` du pack Camp).
- Herbe : matériau `Herbe3D` (`Ranch/Herbe`), sans ombres ni collider. RVB des sommets = teinte, alpha = hauteur (vent).
  Exportées : 3 stades x 4 saisons, `Herbe_LOD1`, `Herbe_LOD2`, `Herbe_Tapis`, `Herbe_LOD1_Saisons`, `Herbe_LOD2_Saisons` (celles de la carte).
- **Piège : un sapin n'est jamais fusionné par le regroupement statique.** Son vent (`Ventiler`) lit sa position dans l'arbre ; fusionné, les branches partaient à des kilomètres (nappes vertes qui vont et viennent).
  `Sapin.shader` a `"DisableBatching" = "True"`, `RendreStatique` (ValleeOuest.cs) ne met pas `BatchingStatic` sur un arbre, « Poser au sol les arbres en l'air » le retire.

## Saisons (`Scripts/Systeme/Saison.cs`)

- Réglages : section **« Saisons et vent »** de `ReglagesRanch` (jours par saison, saison de départ, durée du passage, saison montrée dans l'éditeur, vent de départ). Les champs des objets `Saison`/`Vent` ne servent que sans ces réglages. L'horloge (`Temps`) est trouvée seule.
- `Saison` (`[ExecuteAlways]`) déduit la saison des jours écoulés (rien à sauvegarder) et donne `_SaisonPoids` à tous les shaders (x printemps, y été, z automne, w hiver ; fondu `dureeTransition`). API : `Saison.Actuelle`, `Saison.Poids`, événement `Saison.Changee`. Sans objet `Saison` : l'été.
- Sapins : prefab sans suffixe (`Sapin_Dense_Grand`…), `M_Sapin_Saisons` (`_Mode` 4) ; la neige (`M_Sapin_Neige_Saisons`) grandit avec l'hiver. `NeigeSapins` éteint les couches de neige hors hiver. Les prefabs à suffixe (`_Hiver`…) restent, figés.
- Herbe : `Herbe_Courte_Rase/Moyenne/Pleine` portent leurs 4 saisons (couleur des sommets = printemps, UV0 = (été, automne), UV1 = (hiver, 0) ; couleur rangée en un nombre sRGB r x 65536 + g x 256 + b, maillage sans compression). Matériau `M_Herbe_Saisons` (`_AvecSaisons`).
- Pierres : `Ranch/Pierre` lit `_SaisonPoids.w` : neige sur les facettes tournées vers le ciel (`_SeuilNeige`, `_VariationNeige`).
- Feuilles d'automne en particules : `Prefabs/Exterieur/Particules/FeuillesAutomne.prefab` (`ParticulesSaison`), enfant d'un arbre, échelle 1 pour 8 m. **Pas de limite autour du joueur** (à faire avant une forêt entière) ; ne lit pas le vent.

## Vent (`Scripts/Meteo/Vent.cs`)

- Un seul réglage pour la carte : Calme, Moyen, Fort (`Vent.Choisir(niveau)`, passage en 2 s). Donne `_Vent` (temps, force, appui) et `_VentDirection` à tous les shaders. Jamais de rig.
- `Ranch/Sapin` : tronc et branches (`Ventiler`, ombres et neige comprises). `Ranch/Herbe` : seulement avec `_VentCommun` (`M_Herbe_Saisons`) ; `Herbe3D` et le terrain gardent leur vent.
- Sans objet `Vent`, les arbres ne bougent pas. `PoussiereSable`, `Nuages`, feuilles : ne le lisent pas encore.

## Vitrine (scène d'essai)

- `Assets/Ranch/Scenes/Vitrines/VitrineExterieur.unity`, construite par `Editor/Outils/ConstructeurVitrineExterieur.cs` (« Ranch > Construire la vitrine de l'extérieur », ou fichier `Logs/Vitrine/exterieur.txt`), refaite à chaque fois.
- Une parcelle par saison, une zone de désert, « Suit la saison » au milieu ; terrains « Les quatre sols » et « Les sols de montagne » ; chaque sol posé là où il va (`TerrainSol`, données `VitrineSol<Endroit>.asset`, matériau `M_SolVitrine` qui suit la saison ; `M_SolVitrine_<Saison>` figés).
- `CameraVitrine` en Play : voler (touches du joueur, Maj, Espace/Ctrl), B saison suivante, V vent suivant, N jour/nuit.

## Les sols

- `texture_sol.py` dessine chaque caillou (galets facettés ; 2048 px pour 6 m) : Terre, Sable, Chemin, Herbe, HerbeSeche, Roche, Eboulis, Neige, Asphalte, Feuilles. `exporter_sol.py` copie `Sol<Nom>`, `…Relief`, `…Masque` (bleu = hauteur) dans `Genere/Textures/Exterieur/`.
- Carte : `CoucheRelief` (`Editor/ReliefCarte.cs`, liste `SolsDessines`) pose le sol dessiné sur les couches (tuile 6 m ; posé seulement au passage, un réglage de couche fait ensuite reste). RocheRouge garde sa texture faite par code. Le sol Chemin n'est pas utilisé (pistes sur Terre). `Relief.asset` est partagé avec le Tutoriel.
- 9 couches : pas de mélange par la hauteur (réservé à 4 couches max dans le shader d'Unity), frontières en fondu.

## Sol des saisons (shader `Ranch/Terrain`)

- `Assets/Ranch/Shaders/Terrain/` : copie du shader de terrain d'URP 17.0.4 (`SolSaisons.shader`, `…Ajout`, `…Base`, `SolSaisonsPasses.hlsl` : chercher « Ranch » pour nos changements ; **à recopier à une mise à jour d'URP**). Saisons dans `SolSaisons.hlsl`.
- Herbe du sol : prend la teinte de l'herbe 3D (`_Teinte<Saison>`), reconnue à sa couleur (vert dominant, `_HerbeSeuil`) car le terrain ne dit pas quelle couche est quoi.
- HerbeSeche : ses propres teintes (`_TeinteSeche<Saison>` : olive, dorée, vert profond en automne), marquée par `diffuseRemapMax.w = 0,5` sur sa couche (posé par `CoucheRelief`) ; `PoidsHerbeSeche`.
- Hiver : neige (`_NeigeSol`) d'abord au plus bas entre les cailloux, par plaques, puis partout ; pentes raides en partie nues (`_NeigePente`) ; jamais tout blanc (`_NeigeTrous`, `_NeigeTailleTrous`, l'herbe y prend `_TeinteHiver`).
- Feuilles mortes : `CarteFeuillesAutomne` (HerbeCarte.cs) écrit `Genere/Carte/FeuillesAutomne.png` (tache de `RayonFeuilles` 6 m x échelle autour de chaque arbre actif, arbres du terrain compris) et la pose sur le matériau (`_FeuillesCarte`, `_FeuillesSol`, `_FeuillesZone`, `_FeuillesForce`, `_FeuillesTaille`). Après avoir déplacé ou supprimé des arbres à la main : « Ranch > Carte > Refaire les feuilles mortes autour des arbres » (Ctrl+Z ne remet pas les feuilles).
- Sans objet `Saison` (et hors Play) : l'été. `_SaisonFixe` fige une saison sur un matériau.
- Carte : « Ranch > Carte > Sol des saisons et herbe 3D » (`HerbeCarte.cs`) met `Relief.mat` sur `Ranch/Terrain` (`MateriauRelief`, garde les réglages faits sur le matériau ; partagé par les terrains de fond).
- **Piège :** au loin (au-delà de `basemapDistance`), c'est le shader de base d'URP, sans saisons : notre `SolSaisonsBase.shader` rendait le lointain tout rose (« All subshaders removed » ; piste : son `UsePass` en casse mixte). Il n'était plus référencé : rangé le 2026-11-17 dans `Sauvegardes/Shaders-retires/`. Depuis le 2026-11-17, l'import de l'extérieur ne pose `_VentCommun` de `M_Herbe_Saisons` qu'à la création du matériau, et les textures (roche, sapins) que dans un emplacement vide : tes réglages ne sont plus écrasés. « Poser la nouvelle nature » demande d'abord, refuse si la carte ouverte a des changements non enregistrés, et n'enregistre plus une carte que tu as ouverte.

## Herbe (`Scripts/Commun/HerbeDessinee.cs`)

- Le terrain ne dessine plus l'herbe (`detailObjectDistance` 0 ; pour revenir : 100 et désactiver l'objet). Ses couches de détails restent **la donnée** (broutage, dégagement, sauvegarde : `HerbeTerrain`, signal `CasesChangees`).
- `HerbeDessinee` pose des plaques en quinconce (0,68 m) par carrés de 16 m autour de la caméra : vraie plaque jusqu'à 8 m (`Herbe_Courte_Rase/Moyenne/Pleine` selon `HerbeTerrain.PartRepoussee`), `Herbe_LOD1_Saisons` (280 tris) jusqu'à 25 m, `Herbe_LOD2_Saisons` (60 tris) jusqu'à `distanceMax` (100 m), puis fondu (`_HerbeFondu`).
- Réglages sur le prefab `Prefabs/Exterieur/Herbe/HerbeDessinee.prefab` : `touffesPourTapisComplet`, `distanceMax`, `fondu`, `visibleDansEditeur` ; champs « Mesure » en Play. Rien sur la couche `Sable`. Vitrine : `terrainVise`, `coucheHerbe`, `seuilCoucheHerbe`.
- Hors Play : `[ExecuteAlways]`, dessinée dans la vue Scene ; pas quand un prefab est ouvert (l'herbe s'affichait dans le prefab du boucher).
- Optimisations sans effet visible : seuls les carrés qui peuvent entrer dans `distanceMax` sont posés ; poids de `Sable` gardé par carré ; plaques hors d'un frustum élargi de 25 % non envoyées sous 25 m.
- Semis : `SemerHerbeCarte` (zone jouable + `LargeurPenteBord`, `TouffesNaturelles`) ; rien à moins de 1,5 m d'une route, 2,5 m d'un chemin, sur le fleuve, les étangs, le désert ; puis `DegagerHerbe` sous ce qui est posé (arbres exclus).
- **Peindre l'herbe à la main** : terrain « Relief », « Paint Details » ; la vue Scene suit. Les retouches survivent aux semis (`Sauvegardes/Herbe-sans-retouches.bin`) ; « Ranch > Carte > Oublier mes retouches d'herbe » les abandonne. Copies : « Ranch > Carte > Sauvegarder l'herbe maintenant / Remettre l'herbe peinte… ».

## Nature dans la carte (`Editor/Carte/NatureCarte.cs`)

- « Ranch > Carte > Nature : les nouveaux assets dans la carte principale » (ou fichier `Logs/Vitrine/nature.txt`). Rejouable : ne prend que l'ancien décor ; le générateur, « Refaire les montagnes » et « Tout refaire » l'appellent en dernier.
- `Decor/Sapin`, `Arbre`, `Rocher`, `RocherRouge`, `Cactus` remplacés sur place (même transform, parent, nom ; modèle choisi par la position). Sapins : 45 % dense grand, 25 % ouvert grand, 20 % dense petit, 10 % ouvert petit.
- Ne change pas en sapins les arbres de rue (groupe « Mobilier ») ni de jardin (« Lot » du « Quartier résidentiel »).
- Ajoute `Saison` (+ `NeigeSapins`), `Vent` et l'instance de `HerbeDessinee`.
- Restent à l'ancien modèle, faute d'asset : `Armoise`, `Buisson` (à modéliser). Tutoriel et autres scènes inchangés.

## Arbres

### Peuplements (`Editor/Carte/PeuplementArbres.cs`)

- « Ranch > Carte > Peupler les arbres (vallée de l'ouest et montagnes) » ; aussi appelée par « Refaire les montagnes » et « Tout refaire », avant `PoserArbresAuSol`. Réglages : constantes commentées en tête du fichier. Déterministe (hasard = position).
- Cache (`SetActive(false)` + suffixe « (peuplement) ») les anciens arbres mal placés : pente > 60 %, roche nue, prés, cours, lieux, étangs, < 3 m d'une voie, doublons ; tous dans la vallée de l'ouest.
- Plante sous « Peuplement » (un groupe par région : Plateau, Collines, Flanc, Prairie, Montagnes, Étangs, Brise-vent) les 4 sapins qui suivent la saison : masque de bruit (150 et 40 m), couverture visée par région (plateau 30 %, collines 40 %, flanc 35 %, prairie 12 %, montagnes 65 %), note d'aptitude (pente, roche, désert, versant, creux/crête, altitude : forêt jusqu'à 150 m, rien au-dessus de 165 m).
- Distances : routes 4 → 10 m, chemins 4 → 8 m, prés/cours/lieux/étangs 4 m ; pas de groupe de moins de 5. Étangs : arcs, jamais une couronne. Brise-vent à l'ouest et au nord des cours.
- Plafond `MaxArbresPeuplement` (9000). Annuler : supprimer « Peuplement », puis « Ranch > Carte > Remettre les arbres cachés par le peuplement ».
- Le groupe n'est pas recalé quand le sol bouge : relancer la passe ou « Ranch > Carte > Poser au sol les arbres en l'air ».
- `PeindreMontagnes` met de la roche partout au-dessus de 50 à 110 m, même à plat. À faire : un sol de forêt sous les peuplements.

### Sapins en arbres du terrain (`Editor/Carte/SapinsEnArbresTerrain.cs`)

- But : Play plus rapide (~11 000 sapins-objets de ~30 objets : 6,1 s pour recharger la carte).
- « Ranch > Carte > Sapins : passer en arbres du terrain (Play plus rapide) » : copie dans `Sauvegardes/Sapins-avant-terrain_<date>/` ; un prefab par sorte (`Prefabs/Exterieur/Arbres/Terrain/<sapin>_Terrain`, neige dans ses LOD, sans collider) ; chaque sapin droit (< 3°) sur un terrain devient un arbre du terrain ; relevé `sapins.json`.
- **Collisions = vraies capsules** sous « Arbres du terrain (collisions) » (carrés de 64 m), pas celles du terrain : bêtes, employés, poules ignorent le `TerrainCollider` et prendraient les troncs pour du sol.
- « Sapins : remettre en objets (annuler…) » refait les objets depuis le dernier relevé. Après le passage, NatureCarte, SapinsSurLesRoutes, « poser au sol »… ne voient plus ces sapins (les remettre en objets d'abord).
- `Sapin.shader` : `SansNeigeHorsHiver` replie la neige hors hiver (sur le terrain, `NeigeSapins` ne peut pas l'éteindre).

### Retirer des sapins

- « Ranch > Carte > Supprimer les sapins sur les routes et trottoirs » (`SapinsSurLesRoutes.cs`) : supprime les sapins du groupe « Mobilier », des jardins et ceux dont le pied repose sur une voie (collider nommé route, rue, trottoir, street, avenue, parking…). Copie de la scène avant, Ctrl+Z ; refait ensuite les feuilles mortes.
- « Ranch > Carte > Retirer tous les arbres du désert » (`ArbresHorsDuDesert.cs`) : tout sapin dans le désert (zone « Territoire des Reed — désert », sinon sable et roche rouge) : arbres et détails du terrain, objets en `Ranch/Sapin`, capsules. Copie dans `Sauvegardes/ArbresDesert_<date>/`.
- « Ranch > Carte > Gomme à arbres » (`Editor/Outils/GommeArbres.cs`).

### Forêt des collines (2026-12-08, voir `Docs/Performances.md`)

- Demandes de Benjamin : enlever les sapins des **collines non jouables** (plus de 20 m hors de la zone jouable, `HorsZoneFinale` ; murs
  invisibles à 18 m) et les remplacer par un effet « beau mais qui ne coûte pas » ; **rien dans la zone jouable** ; pas d'effet bon marché
  « au pied des collines : on peut voir ça de près » ; « il en faudrait beaucoup plus, sinon les montagnes seront nues ».
- **Ce qui est fait** : les sapins des collines quittent le terrain `Relief` et sont dessinés par `ForetDesCollines` (`Scripts/Systeme`,
  `[ExecuteAlways]`, aussi dans la vue Scene), à partir des données `Genere/Carte/ForetCollines.asset` (`ForetDesCollinesDonnees`) :
  - **au pied** (20 à 150 m du bord, `ForetCollines.DebutCanopee`) : les vrais sapins (prefabs `…_Terrain`, mêmes niveaux de détail aux
    mêmes distances, même vent, saisons, neige), **dessinés en série** (`Graphics.RenderMeshInstanced`, par cases de 32 m : une case est vue
    ou pas et change de niveau d'un coup). Copie de chaque matériau faite au lancement (`enableInstancing`) : les réglages des vrais comptent ;
  - **au-delà** : la **canopée** : un cône par sapin (2 formes : lisière, forêt × 4 teintes, dessinés en série) et une nappe à grandes
    facettes (morceaux de 96 m) qui sort du sol là où les sapins sont serrés, entre 138 et 156 m parmi les sapins du pied. Shader
    `Ranch/ForetCanopee` (`M_ForetCanopee.mat`, créé une fois aux couleurs de `M_Sapin_Saisons`, jamais écrasé). Retouches validées :
    nappe en retrait de la lisière, sommets décalés au hasard, sombre en bas / claire en haut, bosquets plus clairs ou plus sombres,
    teintes jaunes ou bleues, automne par bosquets, dessous sombre des sapins de lisière. Réglages : constantes de `ForetCollines.cs`.
  - **plus d'arbres** : `PlanterForetCollines` (`Editor/Carte/ForetCollinesCarte.cs`) plante d'autres sapins dans les collines, jusqu'au bord
    du terrain : le masque de bois, la gêne (voies, fleuve, prés, lieux, étangs, rochers) et les modèles du peuplement, mais couverture
    0,85 (montagnes du peuplement : 0,65 et plafonnées), forêt jusqu'à 230 m d'altitude et plus rien au-dessus de 290 m (peuplement : 150 / 165),
    pentes jusqu'à 100 %, roche nue seulement sur pente forte. Hasard tiré de la position : le même à chaque pose. Ils ne vont jamais dans le terrain.
- Outils (« Arbres » de la carte principale) :
  - « **Forêt des collines : poser** » (carte principale ouverte) : copie de `Relief.asset` et des scènes du terrain dans
    `Sauvegardes/ForetCollines_<date>/`, relevé des sapins retirés (`sapins-retires.json`, dernier dossier dans `Sauvegardes/ForetCollines-dernier.txt`),
    plantation, données, terrain sans les sapins des collines, puis dans **chaque scène qui utilise ce terrain** (carte principale, tutoriel,
    carte de debug, boucle) : objet « Forêt des collines » à la racine, capsules des troncs retirés coupées (`enabled = false`), scène
    enregistrée. Rejouable (la pose d'avant est d'abord défaite dans le terrain). Bilan : `Logs/Tests/foret_collines_carte.txt`.
  - « **Forêt des collines : remettre** » : les sapins reviennent dans le terrain, capsules rallumées, objet retiré des scènes.
  - Les feuilles mortes d'automne ne sont pas refaites (celles des collines restent).
- Essai : « TOUT LANCER : la forêt des collines » (`Editor/Outils/SceneEssaiForetCollines.cs`, `Scripts/Test/EssaiForetCollines.cs`) :
  scène `Essais/ForetCollines`, un carré de 1 024 m **copié** de la carte (relief, sols, sapins), aux vraies coordonnées ; [1] vrais sapins,
  [2] la forêt des collines (plantés compris), [3] sans arbres ; [C] points de vue ; [M] mesure (`Logs/Tests/foret_collines.txt`, touche
  lue sur le clavier du joueur : AZERTY). Se refait seule quand `VersionEssaiForet` change.
- Abandonné : fusionner les maillages des sapins par carrés (~240 Ko par sapin sur le disque).

### Arbres de la zone en série (2026-12-08, `Editor/Carte/ArbresZoneEnSerie.cs`, voir `Docs/Performances.md`)

- **Niveaux de détail (2026-12-09, Benjamin : « les LOD des arbres changent vite alors qu'on est proche, faut faire attention »)** :
  `ForetDesCollines` (zone et collines) repousse les changements de niveau des sapins (`eloignementDetail`, 2 par défaut : un sapin
  reste détaillé jusqu'à ~50-95 m au lieu de 26-47 m ; la disparition au loin ne bouge pas) et ne simplifie qu'une fois 15 % au-delà du
  seuil (`margeDetail` : plus de va-et-vient à la limite, caméra du jeu). Réglables dans l'inspecteur de chaque objet ; plus haut = plus
  beau de près, un peu plus cher. Ne jamais rapprocher ces niveaux pour gagner des images.

- Benjamin : « tu peux optimiser ? » → les arbres de la zone de jeu (tout ce qui reste dans le terrain) dessinés par `ForetDesCollines`,
  comme les sapins du pied des collines : mêmes prefabs, mêmes niveaux de détail, vent, saisons, neige ; cases de 16 m. Les capsules
  des troncs restent (on bute dedans). Données `Genere/Carte/ArbresZone.asset` ; objet « Arbres de la zone (en série) » à la racine
  de chaque scène du terrain ; copie dans `Sauvegardes/ArbresZone_<date>/` (relevé `arbres-zone.json`) ; bilan
  `Logs/Tests/arbres_zone_serie.txt`.
- « **Arbres de la zone : remettre dans le terrain** » les rend au terrain (pour les peindre ou les gommer). Tant qu'ils sont en série,
  la gomme, le peuplement, « arbres du désert », « Sapins : passer/remettre » et « Forêt des collines : poser » refusent (message).
  Le pinceau d'arbres de Unity n'est pas bloqué : remettre d'abord.
- Ceux qui lisaient les arbres du terrain lisent aussi ceux en série (`ForetDesCollines.Pieds()`) : carte du téléphone
  (`CarteDessinee` : les forêts des collines y reviennent aussi), place de la maison d'un terrain (`TerrainAVendre`), zone de
  déménagement des Fox (`ContratFox`).
- **Côté désert sans arbres** (2026-12-08, Benjamin : « supprime tous les arbres côté désert ») : « Retirer tous les arbres du désert »
  (`ArbresHorsDuDesert.cs`) prend tout le côté désert (zone des Reed OU sable/roche rouge OU `PartDesert` > 0,15 : la région qui fait le
  relief rouge, collines comprises) et retire aussi les arbres en série (données de la zone et des collines, triangles de la nappe),
  leurs relevés (« remettre » ne les rend pas) et les capsules dans toutes les scènes du terrain. La forêt des collines n'y replante plus
  (`PlanterForetCollines`). Bilan : `Logs/Tests/arbres_desert.txt`.

## Affleurements rocheux (`Editor/Carte/AffleurementsRocheux.cs`)

- Demande de Benjamin : « rendre les montagnes plus jolies, avec des pierres en relief ».
- « Ranch > Carte > Affleurements rocheux (montagnes et flanc du plateau) » ; aussi appelée par « Refaire les montagnes » et « Tout refaire », après `PeuplerArbres`, avant `SemerHerbeCarte`. Réglages : constantes en tête du fichier.
- Pierres sous « Affleurements » (« Flanc du plateau », « Montagnes ») : groupes de 3 à 9 `Rocher_*` gris, ou du désert là où RocheRouge > 0,4 ; enfoncées 30 à 55 %, penchées avec la pente. Pentes 30 à 80 % et crêtes, espacés de 40 à 90 m, loin des voies, prés, lieux, étangs, fleuve, arbres.
- Peinture : coulée d'Eboulis sous chaque groupe ; dans la roche des montagnes, herbe sèche sous 45 %, éboulis dans les creux, roche nue au-dessus de 55 % (`PenteRocheNueAffleurement`). Jamais sur Terre, Asphalte, Sable, Neige, RocheRouge, ni au-dessus de 160 m.
- Le sol d'avant est gardé dans `Sauvegardes/Relief-affleurements-sol.bin` : rejouée, la passe repart de lui (pas de cumul).
- Plafond `MaxPierresAffleurements` (1500). Annuler les pierres : supprimer « Affleurements » (la peinture reste jusqu'à « Refaire les montagnes »). Pas recalé quand le sol bouge : relancer.

## Pas encore fait

- RocheRouge : ancienne texture. Une seule herbe 3D (la courte) : pas de hautes herbes, d'herbe sèche 3D ni rien sur le sable.
- Armoise et buisson à modéliser.
- Sol de forêt sous les peuplements.
- Feuilles d'automne en particules : limite autour du joueur, vent.
- Trous d'herbe sous les pierres remplacées = ceux des anciennes (`DegagerHerbe` non rejoué : il écrit dans `Relief.asset`, partagé avec le Tutoriel).
- Faces cachées des pierres non retirées (LOD0). Premières plaques d'herbe (`Herbe_Courte_B/C`, `Herbe_Moyenne_*`, `Herbe_Haute_*`) non refaites, non exportées.
- Shader de terrain à nous pour le mélange par la hauteur au-delà de 4 couches ; saisons au loin.
