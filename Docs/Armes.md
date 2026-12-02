# Les armes : le pistolet (prototype)

Relu le 2026-12-02 (audit : l'arme d'un PNJ est accrochée à l'os de sa main) ; 2026-11-30 (création ; puis les PNJ armés : `ArmePnj`). Codé, compile ; les PNJ armés **pas encore vus en jeu**.

Benjamin (2026-11-30) : « la possibilité de ranger, positionner l'arme dans la main, de tirer, mettre des dégâts ; pour le prototype,
seulement l'arme de poing ». Le modèle est le **M1911 du pack « Low Poly Weapons VOL.1 »** (un prototype, remplacé plus tard).

## Décidé avec Benjamin (2026-11-30)

- **Une case d'inventaire** : le pistolet est un objet comme les autres ; sa touche (1 à 6) le sort dans la main, la même le range.
- **Clic droit tenu = viser** (l'arme vient au centre, à deux mains, la vue se resserre, le tir est précis) ; **clic gauche = tirer**
  (sans viser aussi, moins précis). Un coup par clic.
- **Chargeur + [R]** : 7 balles, [R] recharge (1,6 s) ; **réserve illimitée** pour le prototype (pas de boîtes de balles).
- **Ça tue** : assez de balles = mort ; le corps reste au sol. Les conséquences (shérif…) viendront après.

## Les classes

- **`Pistolet`** (`Scripts/Objets`, hérite d'`ObjetTenu`, `TypeObjet.Pistolet`) : tenu devant la caméra à `positionEnMain` (la hanche,
  à droite) ; en visant, au centre (`distanceVisee` 0,3 m, les organes de visée à `sousLOeil` sous l'œil, `hauteurMire` mesurée sur le
  modèle), en `dureeVisee` 0,16 s, champ de vision − `zoomVisee` (12°, `Joueur.ZoomVisee`). **La main** : `PriseEnMain` réglée par le
  script (`poignetDroit`, `doigtsDroits` ; en visant, deux mains : `poignetGaucheVisee`) ; `CorpsJoueur` amène les bras dessus.
  - **Le tir** : du centre de l'écran (le viseur), écart au hasard `dispersion` (3° sans viser, 0,35° en visant) ; le premier obstacle
    qui n'est pas le joueur (`portee` 80 m). **Un PNJ** : sa capsule fait 1 m de large, la balle doit passer à moins de 20 cm d'un **os
    de son corps** (tête, cou, buste, hanches, bras, jambes), sinon elle continue ; **la tête** : à moins de `rayonTete` (13 cm) de
    l'os Head. Dégâts `degatsCorps` 40 (3 balles tuent une vie pleine), `degatsTete` 100 (une balle). Un décor : une trace de balle
    (les 40 dernières restent) et la bouffée de l'impact (`EffetCoup`).
  - **Le recul** : le regard monte (`reculRegard` 2,2° sans viser, 1,4° en visant ; il y reste, `Joueur.Recul`) ; l'arme recule et se
    relève puis revient (`reculArme`, `releveArme`, `retourRecul`).
  - **L'éclair** (lumière + petite flamme au bout du canon, 0,045 s) ; **le son** : `sonTir` (vide : un son FABRIQUÉ par le code,
    provisoire) ; clic à vide, clics du rechargement.
  - **Le bruit** : `bruitTir` (force 0,95, portée 90 m) : `Bruits.Emettre`, les bêtes ont peur (`Peur.md`).
  - `Evenement` (texte de chaque tir, pour l'essai), `Impact` (un décor touché).
- **`Vie`** : `Encaisser(dégâts, frappeur, mortel)` ; un coup **mortel** (une balle) qui met la vie à 0 → **`Mort`** (il reste au sol,
  `ResteAuSol`), événement `Meurt` ; la garde ne protège pas d'une balle ; une balle tue aussi un K.O. Les poings ne tuent pas.
- **`CombattantPnj.PrendreCoup(…, arme)`** : une balle = une agression qui s'entend de loin (délit, bruit 40 m) ; touché, il **fuit**
  (on ne charge pas un homme armé), sauf ceux qui ne fuient jamais (`NeFuitPas`, les hommes de main) ; **mort** (`Mourir`) : au sol
  (Dying_1), un **MEURTRE** déclaré aux témoins (`GenreDelit.Meurtre`, clan du lieu −30, bruit 40 m) ; plus de regard, de témoin, de
  cerveau, de promenade, de dialogue ni de routine (éteints ; `Remettre` les rallume, pour l'essai). Pas de renommée « bagarre gagnée ».
- **`EcranArme`** (`Scripts/UI`) : tant que l'arme est en main, une barrette par balle en bas à droite (pleine / tirée) et un trait qui
  se remplit pendant le rechargement. Aucun texte.
- **`InventaireJoueur.NouveauPistolet`** : `ReglagesRanch.prefabPistolet` (section « Armes »), sinon un pistolet de la scène, sinon (éditeur)
  le prefab.
- **Sauvegarde** : les pistolets de l'inventaire, des rangements et posés au sol, avec **les balles du chargeur** (`ObjetSauve.balles`,
  −1 = absent : plein ; `pistoletsSauves`).

## Sous la menace : les options en visant quelqu'un (2026-11-30)

Benjamin : « le système d'interaction avec la molette : quand on a l'arme en main et qu'on vise un clan qui veut nous braquer, des options
qu'on peut choisir ; on peut intimider… un peu à la Red Dead ou à la GTA ». **Décidé** : la colonne apparaît **tout de suite en visant**
(clic droit tenu sur une personne) ; on commence par **les hommes du racket** ; deux options : **« Intimider »** et **« Ordonner de
partir »** (« Mains en l'air » et « Vider la caisse », proposées, pas retenues). **LE JOUEUR NE BRAQUE JAMAIS** (Benjamin, même jour :
« le joueur ne pourra pas braquer dans le jeu ; je parlais des clans qui viennent racketter nos commerces ») : pas de braquage de boutique.
**Tant que le joueur vise, aucun PNJ ne lui lance de dialogue** (même jour : « j'étais en train de viser et le dialogue apparaît et
coupe tout le gameplay ») : `Pistolet.JoueurVise` bloque `VendeurMenu.Aborder` ; le racket se tient « en joue » dès que le joueur vise à
moins de 15 m du chef (même pas pile sur l'un d'eux) ; « Ordonner de partir » : ils partent sans un mot.
- **`Menace`** (`Scripts/Combat`) : `IMenacable` (une situation qui propose ses options pour la personne visée : `OptionsSousLaMenace`),
  `Inscrire` / `Retirer`, `EnCours` et `Vise` (qui est tenu en joue), `EstVise(pnj)`. L'arme ne sait pas qui est là.
- **L'OUVERTURE : l'option B de la maquette** (2026-11-30, maquette « Menu de l'arme » : A tout de suite, B à la touche, C une touche
  par option ; Benjamin : « l'option B m'intéresse plus ») : en visant quelqu'un qui a des options, **son nom et un petit losange or
  au-dessus de sa tête** et une **touche E discrète** à droite du viseur (`MarqueCible`), la colonne FERMÉE ; **[E] l'ouvre** ;
  molette ; [E] fait l'option ; une autre personne visée : la colonne se referme. Plus de menu qui s'ouvre quand on veut juste tirer.
- **L'IDÉE DE FOND** (Benjamin, même jour : « en game design, c'est : quand on tient un objet et qu'on veut faire quelque chose avec cet
  objet au PNJ ») : un OBJET TENU + un PNJ visé = des options avec cet objet sur lui (B : repère, [E], colonne). Aujourd'hui seulement
  l'arme (le racket) ; les autres objets et leurs options : à décider avec lui, un par un.
- **`Pistolet.GererMenace`** : en visant, la personne au centre de la vue (un PNJ vivant, son corps près du rayon, à moins de
  `porteeMenace` 25 m) ; ses options dans la colonne (`ChoixActions`), ouverte par [E] (ci-dessus) ; molette pour choisir,
  **[E]** pour la faire (et « Retour ») ; le clic gauche tire toujours. `DefaultExecutionOrder(-20)` : avant `Interaction`, qui laisse la
  colonne tranquille tant que `Menace.EnCours` (et [E] ne « parle » pas au chef).
- **Le racket** (`RacketClan`, `IMenacable`) : options seulement pendant leur venue (arrivée, en place, face-à-face), pas en bagarre, pas
  sur un homme au sol ou assis. **Tenus en joue** : ils ne parlent plus, la tension ne monte plus, ils regardent le joueur ; baissée,
  le face-à-face reprend.
- **LE BRAS DE FER** (2026-11-30, Benjamin : « ma renommée est à zéro, comment ça se fait qu'ils partent ? il faudrait un échange, de la
  tension » ; choisi : bras de fer + phrases courtes à l'écran) : tenus en joue (le joueur vise à moins de 15 m du chef, ou l'un d'eux),
  le chef lâche une **phrase courte en bas de l'écran** (`SousTitre` : nom + phrase, quelques secondes, sans choix ni souris : le jeu
  continue) ; ils **avancent d'un pas** (`longueurPas` 0,9 m, en marchant) toutes les `secondesParPas` (2,4 s ; ×0,55 une fois
  énervés), une phrase un pas sur deux ; le chef à `distanceDesarmer` (1,7 m) : « Donne-moi ça ! », il se jette sur lui et c'est
  **la bagarre** ; **le joueur garde son arme en main** (2026-11-30, Benjamin : « il prend direct ses poings, je ne veux pas » : plus de
  désarmement forcé). Selon la renommée, ils avancent, tiennent leur place ou reculent (`CommercesPossedes.md`, « La renommée se sent »). Le joueur baisse l'arme : « Voilà. Sois raisonnable. », le face-à-face reprend. Il peut aussi tirer (la bagarre).
  - **« Ordonner de partir »** : seulement à partir de `renommeeOrdonner` (25, FICTIF) : ils s'en vont (« D'accord, d'accord… On s'en
    va. ») ; en dessous : **refus** (« Et sinon quoi ? ») et un pas tout de suite.
  - **« Intimider »** : chance = renommée ÷ `renommeeIntimiderSur` (60) : **0 de renommée, aucune chance** ; réussi : ils **détalent en
    courant** (« OK ! OK ! On se casse ! », renommée + `renommeeIntimider` 1, `Humiliations` + 1) ; raté : « T'as pas les tripes. », ils
    s'énervent et avancent plus vite.
  - Leurs phrases sont des champs de la boutique (`phrasesEnJoue`, `phrasesAvancent`, `phrasesRefus`, `phrasesIntimiderRate`,
    `phrasesPartent`, `phrasesDetalent`, `phraseDesarme`, `phraseBaisse`), traduites dans `anglais.txt`. Journal : chaque phrase, chaque
    pas (la distance du chef), chaque option et la renommée.
  - (La 1re version, le même jour : Intimider à 55 % sans renommée et Ordonner toujours réussi : « ils partent tout simplement, pas de
    tension » : remplacée.)
