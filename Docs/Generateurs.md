# Générateurs (éditeur) : scènes construites par code, prefabs, migrations

Dossier : `Assets/Ranch/Editor/` (namespace `Ranch.Editeur`). Toutes les commandes sont dans le menu **Ranch** d'Unity.
Le plugin de cartes : `Assets/Cartographe/` (lire `Assets/Cartographe/CARTOGRAPHE.md`).
Relu le 2026-10-18.

## Principe

- Les scènes sont **construites par code** : rien n'est placé à la main, on reconstruit en un clic.
- `ConstructeurScene` est une **classe partielle** répartie sur presque tous les fichiers `Constructeur*.cs`,
  `OutilsScenes.cs`, `OutilsPnj.cs` et les migrations : une même méthode peut servir à plusieurs scènes.
- **Rien n'est écrasé** :
  - `ReglagesRanch.asset` et les fiches `Nourritures/*.asset` sont créés une fois (`ChargerOuCreerReglages`,
    `ChargerOuCreerNourritures`) ;
  - chaque prefab est créé **une seule fois** (`PrefabModele(nom, construire, dossier)` / `InstancierPrefab(...)`) :
    s'il existe déjà (cherché dans tous les sous-dossiers de `Assets/Ranch/Prefabs` par `TrouverPrefab`), il est
    utilisé tel quel ; ensuite c'est celui de Benjamin ;
  - reconstruire une scène qui existe demande confirmation (`ConfirmerReconstruction`) : tout ce qui a été réglé à la
    main dans la scène est perdu (pas les prefabs ni les réglages).
- `VersionGenerateur` (101) : à incrémenter quand le générateur change. **Aucune reconstruction automatique** (coupée
  le 2026-10-11) : une scène plus ancienne est seulement signalée dans la console au lancement d'Unity.
- Les nouveaux prefabs vont dans le sous-dossier de leur domaine (constantes `DossierVehicules`, `DossierPnj` (« NPC »),
  `DossierAnimaux`, `DossierPoulailler`, `DossierFerme`, `DossierObjets`… ; d'autres fichiers passent directement
  « Stockage », « Paturage », « Chevaux », « Meteo », « Ville », « Decor », « Employes »).
- Les champs des scripts sont privés : on les remplit par `Regler(cible, "champ", p => …)` et `Lier(cible, "champ",
  valeur)` (via SerializedObject ; un nom de champ faux est signalé ; `Lier` ne remplace jamais un lien par null).
- Les modèles sont faits de primitives (`Bloc`, `Vide`) et de matériaux simples (`CreerMateriaux` : une couleur franche
  par élément, dans `Genere/Materiaux`). Les images des produits et des éléments du PC sont des photos prises à la
  construction (`Photographier`, `Genere/Icones`).

## Les scènes

| Scène | Menu | Fichier principal | Contenu |
|---|---|---|---|
| `RanchTest.unity` | Construire la scène de test | `ConstructeurScene.cs` (`Construire`) | deux pâturages reliés, troupeau (taureau + vache), grange, pick-up + remorque, fournisseur, source, abattoir, boucher, lit, chien ; sauvegarde |
| `Niveau1.unity` | Construire le niveau 1 | `ConstructeurNiveau1.cs` | la carte commune (`ConstruireCarte`) dans l'état de fin du tutoriel de Walt, agence foncière (`Propriete`), ouvrier ; sauvegarde |
| `BacASable.unity` | Construire le bac à sable | `ConstructeurBacASable.cs` | la carte commune + plus de bêtes, agence foncière, 5 terrains max, 100 000 €, ouvrier, carrière et cheval, lasso, bêtes sauvages ; **pas de sauvegarde** |
| `CartePrincipale.unity` | Construire la carte principale | `ConstructeurCartePrincipale.cs` | toute la carte du jeu (800 m) : ferme de Stanley, Beckwood, quartiers, clans, terrains à vendre, relief, routes, paysage, poussière, ambiance, nuages ; pas de chien ni de sauvegarde |
| `Tutoriel.unity` | Construire le tutoriel | `ConstructeurTutorielCarte.cs` (+ `ConstructeurTutorielHill.cs`) | copie de CartePrincipale + l'objet « Tutoriel » (voir `Tutoriel.md`) ; garde les réglages faits sous « Tutoriel » |

