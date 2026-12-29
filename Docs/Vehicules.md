# Véhicules : conduite, pick-up, remorque à bétail, quad, voiture citerne

Dossier : `Assets/Ranch/Scripts/Vehicules/` (`Vehicule`, `Camionnette`, `Remorque`, `Quad`, `QuadFoin`,
`VoitureCiterne`). La cuve, le tuyau et la pompe de la voiture citerne : `Eau.md`.
Prefabs : `Prefabs/Vehicules/` — Camionnette (le pick-up du joueur), Remorque, Quad (avec sa remorque à foin),
VoitureCiterne ; décor et cinématiques sans conduite : BusScolaire, VoitureDepot (dépose John), VoitureHill, WagonTremie.
**Voitures garées de décor SUPPRIMÉES** (2026-11-16, Benjamin : « supprime tous les faux véhicules, aussi dans le projet » ;
PickUpRouge/Gris/Bleu/Beck, BerlineBlanche/Noire) : les générateurs ne les posent plus (rues de Beckwood, allées, concessionnaire,
supermarché, agence Fox, domaines des clans, épaves de la casse, Beckwood Trucks) ; « Ranch > Migrations > Voitures de décor :
1. les retirer de la scène ouverte » (CartePrincipale, Tutoriel, Essais/Temoins ; copie d'avant) puis « 2. supprimer leurs prefabs
du projet » (refusé tant qu'une scène s'en sert ; copies dans `Sauvegardes/Voitures-decor/`). Les voitures viendront des PNJ, en vrais
véhicules (`Pnj.md`, circulation). La voiture à voler de la scène des témoins : le modèle du pick-up 4x4.
Relu le 2026-12-29 (la caméra au volant en pente : à essayer) ; 2026-12-23 (le bouton de la remorque côté conducteur : validé) ; 2026-12-22 (« Jamais en rond ») ; 2026-12-21 (le camion de l'abattoir) ; 2026-12-19 (la porte des remorques ne se ferme jamais seule ; accrocher / décrocher sur l'attache seulement ; les bêtes choisies montent seules près de la rampe) ; 2026-12-18 (le van : une par une, sabots, la caisse se tasse, la porte se ferme après le chargement) ; 2026-12-17 (caméra et radar de recul ; remorque de 8 places, camion de 12 places) ; 2026-12-08 (les poules prennent une case du coffre du pick-up, et sont sauvées dedans) ; 2026-12-07 (le van à bêtes) ; 2026-12-03 (`PilotePoursuite`, `EvitementVehicule`, `FacteurMoteur`) ; 2026-12-02 (un cheval dans la remorque) ; 2026-11-27 (un PNJ passager : `PassagerVehicule`) ; 2026-11-17 (optimisation : véhicule garé qui dort) ; avant : 2026-11-15.

## VehiculeAMoteur — un vrai moteur (2026-11-15)

Sous-classe de `Vehicule` (monter, descendre, klaxon, garage inchangés) qui remplace `Conduire()` :
- **Z** accélère jusqu'à `vitesseMaxKmh` (poussée `accelerationKmh`, plus faible près du max) ; **S** freine
  (`freinageKmh`) puis recule jusqu'à `vitesseMaxArriereKmh` ; **Espace** freine ; rien : il ralentit (`ralentissementKmh`).
- Direction de vraie voiture : roues avant braquées (`braquageMax`, réduit à `braquageAVitesseMax` à fond,
  `vitesseBraquage`), il tourne autour de l'essieu arrière (`empattement`) ; pas de rotation à l'arrêt.
- Pesanteur ; contre un mur, il prend sa vitesse réelle. `Vitesse` (m/s) publique pour les sons à venir.
- Pièces animées (facultatives) : `pivotsBraquage`, `roues` (`rayonRoue`), `volant` (`rapportVolant`, `inverserVolant`) ;
  les axes sont lus dans Awake, quelle que soit l'orientation de l'export.
- Le pick-up, le quad et la voiture citerne gardent l'ancienne conduite (base `Vehicule`).

**Pick-up 4x4** (modèle `SM_DonttouchmyranchVehicules`, Modeles/Vehicules) : Ranch > Véhicules > Créer le prefab du pick-up
4x4 → `Prefabs/Vehicules/PickUp4x4.prefab` (une seule fois : refuse si le prefab existe). Avant vers +Z, posé au sol,
CharacterController (capsule : l'avant et l'arrière dépassent), siège derrière le volant. Boîte à gants, feux : pas
encore branchés.

**Collisions par morceaux** (2026-11-17, Benjamin : « collision d'un seul bloc : je ne peux pas mettre une poule ») : la « Caisse » n'est
plus une boîte unique mais des boîtes calculées sur le modèle (`CreationPickUp4x4.AjouterCaisse`) : Chassis (sous le plancher), Cabine
(portières → toit), Capot, BenneGauche / BenneDroite / BenneAvant (jusqu'au haut du hayon), la benne OUVERTE au-dessus de son plancher
(bas du hayon) ; le hayon a sa BoxCollider (elle suit son ouverture). Outil « Véhicules › Pick-up 4x4 : collisions par morceaux » (le
prefab, copie d'avant dans `Sauvegardes/` ; la console donne les cotes). Le dessous de la benne est sa propre boîte « Benne »
avec **`BennePoules`** (`BennePoules.cs` : rangée d'abord dans `ITransportePoules.cs`, elle était un script manquant dans le prefab ;
un MonoBehaviour doit être dans un fichier à son nom ; 2026-11-17 : « je ne peux pas mettre la poule dans le pick-up ») : c'est elle qu'on
vise pour le coffre du pick-up (`CoffreVehicule`, 6 cases). **Les poules prennent une case du coffre** (2026-12-08, Benjamin : « les poules
ne prennent pas la place des slots, on peut en mettre autant qu'on veut ; reprends le système des slots ») : plus de places à part
(l'ancien `poulesMax` 4, hors des 6 cases, est retiré). Poule dans les bras, [E] sur la benne ouvre le menu du coffre : la poule est dans
la case « dans les mains », on la glisse dans une case (ou clic : la première libre) ; elle se pose dans la benne avec le reste, immobile,
et suit le véhicule. On la reprend en la glissant vers « dans les mains » ou en cliquant sa case (mains libres), ou en la visant. Pas
pendant qu'on conduit. Viser n'importe quel morceau du pick-up, ou y LÂCHER [G] la poule, la met dans la première case libre
(`BennePoules.De` / `Accueillir` ; coffre plein : « La benne est pleine ») ; rangée, elle ignore tous les colliders du véhicule (2026-11-17 :
lâchée, elle était posée libre, flânait et tombait en roulant). Toute poule LIBRE dont le sol est un pick-up à benne y passe
d'office, s'il reste une case (`Poule.MonterSiSurUnPickUp` ; sinon elle descend à côté) ; journal `Logs/Tests/poule.txt` (posée sur quoi, mise dans la benne, position chaque seconde ; seulement si `journalDebug` est coché sur une poule, coupé par défaut depuis le 2026-11-17).

**Colonne des actions** (2026-11-15) : `Vehicule` est un `IActionsColonne` et propose **ce qu'on vise** (`PieceVisee` : le
regard contre la boîte de chaque `PieceOuvrante`, 4 m) : la pièce d'entrée (`entree`, portière conducteur) → « Monter » puis
« Ouvrir / Fermer » ; une autre pièce → seulement elle ([E] tout de suite) ; la caisse → « Monter ». Grisée (« Trop loin »)
au-delà de `portee` (1,8 m au sol de la pièce). Un véhicule avec des pièces montre sa colonne **même pour une seule action**
(`IActionsColonne.ColonneMemeSeule`, `ChoixActions.Montrer(…, minimum)`) : [E] la montre, [E] la fait. Une boîte « Caisse » (BoxCollider, enfant de la racine) rend tout le
véhicule visable et solide ; `Vehicule.Awake` l'ignore pour son propre corps. La pièce
tourne autour d'un axe du véhicule (`Vertical` : portière, `DeCote` : hayon) jusqu'à `angleOuvert` en `duree`. Pick-up 4x4 :
Door_L conducteur +70°, Door_R passager −70°, Tailgate −90° (posées par les menus du pick-up). Sans pièce (camionnette,
quad…), rien ne change : une seule action, [E] la fait. Pas de son de portière pour l'instant.

**Import du kit Blender** (`Editor/Outils/ImportVehicules`, tout modèle sous `Modeles/Vehicules/`) : l'export FBX de
Blender sort la palette emballée sans extension (véhicule gris) et les roues avant décalées sous `SteerPivot_*`. À chaque
import, les `Wheel_*` sous un `SteerPivot_*` sont remises sur leur pivot et la palette passe en filtre Point.
`M_Ranch_Palette` est relié (remap de l'importeur) à un vrai matériau `M_Ranch_Palette.mat` (URP Lit + `ranch_palette.png`),
créé à côté du modèle par `ImportVehicules.AssurerPalette` (appelé par les menus du pick-up). Ranch > Véhicules > Réparer le pick-up 4x4 : réimporte et recale le modèle dans le prefab existant.

### Encaisser un choc (2026-12-27, à essayer)

- La capsule du véhicule laisse le capot entrer de 1,2 m environ dans un obstacle. `PareChocs` (dossier `Livraison`) teste une boîte devant le pare-chocs : de face il s'arrête avec un petit rebond, en biais il glisse le long.
- Ce qu'il appelle : `VehiculeAMoteur.ButerDevant(vitesse restante)`, valable une image ; `VehiculeAMoteur.Heurter(dv)`, la vitesse change d'un coup ; `RouesAuSol.Cogner(dv)`, la caisse penche et revient ; `Remorque.Cogner(côté, tour)`, la remorque se balance et chasse.
- Entre véhicules : `Carambolages` (`LivraisonProtegee.md`).
- Tout ça sert seulement à la livraison à protéger. Sans `PareChocs`, la conduite est inchangée.

## Caméra et radar de recul (`CameraRecul`, 2026-12-17, à essayer)

Benjamin : « on ne voit rien quand on recule, pourquoi pas mettre un radar de recul avec une caméra ».
- Tout `VehiculeAMoteur` conduit par le joueur (pas le quad) : dès qu'il recule, l'arrière (de la remorque si elle est accrochée) en bas de
  l'écran, en miroir ; l'image reste à l'arrêt, disparaît en repartant en avant ou en descendant.
- Lignes au sol (`LignesRecul`) : largeur de l'arrière, 1 m rouge, 3 m orange, 6 m vert. Elles vont tout droit (pas la trajectoire braquée).
- Radar : 8 m, bips de plus en plus rapprochés (muet à l'arrêt) et 8 barres. Seulement pour un vrai obstacle (2026-12-20 : il
  sonnait aussi pour la zone du quai) ; bien garé devant un enclos (`Remorque.Quai`) : cadre vert, sans son.
- Réglages sur le prefab du véhicule : `cameraDeRecul`, `volumeRadar`. Coût : une 2e vue en 640 × 344, 30 images/s, sans ombres.

## Les roues sur la route (`RouesAuSol`, 2026-11-16)

Benjamin : « les roues du pick-up ne touchent pas la route ». Le corps (CharacterController, capsule) flotte de son skin width (8 cm) et
ne s'incline jamais (pente, bombé, bord de trottoir). Il n'est pas touché (il fait les collisions) : `RouesAuSol`, posé tout seul par
`VehiculeAMoteur` sur ses `roues`, pose le MODÈLE visible (l'enfant direct qui porte les roues) chaque image, après l'animation : un
rayon sous chaque roue (le plus haut sol trouvé, sauf le véhicule et les CharacterController), puis le modèle descend / monte de l'écart
moyen (`decalageMax` 0,5 m) et s'incline (tangage avant / arrière, roulis gauche / droite, `inclinaisonMax` 12°), en douceur
(`douceur` 14). Lecture en Play : `ecartMoyen`, `tangage`, `roulis`. **Garé, il dort** (optimisation du 2026-11-17) : véhicule
immobile et pose convergée → ni rayon ni écriture, sauf une mesure de contrôle toutes les 0,25 s ; et `VehiculeAMoteur.Conduire` sort
tôt à l'arrêt sans conducteur ni pilote (pièces déjà posées). Un réglage changé en Play sur un véhicule garé s'applique donc au plus 0,25 s après. **La place du joueur suit la carrosserie** (2026-11-16,
« caméra mal placée dans la cabine ») : **`decalageYeux`** (sur le véhicule, repère du véhicule) monte / descend / avance la caméra, réglable en Play.
**Ses yeux restent au même endroit de la cabine en pente** (2026-12-29, « elle recule énormément » ; à essayer) : `RouesAuSol.CorrigerYeux`, carrosserie posée d'abord (`Poser`).
Le regard penche avec la cabine : `suiviPente` 1 (0 = horizon droit), `douceurRegardPente` 6 (plus bas = plus doux), sur le véhicule.
Les repères du PNJ conducteur (assise, mains) sont accrochés au modèle posé : il descend et penche avec lui.

## Monter par la portière (2026-11-16)

Benjamin : « si le joueur choisit de monter directement dans la voiture, il ouvre la porte et monte ». Un véhicule qui a une portière
d'entrée (`PieceOuvrante` « entree ») : « Monter » l'ouvre (`Ouvrir`), il monte à 85 % de son ouverture, elle se referme
(`FermerDoucement`, en tournant) ; déjà ouverte : il monte tout de suite. En descendant, elle s'ouvre puis se referme. Les PNJ
conducteurs la referment aussi en tournant (`ConducteurPnj`).

## Au volant : le point, et tirer par la fenêtre (validé en jeu le 2026-12-27)

Benjamin : « le point d'interaction dans la voiture, il faut pas qu'il apparaisse » : plus de point au volant, dans tous les véhicules. Le bras par la fenêtre avec le pistolet (`TirParLaVitre`, branché par `Vehicule.MonterMaintenant` et `Descendre`) : `Armes.md`. `Vehicule.PencheConducteur` : le conducteur se penche ; `DansLaCabine` : un point de la cabine là où elle est dessinée. La vitre descend : le modèle n'est pas lisible en jeu, le verre est redessiné à part.

## Les rétroviseurs (`Retroviseurs`, 2026-12-27, VALIDÉS sur le pick-up de la livraison)

Les trois coques sont déjà dans le modèle du `PickUp4x4` ; le script pose l'image sur leur vitre. `Retroviseurs.De(vehicule)`, appelé pour l'instant par la livraison à protéger seulement ; demandé ensuite pour les véhicules du jeu.

- Pas de vrais reflets (on n'y verrait que la benne) : vues larges, retournées. Avec une remorque, les deux du dehors regardent le long d'elle, et celui du milieu montre ce qu'il y a derrière elle (sinon : sa paroi).
- Coût : une vue de plus par image au maximum, 30 fois par seconde au plus par rétro, seulement ceux qui sont à l'écran, sans ombres. Personne au volant : éteints.
- L'herbe dessinée n'y apparaît pas (`HerbeDessinee` ne dessine que pour la caméra du joueur).
- Places et angles réglés sur des rendus Blender pris des yeux de John.

## Un PNJ passager (`PassagerVehicule`, 2026-11-27)

La base commune pour asseoir un PNJ côté passager (l'employé qu'on emmène à son terrain, `Docs/Employes.md`) : `APlacePassager(v)` (un
volant `SteeringWheel`, pas le quad), `Assise(v)` (le volant en miroir, accroché à la carrosserie de `RouesAuSol`), `Portiere(v)` (une
`PieceOuvrante` côté droit qui n'est pas l'entrée), `Dehors(v)` (au sol, à côté de la portière passager). Par passager : `Monter()` /
`Descendre()` (coroutines : portière ouverte, `PoseAssisePnj`, colliders et `CorpsPnj` coupés pendant le trajet) et `Lever()` (debout tout
de suite). Même façon que Stanley dans le tutoriel (`EtapeEnCamionnette`, pas branché dessus).

**Bien assis (2026-12-27, « il est dans le fauteuil » ; puis « c'est beaucoup mieux comme ça »).** Le bassin était 14 cm derrière la face du dossier. Il est maintenant posé d'après les mesures du siège du pick-up (`BassinDepuisVolant`), et l'assise a un enfant « Plancher » : `PoseAssisePnj` y pose les pieds (`Caler`), penche le dos de 10° et met les mains sur les cuisses ; le corps suit la pente de la voiture. Vérifié sur des rendus Blender du corps dans la vraie cabine : assis, blessé, penché à la fenêtre, et aux tailles 0,93 et 1,07. Vaut aussi pour l'employé passager et, depuis, pour les deux Hill de la livraison (`GuetHill` ; à essayer). Sans enfant « Plancher », la pose d'avant ne change pas : les autres conducteurs, les Hill des patrouilles et des vols, et Stanley sont encore dans leur dossier.

**PLUS TARD (Benjamin) : « quand il y a une personne qui rentre dans une voiture, il faut que ça s'adapte à la voiture », avec « des tailles différentes » ; sa référence : GTA 6.** Piste, pas décidée : chaque place de chaque véhicule porte ses mesures (coussin, dossier, plancher, volant), et la pose s'en sert avec la taille de la personne, comme « Plancher » le fait déjà pour les pieds.

## Vehicule — la base

- [E] « Monter dans … » : seulement du côté conducteur (à gauche du véhicule) ; refusé avec la brouette ou une bête
  menée. Le CharacterController du joueur est coupé ; le joueur est posé sur `siege` chaque image (il regarde
  librement). `mains.Vehicule` : `Interaction` ne propose plus que « Descendre ».
- Conduite : ZQSD (touches physiques), vitesse `vitesseCamionnette`, braquage `vitesseRotationCamionnette` (réglages,
  section Véhicules), marche arrière à mi-vitesse, on ne tourne qu'en roulant. Corps : CharacterController.
- **Garage** : en descendant à moins de `rayonGarage` d'une de ses `places`, il s'y range tout seul (`EstGareeA`,
  `IndexPlace`). Le joueur descend à 2,2 m à gauche.
- **Klaxon** : [H] tenu au volant ; il fait peur aux bêtes (`bruitKlaxon`, voir `Peur.md`).
- `Immobilise` (le tutoriel le bloque en attendant un passager), `Arreter()`, `Restaurer(position, rotation, place)`,
  `SuivrePlace()` (sa place a été déplacée au PC), `EstConduite`, `Corps`.
- Surcharges : `Refus(mains)`, `Decrire`, `Interagir`, `PeutSeGarerA(place)`.

## Camionnette — le pick-up

- **Benne** (`IReceptacleFoin`) : remplie à la fourche chez le fournisseur ; `contenance` 300 ; le foin y vieillit.
- Garée à la place du stock de la grange (`placeStock`), [E] « Verser le foin dans le stock » (de n'importe quel côté) :
  la benne bascule et le foin coule au plus lent des deux (`tempsVidage`, `stock.DebitEntree`). Si le stock contient
  une autre nourriture ou est plein, [E] fait seulement monter.
- **Attelage** : `attelage`, `RemorqueAccrochee` ; remorque accrochée, il ne peut pas se garer au stock.
- Une bête menée empêche de monter : « Fais monter X dans la remorque ».

## Remorque à bétail : le VAN à bêtes (2 places)

- Indépendante du pick-up. Pick-up arrêté, attelage à moins de `distanceAccroche` (4 m) : [E] l'accroche (elle se cale
  et devient enfant du pick-up) ; [E] la décroche.
- **Le van** (2026-12-07, Benjamin : « j'ouvre la porte ; la bête me suit ; je vise la place et je mets la bête ; elle va toute seule
  dans son truc. Pour la sortir : je fais sortir, elle recule » ; jamais de camion). Le prefab « Remorque » est devenu un van (migration
  « Transformer la remorque à bétail en van », faite toute seule par « TOUT LANCER : la vente des bêtes » ; modèle commun
  `ConstruireCaisseVan`) : plancher à 0,6 m, **2 couloirs côte à côte de 1,55 m**, 4,4 m de long, parois pleines sur 1,6 m puis une
  bande ouverte, toit à 2,4 m du plancher (les bêtes grandissent avec leur poids : un taureau de 590 kg fait ~1,4 m de large et
  ~4,5 m de long). Blockout en attendant son modèle.
  - **La porte** (`porte` : pivot en bas de l'arrière) : la viser, [E] « Ouvrir / Fermer la porte » ; ouverte, elle descend en
    **rampe** jusqu'au sol (`angleOuverture` 104,5°, `longueurPorte` 2,4 m, `dureePorte` 0,8 s). Elle ne se ferme pas sur une bête qui
    passe. **Elle ne se ferme JAMAIS toute seule** (2026-12-19, Benjamin : « hors de question, c'est au joueur de décider »), ni après le
    chargement, ni en roulant. Elle s'ouvre et se ferme en la regardant, même avec des bêtes qui suivent.
  - **Mettre une bête** : porte ouverte, la bête qui suit le joueur, [E] sur le bouton, « Faire monter X ». La bête y va
    **seule** (`Bovin.EntrerDansVan`) : au pied de la rampe dans l'axe de sa place (avec son corps, en contournant le van ; bloquée,
    elle passe sans corps), se tourne vers le van, monte (`vitesseMontee` 1,8 m/s, 1,1 avant le 2026-12-17, penchée selon la pente sous ses pattes avant et
    arrière : `HauteurSol`), et s'arrête le museau derrière l'avant (`avantInterieur`). Les mains du joueur sont libres dès l'ordre.
  - **À quai** (`QuaiLivraison`, 2026-12-17, à l'essai ; voir `NegociationBoucherie.md`) : les bêtes descendent une par une et vont seules dans l'enclos, on n'y monte pas.
  - **Remorque pleine** (2026-12-19) : l'action reste toujours affichée, grisée, avec « (remorque pleine) » : choisir une bête au lasso, la faire monter au bouton, y mener un cheval.
  - **Remorque trop loin** (2026-12-19) : à plus de `distanceMaxRemorque` (25 m) d'une barrière du pâturage, on ne peut pas choisir de bête à cheval (`Animaux.md`).
  - **Une bête, à pied** (2026-12-19) : comme à cheval : [E] « Choisir cette bête », puis poussée à 2,5 m de la rampe ouverte, elle monte (`FaireMonterChoisies`, `Animaux.md`). Une par une.
  - **Un cheval ne monte pas sur la rampe** (2026-12-19) : `SurLaRampe`, voir `Chevaux.md`.
  - **Le bouton** (`BoutonVan`, 2026-12-17, Benjamin : « un bouton à l'intérieur du van où il faut interagir avec celui-ci » ; le cadre jaune
    au sol : refusé) : gros bouton rouge dans le coin **gauche** de l'entrée, côté conducteur (2026-12-23, Benjamin : « quand on descend, on va de l'autre côté, c'est pas logique » ; avant : à droite ; VALIDÉ), toutes les remorques et le camion, créé au lancement (`hauteurBouton`), visible porte ouverte, visé
    jusqu'à 5 m. [E] : sa colonne (toutes descendre / une ; à l'abattoir, seulement toutes, 2026-12-23) ; **il ne fait plus monter** (2026-12-19, « il sert seulement à pouvoir descendre les bêtes »). Ailleurs sur la caisse : rien (la porte se vise elle-même, l'attache aussi). On ne vise plus
    une place : la bête va à la plus en avant.
  - **Plusieurs à la fois** (2026-12-17, à l'essai) : plusieurs bêtes suivent le joueur (`Mains.BetesMenees`, par rangs de trois ;
    `BeteMenee` = la première) ; les faire monter toutes au bouton : retiré le 2026-12-19. Les choisies, à cheval, montent toutes à la suite
    (`MonterToutes`). **2026-12-18 (la petite boucle, « je veux vraiment un truc où c'est satisfaisant »)** : elles montent **une par une**,
    toutes files confondues (la suivante part quand celle d'avant est sur la rampe) ; un coup de sabot sourd tous les `pasSurRampe`
    (0,45 m, sur le Bovin ; son fabriqué par code `SonsBetes.SabotSurBois`, `volumeSabotsVan`) sur la rampe et le plancher, à la montée
    comme à la descente ; la caisse **encaisse** chaque pas et tout le poids à l'arrivée (`Encaisser` : `tassementBete` 0,05 m et
    `pencheBete` 1,5° pour 600 kg, sur le ressort de la conduite ; seulement attelée) ; ensuite, la porte reste ouverte. L'enclos de vente : « Mettre N bêtes dans l'enclos », ou une seule. [E] sur l'une d'elles : « Lâcher toutes les bêtes ici ».
  - **Les faire descendre** (2026-12-17, Benjamin : « une action qui les fait toutes descendre et une action pour faire descendre une bête
    qu'on choisit » ; `RemorqueDescente.cs`) : le bouton, [E] : « Faire descendre toutes les bêtes » (l'arrière d'abord ; elles suivent
    toutes le joueur, en dégageant la rampe : `Bovin.DegagerLaRampe`) et chaque bête par son nom et
    son poids (cerne jaune sous elle ; elle suit le joueur), même si d'autres le suivent déjà. Celles qui sont derrière elle sortent, puis remontent seules.
    La porte : c'est le joueur qui l'ouvre (2026-12-20) ; fermée, les lignes sont grisées.
  - **La sortir** en la visant : [E] sur elle, « Faire sortir X » (pareil) : elle **recule** le long du
    même axe (`vitesseRecul` 1,3 m/s ; 0,7 avant le 2026-12-17) jusqu'au sol derrière la rampe, sa place se libère, puis elle suit le joueur.
  - Les chevaux et les voleurs des Hill (`ChargerParPnj`) y sont encore **posés** (comme avant). Sans `porte` (ancienne remorque) :
    tout est posé comme avant.
  - Journal : `Logs/Tests/vente_betes.txt`, lignes « (van) » (étape, position, hauteur, pente, longueur du modèle).
- **Le grand van** (2026-12-16, prefab `GrandVan`, blockout, **vendu nulle part** : seulement dans l'essai de la progression) : 4 places, deux
  couloirs de deux, 8,8 m, deux essieux (`ConstruireCaisseVan` avec `rangs`). L'avant d'un couloir se remplit d'abord (`PlaceDuCouloir`) .
- **Remorque de 8 places** (2026-12-17, Benjamin : « livrer avec d'autres remorques de 4, 8, 12 places » ; prefab `Remorque8`, blockout,
  **vendue nulle part**, seulement dans l'essai de la négociation) : 2 couloirs de 4 (17,6 m × 3,1 m). Modèle : `PrefabRemorqueLongue`.
- **Elles pivotent sur l'attelage** (`articulee`, toutes) : en avant,
  l'essieu suit l'attelage, jusqu'à `pliageMax` ; en reculant : voir « Conduite ».
  La remorque ne se cogne toujours à rien en roulant (seul le pick-up a un corps qui bloque).
- **LE CAMION À BÊTES, 12 places** (2026-12-17, Benjamin : « je veux un véhicule entier et pas avec une remorque » ; prefab `CamionBetail`,
  `ConstructeurCamionBetes.cs`, blockout, à l'essai, vendu nulle part, pas sauvegardé) : d'un seul bloc, 17 m, `VehiculeAMoteur` ; sa caisse
  (3 couloirs de 4, places de 3,7 m) est une `Remorque` avec `camion` réglé, fixée à lui : porte, bouton et quai comme les remorques.
  `carrosserie` se balance d'un bloc. `Vehicule.descente` : où l'on se retrouve en descendant. La version articulée (`CamionBetes`) : refusée.
- **Accrocher / Décrocher** (2026-12-19) : SEULEMENT en regardant l'attache (`AttacheRemorque`, posée sur le timon au lancement) ; colonne des actions
  ([E]) ; « Accrocher » grisé sans véhicule à `distanceAccroche`. Le corps invisible du véhicule, devant l'attache, ne la cache pas.
- **Un cheval à la longe** : il monte en regardant l'entrée (rampe ouverte ou intérieur) ; porte fermée : la regarder pour l'ouvrir d'abord.
- **Conduite** (2026-12-17, « elle est trop statique », à essayer ; `RemorqueConduite.cs`, `Remorque.Pivoter`) : toutes pivotent (le van 2
  places aussi). Vraie géométrie en avant et en arrière : l'essieu roule, ne glisse
  jamais de côté, et elle se plie jusqu'à `pliageMax` (78° ; **avant, bloquée à 35° : « beaucoup trop raide »**) ; timon allongé en
  l'accrochant (`timonMin`). En reculant, la touche dit où va la remorque, le véhicule contre-braque seul (`Remorque.Braquer`,
  `pliageRecul`, `reponseRecul`). Refusés : sens inverse à gérer soi-même ; remorque qui glisse de côté. La caisse penche, plonge, tangue (`pencheVirage`, `plongeFreinage`, `cahots`, `balancement`, `amorti`), les roues
  tournent et restent au sol. Elle pèse (`Tonnes` → `VehiculeAMoteur.ChargeTiree` : reprise et freinage ; `lourdeurReprise`,
  `lourdeurFreinage` sur le véhicule ; même vitesse max). Console à chaque arrêt : angle et penchée max.
- `Betes` (les places), `Accrochee`, `CorpsPickUp` (le pick-up roule à travers sa remorque).
- Les acheteurs prennent aussi une bête de la remorque si elle est à portée.
- **Un cheval aussi** (2026-12-02, Benjamin : « je ne peux pas vendre un cheval, il lui faut une remorque ; on peut le faire avec une
  remorque simple ? ») : mené à la longe, viser la remorque : « Faire monter X dans la remorque » (une place de bête ; la longe est
  détachée, gardée en main). Dedans, il ne bouge plus (`Cheval.Remorque` : son corps est coupé, `Update` s'arrête après faim et soif ;
  pas de peur ; on ne le monte pas). Le viser : « Faire descendre X » (`DechargerCheval` : à 2,5 m sur le côté, libre, son licol sur
  le dos). L'acheteur de chevaux le voit dans la remorque garée près de lui (30 m) : il se vend sans descendre. Code :
  `Chevaux/ChevalRemorque.cs`. **Pas sauvé dans la remorque** : au chargement, il est debout à côté d'elle.
- **N'importe quel véhicule la tire** (2026-12-02, Benjamin : « je ne peux pas l'accrocher sur le véhicule, elle reste en l'air ») : le
  pick-up 4x4 de John est un `VehiculeAMoteur`, pas une `Camionnette` : il n'avait pas d'attelage. Le tracteur : le véhicule (à 12 m au
  plus) dont l'attelage est le plus près de son attache, à `distanceAccroche` (4 m) ; son attelage : celui de la Camionnette, sinon un
  point « AttelageRemorque » créé à l'arrière de sa carrosserie (milieu, 55 cm du sol, 15 cm derrière le pare-chocs, mesuré sur ses
  rendus). Pas un véhicule qui tire déjà une remorque. Accrochée : enfant du véhicule, elle **suit le relief** (`LateUpdate` : essieu au
  sol, penchée de ±12°, comme celle des Hill). Décrochée, posée par le debug ou achetée : **au sol** (`PoserAuSol` :
  `TerrainJeu.SolOuRoute` : le relief, ou la route juste au-dessus ; jamais un toit ; posée par [F8], elle tombait sur le toit de la maison).

**Les bêtes choisies (2026-12-19, Animaux.md)** : `FaireMonterChoisies` (appelée par `TroupeauChoisi` à `rayonMontee` m de la rampe) fait monter
une par une celles qui sont dehors, par le même chemin que le bouton du van (`MonterToutes`) ; seule la première de la file, arrivée à `PointDeFile`, entre (`Bovin.PreteAMonter`). Il faut
un van à l'arrêt, sans conducteur, avec de la place (`PreteAEmbarquer`) ; porte fermée, elles attendent devant jusqu'à ce que le joueur l'ouvre.

## Le camion de l'abattoir (`CamionViande`, 2026-12-21, à essayer)

Prefab `CamionAbattoir` (blockout, `ConstructeurCamionViande.cs`), 6,8 m, conduit par un PNJ, jamais par le joueur : `Abattoir.md`.
`AssisePnj` : asseoir un PNJ dans un véhicule (aussi les hommes des Hill).

## Quad et QuadFoin

- `Quad` : un Vehicule sans rien de plus. `QuadFoin` : sa remorque (`contenance` 400). Garée à moins de `portee` (9 m)
  d'un râtelier, [E] la vide dedans (au plus lent des deux) ; près de la grange, [E] la charge depuis le stock
  (`tempsRemplissage`). Repartir arrête le transfert. Pas de mini-jeu.
- Acheté au magasin de matériel (il faut une brouette moyenne) ; caché devant le magasin jusqu'à l'achat.

## VoitureCiterne

Un Vehicule qui refuse de partir tant que le tuyau est sorti. Tout le reste est dans `Citerne`, `TuyauCiterne`,
`BoutonPompe`, `PoigneeTuyau` (voir `Eau.md`).

## Sauvegarde

Le pick-up (position, place de garage, benne), le quad (position, remorque) et la voiture citerne (position, eau) sont
sauvegardés s'ils sont actifs ; la remorque à bétail ne l'est pas (voir `Systeme.md`) : ni sa porte, ni les bêtes dedans (au chargement, elles sont à leur pâturage).

## Poules dans la benne du pick-up (2026-10-21)

`ITransportePoules` (`Camionnette`, l'ancien pick-up, et `Remorque`) : avec une poule dans les bras, viser la benne (ou la remorque) et [E] « Mettre la poule dans la benne ». `Camionnette` : `poulesMax` (4) et `placesPoules` (optionnel : sinon deux de front sur le plancher de la benne, une rangée tous les 0,6 m). La poule transportée est immobile (`Poule.Activite.Transportee`, jauges figées), suit le véhicule et ne le gêne pas ; la viser puis [E] la reprend dans les bras. Pas sauvegardé.
**Le pick-up 4x4** (2026-12-08) : ses poules sont dans les CASES de son coffre (`CoffreVehicule` est un `ITransportePoules`, `Poule` un
`IObjetInventaire` de type `TypeObjet.Poule`, image `ReglagesRanch.imagePoule`) : voir « Collisions par morceaux » plus haut. Une poule ne va
que dans le coffre d'un véhicule (jamais dans la barre ni une armoire : `MenuStockage.Permis`). **Sauvegardée** : la poule garde son coffre
et sa case (`PouleSauvee.coffre` / `positionCoffre` / `caseCoffre`, vide dans une ancienne partie) ; au chargement elle y retourne après
les rangements (`Sauvegarde.RemettreLesPoulesDansLesCoffres`) ; coffre introuvable ou plein : dans son poulailler, comme avant.

## Modèles 3D des véhicules (Blender, règle du 2026-11-15)

- **Feux** : les phares émettent de la lumière et ont un verre transparent ; les clignotants (avant, ailes, feux de gabarit du toit, partie centrale des feux arrière) sont **orange**. Feux arrière rouges et orange seulement (pas de feu de recul blanc, retiré à la demande de Benjamin). Chaque type de feu a son propre matériau émissif (`M_Ranch_Light_Head`, `_Bulb`, `_Turn`, `_Tail`) dans un objet `Lights` à part, pour pouvoir les allumer / éteindre en jeu. Deux spots `Light_Phare_L/R` marquent la position et la direction des phares.
- **Pièces mobiles** (pivot déjà au bon endroit) : `Door_L` / `Door_R` (rotation Z, charnière avant), `Tailgate` (rotation X, charnière basse), `GloveBox` (rotation X de 0 à −75°, charnière basse ; dedans un compartiment vide, rien d'autre), `SteerPivot_FL/FR` (braquage), `Wheel_*` (rotation X), `SteeringWheel`, `GearLever`.
- **Animations de démonstration** (Blender seulement, frames 1-300) : actions `Demo_<pièce>` (portes, boîte à gants, hayon, volant, braquage, roues, levier) et `Demo_Personnage_Monter` (le personnage marche jusqu'à la portière, pose un pied, monte accroupi, pivote et s'assoit). Ses mains tiennent le volant et le suivent quand il tourne : IK vers deux repères `Grip_L/R` enfants de `SteeringWheel` (os d'aide `VolantAide_l/r` du personnage test, volant ±90°). Pneus tout-terrain : 18 crampons en chevron par côté, décalés, qui descendent sur le flanc. En jeu, ces pièces restent pilotées par le code.
- **Gabarit conducteur** : vérifié avec `Modular_Man` (1,80 m, chapeau) assis côté conducteur, mains au volant, pieds aux pédales, ~20 cm sous le pavillon (monster truck vert, `D:\Blender\Projects\MyRanch\Vehicules`).

## Poursuite et évitement (2026-12-03)
- **`PilotePoursuite`** (`IPiloteVehicule`) : le pilote d'une chasse (les Hill) : vise la cible anticipée, tout droit sauf bâtiment (alors
  le réseau routier), éventail de 15 capteurs pour dévier, freinage tard, recule s'il est coincé. Détail : `BoucleClans.md`.
- **Un conducteur habile** (2026-12-21, `PiloteTrajet.Habile`, à essayer) : prévoit sa trajectoire et contourne ce qui le gêne, marche arrière comprise ; voir `Agacement.md`.
- **Jamais en rond** (2026-12-22, Benjamin : « il tournait en rond devant la boucherie et il savait plus quoi faire » ; « un système solide et intelligent, qu'il soit autonome » ; codé, à essayer) : `SuiviTrajet` (calcul pur) remplace les étapes visées une par une dans `PiloteTrajet`, donc pour le camion de l'abattoir, les Hill qui livrent, les voleurs et les patrouilles hors route. Le trajet est une ligne, ce qui est parcouru ne recule jamais (avant, une étape manquée le faisait revenir en arrière). `Habile` (camion, livraison des Hill) : perdu (250° ou 30 m sans avancer de 2 m) ou sa route derrière lui, il s'arrête et cherche une manœuvre avant / arrière (`RetrouverSaLigne`) ; il ralentit avant les virages. Simulé hors d'Unity : 280 départs décalés, 9 avec 3 tours ou plus avant, 0 après. Pas concernés : les voitures de la ville (`PiloteVehicule`) et la poursuite (`PilotePoursuite`).
- **Se garer pour attendre** (2026-12-21, `PlaceBasCote.Chercher`, essayé : « vraiment pas mal, j'aime bien ») : mesure l'attelage, cherche à droite de la voie, au plus près du virage, une place où il tient en entier : hors de la chaussée (`LivraisonHill.chaussee`), hors de la propriété du joueur, sol plat, rien qui touche, ni sur la place ni à l'entrée ni à la sortie. Sert aux Hill quand le quai est pris.
- **Bloqué par le joueur** (2026-12-21, `EquipageBloque`, voir `Agacement.md`) : quelqu'un descend le lui dire ; pendant ce temps `VehiculeAMoteur.Retenu` garde le véhicule à l'arrêt.
- **`EvitementVehicule.DirectionLibre`** : une direction libre (20°, 35°, 50° de chaque côté) pour `PiloteVehicule.Evite` /
  `PiloteTrajet.Evite` (les voitures des Hill en tournée : elles dévient au lieu d'attendre). `PiloteTrajet.Manoeuvre` (2026-12-21, le camion de
  l'abattoir seulement) : coincé, il recule en braquant puis reprend son trajet (`Abattoir.md`).
- **`VehiculeAMoteur.FacteurMoteur`** (1 : normal) : vitesse max et reprise multipliées (la voiture des Hill en chasse).

