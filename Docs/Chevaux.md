# Chevaux : monter, allures, sauts, modèle animé, sabots, écurie

Relu le 2026-12-19 (la rampe des remorques seulement) ; 2026-11-17 (corrections de l'audit : caresse par `PeauAnimee`, qui prend maintenant les morphologies ; plus de « [G] Desseller » écrit ni de `Cheval.ToucheDesseller`, chute finie si désactivé, matériaux partagés) ; avant : 2026-11-12 (fiche allégée : historique retiré)

- **Code** : `Assets/Ranch/Scripts/Chevaux/`. `Cheval` est une classe partielle en trois fichiers, un seul composant : `Cheval.cs` (monte, allures, besoins, selle, chute), `ChevalCompetences.cs` (saut selon le niveau, râles, rodéo, sprint, éjection), `ChevalPeur.cs` (bruits qui font peur, voir `Peur.md`). Autour : `ChevalAnimation`, `AnimationCheval`, `RegardCheval`, `RessortsCrins`, `PeauCorps`, `MorphologieCheval`, `StatsCheval`, `ChevalIdentite`, `SabotsCheval`, `SonsSabots`, `SouffleCheval`, `SelleSonore`, `ChuteCheval`, `DebogageCheval`, `ObstacleSaut`, `BoxCheval`, `PorteBox`, `SupportSelle`, `BrosseBox`, `PosteLavage`, `RangementTuyau`, `LavageCheval`, `Salissure`, `Pelage`, `PelageModele`, `MechesPelage`. La selle : `Scripts/Objets/Selle`.
- **Prefabs** (`Prefabs/Chevaux/`) : `Cheval` (Cheval + AnimationCheval + BeteSauvage + « ModeleAnime »), `ChevalModele` (le modèle Blender seul), `Carriere` (sable avec `SolPoussiereux`, lisses de 1,4 m, cavaletti 45 cm et vertical 95 cm avec `ObstacleSaut`), `BoxEcurie`, `Ecurie`, `BrosseDuBox`, `PosteLavage` ; `Prefabs/Objets/Selle`, `Objets/TuyauArrosage`.
- **Générateurs** : `Editor/ConstructeurChevaux.cs` (cheval, carrière), `Editor/ConstructeurEcurie.cs` (box, écurie), `ConstructeurLavage.cs`, `ConstructeurSalissure.cs`. Les anciennes migrations « Chevaux : … (bac à sable) » sont jouées et leurs menus retirés (rangement du 2026-11-12) ; tout passe par le générateur.
- **Autres fiches** : élevage, approche, rodéo, licol, longe, soins → `Elevage.md` ; compétences, séances, arrêt glissé, profils → `Education.md` ; saleté et lavage en détail → `Lavage.md` ; cou procédural → `Procedural.md` ; peur → `Peur.md` ; fiche du cheval et photo par race → `UI.md`.
- **Élevage retiré du code le 2026-11-04** (Obéissance, Mener, Saut d'éducation, désobéissance en selle ; gardé dans `Sauvegardes/Elevage-retire-2026-11-04`). Restent dans `EducationCheval` les compétences de compétition : `Saut`, `ArretGlisse`, `Sprint` (niveau 0-100, acquise à 100). Voir `Education.md`.

## Monter et commandes (`Cheval`)

- **Monter** : [E] « Monter sur… », avec ou sans selle (à cru permis depuis le 2026-11-04). Selle en main, [E] le selle. Refusé avec la brouette, une poule, le tuyau, ou une bête au licol (sauf tenue au lasso : on l'emmène). Arc de montée/descente en `dureeMontee`. Le CharacterController du joueur est coupé ; les colliders de ce qu'il porte sont ignorés par le corps du cheval.
- **Commandes** (lues dans `Cheval.Update`) :
  - [Z] le pas ; [Z] deux fois vite (`delaiDoubleAppui`) le trot, gardé tant que [Z] est tenu.
  - [Maj] + [Z] le galop après `delaiReaction` (0,5 s), avec élan : accélération × (1 + `pousseeElan`), regard rejeté (`reculElan`), champ de vision (`champElan`). [Maj] lâché : retour à l'allure d'avant.
  - Lâcher [Z] : il ralentit (`ralentissement`). [S] freine (`freinage`) puis recule.
  - [S] au galop au-dessus de `partGalopGlisse` (75 % de SON galop, sur `StatsCheval`) : arrêt glissé (longueur et droiture selon le niveau, voir `Education.md`).
  - [Q]/[D] tournent (degrés/s interpolés entre allures, lissés par `douceurVirage`).
  - [Espace] saute, au sol et au-dessus de `vitesseMinSaut` (3 m/s). Plus de blocage du saut : la hauteur et le retard suivent le niveau de Saut (`sautMaladroit` 0,6, `retardSautMaladroit`, `receptionMaladroite`). Hauteur pleine 1,3 m au galop, un quart de moins au trot : le vertical passe au galop, le cavaletti dès le trot, la lice jamais.
- **Saut ressenti** (`ChevalCompetences`) : le regard suit la courbe du saut (`regardSaut` 16°), caméra qui monte (`hausseSaut` 0,25 m), écrasée à la réception (`descenteReception` 0,28 m, `plongeReception` 7°, `dureeReception` 0,4 s).
- **Allures** : tableau `allures` (Pas 1,8 m/s, Trot 4, Galop 9, avec leur virage). `Cheval.VitesseDe` applique la Vitesse des stats.
- **Obstacles** : un BoxCast devant le poitrail (derrière en reculant) le fait s'arrêter à `margeObstacle` d'un mur, sauf la barre d'un `ObstacleSaut`. Bloqué de côté : il perd sa vitesse. Au galop (≥ `vitesseChute`), il ne freine plus seul : c'est au joueur (voir « Chute »).
- **Descendre** : au sol, sous `vitesseMaxDescente`, ni rodéo ni peur ; à gauche, sinon à droite, sinon derrière (CheckCapsule).
- **Le cavalier** (LateUpdate, après l'animation) : posé aux `yeuxCavalier` (sur l'os `spine_2`, 0,88 m au-dessus de la selle) moins `Joueur.HauteurYeux` ; regard libre ; part du tangage/roulis (`suiviTangage`, `suiviRoulis` ; `TangagePorte`, `RoulisPorte`, `ChampPorte`).
- **Aucun texte d'aide** : pas de consigne de commandes ni d'invite « [E] Descendre ».
- **Jauges en selle** (`UI/JaugesMonture`) : en bas à droite, une jauge ronde par besoin (`Cheval.Jauges()` : soif, faim, santé, propreté, endurance ; le panneau « État » de la roue d'actions n'existe plus) ; anneau blanc, orange sous `seuilBienNourri`, rouge ≤ 20 ; aucun texte. Constantes en haut de `JaugesMonture` (`Hauteur` 76, `Marge` 24 : peuvent descendre). Affichées par `Interaction` → `InterfaceJeu.AfficherMonture`, cachées par [F1].
- **Sauvage** : `BeteSauvage` le mène (`Vitesse`/`VitesseLacet` viennent d'elle). Devenu sauvage en Play : cavalier posé à terre.
- **Débogage** (`DebogageCheval`, rubrique « Debogage » du Cheval) : en Play, cocher « Selle », « Licol », « Longe En Main » équipe sans mini-jeu ; décocher retire (selle et longe détruites). Seule la case changée agit.
- Pièges : `corps.minMoveDistance = 0` (sinon, à haut FPS, il ne part jamais au pas) ; `PoserAuSol()` au lancement (le sable de la carrière dépasse de 5 cm).

## Stats (`StatsCheval`, ajouté par `Cheval.Awake` s'il manque)

- Endurance (secondes de galop), Vitesse (multiplie trot et galop), Vie (`VieMax` points = 100 % de santé).
- Profils sur le composant (réglés par Benjamin en jeu) : `auPlusBas` (sans spécialisation) 20 s / ×0,7 / 40 ; `competition` 45 / ×1,3 / 90 ; `particulier` 35 / ×1 / 100 ; `centreEquestre` 60 / ×0,8 / 120. Le profil se lit dans les curseurs de `MorphologieCheval` (+ `versParticulier`).
- Endurance : seul le galop dépense (`depenseGalop` 1/s) ; récupère au trot (`recuperationTrot` 0,2/s, voulu par Benjamin), au pas 0,5, à l'arrêt 1,5. Vide : il ne galope plus (trot, sans élan) jusqu'à `seuilRegalop` (25 %).
- Vie : la chute (`santePerdueChute`, en points) coûte une plus petite part à un cheval robuste.
- Douteux : le Centre équestre (galop 7,2 m/s) peut-il faire l'arrêt glissé ? Avec `partGalopGlisse` relatif, oui : à confirmer avec Benjamin.

## AnimationCheval (mouvement calculé, cubes cachés)

- Une `Foulee` par allure (longueur, jambes, genoux, dos, tête), mélangées selon la vitesse ; penché en virage (`penchementVirage`, `roulisMax`), suit la pente, cabré/plongé pendant un saut.
- Poussière des sabots sur un `SolPoussiereux`.
- Sert encore : il anime le nœud « Modele » d'où viennent `Tangage` et `Roulis` du cavalier. Appelée par `Cheval.LateUpdate` (`Animer(dt)`). À retirer quand le tangage viendra d'ailleurs.

## Modèle animé (Quarter Horse, Blender)

- **Fichiers** : `Assets/Ranch/Modeles/Cheval/` : `Cheval.fbx` (corps, crinière, queue, 2 yeux, pelage, squelette `Squelette`, 13 clips à 30 i/s), `Cheval_Iris.png`, `Cheval.controller`. Matériaux dans `Genere/Materiaux` : `ChevalPelage`, `ChevalCrins` (shader `Ranch/CouleurSommets`), `ChevalOeil` (URP Lit). Import : `Editor/Outils/ImportPiecesCheval.cs` (« Ranch > Outils > Contrôler les pièces du cheval »). FBX importé **lisible** (Read/Write : `MechesPelage`, `PeauCorps` en ont besoin) avec `importBlendShapes`.
- **Pas d'UV** sur corps, crinière, queue : couleurs dans les sommets, lues par `Ranch/CouleurSommets` (`_Cull` Off pour les crins). Modèle ×2,8 dans le prefab (nœud « Modele ») ; mesuré le 2026-12-20 en jeu : garrot environ 1,85 m, creux du dos 1,68, croupe 1,79, oreilles 2,43 (un vrai Quarter Horse : garrot 1,50 à 1,60). Face à +Z. Crinière et queue sans ombre. Boîtes englobantes élargies de 45 cm.
- **Branchement dans `Cheval`** : « ModeleAnime » (instance de `ChevalModele`) sous la racine ; les cubes restent, `MeshRenderer` désactivés. « DosSelle » sur l'os `spine_2` (champ `dosSelle`, `positionSelle` à zéro) : la selle suit le dos.
- **Squelette** : os du pack « Western Horse » moins rênes, sangle, paupières, plus `eye_L` / `eye_R`. `root` > `pelvis` > `spine_1..4` > `neck_1`, `neck_2`, `head` (> `jaw`, oreilles, yeux) ; pattes `f_leg_1..5` / `b_leg_1..5` ; queue `tail_1..6` ; os de crinière (plus bas). Rig Generic, pas d'optimisation des os.
- **Clips** (« Squelette|<nom> ») : boucles `idle_main`, `idle_eating` (12 s), `idle_look_left/right`, `walk`, `walk_back`, `turn_left/right`, `trot`, `canter`, `gallop` ; un coup `rear`, `jump_full`. **Chaque boucle contient son image de fermeture : ne pas la retirer sous Unity.** Ne pas renommer les clips (identifiant lié au nom).
- **`Cheval.controller`** : paramètres `Vitesse`, `Tourne`, `Mange`, `Recule`, `Cabre`, `Saute`, `RegardeGauche/Droite`, `Galop` (bool). États Repos, Marche (> 0,3), Trot (> 3), Canter (> 6), Galop (> 8), retour avec 0,4 de marge ; Manger, Recul, TourneGauche/Droite, Cabrage, Saut, RegardGauche/Droite. Fondus 0,2 s. `Galop` vrai : passage direct au Galop (fondu 0,6 s), sans retomber sur le canter.
- **`ChevalAnimation`** (racine de `Cheval`, ordre d'exécution 50, après `Cheval`) :
  - `Vitesse` ramenée aux vitesses des clips (`vitessesDesAllures`) ; vitesse de lecture = vitesse / vitesse du sabot dans le clip (marche 1,15, trot 2,7, canter ~5, galop ~9,5 m/s ; bornes 0,6-1,6) : à régler à l'œil si les sabots glissent.
  - `Galop` seulement si le galop est demandé et qu'il va vraiment vite (`partVitesseGalop` 0,35).
  - `Mange` (`Cheval.EnTrainDeManger` ; il boit avec le même clip), `Saute`, `Cabre`, `Recule`, `Tourne`.
  - **Saut** : `jump_full` démarre accroupi ; entrée à 0,39 s du clip (fondu 0,08), vitesse de lecture calée sur le temps en l'air (2 v / g), en deux temps (`partContactAvant` 85 %).
  - **Ruade** (pas de clip) : pendant `Cheval.Ruade`, le modèle bascule de `basculeRuade` (18°) autour de `pivotRuade` (0,9 m devant). `Cheval.TeteBasse` : il broute (`debutDescenteTete`) et ne regarde personne (approche, `Elevage.md`).
  - Regard : monté, devant ; sinon il suit la tête du joueur à moins de `distanceRegard` (`RegardCheval.Viser`).
- **Regard** (`RegardCheval`) : tourne `eye_L/R` vers `cible`, jusqu'à `limite` 18° de leur repos (yeux sur les côtés). **Pas de paupières (refusées : mal faites)**, le cheval ne cligne pas. `jaw` ne fait que mâcher.
- **Pas d'animation** pour la glisse d'arrêt, la ruade, le refus : le cheval garde son allure.
- **Exporter de nouveau** (seulement quand Benjamin le décide) : copie de la scène `QuarterHorse1_...`, puis `blender -b <copie>.blend --python-expr "import bpy; bpy.context.scene.render.fps=30" --python Scripts/export_unity.py` (dossier `D:\Blender\Projects\MyRanch\Animals\Horses\` ; la scène est à 24 i/s, sinon le script s'arrête). Copie `Cheval.fbx` + `Cheval_Iris.png` dans `Modeles/Cheval/` sans toucher aux `.meta`. Exporter avec les curseurs de morpho à 0. Retouche du rig : `Scripts/rig_pack.py` (ordre de montage en en-tête).
- **Licence** : animations et squelette du pack « Western Horse » acheté, sans fichier de licence : à vérifier sur la boutique avant de publier.

### Crinière physique (`RessortsCrins`, racine de `ChevalModele`)

- Crinière exportée = la variante **tombante** (`Criniere_Tombante` dans Blender, sort sous le nom `Criniere` ; l'ancienne crinière est supprimée du .blend à la demande de Benjamin, gardée dans le point de sauvegarde `point145_avant_rig_tombante`, dont le générateur a besoin pour toupet et nuque). Générateur : `Horses/Scripts/criniere_generateur.py` ; os : `os_criniere.py` `construire_tombante(nuque_physique=False)`.
- **Une chaîne d'os par mèche** (voulu par Benjamin) : `Crins_<G|D>_NN_1.._4`, `Toupet_<G|D>_NN_1.._2` ; les 16 mèches de nuque n'ont **pas** de chaîne (avec physique, elles restaient dressées derrière les oreilles). `RessortsCrins` lit des chaînes de toute longueur par leurs noms.
- Principe : bout de chaque os = une masse (Verlet, sous-pas 1/60 s), « comme des cheveux » (Benjamin : poids et collision). Rappel faible vers la pose (`raideur`, `raideurPointe` 0,1 pour les os suivants, `raideurToupet`), `amortissement`, `gravite`, `traine`, `angleMax` / `angleMaxToupet` (20° conseillé), `pliMax` 40°, `frottement`, `adherence`.
- **Collision** : contre la vraie peau (`PeauCorps`, qui suit aussi les blend shapes de morpho) en testant la **pointe réelle** de la mèche (`portee`) et son milieu, à `epaisseur` ; une mèche reste de son côté de la crête. Le toupet garde la moitié du poids (sinon il rentre dans le front).
- Pièges : une pointe déjà au contact au repos coupait toute la collision de sa mèche (corrigé) ; repousser sans retirer la vitesse rendait de l'énergie (crinière agitée) ; les masses suivent le déplacement du cheval chaque image ; repart de la pose après une téléportation (> 2 m).
- **Coût** (Benjamin : « ça rame trop ») : rubrique « Coût » : `distancePhysique` 12 m (au-delà, ou hors écran : pose de Blender, 0 ms) ; `sousPasMax` 2 (un jeu lent ne rattrape pas la physique). ~4 ms par image près du cheval dans l'éditeur. Pistes : Jobs + Burst (pas installé), moins d'os par mèche.
- Plus souple : baisser `raideur` / `amortissement` ; plus de mouvement : monter `angleMax` / `traine`.
- **Ouvert** : à l'arrêt, les mèches bougent « trop toutes seules » (c'est l'animation de repos qui bouge le cou ; la physique seule ne tremble pas) : à décider avec Benjamin, calmer l'animation de repos ou raidir les mèches à l'arrêt.

### Pelage non brossé (`Pelage`, `PelageModele`, `MechesPelage`)

- `Pelage` (sur le cheval) : emmêlement par zone (encolure, dos, flancs, croupe), sans lien avec la saleté ; se brosse (mini-jeu, `Lavage.md` § 4 bis, `Elevage.md` « les soins »).
- Le FBX contient `Pelage` (mèches low poly) et `Pelage_LOD1`, matériau `ChevalPelage`. Le shader `Ranch/CouleurSommets` (option `_AvecTeinte`, posée par `PelageModele`, jamais sur le matériau) mélange le corps vers sa teinte non brossée selon `_DesordreZones` et ne dessine une mèche que si son tirage est sous le désordre. UV : corps UV0/UV1 = teinte + zone ; mèches UV0 = tirage, UV1 = (1, 10 + zone).
- `PelageModele` est posé par `Pelage` au démarrage s'il manque ; copie des maillages par cheval, couche les mèches sous la brosse, efface les nuances du corps (alpha des couleurs), petite poussière ; repousse de `repousse` (0,15). Seul le LOD0 se couche. Modèle seul : `desordreSeul`.
- **LOD** : migration « Ranch > Migrations > Cheval : pelage non brossé (rendu et LOD) » (`LodPelageCheval.cs`) **jamais aboutie** : sans `LODGroup`, `Pelage` et `Pelage_LOD1` sont dessinés tous les deux.
- **Piège** : mèches à l'envers (normale vers l'intérieur) = invisibles dans Unity. Backface Culling coché sur `Cheval_facettes_pelage` et `Cheval_facettes` dans Blender pour voir pareil. Toujours enregistrer le .blend après une correction (un réexport a déjà ramené l'erreur). Méthode : `D:\Blender\Projects\MyRanch\Animals\Horses\Pieces\Poils_Emmeles\METHODE.md`.

### Morphologies (`MorphologieCheval`)

- Athlétique / Équilibré (base) / Robuste : shape keys dans Blender (`Horses/Scripts/morpho_shapekeys.py`), blend shapes dans Unity sur `Corps`, `Criniere`, `Queue`, `Pelage`, `Pelage_LOD1`.
- Deux curseurs `athletique` / `robuste` (0..1), posés **dans `LateUpdate` à chaque image** : 9 clips animent les blend shapes à 0 et l'Animator écrasait les poids. Piste propre : retirer ces courbes à l'export ou à l'import.
- Essai : migration « Chevaux : trois morphologies à essayer (bac à sable) » (`AjoutChevauxMorphologies.cs`, scène ouverte, non enregistrée) : quatre chevaux côte à côte dans la carrière.
- **Pas fait** : lien aux stats et à l'entraînement (progressif ou par paliers ?) à décider avec Benjamin ; `MechesPelage` ignore les morphos (`PeauAnimee` les prend depuis le 2026-11-17 : caresse, boue, lasso, licol sur la peau déformée ; poids lus tels quels, donc à appeler dans `Update`, car l'Animator les remet à 0 avant le `LateUpdate` de `MorphologieCheval`) ; équipements (licol, couverture, selle) sans morphos.

### À faire sur le modèle

- Saleté visible : seule la « peau sale » existe (voir « Entretien ») ; les coques de boue ne sont que sur les cubes cachés.
- Animations de glisse d'arrêt, ruade, refus ; caler la vitesse de lecture ; vérifier la selle sur le dos (dessinée pour le cheval en cubes).
- Le CharacterController du prefab `Cheval` reste.

## Bruit des sabots (`SabotsCheval`, `SonsSabots`)

- **Fichiers** : `SabotsCheval` (racine de `Cheval`) ; sons dans `Assets/Ranch/Sons/Cheval/SonsSabots.asset` (une ligne par sol : Terre, Herbe, Sable, Cailloux, Bois, Beton, Boue, Eau, Neige ; listes `pas`, `trot`, `galop`, `impacts`, `volume`, `sonsBruts`, `dureeMaxCoup`). Sol lu par `SolSonore.Lire` (`Commun.md`). Import : `Editor/Outils/ImportSonsCheval.cs` (mono, préchargé, décompressé ; « Ranch > Outils > Sons du cheval : réimporter en mono »). Un son stéréo sur une source 3D semble venir de partout.
- **Coup ou foulée** : un fichier ≤ `dureeMaxCoup` (0,3 s ; 1,5 avec le pack) est un coup, joué à chaque sabot posé depuis son os ; plus long = une foulée entière, jouée une fois par foulée, découpée en morceaux sur les sabots dans l'ordre des pattes (`EnMorceaux`, `PlayScheduled`). Une allure sans foulée prend celle de Terre, sinon des impacts, jamais une autre allure.
- **Contact** : rayon sous l'os de chaque sabot (`f_leg_5_L/R`, `b_leg_5_L/R`) ; posé sous `seuilPose` (4 cm) au-dessus de son point le plus bas (minimum des 1,5 dernières secondes), levé au-dessus de `seuilLeve` (12 cm) ; même sabot pas avant `intervalleMin` (0,2 s). Allure = état du contrôleur.
- **Réglages sur `SabotsCheval`** : `avanceSon` (0,05 s, « le son joue après le pas » : sabot compté posé un peu avant), `fusionCoups` (0,11 s : deux sabots plus proches = un seul coup, contre les doublons au trot et au galop), `volumeGeneral`, volumes par allure / sol / avant-arrière (`hauteurAnterieurs` 1,04, `volumeAnterieurs` 0,85, `hauteurPosterieurs` 0,94). `dansLOrdre` coché (choix de Benjamin : « son 1, son 2, son 1… » ; le choix se fait après la fusion).
- **Sources** : « Son sabot avant gauche / … » sous les os des sabots dans le prefab `Cheval` (`sourcesSabots`) : leurs réglages sont gardés, le script ne change que la hauteur. Elles ne jouent que les coups ; les morceaux de foulée passent par des copies faites en jeu. `SabotsCheval.Attenuation` refait la courbe d'après Min / Max Distance de chaque source (Min 2 m) ; au-delà de Max de l'AudioListener rien n'est calculé.
- Changement d'allure, arrêt, chute : la foulée en cours est coupée. Pendant `Cheval.EnChute`, rien n'est calculé et chaque sabot réapprend son point bas ensuite (sinon plus aucun son après une chute) ; sabot levé plus de 1 s (`LeveMax`) : il réapprend aussi.
- Retard audio : `LatenceAudio` (`Systeme.md`).
- **Pack « All In One Horse »** (`Assets/Market/All_In_One_Horse_v1`, acheté par Benjamin) : ses pas sont des appuis d'un sabot avec traîne, joués comme des coups (`PlayOneShot`). Branchement : Terre Soil ; Sable Sand / Sand_Run ; Cailloux Gravel / Gravel_Run ; Bois Wood / Wood_Run ; Eau Water / Water_Run ; Neige Snow / Snow_Run (pas = trot = impacts, galop = la version course).
- **État validé par Benjamin** (« les effets de l'herbe restent pour l'herbe, le reste normalement ») :
  - **Herbe** : les `Grass` du pack égalisés (+12 dB sous 200 Hz, −10 dB au-dessus de 2 kHz) dans `Sons/Cheval/Sabots/Herbe_Grave/`, sons bruts, volume 1. Validé (« parfait, reste comme ça »). Refusés : Soil sur l'herbe, retour aux anciens coups de Benjamin.
  - **Boue** : MuddyWater égalisés de même dans `Sabots/Boue_Grave/`, sons bruts.
  - **Béton** : Stone / Rock_Run remontés (~30 dB trop bas) sans toucher au timbre dans `Sabots/Beton_Fort/`, sons bruts. (`Beton_Grave/` reste sur le disque, non branché.)
  - Autres sols : sons du pack sans traitement (`coupureAigus` 0, `hauteurGenerale` 1, `volumePoids` 0 : le traitement général rendait tous les sols pareils). **Couche de poids coupée** : c'étaient des coups enregistrés sur l'herbe, on entendait l'herbe partout.
  - **Bois trop bas** (Wood −37,6 dB) : pas encore remonté. Deux Wood (02, 03) très faibles.
- Outils son (Claude) : `Tools/Son/egaliser.py`, `bandes.py`, `coups.py`, `volume.py`, `normaliser.py` (`python -I`). Ne jamais toucher aux fichiers d'origine : écrire des copies.
- **Leçon** : un seul changement de son à la fois, écouté par Benjamin.
- **`SouffleCheval`** : ébrouements du pack toutes les 8-16 s au galop, 3-6 s endurance vide (`intervalleFrais`, `intervalleFatigue`) ; un par foulée était refusé (« ça se répète, c'est cassé »).
- **`SelleSonore`** (ajouté par `Cheval` s'il manque) : sellé, cuir qui grince de temps en temps (pas 4-8 s, trot 3-6, galop 2-4), `volumeSelle` 0,4 (Benjamin : « plus discret », « trop fort ») ; sons : les 15 `Riding_Human` du pack. Cliquetis vides.
- **Écurie** : la dalle et la paille des box n'ont pas de collider : les sabots y sonnent « herbe » (le sol dessous). Proposé, pas fait : collider fin + `SolSonore` Béton / Terre.
- **Pas encore** : hennissement, saut, cabrage (`Charge_Human` à écouter), glisse ; pas du joueur et des autres bêtes (même `SolSonore`).

## Chute du cheval (choc au galop)

- **Déclenchement** (`Cheval`, réglages « Chute ») : en selle, à `vitesseChute` (7 m/s) ou plus, choc de face contre un collider fixe. Pas par : le sol, la barre d'un `ObstacleSaut`, le cavalier, un Rigidbody qu'on pousse. `chuteActive` décoché : jamais de chute, il freine toujours.
- **Conséquences** (`Cheval.Chuter`) : santé − `santePerdueChute` (30) × vitesse / vitesse du galop ; `EnChute` : plus de commandes ni de physique propre ; on ne peut pas le monter.
- **`ChuteCheval`** (ajouté par `Cheval.Awake`, ragdoll seulement avec « ModeleAnime » ; sans lui, le cheval reste étourdi 4 s) :
  - Le cavalier passe par `ChuteJoueur` (commun avec la ruade, `Joueur.md`) : lancé (`lancerJoueur`), caméra renversée qui se redresse.
  - Le cheval : 12 corps physiques sur ses os (tableau `Segments` : capsules + `ConfigurableJoint`), Animator / regard coupés ; tous les corps partent à 80 % de la vitesse, seule la paroi arrête ce qui la touche (il se plie, ce n'est pas un bloc : demande de Benjamin). Cou et tête plus libres. Puis il se relève (corps reposé sous le bassin, os ramenés en 1,5 s), `Cheval.FinDeChute`.
  - Anti-accrochage dans les clôtures : `Reculer` (tous les corps du bon côté), `PoserParoi` (mur invisible 8 × 3 m le temps de la chute), `VitesseApresChoc`, `PlaceLibre` pour se relever.
  - Désactivé ou détruit en pleine chute (2026-11-17) : `OnDisable` défait le ragdoll, remet les os au repos, rend l'Animator et appelle `FinDeChute` tout de suite (sinon `EnChute` restait vrai). Une seule `PhysicsMaterial` par cheval, détruite avec lui.
  - Piège : le lancer du bassin est en `ForceMode.VelocityChange` (avec la masse, il partait à 100 m/s).
- **Réglages à l'œil** : `basculeCheval`, `amortissementArticulations` (trop raide : baisser ; trop de balancement : monter), rayons, masses et limites dans `Segments`.
- **Pas fait** : bruit et poussière de la chute (sons `sonsChute` du pack posés, `delaiSonChute` 0,35 s — à vérifier), boiterie, animation « se relever », chute sans cavalier ou en sautant, dégâts au cavalier.

## ObstacleSaut

Deux chandeliers et une barre (Rigidbody cinématique). Touchée (`OnControllerColliderHit`) → `Renverser` : physique, poussée selon la vitesse ; remise en place après `dureeAvantRemise` (4 s).

## Dehors : balade et broutage

- **Jamais sur la rampe d'une remorque** (2026-12-19, `ChevalRampe.cs`) : il s'arrête devant, en selle (galop compris) comme en balade ; ses buts de balade évitent la rampe. Avant, il la
  prenait pour une pente. Il monte dans la remorque seulement mené à la longe.

- **Balade** (Benjamin : « plus naturel, il peut marcher dans un périmètre ») : hors box, sans cavalier ni longe, pas sauvage, rassasié : après `pauseBalade` (4-10 s), une fois sur `partBalade` (60 %), il marche au pas vers un point de son cercle (`rayonBalade` 8 m autour de son endroit, qui suit s'il est emmené à plus de 1,25 × le rayon). Cercle vert de debug (`montrerRayonBalade`) ; territoire sauvage en orange (`BeteSauvage.rayonTerritoire`). Pas encore joué par Benjamin.
- **Broutage** : hors box, sous `seuilFaim`, sur de l'herbe : il broute tête baissée (`EnTrainDeManger`, `EnTrainDeBrouter`) jusqu'à 98 ; herbe moins nourrissante (`partHerbe` 0,4).
  - Dans un `Paturage` : use l'herbe comme un bœuf (`Paturage.Brouter`).
  - Sur le terrain de la carte : les brins `HerbeTerrain` (`Ferme.md`) : une bouchée devant lui (`distanceBouche` 1,1 m, `rayonBouchee` 0,5 m, `secondesParBouchee` 8 s) ; les brins disparaissent et repoussent en un jour. Touffe suivante : **il se tourne d'abord sur place, puis marche** (sinon il tournait en rond) ; `rayonRechercheHerbe` 8 m.
  - Autre sol « herbe » (`SolSonore`) : sur place, sans usure. Il ne boit pas dehors.
- **Il ne mange que tête baissée** (Benjamin : « pendant l'animation, pas avant ») : faim et soif ne montent que dans l'état « Manger », fondu fini, dans la partie du clip où la tête est en bas (`ChevalAnimation.tempsTeteEnBas` 0,21-0,90) ; ~69 % du temps à la mangeoire : régler `faimRegagneeParSeconde` / `soifRegagneeParSeconde` en conséquence.

## Besoins, box et écurie

- `Cheval` hérite d'`Animal` : faim, soif, santé (0-100), visibles en le visant. Baisse lente : faim vide en 1800 s (`secondesFaimPleineAVide`), soif en 2400 s. Santé comme les autres bêtes (`Animal.SanteGagnee`) ; aucune autre conséquence (il ne meurt pas).
- **Seul dans son box** (sous `seuilFaim`/`seuilSoif` 60) : va à `PlaceManger` (foin du `Ratelier`, `foinParPointDeFaim`), puis `PlaceBac` (eau de l'`AbreuvoirSimple`, `eauParPointDeSoif`), repos 8 s ; 15 s sans arriver = abandon. Il ne freine pas devant le meuble visé (`meubleVise`), se tourne vers le point du meuble le plus proche de sa bouche et ne mange que bouche au meuble (`BoucheAuMeuble`). Arrivé aussi quand il est arrêté face à sa place à moins d'1 m (sinon `margeObstacle` le bloquait avant le râtelier).
- **Cou procédural** : voir `Procedural.md` (mange à toute hauteur, se place lui-même). Versions refusées : sans limites, avec le dos dans la chaîne, de travers le long de la mangeoire.
- **Vie de box** : sans besoin, toutes les 4-12 s, une fois sur deux il flâne vers `BoxCheval.PointAuHasard`. **Il ne se tourne plus vers le joueur** (Benjamin : « il fait sa vie ») ; seul son regard le suit.
- **`BoxEcurie`** (`BoxCheval`) : 4,5 × 5 m (`LargeurBox`, `ProfondeurBox`), paille, cloisons (bois jusqu'à 1,3 m, puis barreaux), porte de 1,8 m (`PorteBox`), `Ratelier`, `AbreuvoirSimple`, `placeManger`, `placeBac`, support de selle et brosse, un coffre sur la façade à droite de la porte (2026-11-25). `BoxCheval.Contenant(position)`.
- **`Ecurie`** : 13,2 × 13 m, 5 fermes, toit à deux pans, porte au nord, allée de 3,2 m, 2 box par côté (`BoxParCote`), vestibule de 4 m, deux lampes, poste de lavage à l'entrée. Dans le bac à sable : stock de foin `StockFoinChevaux` avec brouette, chevaux `ChevalBox1/2`. On remplit la mangeoire à la brouette, le bac au seau.
- **`PorteBox`** : deux vantaux qui coulissent de 0,9 m en 0,8 s ; [E] ouvrir/fermer ; ne se ferme pas sur quelqu'un ; fermée au départ (`ouverteAuDepart`).

## Entretien : selle, brosse, saleté, lavage

- **Selle** (`Objets/Selle`, `ObjetTenu`, `TypeObjet.Selle`) sur `SupportSelle` dans chaque box. Selle en main, [E] sur le cheval : sur son dos (`PlaceSelle` = `Dos` + `positionSelle`). Sellé, mains vides : [G] (`Cheval.ToucheDesseller`) ou « Reprendre la selle » dans la colonne des actions ([E]) la remet en main (`Desseller`) ; depuis le 2026-11-17, la touche n'est plus écrite à côté de « Monter sur … » (aucun texte de touche). [E] sur un support libre la range (`Selle.Accrocher`). Sauvée sur le cheval qui la porte (2026-11-26) ; sinon remise au box à la reprise. La selle n'est plus obligatoire pour monter.
- **Brosse du box** (`BrosseBox`) : simple accessoire au mur. Le brossage se fait avec la brosse tenue (`Objets/Brosse`, voir `Lavage.md` § 4 bis).
- **Saleté** (`Salissure`, détail dans `Lavage.md`) : saleté, couleur, humidité par patte et pour le corps ; matière lue sous les sabots (`ZoneSalissante`, couche du terrain, `SolPoussiereux`) ; poussière / terre / boue (`profils`) ; séchage. `Cheval.Proprete` = 100 × (1 − saleté), compte dans la santé et la qualité.
  - **Rendu sur le vrai modèle** : copie du maillage `Corps` (objet « Boue », shader `Ranch/BoueSommets`) avec une poussière calculée au pixel (voile mat et grainé, dense sous le ventre, mouchetée sur les pattes : `_Clair`, `_Grain`, `_Griffures`, `hautBoue`, `hauteurPattes`). **Plaques et craquelures refusées** (« on dirait que les pattes sont cassées »). Les coques de boue n'existent que sur les cubes cachés. La copie du maillage, son matériau et les peintures des coques sont détruits avec le cheval (`Salissure.OnDestroy`, 2026-11-17).
- **Caresse** : la main se pose sur la peau visée (`Cheval.PeauTouchee`) ; depuis le 2026-11-17, les sommets viennent de `PeauAnimee` (dans le monde, depuis les os), plus de `BakeMesh` ni de maillage créé.
- **Lavage au tuyau** (`PosteLavage`, `TuyauArrosage`, `LavageCheval` ; détail dans `Lavage.md`) : un poste à l'entrée de l'écurie ; tuyau physique (`CordeSimulee`, 22 m, reste au sol en boucles, ne se rembobine pas, se range à [E] sur l'enrouleur `RangementTuyau`) ; tuyau en main, on lave le cheval **où qu'il soit** (la longueur limite). Mini-jeu en **deux grands plans** (Benjamin) : un flanc, puis l'autre (`Salissure.ZoneEntiere`, `AutreFlanc`), fini à `partALaverDuFlanc` 90 % de ce qui est vu. Eau illimitée. Débogage : curseur « Niveau de saleté » (« Ranch > Débogage > Élevage (tester une compétence) »).

## Identité

- `ChevalIdentite.cs` : `Sexe` (jument, étalon), `AgeAns` (sinon tiré dans `agesPossibles` 3 à 12 ans). L'âge n'avance pas.
- `RaceCheval` (Quarter Horse, Paint, Appaloosa, Mustang, Shire ; une de plus s'ajoute à la fin), champ `race` (défaut Quarter Horse), `Cheval.Race`. Ne sert qu'à la photo de la fiche (`UI.md`) ; ni stats ni robe par race (`Elevage.md` « Les races »).

## Pas encore fait

- Sauvegarde (2026-11-26, `ChevalSauvegarde.cs`, détail dans `Systeme.md`) : besoins, endurance, saleté, pelage, morpho, identité, éducation,
  licol, selle, place. La séance en cours reprend (voir `Education.md`). Pas sauvée : la longe (revient détachée).
- La santé n'a pas de conséquence ; auge d'eau plus petite.
- Écurie : blockout, porte sans verrou, seulement dans le bac à sable (pas dans la carte principale) ; colliders de la dalle et de la paille.
- Saleté : couche « Boue » du terrain, pluie qui détrempe (météo), saleté de la tête, de la queue, de la selle ; boue qui s'effrite au galop ; eau du tuyau branchée sur une source.
- Rôle futur de la brosse du box (lien avec le cheval).
- Priorité du chantier : la physique et le ressenti.

## Points à vérifier

- La selle se vend peut-être déjà à la Sellerie (`Boutique` décrit `TypeObjet.Selle`) : à confirmer avant de la noter « à faire ».