- **La carte commune** (Niveau1, BacASable) : `ConstruireCarte` dans **`ConstructeurTutoriel.cs`** (le nom du fichier
  est historique) : ton pâturage et la parcelle voisine reliés par une barrière, la grange, la source, le pick-up et sa
  remorque, la maison (`ConstruireMaison` : PC, armoire, lit), le matériel d'eau (voiture
  citerne, quad, cachés devant le magasin), la ville et ses bâtiments (`ConstruireVilleCarte`).
- **La carte principale** : plan en coordonnées « du plan » (x vers l'est, y vers le sud, 800 × 800, `Plan(px, py)`),
  lieux (`LieuCarte` : ferme de Stanley, ton terrain, terrains A à G à vendre, Beckwood, quartiers, domaines des Hill,
  Fox et Reed…), routes et pistes (`RoutesCarte`, `PistesCarte`), collines, massifs et mesas. La ferme de Stanley
  (`FermeStanleyCarte`, plan 370, 193 depuis le 2026-10-16) a sa route (`RouteStanleyCarte`) et les chemins des voitures
  qui y arrivent et en repartent (`ArriveeFermeCarte`, `DemiTourFermeCarte`), partagés avec le tutoriel.
  Une **route fait le tour de la carte** en boucle (d'après le plan de Benjamin) : du bord ouest elle passe au nord des
  Fox, longe la lisière jusqu'au coin des Hill, descend le bord est, revient vers l'ouest entre la zone industrielle et
  la voie ferrée (descendue de 17 m pour lui faire place, la casse aussi), passe au pied de la colline du sud jusqu'à
  la route du pont du désert ; l'autre moitié longe le fleuve puis remonte le bord ouest. Le domaine des Fox et sa
  colline sont descendus de 45 m (dans la boucle), avec une allée qui monte en biais depuis la route du tour (22 % au
  plus). Le relief suit le plan de Benjamin (2026-10-16) : la ligne de collines du milieu est **un seul massif de
  granit** (`MassifsCarte`), de la lisière au nord-ouest de la ferme de Stanley jusqu'à la route du tour, flanc raide
  face à la ville, avec un col à la maison du col ; la colline des Fox est un massif qui tombe en falaise au sud, sous
  la villa (domaine à 14 m, raccord de 12 m) ; le domaine des Hill est sur une butte douce (5 m, raccord de 40 m :
  plus de marche), et sa route (`RouteHillCarte`, aussi suivie par la voiture des Hill du tutoriel) part en courbe du
  haut de la rue des équipements ; la ville est serrée comme sur le plan : le quartier résidentiel a trois rues (Oak
  Street ajoutée au nord, l'avenue de la route de Stanley la rejoint), des bois de pins avec des clairières remplissent
  les espaces entre les quartiers, les terrains et les domaines (plus de champs vides), des chemins (terrain C → route
  du tour par la forêt ; bout de la route commerciale → maison du col ; deux vers les champs de Stanley). **Toutes les
  rues se rejoignent** : 1st Avenue tourne en arc jusqu'à 2nd Avenue (plus d'impasse au terrain C), l'avenue de l'ouest
  va d'Oak Street à la rue industrielle, 2nd Street la rejoint et va jusqu'à la rue des équipements. Les champs de
  Stanley (`ChampsStanleyCarte`, `ConstruireChampsStanley` dans `ConstructeurChezStanley.cs`) : un enclos au nord de
  sa cour, champ labouré, grange rouge, silo, remise (décor). Les équipements (lieu agrandi jusqu'à 578) ont leurs
  parkings le long de la rue, un gymnase, des courts de tennis et un terrain de baseball (prefabs `Ville/Gymnase`,
  `CourtsTennis`, `TerrainBaseball`) ; le ranch des Hill a un rond-point, sa fontaine (`Ferme/Fontaine`) et des allées de
  gravier (`AlleesRanchHill`). Les domaines perchés sont les premiers de `TousLesLieux` : le replat des lieux voisins
  passe après le leur ; la maison du voisin est descendue au pied de la colline des Fox (leur domaine la touchait) ; la
  mesa de l'est (coupée par la voie ferrée) est enlevée. Aucune route goudronnée ne
  traverse les collines vers la prairie de l'ouest (la route de l'ouest n'est plus que la rue de la route commerciale) ;
  2nd Avenue monte jusqu'à la route du tour, entre la ferme de Stanley et les Hill. Le panneau des Fox borde la route
  du tour, à l'ouest de la zone industrielle. La prairie de l'ouest a trois maisons (`MaisonsOuestCarte`), des
  chemins de terre, des bosquets de pins et des affleurements de rochers ; le terrain G est décalé. Le désert a son
  réseau de pistes (dans `PistesCarte`), qui montent jusqu'aux murs invisibles.
  La zone jouable (`HorsZone`) = le carré du milieu (±360 m) **plus la vallée du fleuve au sud** (2026-10-16) : le coin
  du sud-est (`CentreCoinSudEst`/`DemiCoinSudEst` : x 30 à 360, z −200 à −660) et la bande du sud-ouest
  (`CentreCoinSudOuest`/`DemiCoinSudOuest` : x −360 à 130, z −200 à −500) ; les murs invisibles
  (`ConstruireLimitesCarte`) suivent ce contour. Pièces :
  - `ReliefCarte.cs` : le terrain Unity de 2 km (`Genere/Carte/Relief.asset`, recalculé à chaque construction ; ses
    couches de sol sont gardées), replats sous les lieux (chaque `LieuCarte` rejoint le relief sur son `raccord`, 20 m
    par défaut), collines douces (`CollinesCarte`), massifs (`HauteurMassifs` : chaque tronçon d'une ligne de crête fait
    une colline allongée, la plus haute l'emporte ; des dômes et des **chaos de granit**, de la roche nue que la grille
    `rocheMassifs` donne à la peinture, à l'herbe et aux plantations : pins serrés autour, pas de blocs posés), une
    prairie de l'ouest qui ondule, pente du bord (depuis le 2026-10-16 : `LargeurPenteBord` 70 m, plus de falaise
    grise, couverte de forêt ; côté désert, en `Gradins` de roche rouge par plaques, jusqu'à mi-hauteur), montagnes
    enneigées qui se dressent vite derrière la route du tour (`HauteurMontagnes` : 235 m en 200 m). Affleurements de
    granit gris par plaques sur les pentes moyennes, hors du désert. 9 couches de sol : Herbe, HerbeSeche, Terre,
    Asphalte, Roche, Neige, Sable (ocre, le désert ; la poussière le trouve par son nom), Eboulis (les flancs clairs ;
    aussi les pistes dans le désert, pour qu'elles se voient), RocheRouge (les pentes raides du désert) ;
  - **Routes du pack RoadKit** (depuis le 2026-10-18 ; `ConstructeurRoutesKit.cs`, `…Ruban.cs`, `…Terrain.cs`) : les routes de
    `RoutesCarte` faites avec `Assets/Ranch/Modeles/RoadKit_Pack` (chaussée de 5 m + trottoirs de 1,5 m). Prefabs
    `Ville/RouteDroite`, `RouteT`, `RouteCarrefour` (modèle du pack + matériaux de `RoadKit_Pack/Materiaux`, créés une
    fois : texture `T_<nom>.png`) : ils ne sont plus posés dans la scène, ils fournissent le modèle et les matériaux des
    meshes générés. Sans le pack dans le projet, `PoserRoutes` retombe sur l'ancien asphalte.
    - **Un ruban par route, un mesh par jonction** (`Genere/Carte/Routes/Ruban<n>.asset`, `Jonction<n>.asset`, objets du même
      nom sous le groupe « Routes ») : le profil du `Road_Straight` (chaussée, lignes, trottoirs, joints de dalles, talus) est
      découpé puis déformé le long du tracé, module de 8 m après module de 8 m, sans raccord ni recouvrement ; les
      `Road_T` et `Road_Cross` sont déformés de la même façon.
    - **Largeur sans étirer le modèle** (`AplatirKit`) : zones de la coupe : 0-0,3 m (ligne centrale, inchangée), 0,3-2 m (la
      chaussée, **répétée** n fois plutôt qu'étirée : les barres d'un passage piéton, une tous les 0,57 m, et le grain de
      l'asphalte gardent leur taille), 2-2,5 m (ligne de bord, décalée), bordure (décalée), dalles du trottoir (étirées de
      `q`), puis tout est décalé. Les jonctions sont déformées avec les largeurs (chaussée et dalles) des routes qui y arrivent : leurs trottoirs ont la même largeur que ceux des routes (pas de ressaut au raccord) ; leurs bras partent là où finit le modèle (8 m) une fois élargi (`AplatirKit(8, …)`).
    - **Piège** : les sommets coupés sont remis exactement sur leur plan et `AplatirKit` tolère un millionième d'erreur ; sans
      cela, un sommet à 0,3000001 m passait pour « zone de chaussée » et se retrouvait au bord de la route (des éclats de
      lignes jaunes sur la chaussée). `PoserRoutesKit` écrit dans la console le nombre de sommets et de triangles lus sur
      chaque modèle et les triangles à cheval sur deux zones (0 attendu).
    - **Le réseau** : `RoutesCarte` lu comme un graphe (`ReseauKit` : bouts, croisements, bouts qui frôlent une route à moins de
      6 m sont prolongés). Un nœud à 3 branches (deux presque en ligne, la troisième à plus de 45° de la route) reçoit un T, à
      4 branches un carrefour ; la branche d'un T part à angle droit puis se coude ; l'axe du T est celui qui plie le moins les trois routes, une longue route droite comptant huit fois plus qu'une route qui tourne (`AxeDuTKit` : elle ne doit pas serpenter). Deux routes qui se suivent sans jonction
      (bout à bout, virage, route qui passe devant une branche) sont fusionnées en une seule (`FusionnerVoiesKit`) ; une fourche
      trop oblique (Fox) laisse la branche s'arrêter au bord de la chaussée. Aux jonctions, les 8 premiers mètres de la route
      prolongent exactement le bras de la tuile, puis une cubique d'Hermite la ramène sur son tracé arrondi (14 m de rayon). Un
      virage plus serré que la largeur de la route ramène son côté intérieur à 85 % du rayon (sinon il se replie).
    - **Largeurs** : les trottoirs sont ceux du pack (1,5 m) partout, sans étirement (un trottoir plus large donnait des joints
      en éventail et des largeurs différentes d'un côté à l'autre d'un coin). Pour que les façades de Beckwood restent au bord du
      trottoir, la chaussée prend la différence (`ChausseeBeckwoodKit` : 18, 13 et 15 m pour Main Street, 2nd Street et les
      avenues). Une rue garde la même largeur de part et d'autre de ses carrefours : prolongements de Main Street (R1, R12),
      de 2nd Street (R9, R10) et des avenues (R14, R16) à la largeur de ces rues (`LargeurRouteKit`) ; toutes les autres routes (Oak, Elm, Pine, avenues du nord, route des Hill, tour de la carte, routes de campagne) ont le même gabarit : 8 m de chaussée. Quand deux largeurs se suivent (limite de la ville), la
      chaussée passe de l'une à l'autre sur 30 m. `ConstruireRuesResidentielles` et `ConstruireRuesBeckwood` ne posent rien
      quand le pack est là. (`q`, la largeur des dalles, existe toujours dans le code mais vaut 1 partout.)
    - **Marquages** (`SurfaceDeVoieKit`) : tirets blancs au centre des routes du centre-ville et d'autour (plan x 330-700, y 150-640),
      double ligne jaune sur la route du tour de la carte (R18, R19) et sur les routes loin de la ville. Sur les routes larges (Main Street,
      avenues de Beckwood : « Plein », `M_Road_Solid_White`) la ligne du milieu est blanche continue (une seule) et un tiret blanc
      sépare les deux voies de chaque sens. Les jonctions ont leurs
      textures du pack avec le jaune passé en blanc (`T_M_Ranch_Jonction_T/X`). **Flèches** : seulement sur les grandes rues
      de Beckwood (demi-chaussée ≥ 4,5 m) qui arrivent à un T ou à un carrefour du centre-ville (plan x 440-622, y 385-520),
      jamais sur les routes de 8 m ; une flèche gauche et/ou droite selon les virages possibles (`CalculerFlechesKit`), un
      sous-maillage de plus par sorte de flèche avec les matériaux `M_Ranch_<Jaune|Blanc|Plein>_<L|R|LR|RV|Voie>` (textures
      `T_M_Ranch_*.png` de `RoadKit_Pack/Textures/Surface`, fabriquées une fois en collant les flèches du pack sur
      `T_M_Road_Double_Yellow` / `T_M_Road_Broken_White`, flèche centrée sur la voie à 1,2 m de l'axe). Le modèle a la flèche sur
      la voie de droite de celui qui roule vers le début du tracé : au bout de fin, la texture est tournée d'un demi-tour. Le nombre de copies est pair sur les routes larges (`CopiesChausseeKit` : le tiret de séparation est au milieu exact de chaque sens, deux voies égales) et le même sur toute la route (celui de sa largeur au milieu : sinon les lignes de voies et les flèches changent de voie d'un module à l'autre là où la route s'élargit). Sur
      une route large (chaque voie est une copie de la chaussée), la flèche gauche est sur la voie de l'axe, la droite sur la voie
      du trottoir.
    - **Carrefour d'Elm Street / route de Stanley** : le coude de la route de Stanley (plan 449, 280) est ramené à 449, 295 (`ReseauKit`) : à 15 m d'Elm Street, leurs deux T de 16 m se recouvraient (trottoir en marche). Règle : deux jonctions à moins de 24 m ne vont pas ensemble.
    - **Hauteurs** : chaque nœud a la hauteur du sol à 3 m autour (`HauteurNoeudKit`), la jonction y est plate et toutes les
      routes qui s'y rejoignent s'y calent ; le long d'une route la chaussée suit le sol lissé sur une dizaine de mètres,
      ramené à la hauteur des nœuds sur 40 m. Le **terrain est aplani** sous les rubans et les jonctions (8 cm sous la chaussée,
      raccordé sur 6 m ; copie du relief avant dans `Sauvegardes/Relief-avant-routes.asset`, faite une fois), l'herbe est
      enlevée dessous, la peinture d'asphalte de l'ancien tracé est effacée là où il n'y a plus de route (`RepeindreSolKit`) et les arbres et rochers du groupe « Paysage » dessous sont retirés (Ctrl+Z).
    - Les allées et chemins de porte des lots du quartier résidentiel (« Allee », « Chemin » sous « Lot ») s'arrêtent au bord du trottoir (9,5 m du milieu du lot) : `RaccourcirAlleesKit`, lancé par « refaire toutes les tuiles », et le générateur.
    - Les piquets des terrains (« Piquet » sous « Piquets <nom> ») ne sont jamais à moins de 7 m d'un axe de route : `SurUneRouteKit` (générateur, `Piquets`), et la migration « Terrains : retirer les piquets sur les routes » (aussi lancée par « refaire toutes les tuiles »).
    - Pas de collider (comme l'ancien asphalte ; les trottoirs font 21 cm). Un nouveau tracé ou de nouvelles largeurs :
      modifier `RoutesCarte` / `LargeurRouteKit`, puis « Routes : refaire toutes les tuiles du pack ». Le calcul est « pur »
      (essayable hors d'Unity) : `ConstruireBaseKit`, `ProfilDeVoieKit`, `ConstruireRubanKit`, `ConstruireJonctionKit`,
      `AplanirKit`.
  - `ConstructeurRoutes.cs` (l'ancien asphalte qui épouse le relief, meshes dans `Genere/Carte/Routes`, et `PoserRoutes` qui
    choisit entre les deux) ;
  - `ConstructeurBeckwood.cs` (centre-ville : Main Street, 2nd Street, 1st/2nd Avenue, façades en prefabs
    `Ville/Commerce<style><travées>x<étages>`, enseignes ; la liste des commerces est dans `CommercesBeckwood`) ;
  - `ConstructeurQuartiers.cs` + `ConstructeurModelesQuartiers.cs` (route commerciale, résidentiel (rues Oak, Elm,
    Pine : `RuesResidentielles`), équipements, zone
    industrielle, voie ferrée ; prefabs `Ville/…`) ;
  - `ConstructeurClans.cs` (domaines Hill, Reed, Fox, panneau « WE BUY RANCHES ») et `ConstructeurRanchHill.cs`
    (maquettes du ranch des Hill, sans script) ;
  - `ConstructeurChezStanley.cs` (la ferme de Stanley : maison avec PC, armoire et lit, clôture et barrière, petit
    poulailler et ses poules, source, Stanley) ;
  - `ConstructeurFleuve.cs` (le sud, d'après le plan vu du dessus fait par Benjamin le 2026-10-16) : le fleuve
    (`FleuveCarte`, x décroissants : de la gorge de l'est, il traverse la forêt du sud-est, passe au sud des Reed et à
    ~120 m sous la zone industrielle (pont de la route du ranch), remonte au nord-ouest entre la prairie de l'ouest et
    le désert (pont de la route du désert, au bout de la route de l'ouest) et repart dans la gorge de l'ouest, au
    niveau du terrain G) ; le désert (`PartDesert` : au sud-ouest du fleuve, via `YFleuve`, à l'ouest de x ≈ 340–370,
    jusque sur les montagnes de l'ouest et du sud ; terrains B, F et maison isolée dedans) ; creusé par
    `CreuserFleuve` **après** les routes ; ses rives se redressent au-delà de `RivesRaides` (50 m) pour rejoindre le
    relief avant `PorteeFleuve` (170 m) : pas de mur là où le creusement s'arrête ; lit arrondi de `DemiLargeurFleuve` 10 m,
    rives en pente qui entament collines et montagnes ; niveau de l'eau de `NiveauFleuveAmont` à `NiveauFleuveAval` ;
    l'eau = une bande `Genere/Carte/Fleuve.asset`, matériau `EauFleuve`), deux ponts (prefab `Ville/Pont`, posés entre
    `PontFleuveNord`/`Sud` et `PontDesertNord`/`Sud`, les bouts des routes, à 19 m de l'axe), le ranch du fleuve (`RanchFleuveCarte` :
    maison, grange rouge, éolienne, vaches de décor ; au bout de la route du pont, dans la forêt ; le terrain D à côté),
    la forêt du fleuve (`PartForetFleuve` dès z −195, pleine à z −260, hors du désert ; des pins épars dans les prés
    jusqu'aux bâtiments ; `ClairieresCarte` restent sans arbres), et la faune (`PoserFaune` : six hardes de cervidés,
    dont des wapitis dans le pré entre la voie ferrée et le fleuve ; deux taureaux sauvages `TaureauNoir` avec
    `BeteSauvage` cochée). Pour vérifier un tracé : distance de chaque lieu, route et clairière à l'axe du fleuve
    (l'eau fait 10 m de demi-largeur, les rives entament le sol plus loin) ;
  - `ConstructeurFaune.cs` (prefabs `Animaux/Cerf`, `Biche`, `Wapiti` en formes simples, script `Cervide`) ;
  - le désert (`PartDesert`) reçoit des saguaros (`Decor/Cactus`), de l'armoise et des rochers rouges
    (`Decor/RocherRouge`), jusque sur la pente du bord ;
  - `ConstructeurMeteo.cs`, `ConstructeurAmbiance.cs`, `ConstructeurNuages.cs`, `ConstructeurJourNuit.cs`.
- Autres scènes du projet : `Assets/Scenes/SampleScene.unity` (modèle Unity), les cartes du Cartographe
  (`Assets/Cartographe/Scenes/`).

## Commandes « créer un prefab » (aucune scène touchée)

« Créer le prefab de la chaise à bascule », « Créer le prefab de la cigarette », « Créer les prefabs des poules et
poulaillers », « Régénérer la musique du générique » (`Genere/Audio/Generique.wav`, guitare synthétisée par code).

## Migrations — modifier l'existant sans reconstruire

- Dossier `Editor/Migrations/`. Chaque migration se relance sans risque : ce qui est déjà fait est laissé tel quel.
  Le générateur n'en dépend pas : une migration jouée partout peut être supprimée.
- Outils (`OutilsScenes.cs`) : `ModifierScenesGenerees(titre, modifier)` (ouvre chaque scène générée, applique,
  enregistre seulement si quelque chose a changé, revient à la scène d'origine, écrit un bilan ; une erreur n'arrête
  pas les autres scènes), `ModifierPrefab(chemin, modifier)`, `MettreDeCote(ancien)` (un panneau remplacé est caché et
  renommé « (ancienne version) », pas détruit).
- Outils des PNJ (`OutilsPnj.cs`) : `RoleDuPnj<T>` (le rôle est ajouté au **prefab** du PNJ s'il n'y est pas),
  `AjouterAuPrefab`, `EtalDuPnj`, `CopierValeursReglees` (ne recopie que les valeurs vraiment réglées), `Rediriger`
  (tout ce qui pointait vers l'ancien pointe vers le nouveau), `DonnerHorairesAuxCommercants`.
- **Deux commandes regroupent tout** (`ToutMettreAJour.cs`) :
  - « Ranch > Mettre à jour les prefabs et les scènes » : graines et mangeoires, remplissage de la mangeoire,
    abreuvoirs des poules (et leur passage en siphoïdes), détresse des bêtes, ramassage des œufs, barrières, coffres et pancartes des poulaillers et des
    pâturages, armoire de la maison, visage de l'ouvrier, jour et nuit, horaires, boucher, ouvrier, doublons du joueur ;
  - « Ranch > Mettre à jour la carte ouverte » : poussière du désert, repères des clans.
- « Ranch > Migrations > Cheval : importer le modèle animé (Quarter Horse) » (`AjoutModeleCheval.cs`) : règle l'import de `Modeles/Cheval/Cheval.fbx`, crée les 3 matériaux, `Cheval.controller` et le prefab `Chevaux/ChevalModele` (une fois chacun, jamais écrasés) ; voir `Chevaux.md`.
- « Ranch > Migrations > Abreuvoirs des poules : siphoïdes » : les trois prefabs d'abreuvoir de poulailler, modifiés
  sur place (aucune scène à ouvrir). « Ranch > Migrations > Détresse des bêtes » : pose `Detresse` sur chaque prefab
  qui a un `Animal` (les variantes après leur prefab de base).
- Migrations à lancer à la main (scène ouverte) : « Chevaux : piste d'essai des sols (bruit des sabots, bac à sable) » (`AjoutSolsEssaiSabots.cs` :
  9 bandes jointives de 50 × 8 m, une par TypeSol, avec collider et SolSonore, devant le joueur de la scène ; relancée, elle remplace la piste déjà posée), « Chevaux : trois morphologies à essayer (bac à sable) » (`AjoutChevauxMorphologies.cs`), « Bêtes sauvages : case à cocher (bac à sable) », « Carrière et
  cheval (bac à sable) », « Chevaux : l'écurie, les portes et l'entretien (bac à sable) » (`ConstructeurEcurie.cs`), « Chevaux : agrandir les box et support de selle (bac à sable) » (reconstruit `BoxEcurie` et `Ecurie` en place), « Chevaux : saleté évolutive (boue, terre, poussière) » (`ConstructeurSalissure.cs`), « Chevaux : tuyau d'arrosage de l'écurie » (`ConstructeurLavage.cs`), « Chevaux : exercice d'arrêt glissé et fiches des box » (`ConstructeurExercices.cs`), « Chevaux : rond de débourrage et approche (bac à sable) » et « Chevaux : soins du débourrage et brosse (bac à sable) » (`ConstructeurDebourrage.cs`), « Lasso (prefab, et posé dans le bac à sable) », « Routes : pack RoadKit (carte ouverte) » (cache l'ancien groupe « Routes », pose les tuiles), « Routes : refaire toutes les tuiles du pack » (défait et refait les rubans et les jonctions après un changement de tracé ou de largeur ; relance aussi le terrain et l'herbe), « Routes : supprimer l'ancien asphalte » (supprime le groupe caché, seulement si les tuiles sont en place), « Routes : supprimer tout le blockout » (en plus : l'asphalte, les lignes, passages, trottoirs et la ruelle des groupes « Rues » de Beckwood et du quartier), « Nuages, collines et herbe », « Colline des
  Hill (terrain E déplacé) », « Ranch des Hill (maquettes…) », « Montagnes découpées et ombres lointaines »,
  « Cigarette : placement et fumée améliorés », « Ambiance de la carte (ciel, brume, sol, herbe) ».
- Pour qu'une nouveauté arrive dans les scènes existantes : l'ajouter au générateur (pour les prochaines
  constructions) **et** écrire une migration (pour les scènes et prefabs déjà là), branchée dans `MettreToutAJour` si
  elle doit être jouée partout.

## Autres outils de l'éditeur

- « Ranch > Effacer les sauvegardes ».
- « Ranch > Débogage > Qu'est-ce qui bouche la vue ? » (`DiagnosticCamera` : en Play, liste ce qui est visible à moins
  d'un mètre de la caméra).
- « Ranch > Interface dans la vue Scene » (`InterfaceCacheeDansScene`).
- « Ranch > Débogage > Captures des routes » (`CapturesRoutes` : ~150 vues PNG (de loin et de près, 4 côtés) du rendu réel d'Unity aux carrefours, virages et bouts de route, dans `Captures/` à côté d'Assets ; la liste des endroits est dans le script).
- `ReglagesRanchEditeur` (volets de l'inspecteur des réglages), `RepereCarteEditeur` (repères dans la vue Scene).

## Règles de Benjamin pour les générateurs

- Ne jamais écraser ce qu'il a réglé ; ne pas recréer un prefab ou un asset de réglages sans le lui demander ; quand un
  changement exige une reconstruction, le dire et rappeler ce qui sera perdu.
- Toute commande qui reconstruit une scène doit garder ses réglages (comme « Construire le tutoriel »).
- Un nouveau modèle va toujours en prefab dans `Assets/Ranch/Prefabs/<Domaine>`.
- La position d'un objet tenu ou imbriqué se règle sur son propre script, pas en surcharge de prefab imbriqué.
