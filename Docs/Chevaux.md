# Chevaux : monter, allures, sauts

Dossier : `Assets/Ranch/Scripts/Chevaux/` (`Cheval`, `AnimationCheval`, `ObstacleSaut`, `BoxCheval`, `PorteBox`, `SupportSelle`, `BrosseBox`, `PosteLavage`, `RangementTuyau`, `LavageCheval`) ; la selle est dans `Scripts/Objets/Selle`.
Prefabs : `Prefabs/Chevaux/Cheval` (Cheval + AnimationCheval + BeteSauvage), `Prefabs/Chevaux/Carriere` (sol de sable
avec `SolPoussiereux`, lisses de 1,4 m, un cavaletti de 45 cm et un vertical de 95 cm, chacun avec `ObstacleSaut`).
Prefabs de l'écurie : `Prefabs/Chevaux/BoxEcurie`, `Prefabs/Chevaux/Ecurie` et `Prefabs/Chevaux/BrosseDuBox` (+ `Prefabs/Objets/Selle`), voir « Besoins et écurie » et « Entretien ».
Générateurs : `Editor/ConstructeurChevaux.cs` (cheval, carrière ; migration `AjoutCarriereCheval`) et `Editor/ConstructeurEcurie.cs`
(box, écurie, poste de lavage ; migrations « Chevaux : l'écurie, les portes et l'entretien (bac à sable) » et « Chevaux : agrandir les box et support de selle (bac à sable) », qui reconstruit les prefabs `BoxEcurie` et `Ecurie` à leur place, les mêmes fichiers).
Relu le 2026-10-31 ; bruit des sabots (`SabotsCheval`, `SonsSabots`) ajouté le 2026-10-26. Modèle animé (Quarter Horse, Blender) ajouté le 2026-10-25 : section « Modèle animé du cheval » ; pilotage écrit (`ChevalAnimation`) et migration de branchement sur le prefab `Cheval` écrite, à lancer depuis le menu.

## Cheval

- **Monter** : [E] « Monter sur… » — **seulement s'il est sellé** (voir « Entretien ») ; refusé avec la brouette, une poule, le tuyau, ou
  une bête au licol — sauf si elle est tenue au lasso : on l'emmène). Monter et descendre : un petit arc en `dureeMontee`. Le CharacterController du
  joueur est coupé et les colliders de ce qu'il porte sont ignorés par le corps du cheval.
- **Commandes** (lues dans `Cheval.Update`) :
  - [Z] le pas ; [Z] deux fois vite (`delaiDoubleAppui`) le trot, gardé tant que [Z] est tenu ;
  - [Maj] + [Z] le galop, après `delaiReaction` (0,5 s), avec un « élan » : accélération × (1 + `pousseeElan`), regard
    rejeté en arrière (`reculElan`), champ de vision qui s'ouvre (`champElan`) ; [Maj] lâché = retour à l'allure
    d'avant ;
  - lâcher [Z] : il ralentit sur son élan (`ralentissement`) ; [S] le freine (`freinage`) puis le fait reculer ;
  - [S] au galop (≥ `vitesseMinGlisse`, 7,5 m/s) : il **glisse** jusqu'à l'arrêt (arrêt glissé : plus il est éduqué, plus la glisse est longue et droite, voir `Education.md`) ;
  - [Q]/[D] tournent (degrés/s interpolés entre les allures, lissés par `douceurVirage`) ;
  - [Espace] saute, au sol et au-dessus de `vitesseMinSaut` (hauteur 1,3 m au galop, un quart de moins au trot : le
    vertical passe au galop, le cavaletti dès le trot, la lice jamais).
- **Allures** : tableau `allures` (Pas 1,8 m/s, Trot 4, Galop 9, avec leur virage).
- **Obstacles** : un BoxCast devant le poitrail (ou derrière la croupe en reculant) limite la vitesse pour s'arrêter
  à `margeObstacle` d'un mur ou d'une clôture, sauf la barre d'un `ObstacleSaut` (au cavalier de sauter). Bloqué de
  côté : il perd sa vitesse.
- **Descendre** : seulement au sol et sous `vitesseMaxDescente` ; à gauche, sinon à droite, sinon derrière (première
  place libre, CheckCapsule).
