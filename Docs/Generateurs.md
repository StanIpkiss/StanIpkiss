# Générateurs (éditeur) : scènes construites par code, prefabs, migrations

Dossier : `Assets/Ranch/Editor/` (namespace `Ranch.Editeur`). Toutes les commandes sont dans le menu **Ranch** d'Unity.
Le plugin de cartes : `Assets/Cartographe/` (lire `Assets/Cartographe/CARTOGRAPHE.md`).
Relu le 2026-12-29 (le ranch du joueur ; la ferme du père et l'abattoir) ; 2026-11-17 (copies avant la reconstruction de la carte et avant les passes du relief).

## Principe

- Les scènes sont **construites par code** : rien n'est placé à la main, on reconstruit en un clic.
- `ConstructeurScene` est une **classe partielle** répartie sur les `Constructeur*.cs`, `OutilsScenes.cs`, `OutilsPnj.cs`,
  `ReliefCarte.cs` et les sous-dossiers `Carte/`, `Tutoriel/`, `Pnj/`, `Migrations/` : une même méthode sert à plusieurs scènes.
- **Rien n'est écrasé** :
  - `ReglagesRanch.asset` et les fiches `Nourritures/*.asset` sont créés une fois (`ChargerOuCreerReglages`, `ChargerOuCreerNourritures`) ;
  - chaque prefab est créé **une seule fois** (`PrefabModele(nom, construire, dossier)` / `InstancierPrefab(...)`) : s'il existe déjà
    (cherché dans tous les sous-dossiers de `Assets/Ranch/Prefabs` par `TrouverPrefab`), il est utilisé tel quel : c'est celui de Benjamin ;
  - reconstruire une scène qui existe demande confirmation (`ConfirmerReconstruction`) : ce qui a été réglé à la main dans la scène est
    perdu (pas les prefabs ni les réglages).
- `VersionGenerateur` (101, `ConstructeurScene.cs`) : à incrémenter quand le générateur change. **Aucune reconstruction automatique** : une
  scène plus ancienne est seulement signalée dans la console au lancement d'Unity.
- Nouveaux prefabs : dans le sous-dossier de leur domaine (constantes `DossierVehicules`, `DossierPnj` (« NPC »), `DossierAnimaux`,
  `DossierPoulailler`, `DossierFerme`, `DossierObjets`, `DossierVille`… ; d'autres fichiers passent « Stockage », « Paturage », « Chevaux »,
  « Meteo », « Decor », « Employes » directement).
- Champs privés remplis par `Regler(cible, "champ", p => …)` et `Lier(cible, "champ", valeur)` (SerializedObject ; un nom de champ faux est
  signalé ; `Lier` ne remplace jamais un lien par null).
- Modèles en primitives (`Bloc`, `Vide`) et matériaux simples (`CreerMateriaux`, `Genere/Materiaux`). Images des produits et du PC : photos
  prises à la construction (`Photographier`, `Genere/Icones`).

## Les scènes

| Scène | Menu | Fichier principal | Contenu |
|---|---|---|---|
| `RanchTest.unity` | Construire la scène de test | `ConstructeurScene.cs` (`Construire`) | deux pâturages, taureau + vache, grange, pick-up + remorque, fournisseur, source, abattoir, boucher, lit, chien ; sauvegarde |
| `Niveau1.unity` | Construire le niveau 1 | `ConstructeurNiveau1.cs` | la carte commune dans l'état de fin du tutoriel de Walt, agence foncière, ouvrier ; sauvegarde |
| `BacASable.unity` | Construire le bac à sable | `ConstructeurBacASable.cs` | carte commune + plus de bêtes, 5 terrains max, 100 000 €, ouvrier, carrière et cheval, lasso, bêtes sauvages ; **pas de sauvegarde** |
| `CartePrincipale.unity` | Construire la carte principale | `ConstructeurCartePrincipale.cs` | toute la carte du jeu : ferme de Stanley, Beckwood, quartiers, clans, terrains à vendre, relief, routes, paysage, ambiance ; pas de chien ni de sauvegarde |
| `Tutoriel.unity` | Construire le tutoriel | `ConstructeurTutorielCarte.cs` (+ `ConstructeurTutorielHill.cs`) | copie de CartePrincipale + l'objet « Tutoriel » (voir `Tutoriel.md`) ; garde les réglages faits sous « Tutoriel » |

- Vitrines (scènes d'essai des assets) : « Construire la vitrine de l'extérieur » / « … des maisons » (`Outils/ConstructeurVitrine*.cs`, voir
  `Exterieur.md`, `Maisons.md`). Autres scènes : `Assets/Ranch/Scenes/SampleScene.unity` (modèle Unity), cartes du Cartographe.
- **La carte commune** (Niveau1, BacASable) : `ConstruireCarte` dans `ConstructeurTutoriel.cs` (nom historique) : ton pâturage et la parcelle
  voisine, grange, source, pick-up et remorque, maison (`ConstruireMaison` : PC, armoire, lit), matériel d'eau, ville (`ConstruireVilleCarte`).

## La carte principale (`ConstructeurCartePrincipale.cs`)

- Plan en coordonnées « du plan » (x vers l'est, y vers le sud, 800 × 800, `Plan(px, py)`). Lieux (`LieuCarte` : **x, y = coin**, pas centre ;
  `raccord` 20 m par défaut) : ferme de Stanley (`FermeStanleyCarte`, route `RouteStanleyCarte`, chemins des voitures `ArriveeFermeCarte` /
  `DemiTourFermeCarte` partagés avec le tutoriel), ton terrain, terrains à vendre, Beckwood, quartiers, domaines Hill / Reed / Fox. Les domaines
  perchés sont en tête de `TousLesLieux` (leur replat passe avant celui des voisins).
- Routes et pistes : `RoutesCarte`, `PistesCarte`. Une route fait le tour de la carte (R18, R19). Toutes les rues de Beckwood se rejoignent.
- Relief : un massif de granit au milieu (`MassifsCarte`), collines (`CollinesCarte`), mesas. Zone jouable (`HorsZone`, puis `HorsZoneFinale` avec
  les passes de relief) ; murs invisibles `ConstruireLimitesCarte` (groupe « Limites »).
- Ordre de construction (fin) : lieux et bâtiments → `PlanterPaysage` → `PoserRoutes` → `PoserFleuve` → `PoserFaune` → poussière →
  `DegagerHerbe` → `PoserTonTerrainEtLaSuite` (chantier du tutoriel, `Editor/Tutoriel/`) → `PasserALaNature`.
- **Le générateur n'applique pas les passes de relief** (sud, désert, vallée de l'ouest, montagnes, peuplements…) : **reconstruire la carte les
  efface** ; il faut relancer « Tout refaire » ensuite (voir plus bas). Depuis le 2026-11-17, quand `Relief.asset` existe : un dialogue le dit
  (à la place de `ConfirmerReconstruction`), puis copie de la scène, du relief et des `Fond<n>.asset` dans `Sauvegardes/Avant-reconstruction-carte_<date>/`
  (rien n'est fait si elle échoue), sculptures gardées (`GarderRetouches`) et remises à la fin, fichiers d'état des passes (`FichiersEtatPasses`)
  déplacés dans cette copie. Sol et herbe peints à la main : perdus (dans la copie). Une erreur pendant la construction : la console donne le
  dossier de la copie et les sculptures sont remises si elles ne l'étaient pas. Sans relief mais avec une scène : la scène est copiée avant.
- Pièces :
  - `ReliefCarte.cs` : le terrain Unity de 2 km (`Genere/Carte/Relief.asset`, recalculé à chaque construction, couches de sol gardées) ;
    replats sous les lieux, collines, massifs (`HauteurMassifs`, chaos de granit = grille `rocheMassifs`), pente du bord (`LargeurPenteBord`
    70 m, côté désert en `Gradins` de roche rouge), montagnes (`HauteurMontagnes`). 9 couches de sol : Herbe, HerbeSeche, Terre, Asphalte,
    Roche, Neige, Sable (le désert ; la poussière le trouve **par son nom**), Eboulis (aussi les pistes du désert), RocheRouge.
  - `ConstructeurRoutesKit*.cs` : les routes du pack RoadKit (section suivante) ; `ConstructeurRoutes.cs` : l'ancien asphalte, et `PoserRoutes`
    qui choisit (sans le pack dans le projet : ancien asphalte).
  - `ConstructeurBeckwood.cs` : centre-ville, façades en prefabs `Ville/Commerce<style><travées>x<étages>`, liste `CommercesBeckwood` ;
    porte ouverte et pièce au rez-de-chaussée avec repères PNJ (`AmenagerRezDeChaussee`, dans `Carte/CommercesOuverts.cs` ; voir `Pnj.md`).
  - `ConstructeurQuartiers.cs` + `ConstructeurModelesQuartiers.cs` : route commerciale, résidentiel (`RuesResidentielles`), équipements
    (`Ville/Gymnase`, `CourtsTennis`, `TerrainBaseball`), zone industrielle, voie ferrée.
  - `ConstructeurClans.cs`, `ConstructeurRanchHill.cs` (rond-point, `Ferme/Fontaine`, `AlleesRanchHill`), `ConstructeurAgenceFox.cs` (agence
    des Fox et parking, prefab `Ville/AgenceFox`, lieu `AgenceFoxCarte`, à la place de l'ancien terrain A ; `PoserAgenceFox` la pose sur une carte
    déjà construite, appelée par « Refaire les montagnes » et « Tout refaire »).
  - `ConstructeurChezStanley.cs` : ferme de Stanley et ses champs (`ChampsStanleyCarte`, `ConstruireChampsStanley`).
  - `ConstructeurFleuve.cs` : le fleuve (`FleuveCarte`, eau `Genere/Carte/Fleuve.asset`, matériau `EauFleuve`), creusé par `CreuserFleuve`
    **après** les routes (`DemiLargeurFleuve` 10 m, `RivesRaides` 50 m, `PorteeFleuve` 170 m) ; deux ponts (`Ville/Pont`) ; désert (`PartDesert`,
    via `YFleuve`) ; ranch du fleuve (`RanchFleuveCarte`) ; forêt du fleuve (`PartForetFleuve`, `ClairieresCarte` sans arbres) ; faune (`PoserFaune` :
    hardes de cervidés, deux `TaureauNoir` avec `BeteSauvage`).
  - `ConstructeurFaune.cs` (prefabs `Animaux/Cerf`, `Biche`, `Wapiti`, script `Cervide`) ; `ConstructeurMeteo.cs`, `ConstructeurAmbiance.cs`,
    `ConstructeurNuages.cs`, `ConstructeurJourNuit.cs`.

## Routes du pack RoadKit (`ConstructeurRoutesKit.cs`, `…Ruban.cs`, `…Terrain.cs`)

- Les routes de `RoutesCarte` faites avec `Assets/Ranch/Modeles/RoadKit_Pack` (chaussée + trottoirs de 1,5 m). Prefabs `Ville/RouteDroite`,
  `RouteT`, `RouteCarrefour` : plus posés dans la scène, ils fournissent modèle et matériaux.
- **Un ruban par route, un mesh par jonction** (`Genere/Carte/Routes/Ruban<n>.asset`, `Jonction<n>.asset`, sous le groupe « Routes ») : le
  profil du `Road_Straight` est déformé le long du tracé par modules de 8 m ; `Road_T` / `Road_Cross` déformés de même.
- **Largeur sans étirer** (`AplatirKit`) : la chaussée est **répétée** (pas étirée) pour garder la taille des marquages ; trottoirs du pack
  partout. Largeurs : `ChausseeBeckwoodKit` (18 / 13 / 15 m : Main Street, 2nd Street, avenues), `LargeurRouteKit` (prolongements à la largeur
  de leur rue) ; toutes les autres routes : 8 m de chaussée ; transition sur 30 m.
- **Piège** : les sommets coupés sont remis exactement sur leur plan et `AplatirKit` tolère un millionième ; sinon un sommet à 0,3000001 m
  part au bord de la route (éclats de lignes jaunes). `PoserRoutesKit` écrit dans la console les triangles à cheval sur deux zones (0 attendu).
- **Réseau** (`ReseauKit`) : 3 branches → T, 4 → carrefour ; axe du T = `AxeDuTKit` ; routes qui se suivent sans jonction fusionnées
  (`FusionnerVoiesKit`). **Règle : deux jonctions à moins de 24 m ne vont pas ensemble** (coude de la route de Stanley déplacé pour ça).
- **Marquages** (`SurfaceDeVoieKit`) : tirets blancs en ville, double jaune sur la route du tour et loin de la ville, ligne blanche continue
  sur les routes larges. Flèches (`CalculerFlechesKit`) seulement sur les grandes rues de Beckwood ; nombre de copies de chaussée pair et
  constant sur une route (`CopiesChausseeKit`). Textures `T_M_Ranch_*` dans `RoadKit_Pack/Textures/Surface`.
- **Hauteurs** (`HauteurNoeudKit`) : jonctions plates, chaussée sur le sol lissé. Le terrain est **aplani** dessous (`AplanirKit`, copie du
  relief avant dans `Sauvegardes/Relief-avant-routes.asset`, faite une fois), herbe enlevée, ancienne peinture d'asphalte effacée
  (`RepeindreSolKit`), arbres et rochers du « Paysage » dessous retirés.
- Allées des lots raccourcies au trottoir (`RaccourcirAlleesKit`) ; piquets des terrains jamais à moins de 7 m d'un axe (`SurUneRouteKit`,
  `RetirerPiquetsSurRoutes`).
- **Collisions** (2026-11-16, Benjamin : « les PNJ traversent les routes, les trottoirs ») : chaque ruban et jonction a un MeshCollider de
  son maillage et `SolMarchable` (le chemin à pied, `Chemin`, ne le prend pas pour un obstacle) ; routes déjà posées : « Ranch >
  Migrations > Routes : ajouter les collisions ». Les véhicules montent le trottoir de 21 cm (stepOffset 0,3 à 0,45). **Nouveau tracé ou nouvelles largeurs** : modifier `RoutesCarte` / `LargeurRouteKit`, puis « Ranch > Carte > Routes : refaire
  toutes les tuiles du pack » (`RefaireRoutesKit` ; relance aussi allées, piquets, terrain et herbe). Calcul « pur », essayable hors d'Unity
  (`ConstruireBaseKit`, `ProfilDeVoieKit`, `ConstruireRubanKit`, `ConstruireJonctionKit`, `AplanirKit`).
- « Ranch > Débogage > Captures des routes » (`CapturesRoutes.cs`) : ~150 vues PNG dans `Captures/` (à supprimer ensuite ; l'outil ne supprime que ses propres fichiers `{endroit}-{vue}.png`).

## Le ranch du joueur (`Editor/Carte/RanchDuJoueur.cs`, 2026-12-29 ; posé, « Ok parfait »)

- « Le ranch du joueur : tout poser », CartePrincipale ouverte : une copie (`SauvegardeAvant`), puis tout, puis la scène est enregistrée.
- Le terrain : x 140 à 430, z -745 à -605 (l'ancien « Grand ranch » de `ReliefSud`), 290 × 140 m.
- Le sol : lac de 88 × 60 m réduit à 44 × 30 m, cour plate autour de (333, -655), allée de 79 m, 14 % en moyenne.
- L'entrée est à x 256, pas au milieu de la façade : là, le talus monte à 31 %. Pas de portail, une ouverture de 7 m.
- La clôture blanche : `Genere/Carte/ClotureRanch.asset`. Les lisses en bois sont retirées du maillage « Clôtures » de la vallée, là seulement.
- La forêt : `Genere/Carte/ArbresRanch.asset`, dessinée par `ForetDesCollines` ; une capsule par tronc. Un décor : on ne coupe rien.
- L'ancien petit ranch DÉMÉNAGE (maison, zone du PC, poulailler, source, John, `DepartApresTutoriel`) : ses branchements restent. Le reste est éteint, pas supprimé.
- Le pick-up et une remorque (`VehiculeOffert` : au joueur, donc sauvegardée). Toutes les pancartes `TerrainAVendre` sont éteintes.
- Relancé : seulement la clôture et la forêt (repère : le groupe « Lieux/Ranch du joueur »). Bilan : `Logs/Tests/ranch_du_joueur.txt`.
- Si une passe de relief du sud est relancée : elle remet la grande eau. Supprimer le groupe « Ranch du joueur », puis relancer l'outil.

## La ferme du père au ranch, l'abattoir à sa place (`Editor/Carte/AbattoirCarte.cs`, 2026-12-29 ; posé à 18 h 22, pas encore commenté par Benjamin)

- « La ferme du père au ranch, l'abattoir à sa place », CartePrincipale ouverte : une copie (scène, relief, `ArbresZone`), puis tout, scène enregistrée.
- Viennent au ranch, une seule fois : `MaisonStanley`, Stanley, `DepartChezStanley`, son pick-up, son repère, la grange, le silo, la remise.
- Restent là-bas, éteints : la clôture, le champ, le poulailler et ses poules, la source, la zone.
- L'abattoir (groupe « Abattoir de la carte ») : le quai en (1,5 ; 202), tourné vers l'est ; l'entrée en (-10 ; 175), au bout de la route du père.
- Il est construit à plat dans le sens du plan du parc (`solFixeParc`), puis tourné d'un demi-tour : un point `p` du plan est en `OrigineAbattoir - p`.
- L'ancien abattoir du sud est supprimé, l'herbe y repousse ; sa petite route d'entrée reste jusqu'à ce qu'on refasse les routes.
- Relancé : seulement l'abattoir, refait à neuf (une retouche à la main dans son groupe serait perdue). Bilan : `Logs/Tests/abattoir_carte.txt`.
- Le générateur du tutoriel vise toujours l'ancienne ferme (`FermeStanleyCarte`) : ne pas le relancer sur la nouvelle carte.

## Les passes de relief et de décor de la carte (`Editor/Carte/`)

Fenêtre **« Ranch > Carte > Relief, désert et montagnes (fenêtre) »** (`Outils/FenetreReliefSud.cs`), sans réglage, carte principale ouverte.
Code dans `Carte/ValleeOuest.cs` (`RefaireGorgeEtMontagnes`, `ToutRefaireLaCarte`, `ToutRetirerDeLaCarte`).

**Les passes** (fichiers de `Editor/Carte/`) :
- `ReliefSud.cs` (`AppliquerReliefSud`) : relief au sud de la voie ferrée (`HauteurReliefSud` 2), zone jouable agrandie (`CentreZoneSud`), grand
  ranch de décor sur un plateau (`HaussePlateauRanch`), petit lac, route du sud (`RouteSudNoeuds`, `PoserRouteSud`).
- `ReliefDesert.cs` (`AppliquerDesert`) : désert agrandi (`CentreZoneDesert`), grandes mesas (`GrandesMesas`, `StratesMesa`), pistes
  (`PistesDesert`, peintes en Terre par `PeindreVoiesDesert`), hameau (`BatimentsHameau`, prefab `Ville/StationEssence`), sol Sable / RocheRouge,
  herbe et armoise retirées ; décor sous « Désert agrandi ».
- `TunnelOuest.cs` (`AppliquerTunnel`) : la gorge de l'ouest (bouche l'ancien lit décalé de ~30 m, creuse sous l'eau réelle) et la forme des
  montagnes hors zone (`HauteurNaturelle`). Tunnel et rails retirés à la demande de Benjamin.
- `ValleeOuest.cs` (`AppliquerFinition` / `CalculerFinition`) : vallée de l'ouest et toutes les montagnes. Zone `HorsZoneFinale`, haut plateau
  (`PlateauOuest`, `HauteurPlateauOuest` 100 m), collines (`CollinesDeLOuest`, 55 m), étangs, chemins (`CheminsOuest`, allée des Fox
  `AlleeFoxCarte` en chemin de terre), route du tour taillée dans la pente (`TaillerMontee`, `PenteMaxMontee` 21 %, puis `RaccorderChemins`,
  bilan `ReleverBosses` dans la console), prés / cours / terrains aplanis en dernier (`AplanirPres`, `PenteMaxPre` 8 %), coin désert-vallée
  raboté (`RaboterCoinDesert`), colline des Fox (`ArrondirColineFox`), montagnes à pente limitée (`PenteMontagneMin/Max`, rabot seulement :
  `combler = false`, combler fait des murs), « Montagnes du fond » (`PoserFondMontagnes` : 8 terrains de décor `Genere/Carte/Fond<n>.asset`, sans
  collision), neige et roche (`PeindreMontagnes`), clôtures des terrains à vendre (`ConstruireClotures`), routes refaites (`RefaireRoutesKit`).
- `ValleeDecor.cs` : ranchs voisins, prés et clôtures (« Décor de la vallée »), peinture de la prairie (`PeindrePrairie`).
- `RetouchesTerrain.cs` : garde les sculptures à la main (voir plus bas).
- `NatureCarte.cs` (`PasserALaNature`), `PeuplementArbres.cs` (`PeuplerArbres`), `AffleurementsRocheux.cs` (`PoserAffleurements`), `HerbeCarte.cs`
  (`SemerHerbeCarte`), `ArbresAuSol.cs` (`PoserArbresAuSol`), `SapinsSurLesRoutes.cs` (`CarteFeuillesAutomne`), `SapinsEnArbresTerrain.cs`,
  `ArbresHorsDuDesert.cs` : le décor extérieur, **détail et réglages dans `Exterieur.md`**.
- `CommercesOuverts.cs` : rez-de-chaussée des commerces (utilisé par `ConstructeurBeckwood`).

**Ordre d'appel :**
- **« Refaire les montagnes »** : `GarderRetouches` → `GarderRetouchesHerbe` → retire finition et tunnel s'ils sont posés → `AppliquerTunnel` →
  `AppliquerFinition` → `RemettreRetouches` → `PasserALaNature` → `PoserAgenceFox` → `PeuplerArbres` → `PoserAffleurements` → `SemerHerbeCarte`
  → `PoserArbresAuSol` → `CarteFeuillesAutomne`.
- **« Tout refaire »** : pareil, mais retire d'abord finition, tunnel **et désert**, puis `AppliquerReliefSud(2)` → `AppliquerDesert` →
  `AppliquerTunnel` → `AppliquerFinition` → (même suite).
- **« Tout retirer »** : retire finition, tunnel, désert, puis relief du sud à 0 (la carte d'origine) ; sculptures gardées et remises aussi.
- Chaque bouton de la fenêtre demande confirmation (sauf en batch) et commence par `CopieAvantPasse` : `Relief.asset` (hauteurs, sol peint, herbe)
  et la scène enregistrée dans `Sauvegardes/Avant-passe-relief_<date>/` (5 dernières) ; si la copie échoue, rien n'est fait. Les passes tournent
  dans `AvecRetouches` (`RetouchesTerrain.cs`) : juste après `GarderRetouches`, **le terrain est remis à la référence** (sans sculptures, paysage
  recalé), pour que les passes calculent et gardent leurs bases sans elles et qu'elles ne soient ajoutées qu'une fois (2026-11-17 : elles
  doublaient après une reconstruction ou « Tout retirer ») ; sur une erreur, ce terrain « calculé jusqu'à l'erreur » devient la référence et les
  retouches sont remises (sans référence : retour au terrain d'avant la passe). Scène pas enregistrée : `CopieAvantPasse` propose de l'enregistrer.
  **La peinture du sol n'a pas de retouches remises** : cette copie est sa seule protection.

**Sauvegardes et retour en arrière** (`Sauvegardes/`) :
- Chaque passe repart de sa base : `Relief-sud-base2.bin` (+ copie entière `Relief-avant-sud.asset`), `Relief-desert-base.bin` / `-sol` /
  `-sol-est` / `-herbe`, `Relief-tunnel-base.bin`, `Relief-finition-base.bin` / `-sol` / `-montagnes` / `-prairie`, `Relief-affleurements-sol.bin`,
  `Herbe-sans-retouches.bin`. Une base absente = la passe n'est pas posée.
- **Retouches à la main gardées** (`RetouchesTerrain.cs`) : au début, ce qui diffère du dernier terrain calculé (`Relief-sans-retouches.bin`)
  va dans `Relief-retouches.bin`, remis à la fin. Copie complète avant chaque passe (`Relief-avant-derniere-passe.bin`) : menu « Ranch > Outils >
  Terrain : revenir au terrain d'avant la dernière passe » ; « Terrain : oublier mes retouches à la main ». Ces trois fichiers sont copiés avant
  d'être réécrits (`Sauvegardes/Avant-retouches-terrain_<date>/`, 2026-11-17). Même chose pour l'herbe peinte
  (« Ranch > Carte > Oublier mes retouches d'herbe » ; copies auto, voir `Outils.md`).
- **Refus de Benjamin** : une commande « référence » qui a fait perdre ses sculptures a été retirée (2026-11-07). Toujours une copie complète
  et un retour possible avant d'écraser son travail.

**Pièges :**
- **`Terrain.activeTerrain` n'est plus forcément le sol du jeu** (terrains de décor du fond) : passer par `TerrainJeu.Principal`
  (`Scripts/Commun/TerrainJeu.cs`).
- **`Genere/Carte/Relief.asset` est partagé avec `Tutoriel.unity`** : les passes recalent paysage et bêtes de la scène ouverte seulement ;
  les objets du tutoriel ne sont pas recalés.
- Le sud refuse de se refaire tant que le désert est posé (d'où l'ordre de « Tout refaire »).
- Changer la route du tour (R18, R19) = refaire les tuiles (fait à la fin de la finition).
- `LieuCarte` (et `CoursVallee`, `GrandsTerrainsOuest`) : x, y = coin nord-ouest, pas le centre.

**Décisions de Benjamin sur le relief :**
- Montagne de l'ouest **retirée** (« une énorme pente… je voulais simplement de la hauteur dans cette partie-là ») : `MontagneOuestPosee = false`
  (`true` la remet). La hauteur est dans la vallée : haut plateau de 100 m et collines à 55 m, fermes en terrasse.
- Route du tour : une épingle de chaque côté du flanc (choix B), pentes adoucies à 21 % ; refusé : pente régulière qui ignore le sol (tranchées).
- Allée des Fox : chemin de terre de face au portail (« enlève la route ») ; un nouveau tracé jusqu'au portail a été refusé.
- Petit ranch du nord-est retiré (pas de place pour deux).

**Reste à faire / à décider** : la route du sud (bande colorée sans collider, pas dans `RoutesCarte`, 25 % en descendant du grand ranch), le
raccord du grand ranch, la porte du terrain D, les terrains F et G (G caché), le grand ranch ne s'achète pas encore ; lot 4 « contrôle
automatique » de la carte pas écrit. La peinture du sol n'est pas refaite par le relief du sud.

## Commandes « créer un prefab » (aucune scène touchée)

« Créer le prefab de la chaise à bascule », « … de la cigarette », « Créer les prefabs des poules et poulaillers », « Ferme > Créer le prefab
de l'armoire à vêtements », « Commerces > Créer le prefab de l'enclos de vente », « PNJ > Créer le prefab SecretaireFox », « Régénérer la
musique du générique » (`Genere/Audio/Generique.wav`). « Outils > Refaire les prefabs de l'extérieur / des maisons et du mobilier (manquants) ».

## Migrations : modifier l'existant sans reconstruire

**Règle :**
- Une migration va dans `Editor/Migrations/` et se relance sans risque (ce qui est déjà fait est laissé tel quel).
- Si elle concerne la carte, elle est branchée dans **« Ranch > Mettre à jour la carte ouverte »** (`Migrations/ToutMettreAJour.cs`,
  `MettreCarteOuverteAJour` : chaque `Etape` est essayée, une erreur n'arrête pas les suivantes ; `Etape` et `PoserTonTerrainEtLaSuite`
  sont dans `Editor/Tutoriel/TonTerrainEtLaSuite.cs` depuis le 2026-11-17, le générateur de la carte en dépend).
- Une nouveauté = l'ajouter au générateur (prochaines constructions) **et** écrire la migration (scènes et prefabs déjà là).
- Une fois jouée partout, elle est **rangée** (« Ranch > Outils > Ranger les migrations jouées », voir `Outils.md` : sortie vers
  `Sauvegardes/Migrations-rangees/`, « Remettre » la ramène).
- **Le code dont un générateur dépend n'a rien à faire dans `Migrations/`** : il va dans `Editor/Carte/`, `Editor/Tutoriel/`, `Editor/Pnj/`,
  `Editor/Outils/`… (sinon le ranger casse la compilation).

**Outils communs** : `OutilsScenes.cs` : `ModifierScenesGenerees(titre, modifier)` (copie toutes les scènes générées, puis ouvre chacune,
applique, enregistre si changé, bilan ; plus appelée que par des migrations rangées), `ModifierPrefab(chemin, modifier)`, `MettreDeCote(ancien)`
(caché et renommé « (ancienne version) », pas détruit). `OutilsCommunsScenes.cs` : `TrouverLePlusProche(nom, près)`. `Editor/Carte/DesertReed.cs` :
`NomZoneDesertReed`, `EstDuDesert`. `SauvegardeAvant.Faire(sujet, chemins…)` : copie datée avant d'écraser (voir `Outils.md`).
`OutilsPnj.cs` : `RoleDuPnj<T>` (rôle ajouté au **prefab** du PNJ), `AjouterAuPrefab`, `EtalDuPnj`, `CopierValeursReglees`, `Rediriger`,
`DonnerHorairesAuxCommercants`.

**« Mettre à jour la carte ouverte »** joue, dans l'ordre : territoires des clans (`AjouterTerritoiresClans`), terrains à vendre de l'agence
des Fox (`AjouterAgenceFoxTerrains`), repères des lieux (`AjouterReperesLieux`), `PoserTonTerrainEtLaSuite` (départ de John, petite propriété,
suite du tutoriel, maison du terrain : code dans `Editor/Tutoriel/`, aussi appelé par le générateur de la carte).

**Ce qui reste dans `Editor/Migrations/` (2026-11-12) :**
- `ToutMettreAJour.cs` (la commande ci-dessus).
- `AjoutTerritoiresClans.cs` (+ « Retracer les territoires des Hill / Reed / Fox », « Retracer le désert des Reed »), `AjoutAgenceFoxTerrains.cs`,
  `AjoutReperesLieux.cs` : du jour, branchées dans la mise à jour.
- `DeplacementRanchReed.cs` (déplacer le ranch des Reed / la casse auto au centre de la vue Scene ; « Reed : garder seulement le désert »),
  `DeplacementSherif.cs`, `RetraitPorteAgenceFox.cs` (« Agence des Fox : retirer l'accès par la porte ») : menus « Ranch > Migrations ».
  Le créateur du prefab SecretaireFox est dans `Editor/Pnj/SecretaireFox.cs` (2026-11-17).
- `AjoutChevauxMorphologies.cs` (« Chevaux : trois morphologies à essayer (bac à sable) »).
- `LodPelageCheval.cs` (« Cheval : pelage non brossé (rendu et LOD) ») : jamais abouti.

**Rangées le 2026-11-12** (37, à la main) : toutes les « Ajout… » des poules, pâturages, stockage, boucher, ouvrier, horaires, jour et nuit,
poussière, repères des clans, corps du joueur, modèle du cheval, sons des sabots, séances du cheval, etc., plus `AmeliorationAmbiance`,
`AmeliorationNuages`, `BrancherPackSonsCheval`, `PancartesHorizontales`, `ReparationContours`, `ReparationDoublonsJoueur`, `SolsDessinesCarte`,
`RetraitDebourrage`. Le menu « Mettre à jour les prefabs et les scènes » n'existe plus. Les menus de bac à sable des chevaux (licol, longe,
écurie, box, débourrage, soins, saut, arrêt glissé, tuyau, saleté), « Routes : pack RoadKit / supprimer l'ancien asphalte / tout le blockout »,
« Commerces : porte et pièce », « Fox : agence immobilière » et les menus du tutoriel et de ton terrain sont retirés : leur méthode reste pour
le générateur.

**Déplacées hors de `Migrations/`** (code utilisé par les générateurs) : `Editor/Carte/` (ValleeOuest, ValleeDecor, TunnelOuest, ReliefSud,
ReliefDesert, RetouchesTerrain, AffleurementsRocheux, PeuplementArbres, ArbresAuSol, HerbeCarte, NatureCarte, SapinsSurLesRoutes,
SapinsEnArbresTerrain, ArbresHorsDuDesert, CommercesOuverts), `Editor/Tutoriel/` (AjoutDepartApresTutoriel, AjoutPetitTerrain,
AjoutSuiteTutoriel, AjoutMagasinsSuite, AjoutMaisonTerrain), `Editor/Pnj/` (PoserAbattoirCarte, PoserBoucherCarte, PoserSellerieCarte : menus
« Ranch > PNJ > Poser… »), `Editor/Outils/AjoutModeleJoueur.cs` (« Ranch > Outils > Joueur : importer le modèle animé (Modular Man) »),
`Editor/AjoutPoulaillersEnVente.cs`.

**Menus de la carte** (« Ranch > Carte > … ») : Peupler les arbres (vallée de l'ouest et montagnes), Remettre les arbres cachés par le
peuplement, Poser au sol les arbres en l'air, Affleurements rocheux, Sol des saisons et herbe 3D, Oublier mes retouches d'herbe, Nature : les
nouveaux assets dans la carte principale, Sapins : passer en arbres du terrain / remettre en objets, Supprimer les sapins sur les routes et
trottoirs, Refaire les feuilles mortes autour des arbres, Retirer tous les arbres du désert, Routes : refaire toutes les tuiles du pack, Ton
terrain : garder mes emplacements / tout remettre à la place calculée, Dessiner la carte de l'agence, Photographier les terrains à vendre,
Gomme à arbres, Gizmo au centre, Sauvegarder / Remettre l'herbe peinte, Relief, désert et montagnes (fenêtre).

## Autres outils de l'éditeur

- « Ranch > Effacer les sauvegardes ».
- « Ranch > Débogage > Qu'est-ce qui bouche la vue ? » (`DiagnosticCamera` : en Play, ce qui est visible à moins d'un mètre de la caméra) ;
  « Débogage > Élevage (tester une compétence) » (voir `Outils.md`).
- « Ranch > Interface dans la vue Scene » (`InterfaceCacheeDansScene`) ; « Ranch > Interface > Réimporter le kit de la cabine ».
- « Ranch > Essais > … » (scènes d'essai d'interface : menu du boucher, achats libres) ; « Ranch > Simulateur d'économie » (`Simulateur.md`).
- `ReglagesRanchEditeur` (volets de l'inspecteur des réglages), `RepereCarteEditeur` (repères dans la vue Scene), `RaccourcisEnJeu.cs`.

## Règles de Benjamin pour les générateurs

- Ne jamais écraser ce qu'il a réglé ; ne pas recréer un prefab ou un asset de réglages sans le lui demander ; quand un changement exige une
  reconstruction, le dire et rappeler ce qui sera perdu (pour la carte : les passes de relief aussi).
- Toute commande qui reconstruit une scène doit garder ses réglages (comme « Construire le tutoriel »).
- Un nouveau modèle va toujours en prefab dans `Assets/Ranch/Prefabs/<Domaine>`.
- La position d'un objet tenu ou imbriqué se règle sur son propre script, pas en surcharge de prefab imbriqué.
