# Générateurs (éditeur) : scènes construites par code, prefabs, migrations

Dossier : `Assets/Ranch/Editor/` (namespace `Ranch.Editeur`). Toutes les commandes sont dans le menu **Ranch** d'Unity.
Le plugin de cartes : `Assets/Cartographe/` (lire `Assets/Cartographe/CARTOGRAPHE.md`).
Relu le 2026-11-08.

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
    `Ville/Commerce<style><travées>x<étages>`, enseignes ; la liste des commerces est dans `CommercesBeckwood` ; depuis le 2026-11-09,
    porte ouverte et pièce au rez-de-chaussée avec repères pour les PNJ : `AmenagerRezDeChaussee`, migration « Commerces : porte et
    pièce au rez-de-chaussée », voir Pnj.md) ;
  - `ConstructeurQuartiers.cs` + `ConstructeurModelesQuartiers.cs` (route commerciale, résidentiel (rues Oak, Elm,
    Pine : `RuesResidentielles`), équipements, zone
    industrielle, voie ferrée ; prefabs `Ville/…`) ;
  - `ConstructeurClans.cs` (domaines Hill, Reed, Fox, panneau « WE BUY RANCHES ») et `ConstructeurRanchHill.cs` ; `ConstructeurAgenceFox.cs` (2026-11-07) :
    l'agence immobilière des Fox et son parking (prefab `Ville/AgenceFox`, lieu `AgenceFoxCarte`) à la place de l'ancien Terrain A (il reste 6 terrains à
    vendre) ; sur la carte déjà construite, « Refaire les montagnes » et « Tout refaire » la posent (`PoserAgenceFox`), ou le menu « Fox : agence immobilière… »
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
- Carte pour la production, lot 1 (2026-11-08, après un audit chiffré des chemins et des arbres, rapports dans le scratchpad de la session) : `TaillerMontee` et `ReleverBosses` suivent pour la route du tour la courbe où le pack la pose vraiment (`AxeRouteKit` = `CheminArrondiKit`, un point tous les 2 m ; avant : `AxeVoieSud`, jusqu'à 15,7 m de la chaussée, d'où des bosses sur le plateau et une plongée de 47 % au coin (81, -215) que le relevé ne voyait pas). Après la taille de la route, `RaccorderChemins` repose en rampe régulière les 30 derniers mètres de chaque chemin qui finit à moins de 10 m de la route du tour (la marche de 4,8 m au bout de la grande traversée) ; bilan dans la console. Lot 2a (vallée de l'ouest, appliqué par « Refaire les montagnes ») : `CoursVallee` et `GrandsTerrainsOuest` ont x, y = COIN nord-ouest (la cour du Ranch de la vallée, posée comme si c'était son centre, ne contenait qu'un bâtiment sur 5 et débordait sur le Ranch du col) → cour (-255, -110, 95 x 60), Ranch du col ramené à 77 m de profondeur, entrée par l'est ; ferme de l'est sortie de son pré à vaches (redessiné au sud, autour de l'étang) avec une entrée ; pré à vaches du nord-ouest réduit à sa partie ouest (il contenait la cour) ; allée de la cour du nord-ouest à 15 m de la clôture du pré à chevaux (elle marchait dessus) ; chemin qui doublait la route du tour sur 211 m remplacé par une entrée sud de 65 m ; zigzag de la prairie redressé, début à 55 % retiré, virages de moins de 12 m élargis, chemin nord-sud à 12 m de l'étang des Fox ; entrées ajoutées (ferme de l'est, Ranch du col, Ranch de l'ouest, Ranch de la prairie : une clôture s'ouvre là où un chemin la traverse). Puis (Benjamin : « ici les tracés partent dans tous les sens », la prairie près de l'agence des Fox) : les 6 anciens chemins de la prairie de la première carte (`PistesCarte`) restaient peints, parce que `PeindrePrairie` épargnait 5 à 17 m autour de chaque lieu, terrain G caché compris → ils sont retirés de `PistesCarte`, et la prairie est repeinte jusqu'à 1 m des lieux, sans le terrain G. Lot 2b (par « Tout refaire ») : piste des champs de Stanley partie de la route (390, 229) ; piste isolée de la ferme de l'ouest remplacée par un raccord (208, 232) → (218, 226) ; chemin de la route du tour à la maison du col, piste contre la grande mesa et raccord du bout de l'asphalte au hameau retirés ; départ de la piste du hameau à (188, 602) ; fin de la piste qui longeait celle de la boucle retirée ; piste à 88 m de toute voie prolongée jusqu'à (32, 770) ; raccord jusqu'à l'entrée du terrain B. Restent, à décider : la route du sud (bande colorée sans collider, 25 % de moyenne en descendant du grand ranch) et le raccord du grand ranch, la porte du terrain D, les terrains F et G. Lot 3 (code écrit le 2026-11-08, pas encore lancé dans Unity) : les arbres en peuplements et les montagnes boisées jusqu'à ~150 m (`PeuplementArbres.cs`, voir plus bas). Lot suivant : 4 un contrôle automatique.
- « Carte : poser au sol les arbres en l'air » (`Migrations/ArbresAuSol.cs`, 2026-11-08) : chaque arbre de la scène ouverte (instance d'un prefab de `Prefabs/Exterieur/Arbres/`, `Decor/Sapin` ou `Decor/Arbre`, quel que soit son groupe) est posé sur le terrain qui est sous lui (le sol du jeu d'abord, sinon un terrain de décor) s'il flotte de plus de 0,25 m ou s'il est enterré de plus de 1,5 m (10 cm dans le sol) ; x, z et rotation gardés ; Ctrl+Z. Appelé aussi en dernier par « Refaire les montagnes » et « Tout refaire » : ces passes ne recalaient que le groupe « Paysage », d'un écart relatif (un arbre qui flottait flottait toujours), et les routes aplanissent le sol après le décor de la vallée.
- « Carte : peupler les arbres (vallée de l'ouest et montagnes) » (`Migrations/PeuplementArbres.cs`, 2026-11-08, lot 3 de la carte pour la production) : cache les anciens arbres qui ne vont pas (pente, roche nue, prés, cours, lieux, étangs, voies, doublons ; tous dans la vallée de l'ouest + 30 m), puis plante sous « Peuplement » (racine) des bosquets et des forêts sur le relief final : vallée (plateau, collines, flanc, prairie jusqu'à plan x 285), montagnes jusqu'à 350 m de la zone, arcs autour des étangs, brise-vent au nord-ouest des cours ; détail et réglages dans `Exterieur.md`. Appelée par « Refaire les montagnes » et « Tout refaire » juste avant `PoserArbresAuSol`. Remplace les plaques de pins et la couronne des étangs de `PoserDecorVallee` (retirées). Annuler : supprimer « Peuplement » et « Carte : remettre les arbres cachés par le peuplement ».
- « Carte : affleurements rocheux (montagnes et flanc du plateau) » (`Migrations/AffleurementsRocheux.cs`, 2026-11-08, pas encore lancée) : groupes de 3 à 9 `Rocher_*` agrandis et enfoncés (« Affleurements », racine, statique) sur le flanc du haut plateau et les montagnes jusqu'à 450 m de la zone (pentes de 30 à 80 %, crêtes, espacés de 40 à 90 m, loin des voies, lieux, prés, étangs, fleuve et arbres), coulée d'éboulis sous chaque groupe et plaques d'éboulis et d'herbe sèche sur la roche des pentes (couches du terrain « Relief », sol d'avant gardé dans `Relief-affleurements-sol.bin`) ; appelée par « Refaire les montagnes » et « Tout refaire » après `PeuplerArbres`, avant `SemerHerbeCarte` ; réglages en tête du fichier (`MaxPierresAffleurements` 1500, `DistanceMaxAffleurements` 450, `PenteRocheNueAffleurement` 0,55…) ; détail dans `Exterieur.md`.
- « Nature : les nouveaux assets dans la carte principale » (`Migrations/NatureCarte.cs`, 2026-11-06) : voir `Exterieur.md` ; remplace sur place sapins, rochers et cactus, passe l'herbe à `HerbeDessinee`, ajoute `Saison` et `Vent`. Appelée en dernier par le générateur, « Refaire les montagnes » et « Tout refaire ».
- « Carte : relief du sud (essai, carte ouverte) » (`Migrations/ReliefSud.cs`, fenêtre `Outils/FenetreReliefSud.cs`, 2026-11-06) : ajoute du relief au sud de la voie ferrée (plan x 300-1200, y 600-1380), nul sous les routes, les lieux, le lit du fleuve et la voie ferrée ; la zone jouable s'agrandit au sud et à l'est (`CentreZoneSud`/`DemiZoneSud`, plan x 430-860, y 640-1160, murs de « Limites » refaits, montagnes de cette partie retirées) ; pas de mur : pente du relief ajouté limitée (`PenteMaxSud` 30 %, arêtes arrondies) et pied des montagnes plafonné (`PenteFondMin/Max`) ; un grand ranch de 290 × 140 m (`RanchX`…, pente `PenteRanchSud` 7 %, piquets et pancarte, décor : il ne s'achète pas encore) ; une route traversante (`RouteSudNoeuds` : route du pont → montée à l'est → devant le ranch → descente vers les pistes du désert en 345, 800) qui **suit le sol** (profil lissé, le sol se cale dessus sur quelques mètres, `PoserRouteSud`) ; pour l'instant un tracé, une bande colorée sans collider (« Tracé route du sud » sous « Lieux »), pas une route du pack ni dans `RoutesCarte` ; un petit lac dans le ranch, à l'intérieur de ses piquets (`CreuserLacSud`, « Eau du ranch » sous « Lieux », matériau du fleuve). Boutons « Appliquer / Retirer le désert » (`Migrations/ReliefDesert.cs`) : zone agrandie à l'ouest et au sud (`CentreZoneDesert`, plan x -220 à 470, y 520 à 1160, murs de « Limites » refaits, le sud et le désert ne font qu'une zone), mesas de roche et pitons calculés à la résolution du sol (`GrandesMesas`, `StratesMesa` : bancs en retrait, bords découpés, fissures, éboulis ; les petites `MesasCarte` sont soustraites ; elles s'arrêtent loin des routes et des lieux), pistes reliées (`PistesDesert`), toutes en couche Terre avec la route du ranch et les pistes existantes (`PeindreVoiesDesert`, qui remplace la bande orange), hameau au bout de l'asphalte (`BatimentsHameau` : prefabs existants + nouveau prefab `Ville/StationEssence`, groupe « Hameau du désert », décor pour l'instant), sol repeint en Sable / RocheRouge (`PeindreDesert`), herbe du terrain et armoise retirées du désert (`HerbeDuDesert`, sauvegarde `Relief-desert-herbe.bin`), décor sous « Désert agrandi », pins des montagnes retirées cachés ; repart du sol trouvé à la première pose (`Relief-desert-base.bin`, `Relief-desert-sol.bin`, `Relief-desert-sol-est.bin`, effacés au retrait) : le sud refuse de se refaire tant que le désert est posé. Repart toujours des hauteurs d'origine (`Sauvegardes/Relief-sud-base2.bin`, copie entière `Relief-avant-sud.asset`), « Revenir au sol d'avant » les remet. Recale le paysage et les bêtes de la scène ouverte. **`Genere/Carte/Relief.asset` est partagé avec `Tutoriel.unity`** : ses objets ne sont pas recalés. Pas dans le générateur tant que l'essai n'est pas validé (une reconstruction de la carte l'effacerait). La peinture du sol n'est pas refaite.
- La fenêtre n'a plus de réglage ni d'ordre à respecter (2026-11-06) : « Refaire les montagnes » (gorge, vallée de l'ouest, montagnes), « Tout refaire » (sud, désert, puis le reste ; hauteur du sud fixée à 2, `HauteurReliefSud`), « Tout retirer » (la carte d'origine).
- Le bouton « Refaire les montagnes » de la même fenêtre (`Migrations/TunnelOuest.cs`, 2026-11-06) : **dans `Relief.asset`, le lit du fleuve à l'ouest de x 240 était décalé d'environ 30 m par rapport à l'eau** (`FleuveCarte`, `Fleuve.asset`), d'où une entaille lisse (`AncienLitOuest`) et de l'eau cachée sous le sol. La gorge rebouche l'entaille, creuse le lit sous l'eau et rend aux montagnes **hors de la zone jouable** leur forme (`HauteurNaturelle`). Le tunnel et ses rails ont été retirés à la demande de Benjamin (la voie du centre-ville est intacte) ; le désert ne se refait plus par-dessus (`Relief-tunnel-base.bin`).
- Le plateau du grand ranch, lac compris, est monté par la même passe pour voir la ville (`HaussePlateauRanch`, `HaussePlateau` 46 m sur une rampe de y 820 à 1130, profil de la route refait après ; le ranch du fleuve ne bouge pas ; piquets, pancarte et eau suivent ; les arbres de la rampe qui dépassent de la vue sont cachés, `BoucheLaVue`).
- Le coin où le désert rejoint la vallée (scène x -680 à -440, z -260 à -20) est raboté en dernier (`RaboterCoinDesert`, 2026-11-07) : les cases du désert ne bougeant pas pendant le rabotage des montagnes, il y restait une pointe de 104 m pour 47 m de large, avec des murs de 57 m. Pente maximale 45 % (`PenteCoinDesert`), mesas et bord du rectangle intouchés.
- La colline des Fox, après les prés (`ArrondirColineFox`, 2026-11-07) : cette passe abaissait un coin du domaine (6,3 m au lieu de 14) et le laissait sur un socle raccordé en 12 m (118 à 160 %). Le replat est remis à 14 m, le sol descend en douceur sur `RayonColineFox` (45 m ± 20 %, 45 % de pente au plus) ; l'étang des Fox est déplacé en (75, 195), sur le plat ; l'agence (`AgenceFoxCarte`) est remise à plat APRÈS le creusement des étangs (`AplatirAgenceFox`, raccord 8 m). Le coin sud-est du domaine reste plus bas (11,9 m) : l'allée des Fox y arrive, la passe des routes aplanit le sol sous elle.
- **2026-11-08 : le haut plateau de l'ouest** (étape 1 sur 3 ; Benjamin : « tout surélever », « une montagne sur un plateau », « un relief qui se lève ») : `PlateauOuest` (`ValleeOuest.cs`), ajouté en dernier au relief calculé (`CalculerFinition`, avec `HaussePlateauRanch`), avant collines, prés, cours et étangs. Toute la vallée de l'ouest monte de `HauteurPlateauOuest` 100 m ; le flanc se lève côté Fox, de x = `FlancOuestBas` (-330) sur `LargeurFlancOuest` 200 m (± 10 m, tordu) ; montagnes autour montées près du plateau, moins au loin (`FonduPlateauHors` 400 m au-delà de 100 m) ; effacé vers le désert au sud (`FonduPlateauSud`) et près du bout du fleuve (`FonduPlateauFleuve` : son lit ne monte pas, il sort du pied du plateau). Simulé : flanc à 52 % en moyenne, 95 % sous 78 %, 88 % au plus ; plafond du terrain non atteint (267 m au plus). Collines du dessus revenues à 28 et 20 m. Le Ranch de la vallée (cour, 5 bâtiments, pré à chevaux, étang), qui était sur le flanc, est monté au milieu du plateau (cour plan (-185, -80)) ; le petit ranch du nord-est (cour (-75, -150), 3 bâtiments, pré à vaches, étang (15, -85), deux allées) est retiré (choix de Benjamin : pas de place pour deux) ; grande traversée et allées retracées autour ; crête et rocher (-160, 20) retirés. Murs invisibles de -40 à 220 m. Étape 2 (même jour, vue par Benjamin : forme validée, « les pentes des routes plus adoucies », « la petite butte entre le terrain avec le lac et celui d'en face, un peu plus l'adoucir ») : la route du tour (R18, R19 de `RoutesCarte`) descend le flanc de chaque côté en deux branches et un virage en épingle (choix B de Benjamin : la boucle reste entière ; une seule grande diagonale était l'autre choix) ; `MonteeNord`/`MonteeSud` (mêmes points) : `TaillerMontee` (après `AplanirPres`, chiffres dans la console) : la route suit le sol lissé et n'en est écartée que là où elle dépasserait `PenteMaxMontee` 21 % (les virages coupent le flanc) ; le sol se cale sur elle (plat `PlatMontee`, talus selon l'écart, 60 % au plus, 15 à 70 m), cibles moyennées entre branches proches (pas d'arête). Simulé : ~20 % en moyenne, 21 % au plus, route jusqu'à 14 m sous le sol et 10 m au-dessus dans les virages. (Premier essai, refusé : pente parfaitement régulière sans regarder le sol, talus fixe de 20 m : tranchées à parois verticales, « une montagne qui se sépare en deux », et des bosses.) ; la grande traversée ne descend plus le flanc : elle longe le haut du plateau et rejoint la montée du nord en (-120, -170) ; le chemin nord-sud part du pied de la montée du sud (45, 262). Butte : seconde colline (-210, -150) ramenée de 20 à 12 m, `TalusTerrasse` 50 → 70 m. Troisième essai (même jour ; Benjamin : bosses au hasard, la montagne et ses barrières « ça ne va pas du tout », le lac à relever, la petite montée sous le virage trop basse) : mesuré sur le terrain (Relief-sans-retouches.bin) : presque toutes les bosses dans le coin sud-est (départ de la montée du sud à 25 m au lieu de 100, clôture du grand pré du sud sur une paroi de 626 %, lac à 84 m en bord de pente) : l'effacement près du fleuve (180 m sur tout son tracé) mangeait le sud du flanc → seule l'eau visible est protégée (`FinVisibleFleuve`, plan x > -25), sur 100 m ; grand pré du sud reculé (bord est à x -160/-165) et son étang en (-200, 215) ; Ranch de la vallée reculé de 25 m (cour (-210, -80)) ; chemin du haut en retrait du bord (x -145) ; crêtes de roche du flanc retirées ((-150, 245), (-60, 250), (60, 170), (40, 100), (-30, 40), (60, 30)) ; `TaillerMontee` APRÈS les chemins (plus de bosse aux croisements) ; remblai large et doux là où la route passe au-dessus du sol (`RemblaiMonteePente` 35 %, jusqu'à 110 m) ; relevé des bosses dans la console à chaque passe (`ReleverBosses` : sol contre sa moyenne sur ± 16 m le long de la route du tour et des chemins, seuil `SeuilBosse` 0,8 m). Quatrième passage (Benjamin : « franchement c'est top », reste une bosse entre deux champs et le sol qui perce la chaussée) : relevé de sa passe : 94 points, pires 2,4 m aux entrées des épingles (le sol sous une branche tiré vers l'autre) et 1,5 à 2 m aux croisements de chemins ((-550, 36), (205, 10)) → `TaillerMontee` sur TOUTE la route du tour de la vallée (`RouteDuTourOuest`, ses deux moitiés lues dans `RoutesCarte` jusqu'à x 260 / y 420) ; sous la chaussée (`PlatMontee` = `DemiLargeurRoute` + 4 m), le sol est exactement à la hauteur du point d'axe le plus proche, plat en travers (le tracé arrondi du pack s'écarte un peu de l'axe : le sol perçait dans les virages). Domaine des Fox (même jour) : un nouveau tracé de l'allée jusqu'au portail (au nord, plan (120, 67,5)) a été essayé puis RETIRÉ (Benjamin : « remets la route comme avant ») ; l'allée et les chemins sont ceux d'avant ; de la terre est peinte (`PeindreTerreFox`, relief inchangé) : une plaque devant le portail côté allée (166, 86), une juste derrière dans le domaine (165, 101), de la poussière éparse sur les bords des 32 derniers mètres de l'allée. Le domaine va de plan (105, 95) à (195, 150) (`LieuCarte` : x, y = coin), portail au milieu du côté nord (165, 95) : l'allée y arrivait en biais et sa fin coupait le muret, puis le sol perçait sa chaussée ; Benjamin : « enlève la route, fais juste un chemin de terre » : l'allée (`AlleeFoxCarte`, dans `ValleeOuest.cs`, juste avant `CheminsOuest`) n'est plus dans `RoutesCarte` mais un chemin de terre qui arrive de face au portail et entre de 9 m dans le domaine ; les deux plaques de `PeindreTerreFox` restent, plus petites (8 et 6 m), sans poussière. Étape 3 : herbe 3D et sol des saisons.
- **2026-11-08 : la montagne de l'ouest est RETIRÉE** (Benjamin : « une énorme pente, une montagne, tu avais agrandi la map, alors que je voulais simplement de la hauteur dans cette partie-là ») : `MontagneOuestPosee = false` dans `ValleeOuest.cs` (ni pied dans la vallée, ni bande derrière la route, « Fond 3 » redevient un décor sans collision, mur de l'ouest remis le long de la route du tour ; `true` la remet). La hauteur passe dans les collines de la vallée (`CollinesDeLOuest`) : 55 m (choix de Benjamin après simulation : 100 m faisait 52 % de pente moyenne et 28 à 65 m de taille pour les fermes), raccords `FonduCollinesOuest` 100 m, `FonduEtangsCollines` 110 m ; simulé : pente moyenne 28 %, 95 % sous 52 %, 69 % au plus ; fermes en terrasse (Ranch du col 32 m d'écart sous lui, cour du nord 36 m, Ranch de l'ouest 22 m). S'applique par « Refaire les montagnes ».
- (Retirée, voir ci-dessus) La montagne de l'ouest (2026-11-07, Benjamin : « pouvoir monter dans les montagnes », grands terrains en hauteur ; étape 1 sur 3 : le relief). Un premier alpage (deux plateaux plats à 107 m, 500 à 850 m derrière la route) a été refusé : « beaucoup trop loin », « la montagne ici avec des reliefs », dès l'intérieur de la vallée, en crêtes et combes. Maintenant (`PoserMontagneOuest`, avant les prés et les étangs) : le PIED monte dans le coin nord-ouest de la vallée (scène x -650 à -960, à partir de z 220) jusqu'à 30 m au bord de la route, qui monte avec (15 % au plus à l'ouest, 12 % au nord) ; les prés le suivent (`AjoutPiedMontagne` compte comme une colline dans `AplanirPres`), cours et étang en terrasse. DERRIÈRE la route (bande x -1000 à -960 et terrain de décor « Fond 3 », qui garde sa collision, est dessiné plus finement et reçoit de l'herbe sèche et verte, `PeindreFond`) : 140 m de plus sur 600 m, des crêtes qui descendent vers la vallée et des combes entre elles tous les 180 m (± 22 m) ; simulé : combes 28 % en moyenne (95 % sous 48 %), crêtes 30 % (56 % au plus), le haut de 130 à 179 m (neige vers 160 m). Les murs invisibles de l'ouest en font le tour, à 600 m de la route (plus hauts : centre à 130 m). Étapes suivantes : chemin, puis grands terrains à vendre en hauteur. Pas d'herbe 3D ni d'arbres derrière la route pour l'instant (le fond n'a pas de couches de détails).
- Les collines de l'ouest, version en cours (2026-11-07, choix de Benjamin : « fermes en terrasse à flanc de colline », modèle : la colline du sud, 30 à 35 m pour 500 à 600 m de large) : deux grandes collines (`CollinesDeLOuest` : 28 m sur environ 460 x 330 m, 20 m sur 340 x 240 m) posées sur le terrain final (`AjouterCollinesOuest`, avant les prés), effacées au bord de la zone (45 m) et autour des étangs (60 m) ; les cours et les terrains à vendre y sont taillés en terrasse par `AplanirPres` (plan de 8 % au plus, talus de `TalusTerrasse` 50 m ; jusqu'à 7 m de taille au Ranch de l'ouest et au Ranch du col), les prés de la zone les suivent. Simulé : pente moyenne 17 %, 95 % sous 44 %, 1 ha au-dessus de 35 % (les talus), 79 % au plus au talus nord du Ranch du col, au bord de la zone. Le 2e jet (`CollinesDeuxiemeJet`) n'est plus appelé. Un 3e jet qui effaçait les collines autour des fermes faisait des cratères (29 % en moyenne, jusqu'à 86 %).
- (2e jet, remplacé) Collines dans la moitié ouest de la vallée : quatre collines, chacune à part (Benjamin : « des collines et non des bosses » ; les ondes régulières de ± 4,5 m du premier essai ont été retirées). Sommet rond, contour un peu irrégulier et allongé, de 12 à 18 m de haut pour 200 à 340 m de large ; là où deux se rejoignent, elles se fondent (racine de la somme des carrés). Pente moyenne 15 %, 95 % sous 21 %, 24 % au plus (formule fixe, vérifiée hors d'Unity), ajoutée au relief de la prairie (`ajoutG`). Placées entre les cours et les terrains à vendre, loin des étangs. Les prés de la zone (plan x -560 à -110, y -260 à 300) les suivent (70 %, plan penché de 4 % au plus) ; cours et terrains à vendre restent plats.
- Les retouches du terrain à la main sont gardées (`Migrations/RetouchesTerrain.cs`, 2026-11-07) : « Refaire les montagnes » et « Tout refaire » enregistrent au début ce qui diffère du terrain qu'elles avaient calculé la dernière fois (`Sauvegardes/Relief-sans-retouches.bin`) dans `Relief-retouches.bin`, et le remettent à la fin (paysage et bêtes recalés). Avant chaque passe, une copie complète du terrain (`Relief-avant-derniere-passe.bin`, menu « Terrain : revenir au terrain d'avant la dernière passe ») ; menu « Terrain : oublier mes retouches ». La commande « référence » est retirée : cliquée après avoir sculpté, elle a fait perdre les sculptures de Benjamin (2026-11-07). Package Terrain Tools installé par Benjamin pour sculpter.
- Les prés clôturés, les cours (`ValleeDecor`) et les grands terrains à vendre sont aplanis en tout dernier (`AplanirPres`, 2026-11-07) : plusieurs débordaient sur le flanc des montagnes, hors de la zone (pré des vaches de l'est : 29 m d'écart, un mur de 298 %). Chacun suit le plan le plus proche de son sol, penché de 8 % au plus (`PenteMaxPre`), plus une ondulation de ± 1,2 m (`OndulationPre`), raccordé sur 30 m (`MargePres`) ; les crêtes de la prairie s'y effacent aussi (`LoinDesPres` dans `FormeOuest`).
- Toute montagne dans la zone est abaissée jusqu'à son bord (`SolVallon`) : la limite de pente part de la zone, une montagne gardée dedans resterait un mur ou une aiguille. Tous les terrains à vendre ont une clôture à lisses avec une entrée (`ConstruireClotures`), qui remplace leurs piquets.
- La vallée de l'ouest est agrandie jusqu'au bord du terrain (zone plan x -560 à 70, y -260 à 300, et x 40 à 250 au nord des Fox, `HorsZoneFinale`, murs refaits) ; **la route du tour (R18, R19 de `RoutesCarte`) en fait le tour** : changer son tracé veut dire refaire les tuiles (fait à la fin de « Refaire les montagnes », `RefaireRoutesKit`) ; l'ancienne route à x 55 devient un chemin de terre ; la peinture entière est gardée par `PeindreMontagnes`.
- La vallée de l'ouest habillée d'après la référence (`Migrations/ValleeDecor.cs`, sous « Décor de la vallée », statique, posé par « Refaire les montagnes ») : ranchs voisins bâtis (`BatimentsVallee`, `CoursVallee`), prés et clôtures à lisses en un seul maillage (`PresVallee`), bêtes de décor, rochers (`RochersVallee`), herbe dorée (les bosquets de pins et les arbres autour des étangs sont retirés le 2026-11-08 : `PeuplementArbres.cs`) (`PeindrePrairie`, sauvegarde `Relief-finition-prairie.bin`) ; les anciens petits chemins sont remplacés par `CheminsOuest` et le terrain G est caché (il chevauchait le ranch de la prairie).
- La vallée de l'ouest et les montagnes (`Migrations/ValleeOuest.cs`, 2026-11-06, posée en dernier par le même bouton) : zone agrandie derrière la route du tour (`CentreZoneOuest`, plan x -280 à 60, y 30 à 270, murs refaits), relief de la prairie (`FormeOuest`, `CretesOuest`, pente limitée à `PenteMaxOuest`), grands terrains (`GrandsTerrainsOuest`, décor), étangs (`EtangsOuest`), chemins reliés aux routes (`CheminsOuest`, couche Terre) ; toutes les montagnes de la carte : surface voulue (`EtagesMontagne`) puis pente limitée depuis la zone jouable jusqu'au bord (`PenteMontagneMin/Max`, ce qui interdit les murs ; ses bords de grille sont recopiés avant le lissage, sinon un mur tout autour de la carte), sommets tassés sous le plafond du terrain, détail (`DetailMontagne`), très grandes montagnes derrière le terrain (« Montagnes du fond », `PoserFondMontagnes` : 8 terrains de décor de 2 km, `Genere/Carte/Fond<n>.asset`, mêmes couches, 4 m par point, sans collision ni herbe ni ombre ; **`Terrain.activeTerrain` ne désigne donc plus forcément le sol du jeu : passer par `TerrainJeu.Principal`** ; visibles jusqu'à `distanceVue` d'`Ambiance`, 2200 m), neige et roche selon l'altitude (`PeindreMontagnes`, sauvegarde `Relief-finition-montagnes.bin`), décor ajouté marqué statique (`RendreStatique`). Sauvegarde du relief entier (`Relief-finition-base.bin`) et de la peinture gagnée ; la limite de pente des montagnes ne fait que raboter (`combler = false`) : combler propage l'altitude du bord jusqu'à la zone (des murs).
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
