# Chevaux : monter, allures, sauts

Dossier : `Assets/Ranch/Scripts/Chevaux/` (`Cheval` — en trois fichiers : `Cheval.cs`, `ChevalCompetences.cs`, la partie compétences (réglages « sans compétences », râles, résistance aux ordres, pas monté avant l'élevage, saut permis), et `ChevalPeur.cs`, les bruits qui lui font peur (`Peur.md`, 2026-11-05) ; même composant, mêmes valeurs —, `AnimationCheval`, `ObstacleSaut`, `BoxCheval`, `PorteBox`, `SupportSelle`, `BrosseBox`, `PosteLavage`, `RangementTuyau`, `LavageCheval`) ; la selle est dans `Scripts/Objets/Selle`.
Prefabs : `Prefabs/Chevaux/Cheval` (Cheval + AnimationCheval + BeteSauvage), `Prefabs/Chevaux/Carriere` (sol de sable
avec `SolPoussiereux`, lisses de 1,4 m, un cavaletti de 45 cm et un vertical de 95 cm, chacun avec `ObstacleSaut`).
Prefabs de l'écurie : `Prefabs/Chevaux/BoxEcurie`, `Prefabs/Chevaux/Ecurie` et `Prefabs/Chevaux/BrosseDuBox` (+ `Prefabs/Objets/Selle`), voir « Besoins et écurie » et « Entretien ».
Générateurs : `Editor/ConstructeurChevaux.cs` (cheval, carrière ; migration `AjoutCarriereCheval`) et `Editor/ConstructeurEcurie.cs`
(box, écurie, poste de lavage ; migrations « Chevaux : l'écurie, les portes et l'entretien (bac à sable) » et « Chevaux : agrandir les box et support de selle (bac à sable) », qui reconstruit les prefabs `BoxEcurie` et `Ecurie` à leur place, les mêmes fichiers).
Relu le 2026-11-08 (race du cheval, section « Identité ») ; avant : 2026-11-04 ; équipement porté (`EquipementCheval` : pièces faites sur le squelette du cheval, le licol et son mini-jeu) ajouté le 2026-10-29, voir `Elevage.md` « Mini-jeu du licol » ; jauges en selle ajoutées le 2026-10-28 ; crinière qui réagit (`RessortsCrins`), pelage non brossé et LOD ajoutés le 2026-10-27 (migrations à lancer depuis le menu) ; bruit des sabots (`SabotsCheval`, `SonsSabots`) ajouté le 2026-10-26. Modèle animé (Quarter Horse, Blender) ajouté le 2026-10-25 : section « Modèle animé du cheval » ; pilotage écrit (`ChevalAnimation`) et migration de branchement sur le prefab `Cheval` écrite, à lancer depuis le menu.

## Cheval

- **Monter** : [E] « Monter sur… », avec ou sans selle (2026-11-04 ; une selle en main, [E] le selle) ; refusé avec la brouette, une poule, le tuyau, ou
  une bête au licol — sauf si elle est tenue au lasso : on l'emmène). Monter et descendre : un petit arc en `dureeMontee`. Le CharacterController du
  joueur est coupé et les colliders de ce qu'il porte sont ignorés par le corps du cheval.
- **Commandes** (lues dans `Cheval.Update`) :
  - [Z] le pas ; [Z] deux fois vite (`delaiDoubleAppui`) le trot, gardé tant que [Z] est tenu ;
  - [Maj] + [Z] le galop, après `delaiReaction` (0,5 s), avec un « élan » : accélération × (1 + `pousseeElan`), regard
    rejeté en arrière (`reculElan`), champ de vision qui s'ouvre (`champElan`) ; [Maj] lâché = retour à l'allure
    d'avant ;
  - lâcher [Z] : il ralentit sur son élan (`ralentissement`) ; [S] le freine (`freinage`) puis le fait reculer ;
  - [S] au galop (≥ `partGalopGlisse`, 75 % de SON galop) : il **glisse** jusqu'à l'arrêt (arrêt glissé : plus il est éduqué, plus la glisse est longue et droite, voir `Education.md`) ;
  - [Q]/[D] tournent (degrés/s interpolés entre les allures, lissés par `douceurVirage`) ;
  - [Espace] saute (**seulement si le Saut est acquis, ou pendant sa séance de Saut** : `PeutSauter`, voir `Education.md` ; sinon il râle et s'arrête devant la barre), au sol et au-dessus de `vitesseMinSaut` (hauteur 1,3 m au galop, un quart de moins au trot : le
    vertical passe au galop, le cavaletti dès le trot, la lice jamais).
- **Saut ressenti** (2026-11-04, Benjamin : il montait tout droit) : le regard suit la courbe du saut (`regardSaut` 16°, vers le haut au décollage, vers le bas en retombant), la caméra monte en plus (`hausseSaut` 0,25 m) ; à la réception elle s'écrase (`descenteReception` 0,28 m, `plongeReception` 7°) et se remet en `dureeReception` 0,4 s.
- **Débogage** (2026-10-30, `DebogageCheval`, sur le Cheval > « Debogage ») : en Play, cocher « Selle », « Licol », « Longe En Main » équipe tout de suite,
  sans mini-jeu (la longe clipsée au licol, mis au besoin, et tenue par le joueur) ; décocher retire (la selle et la longe sont détruites). Seule la case
  changée agit.
- **Stats (2026-11-02, `StatsCheval`, ajouté par `Cheval.Awake` s'il manque au prefab)** : Endurance, Vitesse, Vie, selon le profil lu dans les curseurs de
  `MorphologieCheval` (barème dans `Education.md`, réglé par Benjamin en jeu : **sans spécialisation (départ) 25 s / ×0,85 / 50** ; Compétition 45 s / ×1,3 / 90 ; Particulier 35 s / ×1 / 100 ; Centre équestre 60 s / ×0,8 / 120 ; la progression vers Particulier est `versParticulier`, les deux autres sont les curseurs de la morpho). Sans spécialisation, le plus bas (2026-11-04) : vitesse ×0,7, 20 s de galop, vie 40 ; le seuil de l'arrêt glissé est une part de SON galop (`partGalopGlisse`, 2026-11-04), il peut donc commencer la Compétition. Le Centre équestre (×0,8, galop 7,2 m/s) peut donc glisser lui aussi (avant, sous le seuil fixe de 7,5 m/s, non : à confirmer avec Benjamin). La
  **Vitesse** multiplie le trot et le galop (`Cheval.VitesseDe`). L'**Endurance** (secondes de galop) suit la vitesse au sol : seul le galop dépense (−1/s) ; le trot
  récupère (`recuperationTrot` +0,2/s, Benjamin : « quand il trotte, il peut récupérer »), le pas +0,5/s, l'arrêt +1,5/s ; vidée, il ne galope plus
  (`Limiter` : le trot, plus d'élan) et ne regalope qu'au-dessus de `seuilRegalop` (25 %). La **Vie** = la santé en % ; `VieMax` points = 100 % : la chute (`santePerdueChute`, en points) en enlève une plus
  petite part à un cheval robuste. Jauge « Endurance » (éclair, `IconesRoue.Eclair`) avec les autres (`Cheval.Jauges` : en selle et dans « État »).
  Banc `ChevalEndurance` (2026-11-02, 4 profils) : galop tenu 45,0 / 35,0 / 60,0 / 25,0 s, galop 11,70 / 9,00 / 7,20 / 6,75 m/s (Compétition, Particulier,
  Centre équestre, sans spécialisation) ; vidé, il passe au trot et regalope quand le trot l'a remonté à 25 % (58,4 / 45,4 / ~75 calculé / 32,5 s).
- **Allures** : tableau `allures` (Pas 1,8 m/s, Trot 4, Galop 9, avec leur virage).
  Le paramètre `Galop` de l'Animator (2026-10-29) n'est vrai que si le galop est demandé, qu'il ne désobéit pas **et** qu'il va vraiment vite
  (`ChevalAnimation.partVitesseGalop` 0,35 : au-dessus de 5,8 m/s) ; `ChevalAnimation` passe après `Cheval` (ordre 50). Banc : 0 s de galop animé en
  ralentissant (1,6 s avant).
- **Obstacles** : un BoxCast devant le poitrail (ou derrière la croupe en reculant) limite la vitesse pour s'arrêter
  à `margeObstacle` d'un mur ou d'une clôture, sauf la barre d'un `ObstacleSaut` (au cavalier de sauter). Bloqué de
  côté : il perd sa vitesse.
- **Descendre** : seulement au sol et sous `vitesseMaxDescente` ; à gauche, sinon à droite, sinon derrière (première
  place libre, CheckCapsule).
- **Le cavalier** (LateUpdate, après l'animation) : posé aux `yeuxCavalier` (enfant du modèle, ils suivent le dos)
  moins `Joueur.HauteurYeux` ; il tourne avec le cheval et regarde librement ; il reçoit une part du tangage et du
  roulis (`suiviTangage`, `suiviRoulis`) et du champ de vision au galop (`TangagePorte`, `RoulisPorte`, `ChampPorte`).
- Les commandes ne s'écrivent plus à l'écran (`Consigne` et « [E] Descendre » retirés le 2026-10-28 : aucun texte d'aide).
- **Jauges en selle** (2026-10-28, demande de Benjamin, `UI/JaugesMonture`) : en selle (et hors mini-jeu), **en bas à droite** de l'écran, une jauge ronde par besoin
  (`Cheval.Jauges()` : soif, faim, santé, propreté, les mêmes que le panneau « État » de la roue) : l'image blanche dans un disque sombre, un anneau blanc qui se
  remplit selon le %, orange sous `seuilBienNourri`, rouge ≤ 20 ; aucun texte. `Hauteur` 76 depuis le bas, `Marge` 24 du bord droit (placées quand
  la ligne des commandes existait encore : on peut les descendre) ; taille, écart, position : constantes en haut de `JaugesMonture`. Affichées par `Interaction` → `InterfaceJeu.AfficherMonture`, cachées en descendant (et par [F1]).
- **Sauvage** : `BeteSauvage` le mène ; `Vitesse`/`VitesseLacet` viennent alors d'elle (l'animation galope) ;
  maîtrisé → il se laisse monter, rien ne reste au bout de la corde. Devenu sauvage en Play : le cavalier est posé à
  terre.
- Détails : `corps.minMoveDistance = 0` (sinon, à haut FPS, il ne partirait jamais au pas) ; `PoserAuSol()` au
  lancement (le sable de la carrière dépasse de 5 cm).

## AnimationCheval — le mouvement, calculé

- Pas d'animation faite à la main. Une `Foulee` par allure (longueur, balancement des jambes, pli des genoux, rebond
  du dos, bascule, hochement de tête) ; les allures se mélangent selon la vitesse.
- Décalage des jambes : pas en 4 temps, trot en diagonales, galop en 3 temps.
- Penché dans les virages (inclinaison physique × `penchementVirage`, max `roulisMax`), suit la pente (raycasts
  avant/arrière), se cabre en montant et plonge en descendant pendant un saut, jambes repliées en l'air, tassement à
  l'atterrissage.
- Poussière des sabots si le sol touché a un `SolPoussiereux` (sa couleur et sa quantité), plus forte au galop et à
  l'atterrissage.
- Donne `Tangage` et `Roulis` au cavalier. Appelée par `Cheval.LateUpdate` (`Animer(dt)`), pas par elle-même.

## Modèle animé du cheval (Quarter Horse, fait sous Blender, 2026-10-25)

Le modèle est un prefab à part, `Prefabs/Chevaux/ChevalModele`, qu'on peut poser dans une scène pour le voir. Il est mis dans le prefab `Cheval` (cubes) par la migration « Ranch > Migrations > Cheval : mettre le modèle animé dans le prefab » (`Editor/Migrations/AjoutModeleAnimeCheval.cs`, à lancer à la main ; relançable ; copie du prefab d'avant dans `Sauvegardes/Cheval-avant-modele-anime.prefab`) : voir « Branchement sur `Cheval` » plus bas.

- **Dossier** `Assets/Ranch/Modeles/Cheval/` : `Cheval.fbx` (corps, crinière, queue, 2 globes d'œil, squelette `Squelette` de 42 os, 13 clips à 30 i/s, 6,6 Mo), `Cheval_Iris.png` (texture de l'iris), `Cheval.controller`. Matériaux dans `Genere/Materiaux` : `ChevalPelage`, `ChevalCrins` (shader `Ranch/CouleurSommets`, dans `Shaders/`), `ChevalOeil` (URP Lit). Script : `Scripts/Chevaux/RegardCheval`. Migration : « Ranch > Migrations > Cheval : importer le modèle animé (Quarter Horse) » (`Editor/Migrations/AjoutModeleCheval.cs`, relançable, lancée seule si le prefab manque ; ne remplace jamais un matériau, le contrôleur ou le prefab existants : pour les refaire, les supprimer puis la relancer).
- **Le modèle** : 2 847 triangles (corps), 1 892 (crinière), 1 350 (queue), 260 par œil, + pelage (voir plus bas). **Pas d'UV** sur le corps, la crinière ni la queue : la couleur est dans les SOMMETS (chaque facette a sa couleur, dégradés aux chaussettes), lue par `Ranch/CouleurSommets` (URP : ombres reçues et projetées, lumières supplémentaires, brume ; `_Cull` à Off pour les crins, des rubans). Il mesure 0,57 m au garrot dans Blender : le prefab le met à l'échelle ×2,8 (nœud « Modele » : un dos à ~1,6 m, comme le cheval en cubes). Face à +Z. Crinière et queue ne projettent pas d'ombre. Boîtes englobantes élargies de 45 cm (cabrage, saut).
- **Squelette** : les 48 os du pack acheté « Western Horse » moins rênes, sangle et paupières (sans maillage), plus `eye_L` / `eye_R` (l'axe de l'os = la direction du regard). Hiérarchie : `root` > `pelvis` > `spine_1..4` > `neck_1`, `neck_2`, `head` (> `jaw`, oreilles, yeux) ; épaules `f_leg_1_L/R` sous `spine_4` ; pattes `f_leg_1..5` / `b_leg_1..5` ; queue `tail_1..6`. Rig Generic, Avatar créé depuis le modèle, pas d'optimisation des os (le regard les tourne).
- **Clips** (nom Unity « Squelette|<nom> ») : en boucle `idle_main` et `idle_eating` (12 s), `idle_look_left/right` (3,3 s), `walk`, `walk_back`, `turn_left`, `turn_right` (1,33 s), `trot` (0,7 s), `canter` (0,57 s), `gallop` (0,5 s) ; en un coup `rear` (2,9 s) et `jump_full` (1,1 s). **Chaque clip en boucle contient son image de fermeture** (la dernière image = la première) : ne PAS la retirer sous Unity ; écart mesuré à la jointure : 0,00 mm. Les sabots restent à moins de 2 cm sous le sol de la marche au galop (le saut descend de 3 cm).
- **`Cheval.controller`** (créé une fois) : paramètres `Vitesse` (m/s au sol), `Tourne` (-1 gauche, +1 droite, sur place), `Mange`, `Recule` (bool), `Cabre`, `Saute`, `RegardeGauche`, `RegardeDroite` (trigger). États : Repos (défaut), Marche (> 0,3), Trot (> 3), Canter (> 6), Galop (> 8), avec une marge de retour de 0,4 ; Manger, Recul, TourneGauche/Droite (immobile), Cabrage, Saut (retombe sur l'allure de la vitesse du moment), RegardGauche/Droite. Fondus de 0,2 s. **Galop direct** : le paramètre `Galop` (bool, `Cheval.GalopDemande`, [Maj] tenu) fait passer directement de Marche, Trot ou Canter à Galop (fondu 0,6 s : la marche se mélange au galop pendant le départ), sans suivre la vitesse ; tant qu'il est vrai, le galop ne retombe pas sur le canter (migration « Cheval : régler le contrôleur (galop direct, départ du saut) » pour un contrôleur déjà créé). Il est piloté par `ChevalAnimation` (plus bas).
- **Regard** : `RegardCheval` (sur la racine du prefab) tourne `eye_L` / `eye_R` vers `cible` (vide = devant), après l'Animator (LateUpdate), jusqu'à `limite` = 18° de leur direction de repos (vers l'extérieur, un peu devant et en bas : un cheval a les yeux sur les côtés, il ne peut pas loucher vers une cible loin devant). Direction de repos vérifiée en Unity : 0,0° d'écart avec la forme du globe ; la rotation vers une cible a été vérifiée (elle s'arrête à la limite). Pas de paupières (essayées sous Blender, retirées : mal faites) : le cheval ne cligne pas. La bouche est fermée dans le maillage : `jaw` ne fait que mâcher (0 à 10° quand il broute).
- **Broutage** (`idle_eating`) : pattes avant droites, cou en arc, museau à ~4 cm du sol dans Blender (×2,8 dans Unity). Le cou et la tête du modèle sont allongés (35 % et 20 %) par rapport au premier modèle pour que ce soit possible.
- **Exporter de nouveau** : dans Blender, enregistrer une copie de la scène (`QuarterHorse1_...`), puis `blender -b <copie>.blend --python Scripts/export_unity.py` (dossier `D:\Blender\Projects\MyRanch\Animals\Horses\`) : écrit `Horses/exports/` et copie `Cheval.fbx` + `Cheval_Iris.png` dans `Modeles/Cheval/` SANS toucher aux `.meta` : les réglages d'import (boucles, matériaux) restent. Ne pas renommer les clips (leur identifiant dépend de leur nom). Pour retoucher le cheval dans Blender : `Scripts/rig_pack.py` (son en-tête donne l'ordre de montage).
- **Branchement sur `Cheval`** (migration ci-dessus) : « ModeleAnime » (instance de `ChevalModele`) est posé sous la racine du prefab `Cheval` ; les cubes ne sont pas détruits, leurs `MeshRenderer` sont désactivés (le nœud « Modele » reste actif : `AnimationCheval` continue de le faire bouger, c'est de là que vient le tangage et le roulis du cavalier). Un nœud « DosSelle » est posé sur l'os `spine_2` à la hauteur du dos (champ `dosSelle` de `Cheval`, `positionSelle` mis à zéro) : la selle suit le vrai dos ; les yeux du cavalier (`yeuxCavalier`) sont déplacés sur le même os, à 0,88 m au-dessus de la selle. Pour revenir en arrière : supprimer « ModeleAnime », réactiver les rendus des cubes, remettre `dosSelle` vide et `positionSelle` à (0 ; 0,37 ; -0,1), ou restaurer la copie de `Sauvegardes/`.
- **`ChevalAnimation`** (racine du prefab `Cheval`, comme `PouleAnimation` pour la poule) envoie à l'Animator : `Vitesse` (vitesse au sol lissée), `Recule` (vitesse < -0,3), `Tourne` (`VitesseLacet` / 50 °/s, lissé), `Mange` (`Cheval.EnTrainDeManger` : à son râtelier ou son bac, et immobile ; il boit avec le même clip), `Saute` (quitte le sol en montant à plus de 1,5 m/s), `Cabre` (`Cabrage` passe 0,5). La vitesse envoyée au contrôleur est ramenée à celle des clips (`vitessesDesAllures` : pas du prefab `Cheval` -> 1,8 m/s, trot -> 4, galop -> 9, mélangée entre les deux ; les allures du prefab sont réglées à part : à 4 m/s, le pas faisait jouer le trot). Vitesse de lecture = cette vitesse / vitesse de l'allure de l'animation (marche 1,15, trot 2,7, canter ~5, galop ~9,5 m/s : vitesse du sabot posé dans le clip, mesurée sous Blender ×2,8 le 2026-10-25 ; bornes 0,6 à 1,6) : à régler à l'œil sur le prefab si les sabots glissent. Regard : monté, devant lui ; sinon il suit des yeux la tête du joueur à moins de 9 m (`RegardCheval.Viser`). **Saut** : le clip `jump_full` démarre accroupi (les postérieurs ne poussent qu'à 0,47 s de ses 1,1 s) alors que le cheval quitte le sol tout de suite ; le contrôleur y entre à 0,39 s (offset de la transition, fondu 0,08 s) et `ChevalAnimation` règle la vitesse de lecture pour que les sabots retouchent le sol au moment où le cheval retombe (temps en l'air = 2 v / g ; avec `hauteurSaut` 1,3 et g 20 : 0,72 s). Deux vitesses de lecture : jusqu'à `partContactAvant` (85 %) du temps en l'air, puis jusqu'à l'atterrissage : les antérieurs ne se mettent en position de contact (clip 0,70 s) qu'une fois le cheval près du sol, les postérieurs retouchent à 0,93 s. Pas d'animation pour la glisse d'arrêt, la ruade, la tension, le refus : le cheval continue son allure.
- **Crinière qui réagit (2026-10-27, testé au banc : `ChevalCriniere`)** : la crinière a 18 petites chaînes d'os, **4 os par chaîne depuis le 2026-10-27 au soir** (`Crins_<G|D>_01..08_1.._4`, `Toupet_<G|D>_1.._4` ; avant 2 : une mèche ne se pliait qu'en son milieu et restait une lame raide, Benjamin : « les mèches ne tombent pas » ; `os_criniere.py` `OS_PAR_CHAINE`, points de sauvegarde `point138_avant_criniere_4_os` / `point139_criniere_4_os`, FBX réexporté ; `RessortsCrins` lit des chaînes de toute longueur ; mesuré au repos sur le cheval de BacASable : dernier os à 65° sous l'horizontale contre 37° dans Blender, la crinière retombe le long de l'encolure ; au galop/freinage jusqu'à 50-55 cm de la forme de Blender ; dans le corps ≤ 6,2 cm, comme l'animation seule ; calcul ~1,9 ms par image dans l'éditeur, à optimiser ; **à l'arrêt, les mèches bougent** (Benjamin : « trop toutes seules ») : banc `ChevalCriniereRepos` : cheval vraiment figé, pointes < 1,5 cm/s (la physique ne tremble pas d'elle-même) ; animation de repos en marche, sur un cycle de 12 s, le cou bouge à ~4 cm/s et les pointes à 8-12 cm/s (×2-3) ; essais sans effet net ou pires : tolérance de contact, suivi du mouvement de la racine, freinage de l'air plus fort (0 : 7,8 ; 0,15 : 11,5 ; 0,3 : 10,8 cm/s) ; ajouté : adhérence au contact (`adherence`), repoussée du milieu d'os d'une seule fois l'enfoncement ; reste à décider avec Benjamin : calmer l'animation de repos ou raidir les mèches à l'arrêt) ; historique : 18 chaînes de 2 os (`Crins_<G|D>_01..08_1/_2` le long de l'encolure, `Toupet_<G|D>_1/_2`), enfants de `neck_1`, `neck_2`, `head` ou `spine_3`, sans courbe dans les clips (Blender : `Horses/Scripts/os_criniere.py`, relançable ; point de sauvegarde avant : `QuarterHorse1_point137_avant_os_criniere.blend`). `RessortsCrins` (racine de `ChevalModele`, posé par la migration « Cheval : physique de la crinière », `Editor/Migrations/PhysiqueCriniereCheval.cs`) les fait balancer après l'Animator : bout de chaque os = une masse (Verlet, sous-pas de 1/60 s) comme des cheveux (Benjamin : « elles ont un poids, une collision ») : rappel faible vers la pose de repos (`raideur` 0,05, `raideurToupet` 0,1), freinage de l'air (`amortissement` 0,15), vrai poids (`gravite` 0,5), traîne au galop (0,04), grand débattement (`angleMax` 70°, toupet 30°) ; c'est la COLLISION qui les tient : jamais plus près de l'axe du cou que la vraie pose de repos de l'image (`marge` 0), et contre le cou la mèche s'arrête (choc absorbé : la repousser sans lui retirer sa vitesse lui rendait de l'énergie, la crinière s'agitait de 36 à 70 cm au repos). Historique : trop forte et traversait le corps (35°, marge 12 %), puis trop rigide (15°, raideur 0,3) ; la migration remplace ces anciens réglages s'ils n'ont pas été changés à la main ; les masses suivent le déplacement du cheval à chaque image (sinon, à haute fréquence d'image, elles sautaient en arrière au galop) ; repart de la pose après une téléportation (> 2 m en une image). Mesures du banc (réglages « cheveux ») : au repos la crinière pend de 3 à 4 cm sous son poids, départ au pas 15 cm, galop jusqu'à 31 cm, oscille encore doucement après l'arrêt (7 cm à 4 s) ; mèches de l'encolure jamais plus près du cou qu'au repos (marge ≥ 0,95). Plus souple : baisser `raideur` / `amortissement` ; plus de mouvement : monter `angleMax` / `traine`. **Collision avec la vraie peau (2026-10-27, banc : `ChevalCriniere`, `ChevalCriniereSansPhysique`)** : `PeauCorps` (corps posé à l'image, triangles proches, distance signée) ; chaque os teste la **pointe réelle** de sa mèche (le maillage dépasse le bout de l'os : `portee`, mesurée à la pose de repos, jusqu'à 1,6 longueur d'os) et son milieu contre la peau, à `epaisseur` (5 cm) ou moins si la pose de repos est déjà plus près ; l'axe du cou reste en plus (sans lui, les mèches passaient par-dessus la crête et leur maillage traversait le cou) ; `frottement` 0,6 au contact ; `pliMax` 40° : une mèche ne se replie pas à sa jointure (pliée à 113° au galop, son maillage coupait dans le garrot). Mesuré au galop franc (6,7 m/s, arène d'essai) : avant, jusqu'à 10 cm (≈600 sommets) dans le garrot ; après, la crinière ≤ 2,8 cm, le toupet ≤ 5 cm, moins que l'animation seule sans physique (5,9 cm). Toupet : `angleMaxToupet` 20° conseillé (30° : 8,9 cm dans le front). Piège corrigé : une pointe déjà au contact de la peau au repos (distance ≤ 0) coupait toute la collision de sa mèche. Calcul : ~1,7 ms par image dans l'éditeur (à optimiser). Le prefab `ChevalModele` était resté aux réglages « trop raides » (raideur 0,3, gravité 0,15, angleMax 15°, toupet 10°) : en jeu la crinière ne bougeait presque pas. Passé aux réglages « cheveux » le 2026-10-27 à la demande de Benjamin (raideur 0,02, toupet 0,1, amortissement 0,15, gravité 1, traîne 0,04, angleMax 70°, toupet 20°) ; `ChevalCriniere` passe avec ces valeurs du prefab. **Les mèches pendent** (Benjamin : « rigides, pas de gravité ») : mesuré au repos, la pointe ne descendait que de 0,4 cm sous la forme de Blender (2e os à 47° sous l'horizontale, Blender 45°), le rappel battant la gravité et l'ancienne règle « jamais plus près de l'axe du cou qu'au repos » les empêchant de retomber contre l'encolure. Maintenant : le rappel tient la racine, le 2e os n'en garde que `raideurPointe` (0,1) ; règle de côté (une mèche reste de son côté de la crête, à 1 cm) au lieu de l'axe ; épaisseur 3 cm ; le toupet garde son rappel et la moitié du poids (sinon il rentre dans le front) → au repos, pointe 4,1 cm plus bas, 63° sous l'horizontale, couchée contre l'encolure (image vue du cavalier) ; au galop jusqu'à 31-34 cm de la forme de Blender ; dans le corps au plus 3,3 cm (crinière) et 5,1 cm (toupet, au freinage).
- **Crinière tombante (Blender, 2026-10-28, pas encore exportée)** : variante `Criniere_Tombante` dans `QuarterHorse1.blend` (`criniere_generateur.py` : `construire_criniere_tombante`, `accrocher_au_corps`, `sortir_de_la_peau`) : 52 mèches qui tombent des deux côtés depuis la sortie des oreilles, nuque et toupet copiés de la crinière d'origine (`nuque_de_source`, validé par Benjamin). Ses os : `os_criniere.py` `construire_tombante()`, **une chaîne par mèche** (Benjamin : « toutes les mèches riguées » ; avant, 18 chaînes de 4-5 mèches qui bougeaient en paquets) : 80 chaînes, 264 os (`Crins_<G|D>_01..34_1.._4` pour les 52 tombantes, `_1.._2` pour les 16 de nuque ; `Toupet_<G|D>_01..06_1.._2`), noms lus tels quels par RessortsCrins ; les os suivent la courbe de leur mèche ; vérifié : chaque pointe portée à 100 % par sa chaîne, tourner une chaîne ne bouge qu'une mèche (point de sauvegarde avant : `point146_avant_rig_par_meche`). À mesurer dans Unity : le coût de RessortsCrins avec 3,7 fois plus d'os (≈1,7 ms avec 72) ; **depuis le 2026-10-28 (après essai en jeu)** les 16 mèches de nuque n'ont plus de chaîne (`construire_tombante(nuque_physique=False)` : avec la physique, ces mèches plates basculaient sur le côté et restaient dressées derrière les oreilles, même à l'arrêt) : 64 chaînes, 232 os ; et la bande de crête part de -0,395 comme celle d'origine (`y_bande_nuque`, sinon une « séparation » nue au milieu quand la nuque bougeait) ; point de sauvegarde avant : `point147_avant_nuque_sans_physique` ; exporté (2026-10-28) : banc `ChevalCriniere` dans le corps 0 au repos, ≤ 5,7 cm au galop/freinage (seuil passé ; 7,0 avant), revenue au calme à 0, calcul 4,0 ms (seul échec restant) ; ce sont maintenant les os du squelette. La crinière d'origine (`Criniere`) a été supprimée du fichier à la demande de Benjamin ; elle reste dans le point de sauvegarde `point145_avant_rig_tombante` (le générateur en a besoin pour recopier toupet et nuque). Mesuré dans Blender sur l'animation de repos : ≤ 7,7 mm dans le cou (2 mm sans les chaînes) au moment où la tête descend. **Exportée le 2026-10-28** à la demande de Benjamin (`export_unity.py` : `Criniere_Tombante` sort sous le nom `Criniere`). Banc `ChevalCriniere` juste après : calcul 6,4 ms par image (médiane, éditeur ; 1,7 avec 72 os) → prochain chantier, LOD de la physique (physique coupée loin / hors écran, voulu par Benjamin) ; dans le corps au plus 7,0 cm au freinage (seuil 6,5 ; 6,2 avant) ; au galop une mèche se plie jusqu'à 168° (`pli_max_galop`) ; au repos elle ne pend que de 0,04 cm sous la forme de Blender (elle est déjà modelée tombante), 54° sous l'horizontale.
- **Coût de la crinière (2026-10-28, Benjamin : « ça rame trop »)** : `RessortsCrins`, rubrique « Coût » : **LOD de la physique**, `distancePhysique` (12 m) : au-delà de la caméra principale, ou crinière hors de l'écran, les os reprennent la forme de Blender et plus rien n'est calculé (0 ms ; banc `ChevalCriniereLod`) ; la reprise ne refait que la pose (la préparation des voisins de peau n'est faite qu'une fois). `sousPasMax` (2, avant 6) : un jeu qui ralentit ne fait plus rattraper la physique (avant, plus lent → plus de sous-pas → plus lent). Calcul de la pose sans relire les Transform (une écriture des rotations par image), 16 triangles proches au lieu de 32, 2 passes de collision au lieu de 3 : de 6,4 à ~4,1-4,5 ms près du cheval (éditeur en Release), mêmes mesures de collision (7,0 cm au freinage). Mesuré par parties : simulation ~3 ms, préparation 0,7, peau du corps 0,45. Pistes si c'est encore trop : Jobs + Burst (paquet à ajouter, pas installé), ou moins d'os par mèche dans Blender.
- **Pelage non brossé et LOD (2026-10-27)** : le FBX contient `Pelage` (mèches low poly, 6 891 triangles) et `Pelage_LOD1` (3 756), même squelette, matériau `Cheval_Pelage` (-> `ChevalPelage`), UV `PoilInfo` (u = zone de `Pelage` : 0 encolure, 1 dos, 2 flancs, 3 croupe ; v = nuance de la mèche). La migration « Cheval : pelage non brossé (rendu et LOD) » (`Editor/Migrations/LodPelageCheval.cs`) pose un `LODGroup` sur `ChevalModele` : pelage complet au-dessus de 35 % de l'écran, allégé jusqu'à 15 %, puis sans pelage (sous 1 % : rien). **Rendu non brossé / brossé (testé au banc : `ChevalPelage`)** : les nuances de roux des MÈCHES sont cuites dans leurs couleurs de sommets à l'export (Cycles) ; celles du CORPS sont cuites en « teinte » dans ses UV (UV0 = teinte r, g ; UV1 = teinte b, zone 0..3), les mèches ont UV0 = (tirage 0..1, 0), UV1 = (1, 10 + zone). Le shader `Ranch/CouleurSommets` (option `_AvecTeinte`, jamais sur le matériau : posée par `PelageModele`) mélange le corps de sa robe de base vers la teinte selon le désordre de sa zone (`_DesordreZones`) et ne dessine une mèche que si son tirage est sous ce désordre (elle disparaît, mèche par mèche, au brossage ; ombre et profondeur aussi). `PelageModele` (racine de `ChevalModele`, posé par la migration « Cheval : pelage non brossé (rendu et LOD) ») lit `Pelage.Zone(...)` (0 brossé, 1 feutré) dans les parents et le donne au corps et aux mèches par MaterialPropertyBlock (seulement quand ça change) ; modèle posé seul : `desordreSeul`. Crins et autres matériaux du shader : inchangés. **Piège (2026-10-27)** : les mèches étaient créées à l'envers (normale vers l'intérieur) : invisibles dans Unity (le shader ne dessine que le devant des faces), alors que Blender les montrait (aperçu double face) ; corrigé dans le .blend et dans `pelage_nonbrosse.py` ; vérifié au banc par `ChevalPelageVisible` (même vue avec / sans mèches, mèches seules, pose de repos). Tant que la migration n'est pas passée (pas de LODGroup), `Pelage` et `Pelage_LOD1` sont dessinés tous les deux. Méthode : `D:\Blender\Projects\MyRanch\Animals\Horses\Pieces\Poils_Emmeles\METHODE.md`. **Mèches à l'envers, encore (2026-10-28, banc : `ChevalPelageScene`)** : la correction du 27 n'avait jamais été enregistrée dans `QuarterHorse1.blend` (seul l'export de ce moment-là en profitait) ; le réexport du 27 au soir pour la crinière les a ramenées à l'envers (0 face sur 985 tournée vers l'extérieur dans Unity : pelage invisible). Retournées dans le .blend (`Pelage_NonBrosse` et `_LOD1`, point de sauvegarde `point140_avant_meches_retournees`) et enregistré ; **Backface Culling coché sur `Cheval_facettes_pelage` et `Cheval_facettes`** : Blender montre maintenant ce que montre Unity (une face à l'envers y disparaît aussi). `ChevalPelageScene` vérifie le sens des faces des mèches des chevaux de la scène. **`Pelage` pose `PelageModele` au démarrage s'il manque** (la migration n'avait jamais abouti : sans lui, la robe non brossée restait unie, Benjamin : « pas la robe avec les taches »). **Brossage (2026-10-27, banc : `ChevalBrossage`)** : `Cheval.fbx` est importé **lisible** (Read/Write, `isReadable`, aussi posé par la migration d'import) : `MechesPelage` retrouve chaque mèche du maillage (5 points, 3 triangles : racine, normale, longueur, tirage, zone ; une fois pour tous les chevaux) ; `PelageModele` prend une copie du maillage des mèches et du corps par cheval, couche les mèches sous la brosse (raccourcies et enfoncées sous la peau), efface les nuances non brossées du corps sous elle (alpha des couleurs de sommets, lu par le shader), fait monter un peu de poussière (particules URP transparentes, très légères), donne au shader le désordre affiché (figé pendant qu'on brosse une partie), trouve la peau sous la brosse (rayon contre le corps posé à l'image) et compte l'avancement d'une partie sur les mèches vues de l'œil du joueur. Les mèches couchées se relèvent quand la zone s'emmêle de nouveau de `repousse` (0,15). Seul le LOD0 se couche (en brossant, la caméra est près). Détail du mini-jeu : `Lavage.md` § 4 bis.
- **Exporter (rappel 2026-10-27)** : la scène Blender est à 24 i/s ; les clips sont à 30 : lancer l'export avec `--python-expr "import bpy; bpy.context.scene.render.fps=30"` avant `--python export_unity.py` (sinon le script s'arrête).
- **Morphologies (2026-11-02)** : chaque cheval pourra évoluer entre trois morphos (planche de Benjamin : Athlétique, Équilibré, Robuste). Le maillage de base = Équilibré ; « Athletique » et « Robuste » sont des **shape keys** dans Blender (`Horses/Scripts/morpho_shapekeys.py` : réglages par os en tête, `follow()` + `push_out()` les donnent à la crinière, la queue et aux deux pelages, sans sommet sous la peau). Exportées dans `Cheval.fbx` comme **blend shapes** sur `Corps`, `Criniere`, `Queue`, `Pelage`, `Pelage_LOD1` (import : `importBlendShapes` 1, aussi dans `AjoutModeleCheval` et `ImportPiecesCheval`). Exporter avec les curseurs à 0 (sinon la base devient la morpho). **`MorphologieCheval`** (à poser sur un cheval) : deux curseurs `athletique` / `robuste` (0..1), le même poids sur tous ses maillages, **à chaque image dans `LateUpdate`** : 9 des 13 clips du FBX animent les deux blend shapes à 0 (courbes exportées par Blender), l'Animator écrasait les poids posés au Start (mesuré, banc `ChevalMorphologies`) ; bouger un curseur en jeu change le cheval tout de suite. Piste plus propre : retirer ces courbes à l'export ou à l'import des clips. **Essai** : migration « Chevaux : trois morphologies à essayer (bac à sable) » (`AjoutChevauxMorphologies.cs`, scène ouverte, non enregistrée) : « Cheval sans spécialisation », « Cheval Athlétique », « Cheval Équilibré » (Particulier : `StatsCheval.versParticulier` 1), « Cheval Robuste » côte à côte dans la carrière (entre les obstacles, au nord du cheval de la carrière), **élevés** (`EducationCheval` : Obéissance, Mener et Saut à 100 %, posé aussi sur ceux déjà là en relançant) pour être montés tout de suite ; la selle : « Debogage > Selle » en Play. `PeauCorps` (collision de la crinière) suit les poids des blend shapes (recalcul seulement quand ils changent). **Pas branché** sur les stats ni l'entraînement : reste à décider avec Benjamin le lien aux stats (Endurance, Vitesse, Physique) et le passage (progressif ou par paliers). Pas encore : `PeauAnimee` (mini-jeux) et `MechesPelage` (brosse) lisent la peau sans les morphos ; équipements (licol, couverture, selle) sans morphos.
- **Perdu en attendant** : la saleté (coques de boue) et le pelage (plaques de poils) étaient posés sur les cubes ; `Salissure` et `Pelage` n'en créent plus sur un cube caché. La boue ne se voit donc plus, et le lavage se joue sans rien voir partir (les cases et les jauges marchent). À refaire sur le maillage (il faut des UV au corps). Le pelage, lui, est revenu sur le maillage : mèches non brossées (plus haut) qui se couchent sous la brosse.
- **Licence** : les animations et le squelette viennent du pack « Western Horse » acheté ; aucun fichier de licence dans son dossier (`C:\Documents\Unity\Projects\DontTouchMyRanch\Assets3D\Animals\Animations\Horse\Western Horse`) : à vérifier sur la page de la boutique avant de publier le jeu.
- **À faire ensuite** : retirer `AnimationCheval` quand on aura son tangage/roulis autrement (il anime des cubes cachés) ; saleté et pelage sur le maillage ; animations de glisse d'arrêt, ruade, refus ; caler la vitesse de lecture ; vérifier la selle sur le dos (hauteur, largeur : elle a été dessinée pour le cheval en cubes). Le CharacterController du prefab `Cheval` reste.

## Bruit des sabots (2026-10-26, testé au banc, pas encore de sons : Benjamin les ajoute)

**État après l'audit du 2026-10-26 (à lire d'abord ; les paragraphes suivants racontent le chemin)** :
- Une seule source à régler par sabot : « Son sabot … » sous l'os de chaque sabot (prefab `Cheval`, `SabotsCheval.sourcesSabots`). Elle ne joue que les
  COUPS. Les morceaux de foulée passent par une COPIE faite en jeu (mêmes réglages) : ils ne se coupent plus et ne changent plus la hauteur l'un de
  l'autre. Les « Son foulée » (milieu du cheval) sont retirés (étape 10 de la migration) : la première foulée d'une allure part entière du sabot qui
  se pose, les suivantes sont découpées sur les sabots dans l'ordre des pattes à partir de celui qui l'a lancée.
- Tout changement d'état de l'animation (allure), arrêt, chute, éloignement : la foulée en cours est COUPÉE (avant : doublon galop -> pas, silence
  trot -> canter) et le suivi de la foulée repart de zéro.
- Point le plus bas de chaque sabot : minimum de ses hauteurs des 1,5 dernières secondes (avant : un minimum qui remontait de 5 cm/s, appuis perdus
  1 à 2 s au changement d'allure). Un même sabot ne se repose pas avant une demi-foulée (doublon à 0,23 s au début du trot).
- `SonsSabots` : une liste mixte joue ses foulées (ses coups ignorés) ; le fichier précédent (« dans l'ordre ») est gardé par cheval ; listes
  calculées une fois. Les réglages pattes avant / arrière s'appliquent aussi aux foulées.
- Débuts des coups d'une foulée calculés à l'`Awake` (plus d'à-coup au premier galop), pas gardés si le son n'est pas chargé, oubliés à chaque partie.
- Bancs, ensemble (5/5) : `ChevalSabots`, `ChevalSabotsFoulees`, `ChevalSabotsBalade` (aucun doublon, aucun trou entendu), `ChevalSabotsVolume`,
  `ChevalSabotsChute`. Les scénarios qui posent leur propre cheval sont à l'écart de l'arène commune (la balade et la chute y laissent le cheval de la
  scène et le joueur).

Le bruit des sabots selon le sol et l'allure. `SabotsCheval` (racine du prefab `Cheval`) ; sons dans `Assets/Ranch/Sons/Cheval/SonsSabots.asset`
(`SonsSabots`, ScriptableObject) ; sol lu par `SolSonore.Lire` (voir `Commun.md`). **Deux sortes de fichiers, reconnues à leur durée** (≤ 0,3 s,
`SonsSabots.DureeMaxCoup`) : un **coup** (un sabot : joué à chaque sabot qui se pose, depuis son os) ou une **foulée entière** (jouée une fois par foulée,
calée dessus). Historique (2026-10-26) : coups seuls, puis foulées seules (« un même son répété n'a aucun rythme »), puis les deux : Benjamin a mis deux
coups (`Grass1`, `Grass2` : 0,1 s, stéréo 24 bits, attaque à 1-3 ms), joués une seule fois par foulée en mode foulée (« rien ne va »).
- **Volume** : `volumeGeneral` (tous les sabots), puis par allure, par sol, avant/arrière (les `AudioSource` sont créées en jeu : rien à régler dessus).
- **Retard** (« le son est après que les pas se posent », 2026-10-26) : mesuré, l'appui est détecté 17 à 33 ms AVANT que le sabot touche le fond ; le
  retard venait de la sortie audio (tampon 1024 × 4 : jusqu'à 85 ms) -> `LatenceAudio` (voir `Systeme.md`) : 21 ms au plus.
- **Sons en place (2026-10-26)** : Benjamin a donné `Sons/Cheval/Grass1 1.wav` (« une loop » : en fait UNE foulée de galop sur herbe, 0,45 s,
  stéréo 24 bits, 4 coups à 0,005 / 0,100 / 0,200 / 0,289 s puis la suspension). Découpée hors d'Unity par Claude (script Python, sans toucher au
  fichier d'origine) dans `Sons/Cheval/Sabots/Herbe/` : `Herbe_Galop_Foulee1.wav` (la foulée, 0,445 s) et `Herbe_Coup1..4.wav` (ses coups, 0,08 à
  0,15 s) ; mono 16 bits, début calé sur le coup (-1 ms), crête -1 dBFS, fondu de fin 12-15 ms. Branchés par `Editor/Migrations/BrancherSonsHerbe.cs`
  dans les lignes Herbe ET Terre (la terre en attendant ses sons) : pas et trot = les 4 coups, galop = la foulée. Banc : coups dans l'ordre au pas et
  au trot ; au galop, une foulée par foulée, même sabot de tête, lancée toutes les 0,483 s, lue à 0,92. `Grass2.wav` et l'original restent sur le disque,
  non branchés. **Recette pour d'autres enregistrements** : même découpe (Claude : analyser l'enveloppe, repérer les coups, couper).
- **Ce qu'on entend vraiment** (2026-10-26, Benjamin : « avec ces réglages-là [Max Distance 15], je n'arrive pas à entendre le son », « fais les
  choses bien ») : les bancs ne comptaient que les coups lancés. `ChevalSabotsVolume` mesure la crête qui sort de l'oreille (`AudioListener.GetOutputData`)
  au pas et au galop, en selle et à pied à 2, 5, 10, 15 m, avec les sons et réglages de Benjamin. Avant : -18 / -17 / -23 / -29 dB puis COUPÉ net à
  15 m (le cheval n'était plus calculé au-delà de Max Distance, et « Logarithmic » ne s'éteint jamais : il cesse de baisser à Max). Corrigé :
  `SabotsCheval.Attenuation` refait en jeu la courbe de chaque source d'après SES Min / Max Distance (plein volume jusqu'à Min, Min / distance, extinction
  douce sur les derniers 40 % jusqu'à 0 à Max) ; Min Distance des sources 1 -> 2 m (migration v9, si encore 1). Après, avec les volumes d'allure de
  Benjamin (0,4) : -11 / -11 / -17 / -24 dB, -74 dB à 15 m (au galop : de la selle à 15 m, -12 / -11 / -18 / -24 / -74). Ni sourdine ni pause.
  Monter Volume Pas / Trot / Galop à 1 : +8 dB.
- **Foulée découpée sur les sabots** (`SabotsCheval.EnMorceaux`, 2026-10-26 ; Benjamin, au galop : « j'ai l'impression que le son est en 2D ») :
  une foulée entière jouée d'un seul point (« Son foulée », au milieu du cheval, sous le cavalier) sonnait centrée. Maintenant les coups du fichier sont
  repérés dans le son (enveloppe par 5 ms, montée au-dessus de 30 % du maximum ; calculé une fois par fichier, il faut `DecompressOnLoad` : réglé par
  `ImportSonsCheval`) et chaque morceau (de son coup au suivant) est joué depuis le sabot qui se pose à ce moment-là, dans l'ordre réel des pattes (leurs
  phases, à partir du sabot de tête), au rythme de l'enregistrement (`PlayScheduled`, `SetScheduledEndTime`). Les « Son foulée » ne servent plus que
  tant que l'ordre des sabots n'est pas connu (première foulée). Arrêt au milieu : les morceaux prévus sont coupés. Banc : 8/8 foulées découpées sur les
  4 sabots, calage inchangé (0,483 s).
- **Variations retirées** (« le son sonne bizarre en termes de variations ») : même hauteur avant / arrière (1), ±2 % de hauteur, 5 % de volume
  (migration v7-v8 sur `SonsSabots`, valeurs de départ seulement). Restent : la lecture d'une foulée à 0,92 (calage, `ecartVitesseMax`).
- **Avance du son** (`avanceSon` 0,05 s, sur `SabotsCheval`, réglable par Benjamin : « le son joue après le pas ») : un sabot qui descend est
  compté posé dès que le temps qu'il lui reste (hauteur au-dessus du seuil / vitesse de descente) passe sous `avanceSon` : le même décalage à toutes les
  allures. Mesuré (appui comparé à l'instant où l'os du sabot arrive à 1 cm de son point le plus bas) : avant -33 / -33 / -17 ms (pas, trot, galop) ;
  avec 0,05 s, -67 ms aux trois allures. Lu à chaque image : réglable en jeu (mode Play), à reporter dans le prefab ensuite.
- **Après une chute** (Benjamin : « je suis tombé, je suis remonté et les sons ne marchaient plus », 2026-10-26) : pendant le pantin physique, le
  point le plus bas des antérieurs descendait sous le sol ; relevé, il restait à 6-10 cm alors qu'ils ne descendent plus sous 15-17 cm en marchant :
  jamais « posés » (3 appuis en 4 s de marche au lieu de 13 ; il ne remonte que de 5 cm/s). Corrigé : pendant `Cheval.EnChute` (ou l'Animator coupé),
  rien n'est calculé et chaque sabot réapprend son point le plus bas ensuite ; et par sécurité, un sabot levé plus de 1 s (`LeveMax`) le réapprend.
  Banc `ChevalSabotsChute` (dérivé de `ChevalChute` : marche 4 s, chute contre la clôture, relevage, remontée, demi-tour, marche 4 s) : 12 coups avant,
  16 après.
- **Fusion des coups** (`fusionCoups` 0,075 s, sur `SabotsCheval`) : un coup moins de 75 ms après celui d'un autre sabot ne sonne pas (même temps).
  Benjamin : « ça fait un doublon dans l'audio ». Mesuré : au trot, les diagonales se posent à 0-17 ms d'écart ; au pas, 217-283 ms. Première version
  à 0,04 s, puis « il y a encore des doublons » : banc `ChevalSabotsBalade` (monté, vraies touches : marche, virages, galop, freinage, arrêt, demi-tour
  sur place, recul, trot) : au galop les deux postérieurs à 67 ms à chaque foulée, au pivot 50 ms, et dans le fondu galop -> pas un même sabot deux fois
  à 183 ms -> `fusionCoups` 0,075 et `intervalleMin` (un même sabot) 0,12 -> 0,2 s (migration v5, seulement sur les valeurs d'avant). Après : 0 doublon
  dans toute la balade ; galop à trois temps (150, 83, 250 ms) ; trot un temps toutes les 283-300 ms ; pas inchangé. Puis « ça bug au moment de la
  course, le son se double » : au galop, les paires (postérieurs 67 ms, antérieurs 83 ms) ne sont qu'à une image d'écart ; à 0,075 s, selon les
  images/s, la paire d'antérieurs passait ou non -> `fusionCoups` 0,11 s (migration v6) : chaque paire du galop fait un coup (deux temps : ~150 ms
  puis ~335 ms), aussi à 30 images/s (`ChevalSabotsBalade`, `Time.captureFramerate`). Le son fusionné part du sabot qui s'est posé le premier.
- **Coups** : antérieurs un peu plus aigus et légers (`hauteurAnterieurs` 1,04, `volumeAnterieurs` 0,85), postérieurs plus graves (`hauteurPosterieurs`
  0,94, `volumePosterieurs` 1), ± `variationHauteurImpacts` (6 %) ; une allure sans son prend les coups d'une autre allure (le rythme vient des sabots),
  jamais une foulée d'une autre allure. **Dans l'ordre** (`dansLOrdre`, coché : choix de Benjamin, « son 1, son 2, son 1, son 2 ») : chaque coup prend
  le fichier suivant de la liste ; décoché : au hasard (jamais le même deux fois de suite à partir de 3 fichiers). Le son est choisi après la fusion des
  coups (un coup fusionné ne fait pas avancer la liste : sinon, au trot, toujours Grass2). Banc : 1-2-1-2 au pas, au trot et au galop.
- **Où mettre les sons** : ouvrir `SonsSabots.asset` : une ligne par sol (Terre, Herbe, Sable, Cailloux, Bois, Beton, Boue, Eau, Neige), chacune avec
  `pas`, `trot`, `galop` (des FOULÉES ; le canter sonne comme le galop), `impacts` (facultatif : des coups isolés) et un `volume`. Plusieurs fichiers par
  liste : un tiré au hasard à chaque foulée (jamais le même deux fois de suite), volume × 0,85 à 1 (`variationVolume`), fois celui de l'allure (`volumePas`
  0,45, `volumeTrot` 0,7, `volumeGalop` 1, `volumeImpacts` 0,8). Une allure sans foulée prend celle du même sol en Terre (jamais une autre allure : le
  rythme serait faux) ; sinon des impacts ; rien : muet. Dossiers de rangement `Sons/Cheval/Sabots/<Sol>/` (seul le fichier `SonsSabots` est lu).
- **Le fichier d'une foulée** : une foulée complète découpée dans un enregistrement, commençant au premier coup sans silence avant (au galop : le premier
  coup APRÈS la suspension), mono. Durées des foulées du cheval aux allures du prefab (mesurées) : pas 0,96 s, trot 0,60 s, galop 0,48 s ; un fichier
  plus long ou plus court est lu plus vite ou plus lentement, au plus ± `ecartVitesseMax` (15 %) ; au-delà, il déborde (fondu) ou laisse un blanc.
- **Foulée** : une foulée sonore part quand le SABOT DE TÊTE se pose : celui qui suit le plus long silence de la foulée, appris en jouant (phase de chaque
  appui dans le clip ; un autre n'est pris que si son silence est plus long de 5 % de foulée). Avant de le connaître : au premier appui quand rien ne
  joue. Vitesse de lecture = durée du fichier / durée de la foulée de l'animation (le temps normalisé de l'état avance de 1 par foulée, lissé). Deux
  `AudioSource` (« Foulée 1/2 », 0,6 m au-dessus de la racine) en alternance : celle qui déborde s'éteint en `fondu` (0,08 s) ; la foulée en cours
  s'éteint aussi quand plus aucun sabot ne se pose depuis 0,6 foulée + 0,1 s (arrêt) ou que l'état n'est plus une allure.
- **Impacts** (coups isolés, depuis l'os du sabot, hauteur ± 6 %) : hors des allures (saut, cabrage, repos, manger), ou sans foulée pour ce sol ni la terre.
- **Contact des sabots** : après l'animation, un rayon vers le bas sous l'os de chaque sabot (`f_leg_5_L/R`, `b_leg_5_L/R`) donne sa hauteur au-dessus du sol (ses propres
  colliders et les CharacterController ignorés). Comparée à son point le plus bas (qui remonte de 5 cm/s : pentes) : posé sous `seuilPose` (4 cm), levé
  au-dessus de `seuilLeve` (12 cm) ; un appui compte au passage levé -> posé, pas plus d'une fois par `intervalleMin` (0,12 s). Marche pour tous les clips
  (saut, cabrage, recul) sans repère dans les animations. Mesuré (`ChevalSabots`) : levée au pas 16 à 21 cm, au trot 36 à 47, au galop 52 à 69 ; en fin
  d'appui le sabot bascule sur la pince et son os remonte de 9 cm (à 9 cm de seuil, l'arrière gauche sonnait deux fois au trot : 10 appuis pour 6,7 foulées).
- **Allure** : l'état du contrôleur (Marche, Recul, TourneGauche/Droite -> pas ; Trot ; Canter, Galop -> galop) ; les autres états n'ont pas de foulée.
- **Sources** : 3D, sur l'os de chaque sabot (les coups), atténuation logarithmique (1 / distance) au-delà de `distanceMin` 1 m, jusqu'à
  `distanceMax` 40 m, sans Doppler. Avant (« faudrait la mettre au niveau des pattes », 2026-10-26) : linéaire, plein volume sous 3 m : les quatre
  sabots sonnaient pareil de près (en selle : même volume, pan ±0,08 : un seul bruit au milieu). Mesuré après (`ChevalSabots`) : en selle, volumes
  0,41 à 0,45 selon le sabot, pan ±0,08 (les sabots sont presque à la verticale du cavalier) ; à pied à 2 m sur sa gauche, face au cheval :
  antérieurs à gauche (pan -0,32), postérieurs à droite (+0,27), côté proche 0,42 contre 0,37 en face. Le son est plus faible qu'avant de près
  (moitié à 2 m) : `volumeGeneral` pour compenser.
- **Import des sons** (`Editor/Outils/ImportSonsCheval.cs`, tout NOUVEAU fichier de `Sons/Cheval/` ; un réglage changé ensuite à la main est gardé) :
  mono, préchargé, décompressé au chargement.
  Grass1/Grass2 étaient en stéréo : sur une source 3D, Unity garde l'image stéréo du fichier et le coup semblait venir de partout (« vrai problème
  d'espace du son »). Réimportés une fois ; « Ranch > Outils > Sons du cheval : réimporter en mono ». Banc : vérifie que les sons joués sont mono.
- **Où sont les sources** (demande de Benjamin : les voir et les régler, 2026-10-26) : dans le prefab `Cheval`, « Son sabot avant gauche / avant droit /
  arrière gauche / arrière droit » (enfants des os `f_leg_5_L`, `f_leg_5_R`, `b_leg_5_L`, `b_leg_5_R`, à leur origine) et « Son foulée 1 / 2 » (sous la
  racine, à 0,6 m), reliées à `SabotsCheval` (`sourcesSabots`, `sourcesFoulees`). Leurs réglages (spatialisation, courbe, volume) sont gardés : le
  script ne change que la hauteur (et, pour les foulées, le volume × celui de la source). Pas dans `SonsSabots` : un fichier du projet ne peut pas viser
  les objets d'un prefab. Vides : créées en jeu (comme avant). Posées par la migration (version 4), seulement celles qui manquent. Au-delà de `distanceMax` de l'AudioListener actif,
  rien n'est calculé (et les foulées sont coupées).
- **Banc** `ChevalSabots` : bandes au pas (bois marqué, gravier deviné par son matériau, terre peinte, flaque `ZoneSalissante` de boue) puis herbe du terrain
  au pas, au trot, au galop : 13/13, 13/13, 14/14, 13/13 appuis reconnus, 9/9 en herbe ; un appui par sabot et par foulée (pas 4/4/4/5 pour 4,1 foulées,
  trot 7/6/6/7 pour 6,7, galop 8/9/8/8 pour 8,2) ; 0 appui au repos ; allure juste à 100 %. Foulées sonores (fichiers d'essai fabriqués par le
  scénario) : une par foulée (pas 4 pour 4,1 ; trot 6 pour 6,7 ; galop 8 pour 8,2), toujours le même sabot de tête (pas : avant droit ; trot et galop :
  arrière gauche), lancées toutes les 0,967 / 0,600 / 0,483 s pour des foulées de 0,963 / 0,595 / 0,483 s ; à l'arrêt, plus aucun son (scénario
  `ChevalSabotsFoulees`). `ChevalSabots` joue les coups de Benjamin (son `SonsSabots`, s'il y a des coups dans Terre > Pas) : un coup par appui (83/83 sur
  les bandes, 17/17 au pas, 26/26 au trot, 33/33 au galop), hauteur moyenne antérieurs 1,04-1,05, postérieurs 0,93-0,94.
- **Pack « All In One Horse » (2026-11-02, acheté par Benjamin, `Assets/Market/All_In_One_Horse_v1`, 242 wav mono 44,1 kHz)** : pas par sol (20 sols,
  version `_Run` pour 6), 11 ébrouements, 9 hennissements, 24 chutes, sons de monte, charge, troupeau. **Analysé (enveloppe)** : ses pas ne sont pas des
  foulées mais des appuis d'UN sabot (parfois deux à 70-170 ms) suivis d'une traîne de sable ou de terre : 0,3 à 1,2 s. D'où `SonsSabots.dureeMaxCoup`
  (réglable, 0,3 par défaut ; **1,5** avec le pack) : ils sont joués comme des coups, un par sabot posé (`PlayOneShot` : les traînes se superposent).
  Migration « Cheval : brancher le pack de sons (All In One Horse) » (`Editor/Migrations/BrancherPackSonsCheval.cs`, relançable) : copie l'ancien réglage
  dans `SonsSabots_avant_pack.asset` (une fois), remplit chaque sol (Terre : Soil ; Herbe : Grass — essayée en Soil, refusé ; mesuré : sol bien reconnu, 10/10 appuis en Herbe ; les Grass ont 80 % de
  leur énergie dans les 50 premières ms, Soil 69 %, Sand 41 % ; Sable : Sand / Sand_Run ; Cailloux : Gravel /
  Gravel_Run ; Bois : Wood / Wood_Run ; Béton : Stone / Rock_Run ; Boue : MuddyWater ; Eau : Water / Water_Run ; Neige : Snow / Snow_Run ; pas = trot =
  impacts, galop = la version course), pose `SouffleCheval` (11 ébrouements : d'abord un à CHAQUE foulée, « des sons qui se répètent énormément, c'est cassé » ; maintenant un toutes les
  8-16 s au galop, 3-6 s quand l'endurance est vide, `intervalleFrais` / `intervalleFatigue`) et `ChuteCheval` (8 chutes au sol, `sonsChute`, `delaiSonChute` 0,35 s) sur
  le prefab `Cheval`. Deux fichiers Wood (02, 03) sont très faibles (-25 dB de crête).
- **L'herbe : les « Grass » du pack, égalisés** (2026-11-02, après « sur l'herbe, rien ne va ») : un retour aux anciens sons de Benjamin a été refusé
  (« mets les sons du pack que j'ai mis ») ; puis « moins aigu, monter les basses » : copies égalisées des 15 `Grass` dans `Sons/Cheval/Sabots/Herbe_Grave/`
  (`*_grave.wav`, crête -1 dBFS ; le pack n'est pas touché). 1re version : +8 dB sous 180 Hz, -8 dB au-dessus de 2,5 kHz (graves 11,8 % -> 30,2 %,
  aigus 49,3 % -> 19,6 %) ; « plus grave » : **+12 dB sous 200 Hz, -10 dB au-dessus de 2 kHz** (graves 41,1 %, aigus 10,4 %), les mêmes fichiers réécrits.
  **Validé par Benjamin** (« parfait, reste comme ça »). **Même recette sur le béton** (2026-11-02, à sa demande) : `Sons/Cheval/Sabots/Beton_Grave/`
  (Stone au pas, au trot et en impacts : graves 14,6 % -> 43,8 %, aigus 53,1 % -> 14,9 % ; Rock_Run au galop : 10,0 % -> 43,9 %, 58,1 % -> 17,2 %),
  ligne Béton en sons bruts. La ligne Herbe de `SonsSabots.asset` les joue à toutes les allures, volume 1, **sons bruts**. Pour refaire avec
  d'autres réglages : `python -I Tools/Son/egaliser.py <sortie> <graves dB> <f graves> <aigus dB> <f aigus> fichiers...` (même dossier : `bandes.py`
  mesure graves / médiums / aigus, `coups.py` repère les coups d'un fichier).
  Deux réglages par sol : `sonsBruts` (coché sur Herbe : ni couche de poids, ni coupure des aigus, ni hauteur générale ; variantes d'origine 5 % / 2 %) et
  `dureeMaxCoup` du sol (0 = la valeur générale, 1,5 ; 0,3 pour un sol avec une foulée entière). La migration du pack saute les sols « sons bruts ». Banc `ChevalSabots` : 31/31 appuis en herbe, sons joués `Herbe_Coup1..4` ; le reste de l'essai n'a pas tourné (cheval bloqué aux
  bandes, scène différente). Leçon : changer UNE chose à la fois sur le son (six changements d'un coup, Benjamin ne pouvait plus dire ce qui n'allait pas).
- **Écurie** (mesuré le 2026-11-02, banc `EcurieSol`) : sa dalle de béton et la paille des box n'ont PAS de collider (`ConstructeurEcurie`, `Bloc(...,
  false)`) : le rayon des sabots passe au travers et touche le sol de la scène (« Sol », matériau « Prairie ») : les sabots y sonnent HERBE (9/9 points de
  l'allée, 4/4 box). À corriger (collider fin + SolSonore Béton sur la dalle, Terre sur la paille) : proposé, pas fait. En attendant, pour écouter les
  sols : migration « Chevaux : piste d'essai des sols (bruit des sabots, bac à sable) » (9 bandes, une par sol, avec collider et SolSonore).
- **État validé (2026-11-02, Benjamin : « les effets de l'herbe restent pour l'herbe, le reste normalement »)** : l'HERBE joue ses Grass égalisés
  (`Herbe_Grave`, sons bruts) ; TOUS les autres sols, béton compris, jouent les sons du pack d'origine sans traitement : `coupureAigus` 0, `hauteurGenerale`
  1, `volumePoids` 0, variantes d'origine 5 % / 2 % (le traitement général rendait tous les sols pareils : « tous les sons se ressemblent ») ; le béton a
  repris Stone / Rock_Run d'origine (les `Beton_Grave` restent sur le disque, non branchés). La migration du pack ne remet plus ces traitements.
  Puis la **BOUE** (« pas du tout bon ») : les MuddyWater du pack ont 1 % de graves et 92 % d'aigus (des éclaboussures sifflantes) ; égalisés comme l'herbe
  (+12 dB sous 200 Hz, -10 dB au-dessus de 2 kHz) dans `Sabots/Boue_Grave/` : 11,8 % de graves, 59,8 % d'aigus ; ligne Boue en sons bruts.
  Puis le **BÉTON** (« très très bas ») : mesuré (`Tools/Son/volume.py`, RMS des 150 premières ms), Stone -47,8 dB et Rock_Run -34,9 dB (de -48 à -22)
  contre -16 à -19 dB pour sable, gravier, terre, neige : ~30 dB trop bas, au-delà du volume de ligne (×2 = +6 dB). Copies remontées sans toucher au timbre
  (`Tools/Son/normaliser.py`, RMS visé -17 dB, crête ≤ -1 dB) dans `Sabots/Beton_Fort/` : +24 dB (deux Rock_Run déjà au niveau : inchangés), arrivées à -21
  / -25 dB (coups secs : la crête limite) ; ligne Béton en sons bruts. **Le bois aussi est bas** (Wood -37,6 dB, crête -21 dB) : pas encore remonté.
- **Couche de poids COUPÉE** (2026-11-02, `volumePoids` 0) : ses fichiers sont les anciens coups d'herbe de Benjamin (sabots enregistrés SUR L'HERBE) :
  joués en même temps que chaque coup, ils faisaient entendre de l'herbe sur tous les autres sols (« si je marche dans la neige, j'ai le son de neige ET
  de l'herbe »). La détection, elle, était juste (un sol par appui). Pour du poids sur un sol : l'égaliser comme l'herbe (`Tools/Son/egaliser.py`), pas
  une couche d'un autre sol.
- **Poids des sabots** (2026-11-02, Benjamin : « trop aigu, pas de poids, ça semble trop léger quand il court ») : mesuré (filtres d'ordre 2), les pas du
  pack ont 3 à 5 % de leur énergie sous 250 Hz et 65 à 72 % au-dessus de 2 kHz (Soil, Sand, Sand_Run, Gravel_Run) ; les anciens coups d'herbe
  (`Sabots/Herbe/Herbe_Coup1..4`), 64 % sous 250 Hz. Dans `SonsSabots` (« Poids et timbre ») : `couchePoids` (des coups graves joués EN MÊME TEMPS que
  chaque coup, depuis une source « Poids » enfant de celle du sabot, mêmes réglages ; `volumePoids` 0,8, `hauteurPoids` 1), `coupureAigus` (filtre
  passe-bas sur la source de chaque sabot, 0 = rien ; 3000 Hz avec le pack), `hauteurGenerale` (0,92 avec le pack). Variantes d'un appui à l'autre :
  `variationVolume` 0,05 -> 0,15, `variationHauteurImpacts` 0,02 -> 0,04. Posés par la migration du pack, seulement s'ils sont encore à leur valeur de
  départ. Banc `ChevalSabots` : la hauteur moyenne attendue tient compte de `hauteurGenerale` ; il mesure les couches de poids jouées.
- **Bruit de la selle** (`SelleSonore`, 2026-11-02, Benjamin : « quand il court, ça ne vit pas ; ajoute des bruits de cuir ») : sellé seulement, depuis la
  selle ; cuir qui grince **de temps en temps** (au pas toutes les 4-8 s, au trot 3-6 s, au galop 2-4 s, calé sur un appui de l'antérieur gauche ;
  volume 0,12 / 0,2 / 0,3 ; avant : 3 foulées sur 4 à 0,3 / 0,55 / 0,75, Benjamin : « ça enchaîne, pas réaliste, plus discret » ; champs renommés
  pour que les anciennes valeurs du prefab ne s'appliquent plus ; puis « trop fort aussi » : `volumeSelle` 0,4 fois tout, soit 0,05 / 0,08 / 0,12) et
  cliquetis des boucles et du mors sur 35 % des appuis des antérieurs au trot et au galop. **Sons** : les 15 `Riding_Human` du pack (le cuir,
  d'après Benjamin qui les a écoutés ; l'analyse y voyait 4 à 9 attaques tous les 70-130 ms, attaque douce, et les avait pris à tort pour un cheval monté
  enregistré en entier), posés par la migration du pack ; cliquetis vides. Ajouté par `Cheval` s'il manque.
- **Pas encore** : hennissement, saut, cabrage (à écouter : `Charge_Human`) ; son de glisse et sons de verdict (absents du
  pack) ; les pas du joueur et des autres bêtes (même `SolSonore`).
- Migration « Cheval : bruit des sabots (sons par sol) » (`Editor/Migrations/AjoutSonsSabots.cs`, lancée seule une fois, relançable) : crée le fichier et
  les dossiers (jamais écrasés), ajoute `SabotsCheval` au prefab `Cheval`.

## Chute du cheval (percuter un obstacle au galop, 2026-10-25, testée au banc d'essai, pas encore en jeu)

Scénarios `ChevalChute` (de face) et `ChevalChuteBiais` (à 40°), contre une vraie clôture à trois lisses (voir `Tests.md`) : passent. Au choc à 9 m/s le bassin monte au plus à 2 m ; le cavalier est éjecté, le cheval retombe, se relève debout et animé, on peut le remonter.

**Un cheval n'est pas un bloc** (retour de Benjamin, 2026-10-25 : il tombait tout droit comme un objet solide) : tous les corps partent avec la même vitesse (80 % de celle du cheval) et la paroi invisible arrête seulement ce qui la touche : la tête et les antérieurs butent, le bassin continue et le tronc se plie. On ne retire plus la vitesse vers l'obstacle à tous les corps (c'était ce qui le rendait rigide). Encolure et tête : articulations plus libres (70° de flexion, 35 à 40° de côté) et amortissement 5 fois plus faible que les jambes. Mesure au banc (`ecart_vitesse_tete_bassin`, juste après le choc) : 1,9 m/s avant, 6,6 à 7 m/s après (sur environ 7 m/s). À régler à l'œil : `basculeCheval`, `amortissementArticulations`, limites de `cou` et `tete` dans `Segments`.

**Des membres qui ont du poids** (retour de Benjamin, 2026-10-25 : les jambes partaient dans tous les sens ; mesuré au banc : jusqu'à 53-80 rad/s) : masses des jambes relevées dans `Segments` (haut 40 / 50 kg, bas 18 / 22 kg, avant / arrière, avant normalisation à `masseCheval`) ; `amortissementArticulations` (tonus des articulations : amortisseur de rotation = masse x ce réglage, sans ressort) ; amortissement angulaire des jambes 2 ; vitesse de rotation plafonnée à 12 rad/s et vitesse de dégagement à 2 m/s. Résultat : 9 à 23 rad/s au plus (mesure `rotation_jambes` des scénarios). Trop raide : baisser `amortissementArticulations` ; trop de balancement : le monter.

**Ne pas rester accroché dans une clôture** (retour de Benjamin, 2026-10-25 : pattes entre les lisses, corps suspendu) : le modèle dépasse du `CharacterController` (la tête surtout), donc au choc, une partie du cheval est déjà dans la clôture. `ChuteCheval`, avant de rendre les corps physiques : (1) `Reculer` : recule le cheval jusqu'à ce que tous ses corps soient du bon côté du point de choc (`Cheval.Chuter` lui passe le point et la normale du choc) ; (2) `PoserParoi` : un mur invisible (8 x 3 m) posé sur l'obstacle le temps de la chute, que le cavalier survole, car les pattes passent entre des lisses espacées de 35 cm ; (3) `VitesseApresChoc` : plus aucune vitesse vers l'obstacle, un petit rebond ; (4) `PlaceLibre` : il se relève à un endroit où sa capsule ne touche rien (sinon de plus en plus loin de l'obstacle). Piège réglé : le lancer du bassin utilise `ForceMode.VelocityChange` (en m/s, sans la masse) ; avec la masse en facteur il partait à plus de 100 m/s.

- **Déclenchement** (`Cheval`, réglages « Chute » sur le prefab) : en selle, à `vitesseChute` (7 m/s) ou plus, un choc de face (normale presque horizontale, assez frontale) contre un collider fixe (clôture, mur, chandelier...) fait tomber le cheval. Pas déclenché par : le sol, la barre d'un `ObstacleSaut` (elle tombe comme avant), le cavalier, un objet qu'on pousse (Rigidbody non cinématique). **Il ne freine plus tout seul à partir de `vitesseChute`** (le freinage automatique devant les obstacles reste au pas et au trot) : au galop, c'est au joueur de freiner ([S]). `chuteActive` décoché : jamais de chute, il freine toujours.
- **Conséquences** (`Cheval.Chuter`) : santé du cheval - `santePerdueChute` (30) x vitesse / vitesse du galop ; `EnChute` : plus de commandes, plus de physique propre (`CharacterController` coupé, ni `Update` ni `LateUpdate`), on ne peut pas le monter ; le cavalier est descendu de selle sans animation.
- **`ChuteCheval`** (ajouté tout seul à la racine du cheval par `Cheval.Awake` ; le ragdoll n'existe que si le cheval a le modèle animé « ModeleAnime ») :
  - Le **cavalier** reçoit un `Rigidbody` et une capsule (celles de son `CharacterController`), est lancé à 90 % de la vitesse du cheval + 4 m/s vers le haut + un peu de côté ; la caméra se renverse (roulis jusqu'à 70°, tangage) et se redresse en environ 3 s (`SecousseCamera`) ; il ne tourne pas sur lui-même (rotation gelée). Immobile `joueurAuSol` (1,5 s) et au moins `auSolMin` (2,5 s) : le `CharacterController` reprend, pieds posés au sol.
  - Le **cheval** : 12 corps physiques posés au moment de la chute sur ses os (tableau `Segments` : bassin, poitrail, cou, tête, haut et bas des 4 jambes ; capsules orientées de l'os à l'os suivant, `ConfigurableJoint` avec limites en degrés autour de l'axe latéral, pas de collision entre eux) ; l'`Animator`, `RegardCheval` et `ChevalAnimation` sont coupés ; il part avec la vitesse du choc (80 %), le tronc bascule sur le nez (`basculeCheval`), l'arrière-main se soulève. Quand tout est immobile 0,8 s (au moins 2,5 s, au plus 7 s) : il se relève : les corps physiques disparaissent, le corps est reposé debout sous le bassin dans le sens du tronc, et chaque os revient en 1,5 s à sa pose de repos ; l'`Animator` reprend ; `Cheval.FinDeChute`.
- Le cavalier projeté passe par `ChuteJoueur` (commun avec la ruade du débourrage, voir `Joueur.md`) depuis le 2026-10-28.
- **Ruade et tête basse sur le modèle animé** (2026-10-28, `ChevalAnimation`) : pas de clip de ruade : pendant `Cheval.Ruade`, le modèle (l'objet de l'Animator,
  jamais la racine) bascule de `basculeRuade` (18°) autour de ses antérieurs (`pivotRuade` 0,9 m devant) : l'arrière monte. `Cheval.TeteBasse` : il broute (clip
  du repas commencé à `debutDescenteTete`) et ne regarde personne (mini-jeu de l'approche, `Elevage.md`).
- **À régler à l'œil** : rayons, masses et limites des articulations (tableau `Segments` dans `ChuteCheval`) ; durées ; `lancerJoueur`. Sans le modèle animé (cheval en cubes), seul le cavalier est projeté et le cheval reste étourdi 4 s.
- **Pas fait** : bruit et poussière de la chute, blessure qui dure (boiterie), animation « se relever » (il se redresse par interpolation), chute des chevaux sauvages ou sans cavalier, chute en sautant (un choc de face avec la clôture en l'air tombe aussi), dégâts au cavalier (pas de santé du joueur).

## ObstacleSaut

Deux chandeliers et une barre (Rigidbody cinématique). Le cheval la touche (`OnControllerColliderHit`) → `Renverser` :
physique activée, poussée selon sa vitesse, collision avec le cheval ignorée ; remise en place après
`dureeAvantRemise` (4 s).

## Dehors, il se balade (2026-10-29)

- Benjamin : « à l'arrêt il ne bouge pas, il mange, c'est tout ; il faut que ce soit plus naturel, il peut marcher dans un périmètre ». Hors du box, sans
  cavalier ni longe tenue, pas sauvage : s'il a faim il broute (comme avant) ; sinon, après chaque pause (`pauseBalade` 4-10 s), il marche au pas vers un
  point au hasard de son cercle (`partBalade` 60 %, sinon il reste encore), s'y arrête, puis recommence. Arrivé à 0,8 m ou bloqué 15 s : pause.
- Le cercle : `rayonBalade` (8 m) autour de son **endroit** (là où il est la première fois ; emmené à plus de 1,25 × le rayon, monté ou à la longe, l'endroit
  suit). **Cercle de debug** vert (`montrerRayonBalade`, coché : toujours ; sinon le cheval sélectionné) dans la vue Scene (et Game avec les Gizmos), avec
  une ligne vers le point où il va. Le cheval sauvage montre aussi son territoire (`BeteSauvage.rayonTerritoire`, cercle orange, sélectionné).
- Banc `ChevalBalade` (rassasié, joueur loin, 45 s) : 2 balades, 7,2 m marchés, 11 % du temps en marche, jamais hors de son cercle. Non joué par Benjamin.

## Besoins et écurie

- `Cheval` hérite d'`Animal` : **faim, soif, santé** (0-100), affichées en visant le cheval (`InterfaceJeu.DecrireCheval`).
  Baisse **beaucoup plus lente** que les bovins : faim vide en 1800 s (`secondesFaimPleineAVide`), soif en 2400 s
  (`secondesSoifPleineAVide`), contre 225 s et 300 s. Suit `Temps.MinutesEcoulees`. Réglages sur le prefab du cheval.
- **Santé** : comme les autres bêtes (`Animal.SanteGagnee`) : remonte (`gainSanteParMinute`) quand faim et soif sont au-dessus de
  `seuilBienNourri` ; perd `perteSante` toutes les 120 s si une jauge est à 0 (60 s si les deux). Elle n'a pas d'autre effet pour
  l'instant (le cheval ne meurt pas).
- **Pelage** (`Pelage`, sur le prefab) : emmêlement du poil par partie (encolure, dos, flancs, croupe), qui n'a rien à voir avec la saleté ; se brosse (mini-jeu), après lavage ; voir `Elevage.md` (« les soins »). **Rendu validé dans Blender le 2026-10-27, pas encore branché** : mèches low poly en vraie géométrie (objet `Pelage_NonBrosse`, attribut `zone` = numéros de `Pelage`) + effet de couleur (matériau `Cheval_facettes_pelage`, réglage `Desordre`) ; méthode et suite pour Unity dans `D:\Blender\Projects\MyRanch\Animals\Horses\Pieces\Poils_Emmeles\METHODE.md`.
- **Seul dans son box** : sans cavalier (et monture finie), s'il est dans un `BoxCheval` et sous `seuilFaim`/`seuilSoif` (60), il va
  à `PlaceManger`, mange (retire du foin au `Ratelier`, `foinParPointDeFaim`), puis à `PlaceBac`, boit (retire de l'eau à
  l'`Abreuvoir`, `eauParPointDeSoif`), puis se repose 8 s. Il avance en injectant `avance/direction` dans le calcul normal de
  `Update` (même physique que monté). 15 s sans arriver = abandon. **Arrivé aussi quand le meuble l'arrête** (2026-10-28, Benjamin : « il ne mange
  pas dans la mangeoire ») : il garde `margeObstacle` (0,4 m) devant son nez, et la place du râtelier du `BoxEcurie` est trop près du râtelier :
  il s'arrêtait à 0,53 m, face à elle, et renonçait au bout de 15 s. Maintenant, à l'arrêt, face à sa place (moins de 20°) et à moins d'1 m
  depuis 0,3 s : arrivé. Banc `ChevalBoxMange` : boit (soif 30 → 97, tête baissée 8,5 s) puis mange (faim 30 → 97, tête baissée 14,5 s, foin 80 → 52,6).
- **Dehors, il broute (2026-10-28, banc `ChevalBroute`)** : hors d'un box, sous `seuilFaim`, sur de l'herbe, il broute sur place, tête baissée
  (`EnTrainDeManger`, `EnTrainDeBrouter`), jusqu'à 98. Moins nourrissant que le foin : `faimRegagneeParSeconde` × `partHerbe` (0,4 : 2 points/s
  au lieu de 5 ; mesuré 1,94). Où : dans un `Paturage`, sur place, s'il lui reste ≥ 1 d'herbe, et il l'use comme un bœuf (`Paturage.Brouter`) ;
  **sur le terrain de la carte, ce sont les brins** (`HerbeTerrain`, voir `Ferme.md`) : il broute une bouchée devant lui (`distanceBouche` 1,1 m,
  `rayonBouchee` 0,5 m, `secondesParBouchee` 8 s), nourrissante selon ce qui a repoussé ; finie, ses brins disparaissent (repousse en un jour de
  jeu). Ensuite : une touffe à moins de 0,45 m de sa bouche, ou devant lui à portée de cou (moins de 15° de son axe, à `distanceBouche` ± 0,4 m),
  se broute sans bouger ; sinon il y va : **il se tourne d'abord sur place, puis marche** (moins de 20°), sans s'approcher plus près que
  son poitrail (2026-10-28, Benjamin : « il tourne en rond » ; avant, il avançait en tournant et sa bouche passait à côté : 900° en 20 s ;
  après : 36-41° en ~8 s) ; la recherche ignore les touffes sous son ventre ; `rayonRechercheHerbe` 8 m, 15 s au plus ; sans herbe autour, il
  attend (nouvel essai toutes les 3 s). Sur un autre sol marqué herbe (`SolSonore`, objet nommé
  « herbe ») : sur place, sans usure. Le sol est relu une fois par seconde au plus. Le repas compte avec la fiche Herbe d'un pâturage. Banc :
  `ChevalBroute` (dalles), `ChevalBrouteCarte` (vrai terrain : bouchée, disparition, marche, repousse, sauvegarde). Il ne boit toujours pas dehors.
- **Il ne mange que tête baissée (2026-10-28, Benjamin : « ça doit se jouer pendant l'animation, pas avant »)** : faim (herbe, râtelier) et soif
  (bac) ne montent, et la bouchée n'avance, que pendant l'état « Manger » du contrôleur, fondu fini, **et dans la partie du clip où la tête est en
  bas** (`ChevalAnimation.tempsTeteEnBas`, 0,21-0,90 ; mesuré sur l'os « head » : tête haute 2,14 m jusqu'à 0,10, descend jusqu'à 0,21, en bas
  ~0,77 m jusqu'à 0,90, remonte ; le clip de 12 s boucle) (`ChevalAnimation.TeteBaissee`, `Cheval.MangeVraiment` ; sans modèle animé : à l'arrêt).
  Il mange donc ~69 % du temps passé à la mangeoire : monter `faimRegagneeParSeconde` / `soifRegagneeParSeconde` pour garder la même durée.
  Avant, sa faim montait pendant qu'il marchait vers l'herbe, s'arrêtait, puis pendant que le clip levait la tête. Bancs : `ChevalBrouteCarte`
  (marche + descente : 0 gagné), `ChevalBoxMange` (gagné tête au-dessus de 1,3 m : 0).
- **Au râtelier et au bac du box** : il ne freine pas devant le meuble qu'il va utiliser (`meubleVise`, `DistanceLibre`) ; arrivé, il se tourne vers
  le point du meuble le plus proche de sa bouche (pas l'origine de l'objet, à un bout du râtelier : il mangeait de travers, 59°) et avance d'un pas
  si sa bouche n'y est pas (à moins de 0,6 m en plan, `BoucheAuMeuble`) ; il ne mange qu'avec la bouche au meuble. Mesuré : bouche à 0,19 m du
  râtelier, 0 du bac.
- **Cou procédural (2026-10-28)** : voir **`Procedural.md`** (le système commun). Le cheval mange et boit à toute hauteur : l'état « Manger »
  du contrôleur mélange idle_eating et idle_main selon la hauteur du repas, le cou fait les derniers centimètres dans ses limites, et c'est lui qui
  se place face au meuble (recule, avance) à la distance mesurée (`CouProcedural.PorteePour`). Versions refusées : sans limites (cou replié) ;
  avec le dos dans la chaîne (pattes avant levées) ; de travers le long de la mangeoire.
  **Vie de box** (2026-11-04) : sans besoin, il ne reste plus figé. À chaque essai (toutes les 4 à 12 s) il flâne une fois sur deux vers un point au hasard du box (`BoxCheval.PointAuHasard`, à 1 m des cloisons, 10 s au plus), sinon il reste en place. Il ne se tourne plus vers le joueur qui s'approche (retiré le 2026-10-28, Benjamin : « il fait sa vie » ; avant, au repos, il se mettait face au joueur à moins de 7 m) : seul son regard le suit (`ChevalAnimation.distanceRegard`).
- **`BoxEcurie`** (prefab, composant `BoxCheval`) : 4,5 × 5 m (constantes `LargeurBox` et `ProfondeurBox` du générateur), paille, cloisons (bois plein jusqu'à 1,3 m, puis barreaux métalliques vers
  l'allée), façade à barreaux avec une porte de 1,8 m (`PorteBox`, voir plus bas), un `Ratelier` (foin) et un `AbreuvoirSimple` (eau), deux places
  (`placeManger`, `placeBac`) et `taille`. `BoxCheval.Contenant(position)` trouve le box d'un cheval.
- **`Ecurie`** (prefab) : bâtiment de 13,2 × 13 m, charpente de bois (5 fermes), toit à deux pans, flancs ouverts sous le toit, grande
  porte au nord (+Z), allée de 3,2 m, **2 box de chaque côté** (`Box1`, `Box2` à gauche, `Box3`, `Box4` à droite ; constante `BoxParCote`
  du générateur), deux lampes. Un vestibule de 4 m devant les box. Dans le bac à sable (34, 0, 10), la migration pose aussi le **stock de
  foin** (`StockFoinChevaux`, une grange avec sa brouette) à l'ouest et deux chevaux (`ChevalBox1/2`). Le joueur remplit la mangeoire avec
  la brouette (foin du stock) et le bac avec le seau.
- **`PorteBox`** (enfant « Porte » du box) : deux vantaux (bois en bas, barreaux en haut) qui coulissent chacun de 0,9 m vers leur côté,
  sur la façade, en 0,8 s. [E] « Ouvrir / Fermer le box » ; fermée, les colliders des vantaux bloquent joueur et cheval ; elle ne se ferme
  pas sur quelqu'un dans l'embrasure (« Quelqu'un est dans le passage »). Fermée au lancement (`ouverteAuDepart`).
- Migration : retire l'ancien pré à clôtures (`PreChevaux`) et déménage ses chevaux dans les box ; ne touche à rien d'autre ; relie `reglages` au prefab `Cheval` (sinon la note de nourriture
  retombe à 50).

## Entretien : selle, brosse, propreté

Dans chaque `BoxEcurie` : une **selle** sur son support (`SupportSelle` : un bras contre le mur de gauche, que la selle enfourche) et une **brosse** accrochée
plus haut sur ce même mur. Visées à travers la porte ouverte, ou depuis le box.

- **Selle** (`Objets/Selle`, un `ObjetTenu`, `TypeObjet.Selle`) : [E] la prend (elle se tient devant soi, [G] la pose au sol). Selle
  en main, [E] sur un cheval « Seller le cheval » : elle quitte les mains et se pose sur son dos (enfant de « Modele », `positionSelle`
  sur le script du cheval ; `dosSelle` pour changer de support). Sans selle, « Il faut une selle (dans le box) » et on ne monte pas
  (`selleObligatoire`, décochable sur le cheval). Selle en main, [E] sur un support libre (« Ranger la selle sur son support ») la range : c'est alors sa place de départ
  (`Selle.Accrocher`). Cheval sellé, mains vides : l'invite ajoute « [G] Desseller » (`Interaction` : la
  touche de dépose sur un cheval sellé → `Cheval.Desseller` : la selle revient en main). Un cheval déjà dans la scène (carrière) a besoin
  d'une selle comme les autres : il faut en apporter une. **Pas sauvegardée** (ni les chevaux) : à la reprise, `Sauvegarde` la remet
  sur son support (`Selle.RemettreAuBox`).
- **Saleté évolutive** (`Salissure`, sur le cheval ; `ZoneSalissante` dans `Scripts/Meteo/`). Le cheval a une quantité de saleté
  (0 propre, 1 couvert), une couleur et une humidité **par patte (AvG, AvD, ArG, ArD) et pour le corps**.
  - *Ce qui salit* : `ZoneSalissante.Lire(position)` donne la matière sous ses sabots (lue 4 fois par seconde) : une `ZoneSalissante` posée
    dans la scène (boîte X × Z : matière, force), sinon la couche de sol du terrain sous lui (« Terre » → terre, « Sable »/« Eboulis » →
    poussière, une couche « Boue » → boue ; herbe, roche, asphalte ne salissent pas), sinon un `SolPoussiereux` (sable de la carrière).
    Trois matières (`Salissure.profils`) : poussière (0,004/m, plafond 0,45), terre (0,012/m, plafond 0,85), boue (0,03/m, plafond 1).
  - *Évolution* : par mètre parcouru, chaque patte reçoit `depotParMetre × force` jusqu'au plafond de la matière (la poussière ne le couvre
    jamais, la boue oui) ; le corps reçoit des éclaboussures (`eclaboussureCorps`, plus fortes quand il va vite) ; la couleur est celle de la
    dernière matière déposée (la boue recouvre la terre) ; la boue est humide (sombre, luisante) puis sèche en `dureeSechage` (240 s :
    plus claire, mate) ; il s'empoussière doucement avec le temps (`poussiereParMinute`), même au box ; repasser dans la boue le remouille.
  - *Rendu* : au lancement, chaque morceau du modèle (corps, croupe, poitrail, haut de patte, canon, sabot) reçoit une **coque** (copie
    plus épaisse de `epaisseur` = 3 cm, enfant du même parent) avec le matériau `CoqueSaleteCheval` : URP Lit, texture de boue
    (`Genere/Textures/BoueChevalCouleur.png`, dont l'alpha est un masque de couverture qui monte vers le bas de chaque face, et
    `BoueChevalNormale.png` pour le relief), découpée par seuil. Le seuil, la couleur et le lustre sont posés par morceau (MaterialPropertyBlock) :
    la boue apparaît en taches au bas des pattes, monte, puis couvre. Le haut de la patte est moins sale que le bas (facteur 0,6 ; sabot 1,25).
    Les quantités sont visibles et modifiables dans l'inspecteur du cheval en Play (section « État » de `Salissure`).
  - *Propreté* (`Cheval.Proprete`, 0-100, affichée avec les autres jauges) = 100 × (1 − saleté), saleté = `partDesPattes` (0,55) des pattes +
    le reste pour le corps. Sous `seuilSale` (30) la santé remonte moins vite (`santeSiSale`) ; elle compte dans la qualité (moyenne de
    4 jauges).
- **Brosse** (`BrosseBox`) : accrochée au mur du box, **un simple accessoire** pour l'instant (aucune interaction). Elle n'est pas faite pour
  nettoyer ; Benjamin lui donnera un autre rôle plus tard (pelage, lien avec le cheval).
- **Tuyau d'arrosage : laver le cheval** (`PosteLavage`, `TuyauArrosage`, `LavageCheval`). Un seul poste, à l'entrée de l'écurie (contre le mur
  d'entrée, à gauche de la porte, prefab `Chevaux/PosteLavage` posé dans l'`Ecurie`) : un enrouleur, un pistolet sur son bras, et le mini-jeu.
  - Le **pistolet** (`Objets/TuyauArrosage`, un `ObjetTenu`, `TypeObjet.TuyauArrosage`) : [E] « Prendre le tuyau d'arrosage » (zone de visée de 0,32 × 0,36 × 0,6 m autour du pistolet, accroché ou par terre). Le tuyau a **la physique de la
    corde du lasso** : `PosteLavage` le fait vivre avec `CordeSimulee` (Verlet, 32 points, mêmes réglages `simulation` que le lasso : gravité, frottement,
    passes), attaché à l'enrouleur par un bout (`CordeSimulee.FixerFin`) et au pistolet de l'autre (la main). Il se **déroule à mesure qu'on s'éloigne**
    (jamais plus que `longueur`, 22 m) ; quand on revient, ce qui est déroulé **reste au sol en boucles** (il ne se rembobine pas). Il tombe, frotte sur le
    sol (`gardeAuSol`, 6 cm : le sol que voit la physique est le terrain, sous la dalle et la paille, qui n'ont pas de collider), se pose et s'accroche aux obstacles (poteaux, cloisons, seuil : la sonde `SondeTuyau`) ; il ignore le joueur, son cheval et les bêtes. Plus loin
    que `longueur` de l'enrouleur (tuyau en main ou à la ceinture) : le pistolet échappe des mains et reste par terre (« Le tuyau est trop court : tu l'as lâché »). [G] **laisse le pistolet par terre** (le tuyau derrière lui : la corde simulée s'y attache) ; on le reprend avec [E]. La zone de l'enrouleur (large, `RangementTuyau`) sert aussi à le **prendre** quand il est accroché. Pour le **ranger**, tuyau en main, [E] sur l'enrouleur (`RangementTuyau`, zone « Rangement » du poste, large de 1,2 m : « Ranger le tuyau d'arrosage ») : le pistolet retourne à son crochet. Il ne se range jamais tout seul. Non sauvegardé.
  - **Tuyau en main**, viser un cheval, **où qu'il soit** (2026-11-04 ; la longueur du tuyau, 22 m, limite le lieu) : « Laver le cheval ». [E] lance `LavageCheval.Laver` : il ne bouge plus (`EnSoin`).
  - **La boue sur le vrai modèle** (2026-11-04, `Salissure`, « La peau sale ») : les coques décrites plus bas n'existent que sur le cheval en cubes, caché. Une copie du maillage `Corps` (objet « Boue », shader `Ranch/BoueSommets`) porte **une poussière calculée au pixel** depuis la pose de repos, d'après la référence de Benjamin (2026-11-04 ; pas de plaques ni de craquelures, refusées : « on dirait que les pattes sont cassées ») : voile mat et grainé, plus clair que la robe (`_Clair`, `_Grain`), dense sous le ventre et en bas de la croupe, poussière mouchetée sur les pattes jusqu'à `hautBoue`, rares griffures (`_Griffures`). Couleur des sommets convertie en linéaire (sinon la terre sort beige), lustre selon l'humidité, frontière patte/corps `hauteurPattes` sous le ventre. Le jet cherche le premier triangle touché (grandes facettes) et lave autour. **Le mini-jeu se cale sur le corps** : `Salissure.Etendue` donne les limites du jet et le recul de la caméra (tête et encolure comprises) ; **deux grands plans seulement** (2026-11-04, Benjamin) : tout le cheval d'un flanc, puis de l'autre (`Salissure.ZoneEntiere`, `AutreFlanc`), plus de partie patte par patte ; un flanc est fini quand `partALaverDuFlanc` 90 % de ce qui est sali et tourné vers les yeux du joueur est lavé (`Salissure.PreparerLavage` : le ventre et l'intérieur des pattes, qu'il ne voit pas, partent avec le reste). Débogage : curseur « Niveau de saleté » (« Ranch > Débogage > Élevage »).
  - **LavageCheval** (un `MiniJeu`, même système que l'ancienne brosse) : le geste va **partie par partie** : les parties sales sont les zones de
    `Salissure` (une des 4 pattes, ou le corps) dont la saleté dépasse 0,02, **la plus sale d'abord**. La caméra se met de profil face à la
    partie en cours (patte : à 1,1 m, basse ; corps : à 1,6 m) ; le texte du bas dit « Partie 2/3 : patte avant droite ».
    **Clic gauche maintenu** : le jet coule (gouttes de `materielJet`, créées par le script), la souris promène le pistolet, borné à la partie.
    Sans clic, pas de jet. Le pistolet qu'on voit est celui du mini-jeu (celui de la main se cache) ; le tuyau le suit.
  - **La saleté s'efface exactement où le jet frappe** (`Salissure.Geler` / `Nettoyer` / `Degeler`). Au début d'une partie, sa saleté s'affiche figée
    (elle ne rétrécit plus partout) ; à chaque image de clic, `LavageCheval` lance un rayon du bout du pistolet vers le point visé et
    `Salissure.Nettoyer` le teste sur les triangles des coques de la zone (Möller-Trumbore, sans collider) : au point touché, il perce un **trou** de
    `rayonJet` dans une copie de la texture de boue (alpha à 0, doux sur les bords ; chaque texel est ramené au monde par la carte UV du triangle,
    donc même sur des morceaux étirés). Le trou est visible tout de suite : on voit la boue partir là où l'eau passe. La copie (128 × 128) est créée au
    premier impact sur un morceau ; la texture d'origine doit être **lisible** (la migration règle son import). Les six faces d'un cube partagent les
    mêmes UV : laver un flanc perce aussi le même endroit du flanc opposé. Si on quitte avant la fin de la partie, les trous disparaissent et ce qui
    reste de saleté s'affiche de nouveau partout, selon sa quantité (`Degeler`).
  - Le **gameplay** reste celui des cases : la partie est découpée en **cases** de `tailleCase` (0,22 m ; une dizaine à une vingtaine par partie) ; le jet
    nettoie les cases à `rayonJet` du point visé, chacune demande `secondesParCase` (0,6 s) de jet : il faut arroser toute la partie. La saleté de la
    partie (donc la propreté) baisse avec la part de cases nettoyées ; sous 0,02 ou toutes les cases faites : propre. Le texte du bas donne le
    **pourcentage** de la partie (« Partie 1/5 : le corps (45 %) »).
  - Une partie propre : « … : propre ! », pause (`pauseEntreParties`, 0,8 s), puis la caméra **tourne autour du cheval** (`vitesseOrbite`, par
    l'arrière) jusqu'au côté de la partie suivante (pattes gauches : côté gauche ; droites : côté droit ; corps : le côté où elle est déjà). Plus
    aucune partie sale : « le cheval est propre ! » et le mini-jeu se ferme ; [E] le quitte avant.
  - **L'eau se voit comme un fluide** (particules étirées dans le sens de leur vitesse, avec une goutte douce : un exemplaire du matériau `materielJet`
    auquel `LavageCheval` donne une texture de disque estompé) : un **jet continu** de gouttes rapides (8 m/s) qui part du bout du pistolet ; sa durée de
    vie suit la distance au point visé, donc **il s'arrête sur le cheval**. **À l'impact** : chaque goutte qui arrive fait naître (sous-systèmes de
    mort du jet) des **éclaboussures** qui giclent du flanc vers l'extérieur (en éventail, elles retombent) et, de temps en temps, une **bouffée de
    brume** qui grossit et s'efface ; des **filets** ruissellent vers le bas autour du point touché ; et le **poil mouillé** (`Salissure.Mouiller`,
    `mouilleParSeconde`) : la zone arrosée s'assombrit et luit (`assombrissementMouille`, `lustreMouille`), puis sèche en `dureeSechageEau` (90 s).
    Le mouillé est un bloc de propriétés sur les morceaux du modèle (le matériau partagé n'est pas touché).
  - **Ce qui gêne la vue est caché** : à chaque image, `LavageCheval` lance un tube (`rayonDegagement`, 0,3 m) de la caméra à la partie lavée, et cherche aussi ce qui
    entoure la caméra ; les rendus des colliders trouvés (le bac, une cloison, un autre cheval…) sont désactivés, sauf le cheval lavé, le joueur, le
    pistolet et le terrain, et réactivés dès qu'ils ne gênent plus et à la fin. Seul ce qui a un collider est caché (les barreaux n'en ont pas).
  - **La souris est plus douce** pendant le lavage : `LavageCheval.sensibiliteSouris` (0,4) multiplie le déplacement du pistolet, en plus des réglages
    généraux (`MiniJeu.FacteurSouris`, un facteur par mini-jeu).
  - L'impact reste discret : `eclaboussures` (2 gouttes, 1 goutte sur 5 qui arrive), `brume` (rare, très claire), `filets` (16/s) ; à régler dans
    `LavageCheval.CreerEau`.
  - **Le pistolet est tenu près de la caméra** (`distanceCamera`, 0,55 m), un peu plus bas et vers la droite de l'écran que le point visé
    (`decalagePistolet`), et braqué dessus.
  - Pendant le geste le cheval reste en place (`Cheval.EnSoin`) ; le repère de MiniJeu (l'objet « Lavage » du poste) est reposé sur lui à chaque
    image, selon l'angle de la caméra (0 gauche, 180 droite).
  - L'eau est **illimitée** pour l'instant (pas de consommation sur une source ni une citerne). Avec le vrai modèle de cheval, le masque par zone remplacera la copie de texture percée (voir « À améliorer plus tard »).
- Migration « Chevaux : l'écurie, les portes et l'entretien » : ajoute le support, la selle et la brosse au prefab `BoxEcurie` (les écuries
  déjà posées les montrent), sans rien déplacer ; sans effet si déjà fait.
- Migration « Chevaux : tuyau d'arrosage de l'écurie » (`ConstructeurLavage.cs`) : crée les prefabs `Objets/TuyauArrosage` et `Chevaux/PosteLavage` (une fois,
  jamais écrasés) et ajoute la zone « Rangement » au poste, abaisse la paille des box et ajoute le poste au prefab `Ecurie` (les scènes le montrent aussitôt), sans rien déplacer ; sans effet si déjà fait.
- Migration « Chevaux : saleté évolutive (boue, terre, poussière) » (`ConstructeurSalissure.cs`) : crée les textures et le matériau (une fois,
  jamais écrasés), ajoute `Salissure` au prefab du cheval, élargit le cadrage du prefab de la brosse (seulement s'il a gardé ses valeurs de départ), et
  dans le bac à sable pose une flaque de boue (22, 0, 28) et un champ de terre (22, 0, 38) (prefabs `Decor/ZoneBoue` et `Decor/ZoneTerre`, 8 × 6 m).

## À améliorer plus tard (notes de Benjamin, 2026-10-23)

Benjamin garde la saleté et l'écurie telles quelles tant qu'il n'a pas ses assets, mais veut les améliorer ensuite. Ce qui est provisoire :

- **Rendu de la boue** : des coques (copies plus épaisses des cubes du modèle) avec une texture de boue générée par code. Avec le vrai modèle de
  cheval (mesh, UV, SkinnedMeshRenderer) : remplacer les coques par un matériau ou un shader de saleté sur le cheval lui-même, avec un masque
  par zone (pattes, ventre, flancs, tête), éventuellement des gouttes et de la boue qui s'écaille en séchant.
- **Matières et sols** : la boue n'existe que dans les `ZoneSalissante` d'essai ; il manque une couche « Boue » sur le terrain, et la pluie qui
  détrempe les chemins (la météo changera la matière ou la force d'une zone).
- **Nettoyage** : l'eau du tuyau est illimitée (la brancher sur une source ou une citerne) ; le cheval mouillé après un lavage ; un autre rôle pour la
  brosse (pelage, lien avec le cheval).
- **Effets** : éclaboussures et boue qui coule du cheval qu'on lave ; boue qui s'effrite au galop ; saleté sur la tête, la queue, la selle.
- **Écurie** : les box et le bâtiment sont un blockout ; porte du box sans verrou ; pas encore dans la carte principale.

## Pas encore fait

Pas de sauvegarde (cheval, contenu de la mangeoire, saleté, selle) ; la santé n'a pas de conséquence ; auge d'eau dédiée plus petite ;
selle à vendre au magasin de matériel (il n'y a que celles des box) ; poussière qui s'envole en brossant ; la pluie qui détrempe les chemins (la météo changera la matière ou la force d'une `ZoneSalissante`) ; saleté du museau et de la tête ; l'écurie
n'existe que dans le bac à sable (pas dans la carte principale). Priorité du chantier : la physique et le ressenti (mémoire « Chevaux »).

## Identité (2026-11-05)

`ChevalIdentite.cs` : `Sexe` (jument ou étalon) et `AgeAns`, réglables sur le prefab, sinon tirés une fois (`agesPossibles` 3 à 12 ans) ; `Identite` les écrit sur la fiche. L'âge n'avance pas encore ; rien n'est sauvegardé, comme le reste du cheval.
- **Race (2026-11-08)** : `RaceCheval` (Quarter Horse, Paint, Appaloosa, Mustang, Shire ; une de plus s'ajoute à la fin), champ `race` sur le prefab (par défaut Quarter Horse), lu par `Cheval.Race`. Elle ne sert pour l'instant qu'à la photo de la fiche (`UI.md` « Photo par race ») ; pas de stats ni de robe par race encore (`Elevage.md` « Les races »). Relu le 2026-11-08.