- Essai : la scène du racket (« TOUT LANCER : acheter un commerce ») donne le pistolet dans une case libre au lancement.

- **Tous les PNJ prennent les balles** (2026-11-30, Benjamin : « il n'y a que le chef qui prend des dégâts ») : le gros bras et le
  guetteur n'ont plus de `VendeurMenu` (retiré pour qu'ils ne parlent pas) et `DialoguePnj.RacineDe` (« le PNJ entier ») rendait le
  morceau touché : la balle comptait comme un décor. `RacineDe` se replie maintenant sur son corps (`CorpsPnj`), puis son rôle d'homme de
  main (`HommeDeMain`). La scène du racket écrit aussi chaque tir dans son journal (« arme : … »).

## Les PNJ armés : `ArmePnj` (2026-11-30)

Benjamin : « que l'employé qui a l'arme puisse braquer les clans et se défendre ; arme aussi ceux qui rackettent ; dans tous les cas ils
sont armés et braquent ; ce qui change avec la renommée, c'est quand ils sont intimidés et quand ils peuvent tirer ; je veux voir une
situation où ça dégénère ». `Combat/ArmePnj.cs`, posé par code (`ArmePnj.De`) ; il ne décide rien : celui qui le commande choisit.
- `Sortir` / `Ranger` : une copie du pistolet du joueur (`ReglagesRanch.prefabPistolet`, ses scripts et collisions retirés, créée
  inactive) ACCROCHÉE à l'os de sa main droite (enfant de l'os, audit 2026-12-02) et orientée chaque image : canon vers le sol, ou vers sa cible.
