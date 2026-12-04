# Clans et territoires

Relu le 2026-12-02 (audit : les clans agissent sur les commerces par `MenacesCommerce` ; maison livrée avec un terrain acheté) ; 2026-11-12 (création, demande de Benjamin). Codé, pas vu en jeu.

## L'idée

Trois clans à Beckwood : **Hill** (ils dirigent la ville), **Reed** (anciens, presque ruinés), **Fox** (agence immobilière, étrangers
détestés). Chaque clan a des **territoires** sur la carte : les gens y sont plus influencés par ce clan. Entre les territoires : **terre
neutre** (aucun clan). **La ville appartient aux Hill** (choix de Benjamin, 2026-11-12).

**Un statut social par clan** (codé le 2026-11-12, `StatutSocial.md`) : selon ses actions, le joueur est mieux vu d'un clan et peut
rester mal vu d'un autre ; une source sans clan précis touche le clan du territoire où elle se passe ; une seule barre.

## Les classes

- **`Clan`** (`Scripts/Clans`) : `Aucun` (terre neutre), `Hill`, `Reed`, `Fox`. Un nouveau clan : à la fin.
- **`TerritoireClan`** (`Scripts/Clans`) : une zone fermée tracée par des coins (`points`, repère de l'objet, seuls X et Z comptent), son
  `clan` et sa `couleur`. Un clan peut avoir plusieurs zones (plusieurs objets). Liste `Tous`. `TerritoireClan.ClanEn(position)` : le
  clan du territoire où est ce point (`Aucun` hors zone ; zones qui se chevauchent : la plus petite l'emporte). `Contient(position)`, `Aire()`.
- **`TerritoireClanEditeur`** (`Editor/Outils`) : le tracé à la souris dans la vue Scene, objet sélectionné : glisser une boule (le coin
  reste posé sur le sol), cliquer un « + » au milieu d'un côté pour ajouter un coin, Ctrl + clic sur une boule pour le retirer (3 au
  minimum). Ctrl+Z défait. Hors sélection, les frontières se voient en lignes de couleur (gizmos).
- **Clans → commerces, dans ce sens seulement** (audit du 2026-12-02) : un clan agit sur un commerce du joueur en s'inscrivant dans
  `Commerces/MenacesCommerce` : le racket (`RacketClan`, une `IMenaceCommerce` : tant qu'il est en cours, pas de clients) et la hausse
  des Fox (`MoteurClans`, `IHausseFournisseurs`). Le code des commerces ne cite aucune classe des clans (détail :
  `CommercesPossedes.md`, « Le code »).

## Debug en jeu

Un **mur transparent** de la couleur du clan le long de chaque frontière (opaque en bas, il s'efface vers le haut ; `hauteurMur` 6 m,
`opaciteMur` 0,3) et une **ligne au sol** (`largeurTrait` 3 m ; vue Scene : trait de `epaisseurVueScene` 6 px), qui suivent le relief (un échantillon tous les 2 m). **Pour Benjamin
seulement, jamais pour le joueur** (2026-11-12) : CACHÉS au départ ; la touche **F6** (`ReglagesRanch` > Debug > `toucheTerritoires`) les
montre et les cache, dans l'éditeur et les builds de développement seulement. Le joueur voit le clan sur la boussole (`StatutSocial.md`). Maillages faits au Play, jamais enregistrés
(shader `Sprites/Default`, couleurs de sommets). Un tracé retouché pendant le Play est refait.

## Dans la carte

Migration **Ranch > Migrations > Territoires des clans (carte ouverte)** (aussi dans « Mettre à jour la carte ouverte ») : pose
« Territoires des clans » avec un premier tracé par clan, à corriger à la souris ; ne touche à rien si la scène en a déjà.
**Ranch > Migrations > Retracer les territoires des Hill (carte ouverte)** : remplace les zones des Hill (Ctrl+Z les rend).

**Les Hill** (2026-11-12, Benjamin : « la police, le maire, des commerces, mais pas les résidences ; et le terrain de rodéo ») :
quatre zones, chacune mesurée sur l'emprise des VRAIS bâtiments de la scène ouverte + une marge (sinon sur le plan du générateur, avec
un avertissement) :
- **centre-ville** : tous les commerces de Main Street et 2nd Street (`CommercesBeckwood`), dont la mairie (CITY HALL), le shérif
  (SHERIFF), la banque ; marge 8 m (rues et trottoirs) ;
- **route commerciale** : motel, supermarché, fast-food, concessionnaire ; marge 10 m ;
- **rodéo** : l'arène de la ville (`AreneRodeo`, quartier des équipements) ; marge 10 m ;
- **domaine** : `Domaine des Hill` ; marge 15 m. Son repère « Clan des Hill » n'apparaît plus sur la carte du téléphone (2026-12-04 :
  rien n'y est construit, le joueur voyait les Hill dans le désert vide ; `CarteTelephone` le saute).

- **shérif** : le bâtiment SHERIFF, sa propre zone (marge 6 m). **Ranch > Migrations > Déplacer le bureau du shérif (carte ouverte)**
  (2026-11-12, Benjamin) : le hangar `Entrepot` de la zone industrielle (à côté de BECKWOOD CO-OP) est désactivé (pas supprimé),
  SHERIFF va à sa place (même orientation, façade sur la ligne du hangar), pastille de la vue Scene « Bureau du shérif » (`RepereCarte`
  bleu), zones des Hill retracées ; Ctrl+Z défait tout. Sa place dans 2nd Street reste vide.

Hors de leur territoire : le quartier résidentiel, les autres équipements (école, église, sports), la zone industrielle.
**Les Reed** (2026-11-12, Benjamin : « dans le désert ; plus anciens que les Hill, ils ont perdu leur pouvoir en deux générations et
veulent reprendre leur place ; des contacts avec des commerces et des habitants ; la décharge des véhicules est à eux ; un ou deux
commerces en ville ») — **Ranch > Migrations > Retracer les territoires des Reed (carte ouverte)** :
- **désert** : suivi sur le SOL PEINT (« Retracer le désert des Reed » refait seulement cette zone) : grille de 5 m sur x -650 à 45,
  z -790 à -90 (bord est à x 45 : la zone industrielle reste dehors) ; une case est du désert si sable + roche rouge ≥ 50 % ; le plus
  grand morceau d'un seul tenant, trous bouchés (pistes, hameau), une passe de lissage, bord simplifié à 6 m près. Sans ces couches :
  l'ancien rectangle, avec un avertissement ;
- **leur ranch et la casse auto sont DANS le désert**, sans zone à part (Benjamin, 2026-11-12 : « les Reed ont tout le désert, les
  habitants sont de leur côté ; pas de notoriété, presque pauvres : une grande famille qui vit dans le désert ») :
  **Ranch > Migrations > Déplacer le ranch des Reed / la casse auto au centre de la vue Scene** — tout le groupe va au point visé par
  la vue Scene (son centre mesuré sur ses rendus, même orientation), chaque pièce directe reposée sur le sol à sa hauteur d'avant
  au-dessus de lui ; terrain NON modifié ; Ctrl+Z défait tout ; relançable ; avertit si le point n'est pas sur le sable ou la roche
  rouge. **Ranch > Migrations > Reed : garder seulement le désert** retire leurs autres zones (ranch, casse) d'une scène déjà tracée.
  La pastille « Clan des Reed » (`RepereCarte` du domaine) suit le ranch ;
- **REED FEED & SUPPLY**, leur SEULE boutique en ville (Benjamin, 2026-11-12 : ANTIQUES retirée) : enclave dans le centre-ville des
  Hill, marge 1,5 m.

**Les Fox** (2026-11-12, Benjamin : « les Fox, c'est l'immobilier : toutes les maisons, toutes les résidences, c'est eux qui contrôlent
ça ; et le parking juste devant leur bâtiment ») — **Ranch > Migrations > Retracer les territoires des Fox (carte ouverte)**, sur les
vrais bâtiments :
- **résidences** : tout le `Quartier résidentiel` (ses lots), marge 4 m ;
- **agence et parking** : `Agence des Fox` (à côté de la villa, avec son parking), marge 6 m ;
- **villa** : `Domaine des Fox`, marge 15 m ;
- **FOX REALTY** (Main Street) : enclave dans le centre-ville des Hill, marge 1,5 m.

Les maisons isolées de la vallée (ferme de l'ouest, maison du col…) ne sont pas à eux : ce sont les ranchs qu'ils veulent acheter.

**Chevauchement** : la plus petite zone l'emporte (`ClanEn`) : une enclave gagne sur la grande zone qui l'entoure.

## L'agence des Fox : les terres (2026-11-12, première version)

Benjamin : « pour avoir des terres, il faut passer par les Fox », prix selon le statut, prix FICTIFS en attendant son tableau.
- **`TerrainAVendre`** (`Scripts/Commerces`) sur chaque pancarte « À vendre … » (terrains B à G, et depuis le 2026-11-12 les grands
  terrains des collines et du sud : Ranch de l'ouest, Ranch du col, Ranch de la prairie — `ValleeOuest.GrandsTerrainsOuest`, sans
  piquets, taille et centre lus sur le plan — et Grand ranch — `ReliefSud` ; jamais « Ton terrain », qui a son `PanneauTerrain`) : `nomTerrain`, `taille`, `prixDeBase` (0 =
  surface × `prixTerrainFoxParM2`, arrondi à 100 €). Liste `Tous`. `Acheter()` : la pancarte disparaît, le terrain est au joueur.
- **`MenuAgenceFox`** (`Scripts/UI`, un `MenuPnj`) : ouvre la **carte de l'agence** ; `ZoneCarte()` (champ `zoneCarte`, -420…420 m,
  agrandie pour contenir tous les terrains + 40 m, carrée), `Prix(terrain, joueur)` = `ReglagesRanch.PrixTerrainFox(base, statut Fox)`
  (-1 : refus), `Acheter(terrain, joueur, out payé)`.
- **`CarteDessinee`** (`Scripts/UI`, 2026-11-12, Benjamin : « une vraie map en 2D avec tous les reliefs, les routes, les terrains, comme
  une carte » — pas une photo, pas une caméra : les deux premiers essais, refusés) : une image 640 px faite à partir des DONNÉES du monde,
  une fois par partie (coroutine : la carte apparaît au fur et à mesure), pour la zone carrée de `MenuAgenceFox.ZoneCarte()`.
  1. le **sol** d'après les terrains : couleur par couche peinte (herbe, herbe sèche, terre, asphalte = les routes repeintes par le
     RoadKit, roche, neige, sable, éboulis, roche rouge ; alphamaps lues par `alphamapTextures.GetPixelBilinear`, sinon `GetAlphamaps`),
     teintée vers la roche avec l'altitude, **ombrée** par la pente (lumière du nord-ouest), **courbes de niveau** tous les 10 m (fortes
     tous les 50 m) ;
  2. les **forêts** : un point vert par arbre du terrain (+ les sapins-objets, shader Sapin) ;
  3. l'**eau** : les maillages d'eau (nom Eau/Fleuve/Mare/Lac/Piscine, matériau Eau…, ou couleur bleue) dessinés triangle par triangle
     (emprise si le maillage n'est pas lisible) ;
  4. les **constructions** : un rayon vers le bas par pixel ; collider classé (mémo par collider) par le nom du matériau puis sa couleur
     (asphalte → route gris sombre, béton/trottoir/gravier → gris clair, terre/chemin → brun clair, le reste → bâtiment brun bordé de
     sombre si ≥ 2,6 m au-dessus du sol) ; ignorés : terrain, corps physiques (bêtes, véhicules, joueur), arbres, pierres, cactus,
     armoises, clôtures, piquets.
  Palette d'une carte imprimée (douce, sol clair). `Texture`, `Zone`, `Prete`, `EnCours`. 1 024 px (net zoomé ×4). L'eau : jamais
  l'emprise d'un maillage illisible (le gros bloc bleu du 3e essai), et seulement les surfaces plates (< 1,5 m) si c'est la couleur
  qui décide (pas une vitre ni une enseigne).
- **`CarteAgenceFox`** (`Scripts/UI`, un `MenuFlottant`, 1 500 × 860 ; refaite le 2026-11-12, Benjamin : « surtout mettre en évidence les
  terrains à vendre ; enlève Route commerciale etc. ; des icônes ; on ne voit pas le haut ; qu'on puisse naviguer ; agréable et claire ») :
  à GAUCHE la carte dessinée dans un cadre papier à passe-partout, **adoucie par un voile crème** (32 %) pour que les terrains ressortent
  (nord en haut, « N »). **Naviguer** : molette = zoom ×1 à ×6 autour de la souris (`uvRect`) ; **glisser** avec n'importe quel bouton
  (au-delà de 6 px) = déplacer ; un clic gauche SANS glisser (au relâcher) choisit un terrain ; jamais hors de la carte ; ce qui sort est
  coupé (`RectMask2D`).
  - **Terrains à vendre, mis en avant** : la parcelle (fond orange 38 %, gros bord blanc puis orange) et, au-dessus, une **étiquette de
    taille fixe** (fond orange, nom en Merriweather, prix, pointe vers la parcelle, ombre) qui **respire** doucement ; gris « Refusé » :
    les Fox refusent ; vert « Déjà à toi » ; dorée (texte sombre) : choisie ; survolée : plus claire et plus grande.
  - **Lieux en icônes** (`IconesCarte`, dessinées par code, 96 px lissés, teintées) : rond sombre cerclé de la couleur du lieu ; étoile du
    shérif (Bureau du shérif), lettre H / R / F (domaines des clans), clé (Agence des Fox), mairie (Beckwood), voiture (Casse auto),
    maison (Résidences, Hameau du désert, Ferme de Stanley, Ranch du fleuve), point (autres). **Nom seulement au survol** (bulle sombre).
    Pas montrés : Route commerciale, Zone industrielle, École et sports.
  - le **joueur** (losange crème).
  - **Zone** : `MenuAgenceFox.zoneVisible` (-725…545 × -790…500 : toute la carte jouable, collines du nord et désert compris ; l'ancien
    champ `zoneCarte` coupait le haut), agrandie pour contenir chaque terrain (+40 m) et chaque `RepereCarte` (+80 m), carrée
    (`ZoneCarte()`). **Zone dessinée** = celle-ci + `margeNavigation` (250 m) tout autour (`ZoneComplete()`, Benjamin : « agrandis les
    limites pour naviguer ») : à l'ouverture, la vue cadre la partie jouable ; on navigue jusqu'aux bords ; le zoom maximal (×6) se
    compte depuis cette vue de départ.
  - **Photos des terrains** (2026-11-12, Benjamin : « un aperçu de ce qu'on veut acheter, prises en une fois, au milieu de la fiche
    avec le prix en bas ») : prises dans l'éditeur par la commande de la carte (ou **Ranch > Carte > Photographier les terrains à vendre
    (carte ouverte)**) : une caméra de trois quarts (35° au-dessus de l'horizon, depuis le sud-est, 40° de champ), le terrain et ~40 %
    d'abords, ses limites tracées en orange sur le sol le temps de la photo (`LineRenderer` temporaire), les nuages (dôme `Nuages`)
    cachés le temps des photos puis remis (Benjamin : « sur le Grand ranch on voit les nuages ») ; 768 × 480, PNG dans
    `Genere/Carte/Terrains/<nom>.png`, relié à `TerrainAVendre.photo`. **Fiche** : nom ; taille à gauche, surface à droite ; la photo au
    milieu (cadre sombre, ombre ; sans photo : une maison pâle sur papier) ; « PRIX » en petites capitales, le montant en grand, la remise
    à droite ; « Acheter » en bas.
  - **Dessinée d'avance** (Benjamin : « optimise, quand on l'ouvre tout charge ») : **Ranch > Carte > Dessiner la carte de l'agence
    (carte ouverte)** (`Editor/Outils/DessinCarteAgence.cs`) déroule `CarteDessinee.Dessiner(zone, 2048)` dans l'éditeur (barre de
    progression, annulable), enregistre `Assets/Ranch/Genere/Carte/CarteAgence.png` (mipmaps, trilinéaire, CompressedHQ) et la relie à
    l'accueil (`carteDessinee`, `zoneDessinee`) : en jeu, l'ouverture est instantanée. À relancer quand la carte change. Sans elle : dessin
    en jeu à la première ouverture (1 280 px, plus lent). Le sol se lit maintenant une fois par texture d'alphamap (4 couches), pas une
    fois par couche. En-tête (emblème orange « F », « AGENCE
  IMMOBILIÈRE », « Agence des Fox ») ; **fiche** à droite : nom, taille, surface (m²), prix, la remise ou la hausse (« −25 % »,
  « +50 % »), « Acheter » (ou « Déjà à toi », « Les Fox refusent de te vendre », « Pas assez d'argent »), Oui / Non, pièces. Le premier
  terrain à vendre est choisi d'office. Style des commerces (papier, sons, survol, fondu).
- **Repères des lieux** : **Ranch > Migrations > Repères des lieux (carte ouverte)** (aussi dans « Mettre à jour la carte ouverte ») :
  un `RepereCarte` (centre des rendus, posé sur le sol) sur Beckwood, Route commerciale, Résidences, École et sports, Zone industrielle,
  Casse auto, Ranch du fleuve, Agence des Fox, Ferme de Stanley, Hameau du désert (couleur du clan du lieu, crème sinon) ; les domaines
  des clans et le shérif ont déjà le leur. Introuvable dans la scène : posé d'après le plan. Relançable.
- `TerrainAVendre.centre` : le centre du terrain (emprise de ses piquets ; posé par la migration, qui le complète aussi sur les terrains
  déjà reliés). Taille : emprise des piquets, sinon le plan.
- **Prix selon le palier** (`Clans.PalierDe`, `ReglagesRanch` > Agence des Fox, en %) : **ennemi +100 %** (`hausseFoxEnnemi` ; depuis
  le 2026-11-12 les Fox ne refusent plus jamais de vendre, Benjamin : « la possibilité d'acheter, mais plus cher ») ; mal vu
  +50 % (`hausseFoxMalVu`) ; inconnu prix normal ; apprécié **-25 %** (`remiseFoxApprecie`) ; allié **-40 %** (`remiseFoxAllie`)
  (Benjamin, 2026-11-12 : « le joueur n'y gagne pas tellement »). Prix au m² : 1 € (fictif).
- **Où** : **la secrétaire des Fox** (prefab `Prefabs/NPC/SecretaireFox`, **Ranch > PNJ > Créer le prefab SecretaireFox**, créé une fois
  et jamais écrasé : capsule en tailleur sombre, `VendeurMenu` « Parler » + `AccesAgenceFox`, qui ouvre la carte de l'agence la plus
  proche, `MenuAgenceFox.OuvrirLaPlusProche`). Sans dialogue, [E] sur elle ouvre la carte ; habillée avec une fiche à dialogue, elle
  parle. **Plus par la porte** (2026-11-12, Benjamin) : « Accueil de l'agence » ne garde que `MenuAgenceFox` (carte dessinée, réglages) ;
  **Ranch > Migrations > Agence des Fox : retirer l'accès par la porte (carte ouverte)** enlève son collider et son `VendeurMenu`.
  **Par un dialogue**
  (2026-11-12, Benjamin : « un personnage pour avoir un dialogue et ouvrir la carte ») : carte Faire… « Ouvrir la carte de l'agence des
  Fox (terrains à vendre) » (Yarn `<<carte_agence>>`, catégorie Commerce, termine le dialogue) : l'agence portée par le PNJ, sinon la
  plus proche de lui ; rien à régler sur le personnage. Seulement là (choix de
  Benjamin), pas à FOX REALTY.
- **Statut** : l'achat NE change PAS le statut (2026-11-12, Benjamin : « un choix du joueur, pas un truc automatique » ; le +2 est
  retiré). Le barème des gains et pertes : `ClansMecaniques.md` § 0 bis.
- **Migration** : **Ranch > Migrations > Agence des Fox : terrains à vendre (carte ouverte)** (aussi dans « Mettre à jour la carte
  ouverte ») ; relançable.
- **À l'achat** (2026-12-02) : la petite maison (lit + PC qui gère le terrain) est livrée sur le terrain (`Docs/Ferme.md`, « Terrains
  achetés à l'agence des Fox »). **Pas encore** : la clôture ; l'allié qui voit les nouveaux terrains avant les autres ; les vrais
  prix (tableau Google de Benjamin).

## Pas encore

- Le statut social par clan, et ce qu'un territoire change (accueil des PNJ, prix, missions) : à décider avec Benjamin.
- Les PNJ ne savent pas encore à quel clan ils sont liés.