- **Le cavalier** (LateUpdate, après l'animation) : posé aux `yeuxCavalier` (enfant du modèle, ils suivent le dos)
  moins `Joueur.HauteurYeux` ; il tourne avec le cheval et regarde librement ; il reçoit une part du tangage et du
  roulis (`suiviTangage`, `suiviRoulis`) et du champ de vision au galop (`TangagePorte`, `RoulisPorte`, `ChampPorte`).
- `Consigne` : les commandes, affichées seulement à l'arrêt.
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
- **Le modèle** : 2 847 triangles (corps), 1 892 (crinière), 1 350 (queue), 260 par œil. **Pas d'UV** sur le corps, la crinière ni la queue : la couleur est dans les SOMMETS (chaque facette a sa couleur, dégradés aux chaussettes), lue par `Ranch/CouleurSommets` (URP : ombres reçues et projetées, lumières supplémentaires, brume ; `_Cull` à Off pour les crins, des rubans). Il mesure 0,57 m au garrot dans Blender : le prefab le met à l'échelle ×2,8 (nœud « Modele » : un dos à ~1,6 m, comme le cheval en cubes). Face à +Z. Crinière et queue ne projettent pas d'ombre. Boîtes englobantes élargies de 45 cm (cabrage, saut).
- **Squelette** : les 48 os du pack acheté « Western Horse » moins rênes, sangle et paupières (sans maillage), plus `eye_L` / `eye_R` (l'axe de l'os = la direction du regard). Hiérarchie : `root` > `pelvis` > `spine_1..4` > `neck_1`, `neck_2`, `head` (> `jaw`, oreilles, yeux) ; épaules `f_leg_1_L/R` sous `spine_4` ; pattes `f_leg_1..5` / `b_leg_1..5` ; queue `tail_1..6`. Rig Generic, Avatar créé depuis le modèle, pas d'optimisation des os (le regard les tourne).
- **Clips** (nom Unity « Squelette|<nom> ») : en boucle `idle_main` et `idle_eating` (12 s), `idle_look_left/right` (3,3 s), `walk`, `walk_back`, `turn_left`, `turn_right` (1,33 s), `trot` (0,7 s), `canter` (0,57 s), `gallop` (0,5 s) ; en un coup `rear` (2,9 s) et `jump_full` (1,1 s). **Chaque clip en boucle contient son image de fermeture** (la dernière image = la première) : ne PAS la retirer sous Unity ; écart mesuré à la jointure : 0,00 mm. Les sabots restent à moins de 2 cm sous le sol de la marche au galop (le saut descend de 3 cm).
- **`Cheval.controller`** (créé une fois) : paramètres `Vitesse` (m/s au sol), `Tourne` (-1 gauche, +1 droite, sur place), `Mange`, `Recule` (bool), `Cabre`, `Saute`, `RegardeGauche`, `RegardeDroite` (trigger). États : Repos (défaut), Marche (> 0,3), Trot (> 3), Canter (> 6), Galop (> 8), avec une marge de retour de 0,4 ; Manger, Recul, TourneGauche/Droite (immobile), Cabrage, Saut (retombe sur l'allure de la vitesse du moment), RegardGauche/Droite. Fondus de 0,2 s. **Galop direct** : le paramètre `Galop` (bool, `Cheval.GalopDemande`, [Maj] tenu) fait passer directement de Marche, Trot ou Canter à Galop (fondu 0,6 s : la marche se mélange au galop pendant le départ), sans suivre la vitesse ; tant qu'il est vrai, le galop ne retombe pas sur le canter (migration « Cheval : régler le contrôleur (galop direct, départ du saut) » pour un contrôleur déjà créé). Il est piloté par `ChevalAnimation` (plus bas).
- **Regard** : `RegardCheval` (sur la racine du prefab) tourne `eye_L` / `eye_R` vers `cible` (vide = devant), après l'Animator (LateUpdate), jusqu'à `limite` = 18° de leur direction de repos (vers l'extérieur, un peu devant et en bas : un cheval a les yeux sur les côtés, il ne peut pas loucher vers une cible loin devant). Direction de repos vérifiée en Unity : 0,0° d'écart avec la forme du globe ; la rotation vers une cible a été vérifiée (elle s'arrête à la limite). Pas de paupières (essayées sous Blender, retirées : mal faites) : le cheval ne cligne pas. La bouche est fermée dans le maillage : `jaw` ne fait que mâcher (0 à 10° quand il broute).
- **Broutage** (`idle_eating`) : pattes avant droites, cou en arc, museau à ~4 cm du sol dans Blender (×2,8 dans Unity). Le cou et la tête du modèle sont allongés (35 % et 20 %) par rapport au premier modèle pour que ce soit possible.
- **Exporter de nouveau** : dans Blender, enregistrer une copie de la scène (`QuarterHorse1_...`), puis `blender -b <copie>.blend --python Scripts/export_unity.py` (dossier `D:\Blender\Projects\MyRanch\Animals\Horses\`) : écrit `Horses/exports/` et copie `Cheval.fbx` + `Cheval_Iris.png` dans `Modeles/Cheval/` SANS toucher aux `.meta` : les réglages d'import (boucles, matériaux) restent. Ne pas renommer les clips (leur identifiant dépend de leur nom). Pour retoucher le cheval dans Blender : `Scripts/rig_pack.py` (son en-tête donne l'ordre de montage).
- **Branchement sur `Cheval`** (migration ci-dessus) : « ModeleAnime » (instance de `ChevalModele`) est posé sous la racine du prefab `Cheval` ; les cubes ne sont pas détruits, leurs `MeshRenderer` sont désactivés (le nœud « Modele » reste actif : `AnimationCheval` continue de le faire bouger, c'est de là que vient le tangage et le roulis du cavalier). Un nœud « DosSelle » est posé sur l'os `spine_2` à la hauteur du dos (champ `dosSelle` de `Cheval`, `positionSelle` mis à zéro) : la selle suit le vrai dos ; les yeux du cavalier (`yeuxCavalier`) sont déplacés sur le même os, à 0,88 m au-dessus de la selle. Pour revenir en arrière : supprimer « ModeleAnime », réactiver les rendus des cubes, remettre `dosSelle` vide et `positionSelle` à (0 ; 0,37 ; -0,1), ou restaurer la copie de `Sauvegardes/`.
- **`ChevalAnimation`** (racine du prefab `Cheval`, comme `PouleAnimation` pour la poule) envoie à l'Animator : `Vitesse` (vitesse au sol lissée), `Recule` (vitesse < -0,3), `Tourne` (`VitesseLacet` / 50 °/s, lissé), `Mange` (`Cheval.EnTrainDeManger` : à son râtelier ou son bac, et immobile ; il boit avec le même clip), `Saute` (quitte le sol en montant à plus de 1,5 m/s), `Cabre` (`Cabrage` passe 0,5). La vitesse envoyée au contrôleur est ramenée à celle des clips (`vitessesDesAllures` : pas du prefab `Cheval` -> 1,8 m/s, trot -> 4, galop -> 9, mélangée entre les deux ; les allures du prefab sont réglées à part : à 4 m/s, le pas faisait jouer le trot). Vitesse de lecture = cette vitesse / vitesse de l'allure de l'animation (marche 1,15, trot 2,7, canter ~5, galop ~9,5 m/s : vitesse du sabot posé dans le clip, mesurée sous Blender ×2,8 le 2026-10-25 ; bornes 0,6 à 1,6) : à régler à l'œil sur le prefab si les sabots glissent. Regard : monté, devant lui ; sinon il suit des yeux la tête du joueur à moins de 9 m (`RegardCheval.Viser`). **Saut** : le clip `jump_full` démarre accroupi (les postérieurs ne poussent qu'à 0,47 s de ses 1,1 s) alors que le cheval quitte le sol tout de suite ; le contrôleur y entre à 0,39 s (offset de la transition, fondu 0,08 s) et `ChevalAnimation` règle la vitesse de lecture pour que les sabots retouchent le sol au moment où le cheval retombe (temps en l'air = 2 v / g ; avec `hauteurSaut` 1,3 et g 20 : 0,72 s). Deux vitesses de lecture : jusqu'à `partContactAvant` (85 %) du temps en l'air, puis jusqu'à l'atterrissage : les antérieurs ne se mettent en position de contact (clip 0,70 s) qu'une fois le cheval près du sol, les postérieurs retouchent à 0,93 s. Pas d'animation pour la glisse d'arrêt, la ruade, la tension, le refus : le cheval continue son allure.
- **Perdu en attendant** : la saleté (coques de boue) et le pelage (plaques de poils) étaient posés sur les cubes ; `Salissure` et `Pelage` n'en créent plus sur un cube caché. La boue ne se voit donc plus, et le lavage se joue sans rien voir partir (les cases et les jauges marchent). À refaire sur le maillage (il faut des UV au corps).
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
- **Pas encore** : souffle, ébrouement, hennissement, saut, cabrage, chute, selle et mors ; les pas du joueur et des autres bêtes (même `SolSonore`).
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
- **À régler à l'œil** : rayons, masses et limites des articulations (tableau `Segments` dans `ChuteCheval`) ; durées ; `lancerJoueur`. Sans le modèle animé (cheval en cubes), seul le cavalier est projeté et le cheval reste étourdi 4 s.
- **Pas fait** : bruit et poussière de la chute, blessure qui dure (boiterie), animation « se relever » (il se redresse par interpolation), chute des chevaux sauvages ou sans cavalier, chute en sautant (un choc de face avec la clôture en l'air tombe aussi), dégâts au cavalier (pas de santé du joueur).

## ObstacleSaut

Deux chandeliers et une barre (Rigidbody cinématique). Le cheval la touche (`OnControllerColliderHit`) → `Renverser` :
physique activée, poussée selon sa vitesse, collision avec le cheval ignorée ; remise en place après
`dureeAvantRemise` (4 s).

## Besoins et écurie

- `Cheval` hérite d'`Animal` : **faim, soif, santé** (0-100), affichées en visant le cheval (`InterfaceJeu.DecrireCheval`).
  Baisse **beaucoup plus lente** que les bovins : faim vide en 1800 s (`secondesFaimPleineAVide`), soif en 2400 s
  (`secondesSoifPleineAVide`), contre 225 s et 300 s. Suit `Temps.MinutesEcoulees`. Réglages sur le prefab du cheval.
- **Santé** : comme les autres bêtes (`Animal.SanteGagnee`) : remonte (`gainSanteParMinute`) quand faim et soif sont au-dessus de
  `seuilBienNourri` ; perd `perteSante` toutes les 120 s si une jauge est à 0 (60 s si les deux). Elle n'a pas d'autre effet pour
  l'instant (le cheval ne meurt pas).
- **Pelage** (`Pelage`, sur le prefab) : emmêlement du poil par partie (encolure, dos, flancs, croupe), qui n'a rien à voir avec la saleté ; se brosse (mini-jeu), après lavage ; voir `Elevage.md` (« les soins »).
- **Seul dans son box** : sans cavalier (et monture finie), s'il est dans un `BoxCheval` et sous `seuilFaim`/`seuilSoif` (60), il va
  à `PlaceManger`, mange (retire du foin au `Ratelier`, `foinParPointDeFaim`), puis à `PlaceBac`, boit (retire de l'eau à
  l'`Abreuvoir`, `eauParPointDeSoif`), puis se repose 8 s. Il avance en injectant `avance/direction` dans le calcul normal de
  `Update` (même physique que monté). 15 s sans arriver = abandon. Dehors, il ne mange ni ne boit.
  **Vie de box** (2026-11-04) : sans besoin, il ne reste plus figé. À chaque essai (toutes les 4 à 12 s) il flâne une fois sur deux vers un point au hasard du box (`BoxCheval.PointAuHasard`, à 1 m des cloisons, 10 s au plus), sinon il reste en place. Au repos, il se tourne vers le joueur qui passe à moins de 7 m (`DistanceRegard`).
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
  - **Tuyau en main**, viser un cheval **dans son box** (porte ouverte : le vantail bloque la visée) : « Laver le cheval » ; hors du box : « Il
    doit être dans son box pour être lavé ». [E] lance `LavageCheval.Laver`.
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