- `Braquer(cible)` : le bras tendu par IK (`GestePnj.PoserBras`, épaule → poitrine de la cible), le canon sur elle ; il se tourne vers
  elle (pas pendant un pas qu'on lui fait faire) ; son corps est à lui (`CorpsPnj.Suspendre`) et il ne se bat plus aux poings
  (`CombattantPnj.Cesser`) ; touché, il encaisse sans fuir ni charger (`CombattantPnj.PrendreCoup` le laisse au commandant).
- `Feu(cible)` : un tir toutes les `cadenceTirPnj` (0,9 s ± 20 %), après `delaiPremierTirPnj` ; touche selon la distance
  (`precisionPnjPres` 60 % à 3 m → `precisionPnjLoin` 15 % à 25 m) ; raté, la balle part à côté et peut toucher quelqu'un d'autre ; le
  décor l'arrête (trace, poussière). Sur un PNJ : `degatsBallePnj` 40 (tête `chanceTetePnj` 10 % : 100), il peut mourir ; sur le
  JOUEUR : `degatsBalleJoueur` 25, **K.O. à 0, pas la mort** (pas encore de mort du joueur). Le son fabriqué du pistolet, l'éclair,
  un bruit déclaré, et la conversation coupée. K.O. ou mort : l'arme lui échappe (rangée). Toutes les valeurs : `ReglagesRanch > Armes`.
- Le racket s'en sert : `CommercesPossedes.md`, « Armés ».

## Le prefab

« Outils et debug › Créer des objets › **Pistolet** » (`SceneEssaiArme.cs`) : `Prefabs/Objets/Pistolet`, créé une fois, jamais écrasé.
Le M1911 a le canon vers −Z (son chien, « Hammer », est vers +Z) : demi-tour, **canon vers +Z** (vérifié par la place du chien) ; mis à
21 cm s'il n'est pas à l'échelle ; **la crosse à l'origine** (là où est la main) ; « Bouche » au bout du canon ; une boîte pour le
reprendre posé ([E]) ; son image d'inventaire. Relié dans `ReglagesRanch.prefabPistolet` s'il est vide. La console dit ses dimensions.

## Essayer

« Outils et debug › Tester en jeu › **TOUT LANCER : l'arme de poing** » : la scène `Essais/Arme.unity` (faite une fois, puis rouverte ;
« Refaire la scène de l'arme » la reconstruit), Play ; le pistolet est donné **en main, case 1** (`EssaiArme`). Trois **cibles** à 10,
20 et 40 m (un rond rouge au centre), trois **habitants** qui se promènent (peureux, dur, tranquille). Onglet **« Arme »** de la
fenêtre de debug [F8] : balles, visée, tirs / touchés / à la tête / morts, la vie de chaque habitant ; « Relever tout le monde »,
« Chargeur plein », « Redonner le pistolet ». Journal **`Logs/Tests/arme.txt`** : chaque tir (ce qu'il touche, distance, tête ou corps,
vie avant → après, écart), et sur une cible la distance du trou au centre.

## Ce qui n'est pas sauvegardé (à valider avec Benjamin)

- **Un PNJ tué** : les PNJ n'ont pas encore de sauvegarde de leur état ; rechargé, il est vivant.

## Pas encore

- Le vrai son du tir ; l'animation du corps (les bras suivent l'arme par cinématique inverse, pas de clip de tir) ; régler la prise en
  main à l'œil (atelier de prise en main, `Outils.md`).
- Les PNJ qui réagissent à une arme SORTIE et à un coup de feu en l'air (la loi : « sortir une arme fait réagir les PNJ, on ne peut pas
  la sortir partout ; tuer devant un témoin → il appelle le shérif, qui arrive », `ClansMecaniques.md`) ; le shérif.
- ~~Les PNJ armés~~ : faits le 2026-11-30 (`ArmePnj`, prototype) ; reste : une vraie animation de visée et de tir, se mettre à couvert,
  recharger ; la mort du joueur.
- Les balles comptées et achetées, l'armurerie (aux Hill, armes basiques ; les bonnes armes chez les Reed) ; les autres armes du pack.
- Tirer sur les bêtes, les véhicules ; tirer depuis un cheval ou une voiture.
