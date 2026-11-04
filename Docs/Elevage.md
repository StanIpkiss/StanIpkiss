# Élevage du cheval : du sauvage au cheval éduqué (conception ; voir d'abord la RÈGLE du 2026-10-29)

Statut : **réflexion avec Benjamin, 2026-11-02 ; la première étape du débourrage (l'APPROCHE) est codée le 2026-11-03**, le reste n'existe pas encore (sauf ce qui est dit « existe déjà »). Complète `Education.md` (l'éducation pour la compétition, le particulier,
le centre équestre), `Chevaux.md` (le cheval, l'écurie, les soins), `Animaux.md` (`BeteSauvage`, le lasso).

> **ÉLEVAGE RETIRÉ le 2026-11-04 (Benjamin).** Obéissance, Mener, Saut (compétences), leurs séances (`SeanceElevage`, `SeanceMener`, `SeanceSelle`, `SeanceSaut`, `SeanceAmeliorationSaut`), `MiniJeuSelle`, `MenerEnMain`, l'amélioration du saut, le cheval déchaîné, la selle refusée, la désobéissance et la résistance en selle n'existent plus (copies : `Sauvegardes/Elevage-retire-2026-11-04`). Tout ce qui en parle plus bas est de l'histoire. Aujourd'hui : un cheval sauvage se calme (approche), se débourre (rodéo), puis se monte, court et saute, **toutes ses stats au plus bas** (`StatsCheval.auPlusBas` : 20 s de galop, vitesse ×0,7, vie 40 ; saut limité à 78 cm : `sautMaladroit`). Mené à la longe, il suit sans lutter. Les compétences de **compétition** (arrêt glissé…) restent, sans condition d'élevage.

## Le lasso sur un cheval (Benjamin, 2026-11-04) — remplace la section « Le débourrage au lasso » plus bas

Pas comme un taureau : plus de clics, plus de charge, plus de joueur renversé (`DebatCheval` retiré ; copie dans `Sauvegardes/Elevage-retire-2026-11-04`).
- **À soi** (`Etat.Tenu`) : il ne s'excite pas et reste là ; **tenir le clic gauche le tire vers soi**, au pas (`SuivreTenu`). Corde tendue, il suit. Clic droit : lâché.
- **Sauvage** (`AuBoutDeLaCorde`) : il sursaute, puis tire par à-coups (`vitesseTraction`, `dureeTraction`, `pauseTraction`, bloc Approche) sans se libérer. La corde **raccourcit quand le joueur vient vers lui** (2,5 m au moins). L'approche marche pareil : zone, tremblement, [H], gestes, caresse, calme. Le joueur agité le fait paniquer (`dureePanique`) : il tire fort, entraîne le joueur et perd du calme. Calmé : il n'est plus sauvage, la corde revient, et il reste à le débourrer (rodéo). Clic droit : il s'enfuit.

## NOUVELLE MÉCANIQUE (Benjamin, 2026-11-04) — s'approcher, monter, tenir : en cours

Benjamin : les exercices actuels sont pénibles (au Mener, le cheval se débat tout le temps), on change de mécanique. Prévu : **1. s'approcher doucement** sans lui faire peur, **2. le monter**, **3. un exercice avant / arrière** pour tenir dessus. Les points encore à trancher : ce qui remplace quoi (Mener, Accepter la selle, le lasso), où ça se passe, la règle des 30 % d'Obéissance.

**Étape 1 codée : l'approche** (`ApprocheSauvage`, bloc « Approche » de `BeteSauvage`, chevaux seulement ; les autres bêtes gardent `distanceFuite`), refaite le même jour : une première version à tension cumulée sur 15 m n'a rien donné à l'essai de Benjamin (cause probable : un cheval qui n'était pas sauvage, non prouvée). Sur PC, pas de vibration de manette : **l'écran tremble** (`Joueur.SecousseCamera`, `secousseMax` 0,6°), « plus ça tremble, plus tu gères pas ». Aucune jauge ni texte.
- **Une zone** (`rayonZone` 8 m) : le joueur y est **agité** (au-dessus de `vitesseDouce` 2,6 m/s : marche, sprint) pendant `patience` 0,2 s : il s'enfuit, puis se calme après `dureeFuite` même si le joueur est près. Pas orienté vers le joueur (Benjamin, 2026-11-04 : « il faut qu'il fasse sa vie ») : seule sa tête le suit (`ChevalAnimation.Regarder`), et il **n'est pas à l'aise** (même jour : « un cheval sauvage ne se laisse pas trop approcher »). **Chaque réaction a une cause** (Benjamin : « il bouge dans tous les sens, il bouge vite vers le joueur, après il repart ») : figé, il surveille ; le joueur s'est rapproché de `avanceJoueur` 1,2 m depuis sa dernière réaction (`repitReaction` 1,2 s au moins) : il **s'écarte** de lui **de profil** (`longueurEcart` 1,4 m à `vitesseEcart` 2 m/s, en tournant à `virageEcart` 80°/s, dans la direction de biais qui lui demande le moins de tourner : droit à l'opposé, il tournait les fesses au joueur ; jamais vers lui), dans un petit périmètre (`rayonNerveux` 2,5 m autour de l'endroit où il était quand le joueur est entré, `Ancre`) ; au bord il glisse sur le côté, **acculé** il se cabre. Joueur derrière lui à moins de `distanceRuade` 3,5 m : **ruade** ; à moins de `distanceCabre` 4 m : cabrage possible (`chanceCabre` 0,25) ; un geste fort toutes les `repitGesteFort` 6-10 s au plus. **Le râle est à part et rare** (`intervalleRale` 8-14 s). Moins de tout à mesure que `Calme` monte. (Essayés puis retirés : s'écarter sans cesse, on ne le rattrapait jamais ; piétiner et sursauter au hasard ; un râle toutes les 2-4 s.) Il s'arrête vraiment une fois confiant.
- **Tension** (0-1) qui va, à `reactivite` 1,2/s, vers 0 à l'arrêt, `tensionDouce` 0,5 à pas doux, 1 agité. Fait trembler l'écran ; lentement, il ne part jamais.
- **Lui parler doucement** (2026-11-04, à l'essai) : dans la zone, un appui sur [H] (`toucheApaiser`), toutes les `delaiApaiser` 2 s : pendant `dureeApaise` 1,5 s, le tremblement baisse (`partApaisee` 0,3 de `tensionDouce`, deux fois plus vite) et il faut avancer deux fois plus pour qu'il réagisse. Agité, [H] ne sert à rien. Il reste sauvage : il répond parfois d'un râle (`chanceRaleApaise` 0,35, pas plus d'un toutes les 3 s), et il réagit toujours aux avances. **Repère à l'écran** (`RepereApaiser`, demandé par Benjamin, exception à « aucun texte d'aide ») : en bas à droite de l'inventaire, la touche dans un carré et « Calmer le cheval » ; grisé après un appui, clair quand on peut appuyer de nouveau.
- **Tout près** (`distanceContact` 2,6 m) : « Caresser » s'allume dans la roue, sans attendre (`PeutCaresser`) ; si son bras n'atteint pas le cheval, le joueur fait les pas qui manquent (une fois par caresse : `vitesseRapprocheCaresse`, `distancePourCaresser` 0,7 m ; il s'arrête aussi s'il bute). Il reste nerveux jusque-là, et il le dit (un râle dans la seconde) ; **c'est la caresse qui l'apaise** (`Confiant` : il s'arrête, plus de gestes , tête basse dès le début, pour qu'on voie qu'elle prend). (Avant : il fallait rester immobile 1,2 s, et la roue, lue à son ouverture, restait grisée.)
- **Calme, la jauge invisible** : la caresse dure tant que le joueur reste là sans bouger ; bouger y met fin, le calme acquis reste ; il souffle à chaque quart du chemin, et elle remplit `Calme` en `dureeCaresse` 3 à 8 s selon le **tempérament** du cheval (`temperament` -1 : tiré au sort). Une fuite en reprend `perteFuite` 25 %. Pleine : il souffle et il n'est plus sauvage (`Cheval.AccepterLeCavalier`).

**Étape 2 codée : le rodéo** (`RodeoCheval`, bloc de `Cheval`). Calmé, il est `ADebourrer` : il se monte à cru ([E], sans selle). Il **galope** en changeant de direction (`dureeDirection` 0,5-1,2 s ; devant un obstacle il tourne, et le freinage automatique joue : il ne percute rien) et se débat par **coups violents et lisibles** (Benjamin : « il faut vraiment que ça cabre ») : il casse son élan (`vitesseEnCoup` 3 m/s, plus de virage), bascule d'un coup (`montee` 0,22 s) vers l'arrière (`angleCabre` 30°, le joueur voit presque le ciel : regard -51°, caméra 0,9 m en arrière et vers le haut, champ +13°) ou vers l'avant (`angleAvant` 26°, il voit presque les sabots : regard +49°, caméra 0,5 m en avant et 0,3 m vers le bas, champ -12° ; constantes `RegardRodeo…`, `AvanceRodeo`, `ReculRodeo`, `ChampRodeo`), y reste jusqu'à la réponse (`tenueMax` 1,3 s au plus), retombe (`retombee` 0,3 s, choc à l'écran) et repart au galop (`galopEntreCoups` 0,6-1,2 s). L'écran tremble tout du long (`secousseGalop`). Le joueur répond dans les `tempsPourRepondre` 1,5 s, dans le sens du cheval : **[Z] quand il part vers l'avant, [S] quand il part vers l'arrière** (case `compenser` pour inverser); une mauvaise touche dans les 0,25 premières secondes ne compte pas. Une touche déjà enfoncée compte (la gardée d'un coup au suivant, du même côté, prenait « trop tard » : banc `ChevalRodeo`, 3 erreurs en 5 coups sans se tromper) ; un nouvel appui sur la bonne compte toujours, même si l'autre n'est pas relâchée ; la mauvaise ne compte que si on l'enfonce sans la bonne. **Le bon geste se voit** : il renonce et retombe aussitôt, et un point de l'objectif se remplit. `reussitesATenir` 3 réussites : débourré (objectif « Rester sur le cheval » coché ; à 6 s de temps tenu, le 3e point ne s'allumait jamais : on gagnait à 2 sur 3). Une erreur (mauvaise touche, trop tard ; écran secoué, râle) retire une réussite ; `erreursPourTomber` 2 : éjecté (`Ejecter`), il peut remonter. On ne descend pas pendant le rodéo. Tout cheval qui n'est pas sauvage se monte, avec ou sans selle ; une selle en main, [E] le selle d'abord. **Défaut trouvé le 2026-11-04** : à Obéissance < 30, la règle « il se déchaîne et éjecte » s'appliquait pendant le rodéo : éjecté en 2-3,5 s quoi que fasse le joueur, et le rodéo continuait sans cavalier. **L'Obéissance ne décide plus rien** (Benjamin : l'élevage est refait, elle sera retirée) : `PeutEtreMonte` est toujours vrai ; `Ejecter` arrête le rodéo. La console note chaque coup (sens, verdict, moment, touches reçues) et l'éjection. Débogage : « À débourrer (rodéo) » dans « Ranch > Débogage > Élevage ».
- **Débogage** : anneau au sol autour du cheval sauvage (`zoneVisible`, vert → rouge selon la tension) ; « Ranch > Débogage > Élevage » : cases « Sauvage (approche) » et « Voir sa zone », calme et temps de caresse ; la console note l'entrée dans la zone et la fuite, avec la vitesse. **Pas essayé** (essai sans banc) ; le banc `ChevalSauvageRond` décrit l'ancien comportement (fuite à 8 m).

## RÈGLE (Benjamin, 2026-10-29) — achetés débourrés, sauvages au lasso

- **Un cheval acheté est déjà débourré** : il se monte tout de suite, aucun débourrage à faire.
- **Un cheval sauvage se débourre en jouant avec le lasso** : c'est le lasso qui sert de débourrage (comment exactement : à décider avec Benjamin).
- Conséquence : le débourrage « en étapes dans le rond » ci-dessous (approche, caresse, licol, selle, premier cavalier) **n'est plus le plan**. L'approche
  refaite le 2026-10-29 ne fonctionnait pas pour Benjamin (« ça ne fonctionne pas du tout »). Le licol et la longe restent (équipement et mener le cheval).
- **Code supprimé le 2026-10-29** (demande de Benjamin) : `Debourrage`, `ApprocheDebourrage` et leurs essais (`DebourrageApproche`, `DebourrageEtat`,
  `DebourrageRuade`, `JoueurCaresse`) ; avec eux, la ruade du cheval pas débourré et la caresse « en étapes ». `Cheval.EstDebourre` = pas sauvage.
  Gardés : le rond (`RondDebourrage`, un enclos), `Cheval.Pilote…` (la longe s'en sert), la main qui caresse (`PoserMainQuiCaresse`, caresse ordinaire).
- **Le cheval du rond est un cheval SAUVAGE** (`BeteSauvage`, case « Sauvage ») : il flâne, s'enfuit quand on approche à moins de 8 m, et ne se laisse pas
  approcher ; sa roue est grisée (« Il est sauvage »), [E] ne le monte pas. C'est l'état qu'il garde jusqu'au débourrage au lasso. Dans un rond, il longe la
  clôture au lieu de s'y coincer (`BeteSauvage.poidsObstacles` 6 ; à 3, il restait face à la clôture et se laissait approcher à 1 m). Banc
  `ChevalSauvageRond` : on marche vers lui 8 s depuis le bord, il fait le tour, jamais à moins de 4,3 m.
- **Un cheval acheté se comporte normalement** : dans le code, tout cheval qui n'est pas sauvage est débourré (`Cheval.EstDebourre = !Sauvage`), sans
  autre condition. Il n'y a pas encore de vendeur de chevaux : les chevaux « achetés » sont ceux qu'on a (box, carrière). Banc `ChevauxAchetes` (scène de
  Benjamin, rien de forcé) : les 4 chevaux hors du rond ne sont pas sauvages, sont débourrés, se caressent ; [E] dit « Il faut une selle (dans le box) »
  ou « Monter sur le cheval » ; celui du box ne bouge pas avec le joueur à 1 m, se caresse, se selle avec la selle du box et se monte. Remarque : un
  « ChevalBox2 (1) » est hors de tout box dans BacASable (une copie ?).
- **Le débourrage au lasso** (2026-10-29, `BeteSauvage`, section « Cheval au lasso » `debatCheval`) : pris au lasso, un cheval sauvage se débat comme les
  autres bêtes, mais plus brusquement. Il enchaîne au hasard (`poidsTirerChargerTourner`) : **tirer** (tire et rue) ; **charger** : il se cabre
  `dureeAvantCharge` 0,7 s (le signe), puis fonce à `vitesseCharge` 6 m/s, en ne corrigeant sa course que `dureeCorrection` 0,1 s ; le joueur à moins de
  `distanceImpact` 0,8 m de son corps est **renversé** (`ChuteJoueur`, `perteImpact` 0,12 de maîtrise ; à terre, les clics ne comptent plus et la maîtrise
  baisse × `perteAuSol` 2) ; un pas de côté quand il s'élance l'évite ; **tourner** : il galope en rond autour du joueur au bout de la corde
  (`dureeTour` 3-4,5 s, `vitesseTour` 6 m/s). Sa maîtrise est à part (`maitriseDepart` 0,35, `gainParClic` 0,02, `perteParSeconde` 0,06) : avec celle des
  autres bêtes il se libérait en 3-4 s. Maîtrisé : plus sauvage, donc débourré ([E] demande la selle). Banc `DebourrageLasso` : immobile, la charge renverse
  (1 sur 1) ; pas de côté à la vitesse de la marche : charges évitées (2 sur 2) ; il tourne jusqu'à 524° d'affilée à ~5 m ; 7 clics/s : maîtrisé en ~10 s.
  Joué par Benjamin : « ça fonctionne ».
- **Menaçant** (Benjamin, 2026-10-29 : « si je m'approche, il s'éloigne ; il peut s'éloigner, mais ensuite il doit l'attaquer ») : à la fin d'un coup
  « tirer » (il s'éloigne) ou « tourner », si le joueur est à moins de `distanceMenace` (4 m) ou s'est approché de plus de `approcheMenace` (0,8 m) pendant
  ce coup, il charge (`probaAttaque` 85 %). Le joueur à moins de 4 m pendant qu'il s'éloigne : il cesse aussitôt (après 0,5 s) et passe à l'attaque ; à
  moins de `distanceCoupeTour` (2,5 m) pendant un tour : il coupe son tour. Banc : après s'être éloigné, il charge 3 fois sur 4 ; le joueur qui s'approche
  pendant qu'il s'éloigne : chargé 1 fois sur 1 ; 4 charges en 30 s.
- **Il ne traverse pas les obstacles** : sa capsule n'est qu'au milieu de son corps, la tête et la croupe passaient à travers la clôture du rond (69 cm au
  plus). Avant chaque pas, une sphère au poitrail (+1,1 m) et à la croupe (−1 m) lancées dans le sens du pas : un obstacle, il glisse le long ; en pivotant,
  il ne tourne pas plus si l'une d'elles y entrerait (`BeteSauvage`, pour un cheval). Banc : 0 à 6 cm au-delà des lisses (dans leur épaisseur).
- **Bousculé, le joueur lâche** (Benjamin, 2026-10-29) : une charge qui le renverse défait le lasso (le cheval s'enfuit, la corde revient) ; il faut le
  reprendre. (`perteImpact` retiré.) Banc `DebourrageLasso` : renversé → libéré aussitôt.
- **Un cheval qui se cabre ne court pas** (Benjamin, 2026-10-29 : il se cabrait en courant). Le cabrage est déclenché un instant (`Cheval.Cabrage`) et
  l'animation `rear` (2,9 s) le joue en entier : le signe avant la charge dure au moins ce clip (`ChevalAnimation.DureeCabrage`), la charge ne part que
  quand il est retombé, et **tant que `ChevalAnimation.SeCabre`** (le clip joue, ou on y va), BeteSauvage ne le déplace pas, quel que soit son coup (il se
  tourne seulement). Banc : 181 images de cabrage, 0 m/s.
- **Migration à lancer** (scène BacASable) : « Ranch > Migrations > Chevaux : retirer le débourrage (le cheval du rond devient sauvage) » : retire le
  composant supprimé (script manquant) du cheval du rond et coche « Sauvage ». Le générateur pose désormais un cheval sauvage dans le rond.
- Ce qui suit dans cette fiche (cycle de vie, débourrage en étapes, mini-jeux) est l'ancien plan, gardé pour mémoire : **cette règle passe avant**.

## Le cycle de vie d'un cheval

1. **Sauvage** : en liberté, il fuit le joueur, se débat au lasso (existe déjà : `BeteSauvage`, `IApprivoisable`).
2. **Capturé ou acheté** : il arrive au ranch (lasso, ou chez l'éleveur, voir plus bas).
3. **Débourrage** : le dressage de base, par **étapes successives** (voir plus bas). Un cheval sauvage ne se monte pas.
4. **Cheval monté** : débourré, il se laisse seller et monter, il connaît les allures de base.
5. **Éducation** : pour la compétition, le particulier ou le centre équestre (`Education.md`).
6. **Vente** à l'acheteur qui correspond à son profil.

Décisions de Benjamin (2026-11-02) :
- **Le débourrage est obligatoire avant l'éducation** : un cheval sauvage ou à moitié débourré ne peut pas faire de séance (`FicheCheval`).
- Il se joue par **étapes successives, un geste (mini-jeu ou mécanique) chacune**, qui font monter la confiance du cheval envers le joueur.
- On trouve des chevaux **sauvages dans la nature (à capturer au lasso) ET achetés** chez un éleveur, avec leur **race**, etc.
- Les races pour commencer : **Quarter Horse, Paint Horse, Appaloosa, Mustang, Shire**.

## Ce qu'il faut posséder pour élever un cheval (décisions du 2026-11-02)

Quatre éléments, **posés sur le terrain** (par le PC, comme les autres éléments déplaçables), qui s'achètent dans cet ordre et **ouvrent chacun une étape du jeu** :

| Ordre | Élément | Il débloque | Existe déjà |
|---|---|---|---|
| 1 | **Terrain** | y vivre ; capturer un cheval sauvage au lasso | oui (terrains niveau 1 à 5) |
| 2 | **Rond de débourrage** (un petit enclos rond clos, peu cher) | le débourrage : l'approche jusqu'à la selle (le cheval ne peut pas s'enfuir) | non |
| 3 | **Écurie** | loger, soigner (mangeoire, bac, tuyau), la fiche du cheval, les séances, la vente | oui (bac à sable, pas encore à acheter) |
| 4 | **Carrière** | l'éducation de compétition (saut, arrêt glissé, sprint) | oui (bac à sable, pas encore à acheter) |

Benjamin : **un rond de débourrage à part** (pas la carrière : trop grande, trop chère au départ, et le cheval y fuirait). La carrière et l'écurie deviennent des objets à acheter et à poser (prix dans
`ReglagesRanch`, emprise pour le PC) ; le rond est un nouvel objet. Le cheval capturé au lasso est mené au rond.

## Le débourrage refait (décisions de Benjamin, 2026-10-28) — À CODER, remplace le plan ci-dessous

- **Durée : environ 2 minutes** si le joueur réussit chaque étape. **Une étape ratée se recommence** (reste à décider : l'étape seule, ou tout depuis le début).
- **Le brossage (et les soins) n'ont rien à voir** : c'est de l'**entretien**, pas du débourrage. Ils sortent du débourrage (aujourd'hui le code lie encore
  la brosse à l'étape 2 et fait de « soins » l'étape 3 : à délier).
- C'est le débourrage qui décide si l'on peut monter le cheval ; les compétences d'éducation sont autre chose (`Education.md`).
- Étapes proposées (à valider par Benjamin), chacune réussie ou ratée nettement, sans texte (le comportement du cheval dit tout) :

| # | Étape | Réussi si… | Raté si… | Durée |
|---|---|---|---|---|
| 1 | Approche | arriver à portée de main sans l'effrayer | il prend peur (course, trop vite) : fuite, cabrage | ~30 s |
| 2 | Caresse (encolure → dos → croupe) | les trois faites | trop vite vers l'arrière : il rue | ~20 s |
| 3 | Licol | passé quand il baisse la tête | passé tête haute : il recule, secoue la tête | ~15 s |
| 4 | Selle (tapis puis selle) | posés quand il est immobile | posés quand il bouge : il rue, la selle tombe | ~20 s |
| 5 | Premier cavalier (petit rodéo à la souris) | tenir ~15 s : il se calme, débourré | tomber | ~25 s |

Chaque étape est un **mini-jeu** (Benjamin, 2026-10-28) : 1 approche « 1, 2, 3, soleil », 2 caresse à la main (trop vite vers la croupe : il rue), 3 licol passé
quand la tête descend, 4 selle descendue doucement sur le dos, 5 rodéo (tenir l'équilibre 15 s). Un raté : on recommence **ce mini-jeu** (choix par défaut,
Benjamin n'a pas tranché).

### Mini-jeu 1 codé : l'approche (2026-10-28, refaite le 2026-10-29, `ApprocheDebourrage`)

But (Benjamin) : **se faire laisser approcher par le cheval, pour pouvoir ensuite lui mettre le licol** ; tout passe par son comportement, rien à l'écran.
Refaite le 2026-10-29 (« pas d'enjeu ni de fun, il ne fait que fuir », un entre-deux) : une faute ne fait plus tout perdre.

- Réglages dans l'inspecteur de `Debourrage`, rubrique « l'approche ». À l'étape 0. Le cheval alterne :
  - **calme** (`calmeDeLoin` 0,5-1 s de loin, × 1 + `effetProximite` 0,5 tout près) : il broute, **tête basse**, sans regarder le joueur ; on avance
    **accroupi** (au-dessus de `vitesseDouce` 2,6 m/s, debout ou en courant : une faute) ;
  - **doute** (`dureeDoute` 0,5 s, le **signe**) : il cesse de brouter, la tête à mi-hauteur (tension 0,45), sans se tourner ; une part (`partFaussesAlertes` 20 %)
    est une **fausse alerte** : il se remet à brouter ;
  - **alerte** (`alerteDeLoin` 2-3,2 s, plus courte de près) : tête haute, il se tourne vers le joueur ; il faut être **immobile** (`vitesseImmobile`
    0,35 m/s) après `reactionApresSigne` (0,25 s).
- **Nervosité** (cachée, 0 à 1) : chaque faute ajoute `parFaute` (0,4 ; au plus une par `delaiEntreFautes` 0,8 s) ; bien jouer l'apaise (`apaisement`
  0,08 par s). Ce qu'il en fait : un peu nerveux, il **souffle** et surveille (l'alerte s'allonge) ; au-dessus de `seuilRecul` (0,5), il **recule** face au
  joueur (`dureeRecul` 1,1 s, `Cheval.PiloteRecule`) ; à bout, il **fuit** au trot (`dureeFuiteCourte` 2,5 s ; s'il est tout près, `distanceCabrage` 2,5 m, il
  cabre d'abord et la fuite commence après), s'arrête à `distanceApresFuite` (4 m) du joueur, le surveille, puis se remet à brouter (nervosité
  `nervositeApresFuite` 0,35).
- **La fin** : à moins de `distanceCuriosite` (1,8 m) de sa tête, s'il n'est pas nerveux (`nervositeCuriosite` 0,3), il devient **curieux** : il vient
  lui-même vers le joueur, au pas, le nez tendu (détente). À `distanceReussite` (1,3 m) : **réussi** (étape 1, un souffle).
- **Le licol** : en débourrage, « Mettre le licol » est grisé tant qu'il ne s'est pas laissé approcher (étape 0) ; proposé après.
- Mesuré au banc (`DebourrageApproche`, tout en un passage) : avancer sans s'arrêter : faute 1 → il souffle et surveille (nervosité 0,4), faute 2 → il
  recule (0,86 m), faute 3 → il fuit (2,5 m/s ; fuite et replacement 5,3 s ; il s'arrête à 5,2 m du joueur) ; bien joué depuis 10 m (réflexe parfait du
  banc : s'arrêter 0,15 s après le début du doute) : réussi en **10 à 14 s** (3 essais), sans faute, chaque alerte précédée d'un doute, 0 à 2 fausses
  alertes, il vient vers le joueur à la fin ; licol refusé avant, proposé après. Un joueur réagit moins vite : ~15-20 s. Avant les réglages finaux : 4,5 puis
  7 s (trop facile). Non vérifié en image : la tête à mi-hauteur du doute se distingue-t-elle de l'alerte ? Non joué par Benjamin.
- **Le signal sur le modèle animé** : `Cheval.TeteBasse` → `ChevalAnimation` joue le clip du repas en le commençant à `debutDescenteTete` (0,15 : là où la tête
  descend ; depuis le début du clip, elle ne bougeait pas avant 1,4 s) et ne regarde pas le joueur ; faux : la tête se relève (0,25 s) et il regarde le joueur.
- **Coup de pattes** (Benjamin, 2026-10-28 ; dans le rond, tant qu'il n'est pas débourré, à toutes les étapes) : le joueur derrière lui (à moins de `porteeRuade`
  2,3 m de son milieu, à plus de `angleArriere` 130° de sa tête) : il **prévient** `avertissementRuade` 0,5 s (il se fige, oreilles couchées, la queue qui fouette),
  puis **rue** ; le joueur encore derrière est **renversé** (`ChuteJoueur`, projeté de `projectionCoup` 4 m/s en arrière et 2,5 vers le haut ; il se relève
  ~2 s après). S'écarter pendant l'avertissement l'évite. Au plus un coup toutes les `delaiRuades` 3 s. Débourré : plus jamais. La vie du joueur viendra plus tard.
  Mesuré au banc (`DebourrageRuade`) : le coup part 0,87 s après l'arrivée derrière lui, projection 2,6 m, à terre 2,1 s.
- **La main qui caresse** (2026-10-28, pour avoir un retour ; **PROVISOIRE** : Benjamin fera plus tard une vraie animation de caresse dans Blender, comme la
  ruade du cheval, qui remplacera cette main posée par IK) : pendant une caresse acceptée (débourrage, ou cheval déjà débourré), la main du joueur se pose
  là où il regarde (`Cheval.PoserMainQuiCaresse`) : sur la **surface visible** du modèle animé, là où le regard la touche (`PeauTouchee` : la peau « Corps », les
  mèches « Pelage… » et la « Criniere », recalculées dans leur pose de l'image, à l'échelle 2,8 du prefab ; elle suit la tête qui se baisse), la paume contre la
  peau (`hauteurPaume` 5 cm au-dessus, poignet `reculPoignet` 8 cm derrière la paume), les doigts dans le sens du geste, et va et vient dans ce sens
  (`amplitudeCaresse` 9 cm, `frequenceCaresse` 1,1 par s). Sans le modèle animé : autour des os (`rayonsDuCorps`), sinon la boîte du modèle.
  *Erreurs corrigées le 2026-10-28* : main retournée (le sens de la paume se prend au pouce, pas au repli des doigts) ; maillage cuit 2,8 fois trop petit
  (l'échelle des parents manquait) ; main sous la crinière et dans le cou (boîte figée, puis os trop fins).
  **Refusée, la main se retire** (c'est le signe). **Trop loin**, la main se tend vers lui sans le toucher et **la caresse n'avance pas** (avant, elle avançait
  à 2,4 m). Banc `JoueurCaresse` : à 2,2 m, la main se tend (80 cm du poil), rien n'avance ; contre lui, poignet sur sa cible (0,3 cm), main 5 à 12 cm
  au-dessus de la peau (dans les mèches), va-et-vient 14 cm, encolure à 0,71 en 2,5 s ; croupe refusée : la main se retire. Images (vue du joueur, vue de
  côté de la main) : paume contre le cou. Non joué par Benjamin depuis la correction.
- **Rejouer depuis le début** : clic droit sur le composant `Debourrage` → « Recommencer le débourrage » (étape 0, confiance et caresses à zéro). Le mini-jeu ne
  tourne qu'à l'étape 0 : le 2026-10-28, le cheval de BacASable était resté à l'étape 3 (banc `DebourrageEtat`), d'où « aucun enjeu » au premier essai de Benjamin.
- Mesuré au banc (`DebourrageApproche`) : raté à 0,50 s d'alerte si l'on bouge ; debout pendant le calme : raté ; bien fait depuis le bord du rond (12 m) :
  réussi en 8 à 14 s (2 à 5 alertes) ; tête en bas 88 % du calme, relevée en 0,25 s à l'alerte. Non joué en jeu par Benjamin.

### Mini-jeu du licol codé (2026-10-29, `Licol`, `MiniJeuLicol`, `EquipementCheval`) — pas encore branché sur une étape du débourrage

- Benjamin (2026-10-29) : un licol simple (muserolle, montants, têtière derrière les oreilles, anneaux) ; « le joueur avec la souris doit cliquer sur un bout et
  doit le mettre sur l'autre bout pour le brancher, il y aurait 2 bouts à faire ». Il remplace la muserolle simple d'avant (supprimée : migration et scénario).
- **Le modèle** : `EquipementsCheval.blend` (Blender), collection `Equipement_Licol`, générateur `Horses/Scripts/equipement_licol.py` : `Licol_Base` (muserolle,
  montants, anneaux) et `Licol_Tetiere`, pondérés sur `Cheval_RigPack` (mêmes os que le cheval), vides `Attache_Clip_G/D` (anneaux des joues où l'on clipse),
  `Attache_Mousqueton_G/D` (bouts de la têtière), `Attache_Licol_G/D` (anneaux du bas, pour la future longe). Exporté : `Modeles/Equipements/Licol_Simple.fbx`.
  *À nettoyer* : le FBX emporte aussi `Attache_G/D` de l'ancienne muserolle (vides seuls, sans effet).
- **L'objet** : `Licol` (un `ObjetTenu`, `TypeObjet.Licol`), prefab `Objets/Licol` (le maillage figé dans sa forme de repos, ×2,8) posé par terre dans le rond.
  En main, la roue du cheval propose **« Mettre le licol »** (grisée s'il en a déjà un).
- **Le mini-jeu** : la base est enfilée d'office (`EquipementCheval.Equiper` : la pièce prend les os du cheval par leur nom ; l'Animator de l'import est
  retiré) ; la vraie têtière est cachée et le jeu dessine à sa place deux moitiés ouvertes : un ruban de cuir (matériau du licol) de la nuque à chaque
  mousqueton, dont le bout pend `pendant` sous l'anneau. La nuque est **derrière la base des oreilles** (`reculNuque` 8 cm) ; la courbe contourne l'oreille par
  derrière, longe la joue (`ecartTete`), et chaque point est **repoussé hors de la tête** (`margeTete` 1,2 cm) : une « coque » de la peau autour de la tête
  (sans les oreilles), calculée depuis les os (`PeauAnimee`, pas BakeMesh) et relevée au lancement dans le repère de l'os de la tête ; un rayon venu de
  dehors sur ses vrais triangles donne la surface. Le bout tenu y est repoussé aussi. Chaque bout à attraper a un **cerne jaune discret** (plus net sous la
  souris ou tenu) ; le mousqueton est une boule de métal au bout.
  *Erreurs corrigées le 2026-10-29* (retour de Benjamin : « pas clair, le licol passe à travers ») : la boule était dessinée au point de contrôle de la
  courbe, pas au bout (on visait l'un, il fallait cliquer l'autre) ; la sangle était une ligne noire qui traversait la tête ; `BakeMesh(false)` donne ici une
  peau déjà dans le monde (la coque était 2,8 fois trop loin) ; la nuque prise sur la têtière, puis « le plus haut de la peau », tombait à côté. Caméra sur le côté de la tête (`distanceCamera`), côté où se tient le joueur d'abord, souris libre. Cliquer près d'un mousqueton
  (`rayonSaisie` px ; il grossit sous la souris), le tenir, le lâcher à moins de `rayonClip` de l'anneau : il se clipse (petit clic métallique fabriqué par
  le jeu, provisoire), sinon il retombe. La caméra passe de l'autre côté (`dureeChangementCote`). Les deux branchés : la vraie têtière apparaît, le licol quitte
  l'inventaire. [E] abandonne : le licol est retiré du cheval et revient en main. Aucun texte. Le cheval reste en place (`EnSoin`). Non sauvegardé.
- **Réglages** (inspecteur du prefab `Licol`) : `distanceCamera` 1,1 m, `rayonSaisie` 55 px, `rayonClip` 7 cm, `largeurSangle` 2,5 cm, `ecartTete` 7 cm,
  `margeTete` 1,2 cm, `reculNuque` 8 cm, `pendant` 18 cm, `dureeChangementCote` 0,8 s, `volumeClip`.
- **Import du FBX** (migration) : avec son squelette (Generic, sans avatar : en « None », Unity en fait des maillages rigides, et le prefab `Objets/Licol` de la
  première version était vide, impossible à prendre), lisible (Read/Write). La migration répare un prefab `Licol` vide (seulement s'il n'a aucun rendu).
- **Migration** « Ranch > Migrations > Chevaux : licol (bac à sable) » : import du FBX (sans animation, matériau `Genere/Materiaux/EquipementCuir`, shader
  `Ranch/CouleurSommets`), prefabs `Chevaux/Equipements/Licol_Simple` et `Objets/Licol`, licol posé dans le rond. À lancer par Benjamin.
- Mesuré au banc (`LicolCheval`, prefabs de la migration ; la peau mesurée à part, depuis les os, test de parité sur toute la peau « Corps ») : nuque
  derrière les oreilles, bouts 13 cm sous l'anneau, caméra à 1,1 m de la tête, anneau et bout à l'écran ; têtière ouverte : 0/16 points cachés, **aucun
  point dans la tête** (au plus près 2,2 cm de la peau à gauche, 2,9 à droite) ; bout tenu poussé dans la tête : reste à 4,6 cm dehors ; lâché à 20 cm :
  retombe ; sur l'anneau : clipsé, suit l'anneau ; la caméra passe de l'autre côté ; les deux : fini, têtière visible, licol hors de l'inventaire.
  `LicolVisee` : le licol posé se vise et se prend. Non rejoué par Benjamin depuis ces corrections.
- **À savoir** : `Cheval.PeauTouchee` (la main qui caresse, et l'ancien contrôle du banc) suppose que `BakeMesh(false)` rend la peau sans l'échelle ; sur le
  cheval de BacASable le 2026-10-29 ce n'est plus vrai (un rayon vers la tête ne la touchait pas) : la caresse est sans doute touchée aussi, à vérifier
  (`JoueurCaresse`) et à passer sur `PeauAnimee`.
- **Reste** : le brancher comme étape du débourrage (réussi/raté : tête haute, il recule ?).
- **Base commune** (2026-10-29) : le geste du mousqueton est dans `MiniJeuMousqueton` (coque de la tête, cerne jaune, saisir / tenir / lâcher, clic, caméra
  sur le côté de l'anneau) ; `MiniJeuLicol` (2 bouts) et `MiniJeuLonge` (1 bout) n'en disent que leurs bouts, leurs anneaux et ce qu'ils dessinent. Les
  réglages du geste viennent de l'objet (`IObjetAMousqueton` : `Licol`, `Longe`).
- **Où le mettre** (retour de Benjamin, 2026-10-29 : « je ne sais pas où l'accrocher ») : l'anneau visé a lui aussi un **cerne jaune** (« Cible »), qui pulse
  doucement et devient net quand on tient son bout ; sa taille est la zone du clic (`rayonClip` × 0,8).
- **Dans les box** : la migration « Chevaux : licol et longe dans les box » accroche au mur de gauche de chaque box (prefab `BoxEcurie`, à côté de la brosse)
  un licol et une longe roulée, chacun à un crochet. Il faut que le prefab `Objets/Licol` existe (migration du licol) ; la longe est créée au besoin.

### La longe codée (2026-10-29, `Longe`, `MiniJeuLonge`)

- Benjamin : la corde pour tenir le cheval, avec de la physique ; « elle le retient et le mène » ; « le cheval suit le joueur avec une corde de 1,5 m » ;
  attachée par un mini-jeu, le même geste que le licol. Pour l'instant la corde est dessinée par le jeu (pas de modèle Blender).
- **L'objet** : `Longe` (`ObjetTenu`, `TypeObjet.Longe`), prefab `Objets/Longe` (une corde roulée et un mousqueton, faits par le code), posé dans le rond par
  la migration « Chevaux : longe (bac à sable) ». En main, la corde pend de la **main droite** du joueur (l'os de son corps animé), `pendantEnMain` 50 cm,
  mousqueton au bout.
- **L'attacher** : sur un cheval qui porte le licol, la roue propose « Attacher la longe » (grisée sans licol, ou s'il est déjà tenu) → `MiniJeuLonge` : le
  mousqueton pend toujours dans l'image (aux trois quarts de la hauteur, vers l'anneau), la corde venant du bas de l'image (la main) et pendant un peu ; on
  le branche sur l'anneau du bas du licol de son côté (`Attache_Licol_G` / `_D`). Dans un box, le 2026-10-29, le mousqueton tombait hors de l'image et la
  corde simulée laissait un trou de 57 cm : corrigé (banc `LongeBox` : mousqueton à (0,50 ; 0,26), anneau à (0,50 ; 0,43), une seule corde, d'une traite).
  La ficelle verticale qu'on voit parfois devant la tête dans un box est le filet à foin (`Filet`), pas la longe.
  [E] abandonne. « Détacher la longe » (roue), ranger la longe ou la poser par terre libère le cheval.
- **Tenue** (retour de Benjamin, 2026-10-29 : « la longe ne doit pas être vue en cercle », « une seule main ») : en main, le rouleau du prefab est caché, on ne
  voit que la corde qui sort de la main. Prise à **une main** (la droite ; `PriseEnMain` posée par le script `Longe` avec `poignetEnMain` / `doigtsEnMain` ; la
  prise automatique voyait un rouleau de 30 cm et faisait tenir à deux mains) ; l'autre bras garde son animation. La corde part du point de prise (là où le
  bras amène le poignet, pas de l'os de la main lu avant le placement du bras : 70 cm d'écart). Quand elle mène, la main est **le long du corps**
  (`mainQuandMene`, dans le repère du corps et pas de la caméra : elle ne suit pas le regard), sinon devant (`positionEnMain`). La corde ne déroule que
  la distance plus `mou` (25 cm), jusqu'à `longueur`, et elle est retendue depuis ses deux bouts (`CordeSimulee.TendreEntreLesBouts`) : elle traînait aux
  pieds. Le cheval cesse d'avancer assez tôt pour s'arrêter à `distanceArret` sur son élan (v² / 2 × `Cheval.Ralentissement`).
  Banc `LongeCheval` : prise de la longe à une main, rouleau caché, corde à 0 cm de la main droite, poignet sur sa prise ; main droite à (0,30 ; 0,95 ;
  -0,08) du corps, main gauche pendante (poids 0) ; corde à 95 cm du sol au plus bas en marchant ; 1,39 m au plus en marchant, 1,48 m en courant ; arrêt à
  0,83 m de la main.
- **Non attachée, roulée** (Benjamin, 2026-10-29 : « une fois détachée elle reste en l'air ») : « Détacher » libère le bout de la corde (il restait tenu à
  l'ancien anneau) ; en main sans cheval, la longe se montre roulée comme un lasso (le rouleau du prefab, debout face à soi), sans corde qui pend ;
  attachée, la corde seule. Non vu en image (l'essai fabrique une longe sans modèle).
- **Pas de course** (Benjamin, 2026-10-29) : longe en main, le joueur ne sprinte pas (`IEmpecheDeCourir`, lu par `Joueur` ; tout objet tenu peut le
  porter). Banc : [Z] + [Maj] tenus 1,2 s, 1,7 m/s au plus (la marche : 1,8).
- **La lâcher** ([G], la touche qui pose) : elle reste **clipsée au licol** et **traîne par terre** derrière le cheval, de toute sa longueur
  (`longueurTotale` 2,5 m : à 1,5 m elle ne touchait pas le sol depuis la tête levée ; en menant, la main en garde une partie roulée et on ne mène qu'à
  `longueur`). Le cheval est libre (le débourrage le reprend s'il est dans le rond). Elle quitte l'inventaire et **ne se ramasse pas par terre** (pas de prise
  à viser) : la roue du cheval propose « **Reprendre la longe** » (grisée si l'inventaire est plein ou quelqu'un en selle) → en main, il est de nouveau mené.
  Banc `LongeCheval` : lâchée, clipsée, hors de l'inventaire, cheval non mené, corde à 1 cm du sol au plus bas et partant de l'anneau, pas de prise ;
  reprise par la roue : en main, mené. (Changer d'objet en main la détache toujours ; « Détacher la longe » reste dans la roue, longe en main.)
- **Mené** (`Cheval.Longe`) : la longe pilote le cheval (avant `Cheval`, comme le débourrage, qui le laisse tant qu'il est mené). Il marche vers le joueur dès
  que l'anneau est à plus de `distanceSuivi` (1,1 m) de la main, s'arrête à `distanceArret` (0,9 m), se tourne vers lui, trotte si le joueur va plus vite
  que `vitessePourTrotter` (1,8 m/s) ou que la corde est presque tendue. **La corde retient** : après le pas du cheval, jamais plus de `longueur` (1,5 m)
  entre la main et l'anneau ; le cheval est tiré vers le joueur, et s'il bute (une clôture), c'est le joueur qui est retenu. La corde elle-même : la physique
  du lasso (`CordeSimulee`, 20 points, fin tenue à l'anneau), elle pend entre les deux.
- **Reprise sans saut** (2026-10-30, Benjamin : « le cheval se téléporte direct ») : reprise par la roue, la corde part de la distance du moment et ne
  raccourcit qu'à mesure que le cheval vient vers le joueur (`longueurEnCours`) ; de plus loin que toute la corde (`longueurTotale` 2,5 m, du joueur à
  l'anneau), la roue refuse : « Trop loin ». Banc `LongeReprise` : à 4 m refusé ; à 2,3 m, 11 cm par image au plus (il trotte vers le joueur), à 0,83 m
  de la main au bout de 4 s.
- **Selon sa compétence Mener** (2026-10-29) : sans elle, mené, il tire parfois sur la longe (il recule, tête haute ; l'écran vibre, la corde rougit) et elle tombe si le joueur ne se rapproche pas ;
  sa séance (un mini-jeu préparé depuis la fiche du box, section ÉLEVAGE > Mener, qui démarre quand on mène le cheval dans le rond) la fait monter. Voir `Education.md` « Mener » (`MenerEnMain`, `SeanceMener`).
- Mesuré au banc (`LongeCheval`, rond de BacASable, licol posé par le scénario) : mousqueton et anneau à l'écran, clipsé → mené ; le joueur marche 3 s à
  1,4 m/s : anneau à 1,14 m de la main au plus ; il court 1,2 s à 4,5 m/s : 1,33 m au plus, le cheval trotte ; le cheval a fait 7,4 m pour 8,8 m ; le joueur
  arrêté : le cheval s'arrête (0 m/s), l'anneau à 0,58 m de la main (il dépasse un peu `distanceArret`, porté par son élan) ; détachée : libre. Image de
  côté : le joueur le mène au bout de la corde. Non joué par Benjamin. La retenue du joueur (cheval qui bute) n'est pas mesurée au banc.

## Le débourrage (ancien plan, à écrire un geste à la fois)

Une **confiance** (0-100) envers le joueur : sauvage (fuit), puis craintif, puis docile. Les étapes proposées, dans l'ordre ; on ne passe à la suivante qu'une fois la précédente réussie :

| Étape | Ce que fait le joueur | Ce que le cheval doit accepter |
|---|---|---|
| 1. Approche | s'avancer lentement, s'arrêter quand il se crispe, le laisser venir | qu'on soit près de lui |
| 2. Contact | tendre la main, caresser | qu'on le touche |
| 3. Soins | le brosser, l'arroser (tuyau), lui toucher les pattes | les soins, les pattes levées |
| 4. Licol et longe | passer le licol, le mener | être mené |
| 5. Selle | lui poser le tapis, puis la selle | la selle sur le dos |
| 6. Premier cavalier | monter, d'abord couché sur son dos puis assis | un cavalier |
| 7. Allures de base | pas, trot, galop sous la selle | obéir aux aides élémentaires |

Un cheval **stressé** (peur) fait reculer la confiance ; la méthode compte (approcher trop vite l'effraie). **C'est le débourrage (apprivoiser) qui décide si on peut monter le cheval** (Benjamin, 2026-10-28) ; les compétences d'éducation sont autre chose
et ne font plus refuser le cheval (refus retiré, voir `Education.md`).

Ce qui existe déjà et servira : le lasso (capturer, `BeteSauvage`), la selle (objet tenu, `Selle`), la brosse (accessoire), le tuyau d'arrosage (soins), la longe n'existe pas encore, monter (`Cheval`).

## Ce qui était codé : l'approche (étape 1), 2026-11-03 — REMPLACÉE à l'étape 0 par le mini-jeu « 1, 2, 3, soleil » (le reste sert encore au contact)

Décisions : le geste se joue **à pied**, **avec la vitesse du joueur**, et le cheval réagit par **son comportement** : **aucune jauge à l'écran**. S'il a peur, il peut **se cabrer ou ruer**.

- **Le rond de débourrage** (`RondDebourrage`, prefab `Chevaux/RondDebourrage`) : un enclos de douze côtés de 4 m (rayon 7,7 m), clôture à colliders, sol de sable (`SolPoussiereux`), et une **barrière**
  (le prefab des pâturages) sur le douzième côté. Dans le bac à sable : en (22, 0, 56), avec un **cheval à débourrer** (`ChevalADebourrer`) dedans. Migration « Ranch > Migrations > Chevaux : rond de débourrage
  et approche (bac à sable) ».
- **Le débourrage** (`Debourrage`, sur le cheval à débourrer ; ajouté par la migration, pas sur le prefab) : une **confiance** (0-100) et une **peur** (0-1) cachées, une **étape** (0 sauvage, 1 approche réussie, 7 débourré).
  Il pilote le cheval seulement quand il est dans un rond, sans cavalier (`Cheval.Pilote`, `PiloteAvance`, `PiloteDirection`, `PiloteAllure`). Il s'exécute avant `Cheval` (`DefaultExecutionOrder(-10)`).
- **La façon d'approcher = la vitesse du joueur** (lissée) : le joueur **accroupi ([Ctrl], 2,2 m/s)** ou immobile est « calme » (sous `vitesseCalme` 2,4 m/s) ; **debout (5 m/s)** il fait déjà peur à un cheval proche ; au **sprint**
  (8 m/s) c'est à fond (`vitesseBrusque` 6,5). La peur monte avec la brusquerie et la proximité (`tauxPeur`), baisse quand le joueur est calme (deux fois et demie plus vite s'il s'**arrête**, `apaisement`). La confiance monte quand
  le joueur est calme et près (`gainConfiance`, le double s'il s'arrête alors que le cheval est tendu), et baisse quand la peur dépasse 0,5 (`perteConfianceParPeur`). Rester trop près d'un cheval qui n'a pas confiance l'effraie aussi.
- **Ce que fait le cheval** (humeur), lisible sans interface :
  - **Méfiant** (peur > 0,25, c'est-à-dire un joueur brusque) : tête haute, oreilles en arrière, queue qui fouette ; il garde ses distances (s'éloigne si on avance, en longeant la clôture), et se tourne pour suivre le joueur des yeux.
  - **Curieux** : tête plus basse, oreilles en avant ; il s'approche par petits pas, **seulement tant que le joueur reste calme**.
  - **En fuite** (peur > 0,5, jusqu'à 0,32) : il trotte, puis galope si la peur dépasse 0,8, le long de la clôture, loin du joueur.
  - **En réaction** (peur ≥ 0,9, joueur à moins de 4 m, au plus toutes les 6 s) : il **cabre** (l'avant se lève, les antérieurs se plient, 1,3 s) si le joueur est devant lui, il **rue** (l'arrière part en l'air, 0,9 s) s'il est derrière
    (plus de 110°) ; chaque réaction fait perdre 12 de confiance.
  - **Docile** (confiance ≥ 70 et peur < 0,25) : il fait sa vie (voir plus bas) ; **l'approche est réussie** (étape 1, signalée par un souffle du cheval).
- **L'animation** (`AnimationCheval` ; entrées `Cheval.Tension`, `Cabrage`, `Ruade`) : la tension relève la tête et couche les oreilles (les enfants « Oreille » du cou) et fait fouetter la queue ; le cabrage lève l'avant (tangage −34°, antérieurs repliés) ; la ruade
  lance les postérieurs en arrière et plonge l'avant (tangage +17°). Poses calculées sur le blockout.
- **Un cheval non débourré ne se monte pas** (`Cheval.EstDebourre`) : « Il n'est pas débourré ». Un cheval sans composant `Debourrage` (la carrière, l'écurie) est un cheval déjà dressé : rien ne change pour lui.
- **À régler en jouant** : tous les seuils ci-dessus sont des champs de `Debourrage` ; ses `confiance`, `peur` et `etape` se voient et se modifient dans l'inspecteur en Play.
- **Pas encore** : les étapes 3 à 7 ; **mener le cheval capturé au lasso jusqu'au rond** (il faut le licol, étape 4) : aujourd'hui, un cheval sauvage lassé reste montable comme avant ; les troupeaux sauvages ; l'éleveur et les races ; la
  barrière du rond se règle comme les autres (son sens de coulissement peut être à ajuster) ; la fiche du cheval n'affiche pas encore le débourrage.

## Ce qui est codé : le contact (étape 2), 2026-11-03

Décision de Benjamin : **si le joueur a gagné la confiance du cheval, il se laisse caresser ; sinon, il se débat.**

- **Le geste** : à moins de 2,4 m (`distanceCaresse`), en visant le cheval, **roue d'actions** (appui long sur [E]) > « Caresser » ; la caresse dure tant que le joueur le vise (s'il regarde ailleurs, la caresse est en pause). Le cheval du rond non
  débourré (composant `Debourrage`) ; les trois parties se caressent chacune `dureeCaresse` (3 s) : **l'encolure** (devant), **le dos** (au milieu), **la croupe** (derrière), repérées par l'endroit où le rayon du regard touche le cheval.
- **Il se laisse faire** (confiance ≥ le seuil de la partie : **55 / 65 / 75**, `confianceParZone`, et peur ≤ 0,3, `peurMaxContact`) : il s'**immobilise**, la **tête basse**, les **oreilles de côté** (`Cheval.Detente` → `AnimationCheval`) ; la confiance monte un peu. Les trois
  parties caressées en entier : **étape 2** (aucun message). Plus on va vers l'arrière, plus il faut de confiance (la croupe, c'est là qu'il rue).
- **Il se débat** (pas assez de confiance, ou trop de peur) : la caresse s'arrête, sa peur monte, il **cabre** (le joueur est devant) ou **rue** (le joueur est derrière), et il perd 8 de confiance (`perteRefusContact`). Il se débat donc pour de bon : essayer la croupe trop tôt coûte cher.
- On peut donc **essayer** le contact à tout moment : c'est la leçon (revenir plus calme, plus doucement, avec plus de confiance).
- Pas encore : un retour à l'écran (aucun, voulu) ; la touche est [E] en dur (`Key.E`, celle de l'interaction).

### Rendre la confiance lisible (2026-11-04, après un premier essai de Benjamin)

Constat : « quand il me regarde rien ne se passe, et si je le caresse il cabre ». Sans jauge, le joueur ne voyait pas la confiance monter. Changements :
- **Aucune phrase à l'écran** (retirées le 2026-11-04 : les trois messages de réussite et les deux conseils). Tout passe par le comportement du cheval.
- **Des souffles** : chaque fois que la confiance franchit un palier de 10 (et à la réussite de l'approche), le cheval baisse nettement la tête et tourne les oreilles vers le joueur (1,4 s) (`Cheval.Soupir` → `AnimationCheval`). Entre-temps sa tension (tête haute, oreilles couchées) diminue peu à peu jusqu'à 60 de confiance.
- **Il fait sa vie, selon le comportement du joueur** (`VieLibre`, plus aucun seuil fixe de confiance) : tant qu'il n'a pas peur (peur < 0,25, donc tant que le joueur reste calme), il alterne au hasard le **repos** (immobile, 4-9 s), la **balade** vers un point du rond (8 s au plus) et l'**attention** (il vient voir le joueur jusqu'à la distance admise, 3-6 s) ; plus il a confiance, moins il vient voir le joueur (60 % des tirages à 0, 20 % à 100). **Il ne se laisse pas approcher sans confiance** : la distance admise (`DistanceAdmise`) va de 7,5 m (confiance 0) à 1,3 m (confiance ≈ 52, assez près pour la caresse) ; plus près, il s'éloigne tranquillement. Le joueur brusque lui donne de la peur (≥ 0,25) : il est alors méfiant (tête haute, garde ses distances) puis fuit au-delà de 0,5. Pas de balade quand le joueur est à moins de 3 m.
- **Méfiant** : seulement quand le joueur lui a fait peur (plus de seuil de confiance) ; il garde alors la distance admise.
- **Ce qui est acquis le reste** (2026-11-04) : une fois l'approche réussie (étape 1), la peur ne dépasse plus `peurMaxAcquise` (0,2) même si le joueur court, et la confiance ne descend plus sous la confiance visée (70) ; une fois le contact établi (étape 2), elle ne descend plus sous le seuil de la croupe + 5 (80). Il ne se sauve donc plus et se laisse toujours caresser.
- **Refus en deux temps** : à moins de 25 points de la confiance voulue pour la partie touchée, il s'écarte (peur 0,6 : il s'éloigne au trot, −4 de confiance) ; plus loin, il cabre ou rue comme avant (−8).

## Ce qui est codé : les soins (étape 3), 2026-11-04 / 2026-10-23

**Le brossage n'a rien à voir avec la propreté** (Benjamin) : la **saleté** (boue, terre, poussière : `Salissure`) se lave au tuyau ; le **pelage** (`Pelage`) se brosse. Un cheval **sale ne se brosse pas** : il faut le laver d'abord (la roue grise « Brosser » :
« … est trop sale : lave-le d'abord ») ; la poussière seule ne gêne pas (`saleteMaxPourBrosser` de `Pelage`, 0,5).

**Pourquoi un pelage est emmêlé** (`Pelage`, par minute de jeu) : le temps (poils morts, mue : jusqu'à 0,5 seulement), la paille et le foin du box dans la crinière et la queue, la **sueur** sous la selle quand on le monte (dos et flancs, selon la vitesse), et
**n'avoir jamais été soigné** (un cheval à débourrer démarre à 0,6-1 partout). Quatre parties : encolure (et crinière), dos, flancs, croupe (et queue) ; 0 brossé, 1 feutré. Visible dans l'inspecteur (`Pelage`, menu du composant : « Tout emmêler » / « Tout brosser »)
et sur le cheval : une plaque de touffes feutrées (texture de traînées de poil, découpe par seuil, comme la boue) sur chaque face du modèle, une plaque par face (brosser le dos ne démêle pas le flanc) ; plus c'est emmêlé, plus il y a de touffes.

- **La brosse** (`Brosse`, prefab `Objets/Brosse`, un objet tenu comme la selle) : posée à plat sur le sable du rond. [E] pour la prendre. La brosse du mur du box (`BrosseBox`) reste un accessoire.
- **Lancer** : brosse en main, **roue d'actions du cheval > « Brosser »** (grisé si le cheval est sale, si son poil est déjà lisse, ou s'il n'a pas passé l'étape 2 en débourrage). Le cheval peut être n'importe où (le rond), pas seulement dans son box.
- **Le geste** (`LavageCheval`, mode brosse) : celui du lavage, mais le **corps se brosse partie par partie, pas en entier** : l'**encolure**, le **dos**, le **flanc**, la **croupe** (celles dont le poil est emmêlé). Pour chaque partie : la caméra la cadre (l'encolure et la croupe
  de près, le flanc de profil, **le dos vu d'en haut** : le repère se pose à plat sur le dessus du cheval, la caméra regarde droit vers le bas, `HautCamera` de `MiniJeu`), **clic gauche maintenu** : la brosse (celle de la main, agrandie x1,6, `echelleBrosse`) se promène à la place du
  pistolet, les touffes s'effacent exactement où elle passe (trous dans la texture), les cases de la partie se démêlent (97 % pour finir), plus de consigne écrite (le pourcentage « Partie 2/4 : le dos (35 %) » et « propre ! » sont retirés le 2026-10-28), une pause, la partie suivante. On commence du côté où se tient
  le joueur. Pas d'eau. [E] quitte (ce qui est brossé reste brossé). Le progrès est celui des cases : il ne dépend jamais de ce que la brosse a réellement touché.
  **Sur le modèle animé** (2026-10-27, détail dans `Lavage.md` § 4 bis) : vue du joueur debout à côté du cheval, à hauteur de ses yeux ; ce qui est sous la brosse à l'écran se brosse
  (mèches couchées, un peu de poussière, robe qui reprend sa couleur) ; la partie avance avec les mèches couchées (finie à 85 %) ; les deux côtés du cheval, la vue passant par l'arrière (~22 s pour tout le cheval) ; bruit de frottement qui suit la
  vitesse ; réglages sur le prefab de la brosse.
- **Les pattes** : après « Caresser » (roue), l'étape 2 faite, regarder le bas du cheval (sous `hauteurPattes`, 0,8 m) : chaque patte demande 2,5 s (`dureePatte`) ; quelle patte : selon le côté et l'avant/arrière regardés.
- **Étape 3** : tout le pelage brossé (sous `seuilBrosse`, 0,1) et les quatre pattes faites ; un souffle du cheval, aucun message. Le cheval doit avoir passé l'étape 2.
- **Poils des futurs chevaux (low-poly semi-réaliste)** : rien dans le code n'en dépend. L'état du pelage est une valeur ; son rendu (les plaques de touffes) est provisoire et se remplacera par la texture / le matériau du vrai modèle (lustre, matité, crinière et queue en cartes de poil),
  sans toucher au mini-jeu.
- **Pas encore** : lui faire brosser les pattes ; la patte ne se lève pas (pas d'animation) ; le pelage n'a pas d'effet sur la valeur du cheval ; non sauvegardé.
- **La texture et le matériau des touffes sont dessinés par le jeu** (une fois pour tous les chevaux, `Pelage.TextureDesTouffes`) : traînées sombres et claires bien contrastées avec la robe, rien à poser dans l'éditeur ; le champ « Materiau poils » de `Pelage` est facultatif.
- Migration « Ranch > Migrations > Chevaux : soins du débourrage et brosse (bac à sable) » : ajoute `Pelage` au prefab `Cheval` (en retirant tout ancien composant « Missing ») et pose la brosse dans le rond.

### La roue d'actions (2026-11-04)

Conflit sur [E] (monter / caresser / brosser) réglé par une **roue d'actions** : sur un cheval, **appui court sur [E]** = l'action habituelle (monter, seller, laver au tuyau, arrêter un soin), **appui long** (0,35 s, `delaiRoue` sur `Interaction`) = la roue.
- `IActionsRoue` (`Commun/IActionsRoue.cs`, implémenté par `Cheval`) donne la liste d'`ActionRoue` (nom, image, possible, raison, action). `RoueActions` (`UI/RoueActions.cs`) l'affiche : **un anneau circulaire découpé en parts égales**, une part par action
  (séparées par un petit vide), chacune avec son image. La vue est figée et la **souris** pousse un point (dans le trou central) vers la part voulue (éclairée, son nom au centre) ; **relâcher [E]** la fait. Une action impossible est **grise**
  (sa raison s'écrit au centre et s'affiche si on la choisit). Échap, ou relâcher sans choisir : rien. Deux actions : une à gauche, une à droite ; trois : la première en haut, puis dans le sens des aiguilles d'une montre.
- Sur le cheval : **Caresser** (une main dessinée par code, `IconesRoue.Main`), **Brosser** (l'image de la brosse tenue) seulement quand on tient la brosse,
  et **État** (des barres, en dernier). **Monter / Seller n'y est plus** (2026-10-28, Benjamin) : c'est l'appui court sur [E]. *2026-10-28, demande de Benjamin* : la fiche texte qui s'affichait en visant le cheval (soif, faim, santé, propreté, qualité, éducation) est **retirée** ;
  le point sur « État », un panneau s'ouvre à droite de la roue avec le nom du cheval et **quatre anneaux** (soif : goutte, faim : assiette et couverts, santé : croix, propreté : étincelles ; en %, suivis en direct, sans nom écrit). Relâcher [E] dessus ne fait rien. La qualité n'est plus
  affichée ; l'éducation se lit sur la fiche du box. Portrait et race (vus sur la maquette de Benjamin) : quand les races existeront.
- Une caresse lancée par la roue (`Debourrage.CommencerSoin`) dure jusqu'à ce qu'on l'arrête : [E], Échap, ou s'éloigner (rien ne l'écrit). Un cheval hors débourrage se laisse caresser 3 s, immobile, détendu.
- Autres objets à plusieurs actions : il suffit d'implémenter `IActionsRoue` (la roue est générique).

### Viser le cheval en entier (2026-11-04)

Le cheval n'a pour collider qu'une capsule au milieu du corps : on ne pouvait agir qu'en visant ce milieu. Maintenant `Cheval.RayonTouche` / `Cheval.Regarde` testent le regard contre **la boîte de son modèle** (tête, queue, pattes comprises, repère du cheval,
calculée une fois) : il suffit de le regarder, à moins de 3 m (`porteeInteraction`), sauf si un autre objet interactif est devant. `Interaction` l'utilise pour l'invite et la fiche, `Debourrage` pour la caresse et les pattes.

## Les races (propositions à valider)

Chaque race donne : un **tempérament** de départ (sauvage/craintif ↔ docile), un **potentiel** par compétence (il plafonne l'éducation), une **difficulté de débourrage**, une taille et un poids, un
prix, et sa robe. Esquisse, à corriger :

| Race | Tempérament | Forces | Faiblesses | Débourrage | Prix |
|---|---|---|---|---|---|
| **Quarter Horse** | calme, intelligent | cow sense, arrêt glissé, spin, rollback (la race du western) ; sprint | endurance moyenne | facile | moyen |
| **Paint Horse** | très docile | cousin du Quarter : mêmes qualités western, un peu moins vif ; robe pie | un peu moins de sprint | très facile | moyen |
| **Appaloosa** | caractère affirmé, rusé | endurance, robustesse ; robe mouchetée | plus têtu à éduquer | moyen | moyen |
| **Mustang** | sauvage, craintif | très rustique, résistant, courageux | difficile à débourrer, potentiels de compétition moyens | difficile | bas (ou gratuit : on le capture) |
| **Shire** | très placide | grand et puissant (cheval de trait), calme | lent, aucun potentiel de saut ni de compétition western | facile | élevé |

Chaque cheval a en plus un **potentiel individuel** (variation autour de la race) : deux Quarter Horse ne se valent pas.

## Où trouve-t-on des chevaux

- **Sauvages dans la nature** : des troupeaux (des Mustangs surtout) à capturer au lasso. Gratuits, mais sauvages : il faut les débourrer. Existe déjà en bac à sable (un cheval sauvage au nord-est).
- **Chez un éleveur (achat)** : un PNJ vend des chevaux avec **race, âge, tempérament, potentiel, état** (sauvage, ou déjà débourré et plus cher). Il faut les ramener au ranch (la camionnette ou la
  remorque existent pour les bovins : à adapter aux chevaux).
- Plus tard : la naissance au ranch (poulains qui héritent des parents).

## Ce que ça change dans le code existant

- `Cheval` reçoit une **race**, un **potentiel**, une **confiance** et un état de débourrage ; l'éducation (`EducationCheval`) exige le débourrage terminé.
- La fiche du cheval (`FicheCheval`, `PlancheCheval`) affiche la race, l'âge, la confiance/le débourrage, puis l'éducation ; un onglet « Débourrage » avant « Élevage ».
- `BeteSauvage` (le cheval sauvage qu'on lasse) devient « sauvage » par un niveau de confiance faible, plutôt qu'une case à cocher.

## Questions ouvertes

1. **Les gestes du débourrage** : à pied ou en selle ? Faut-il écrire chaque geste en mini-jeu (caméra cadrée) ou en mécanique à la première personne (approcher, lever la main) ?
2. **La peur** : comment se montre-t-elle (oreilles, recul, ruade) et qu'est-ce qui l'augmente (bruit, mouvement brusque, trop près) ?
3. **Les troupeaux sauvages** : où, combien, comment ils bougent ? Chacun a sa race ?
4. **L'éleveur** : où est-il (en ville ?), quels chevaux a-t-il et combien, combien de temps avant qu'il en propose d'autres ?
5. **Transporter un cheval acheté** : une remorque à chevaux (nouvelle) ou la camionnette ?
6. **Les modèles** : chaque race a sa robe (pie, mouchetée, bai…) ; le blockout actuel n'a qu'une couleur de base (`RobeCheval`) : changer la robe par race en attendant les vrais modèles ?

## Prochaine étape

Essayer l'approche et le contact et régler les seuils avec Benjamin. Ensuite les **étapes 4 à 7** (licol et longe, selle, premier cavalier, allures), puis la race (une fiche de race, quelques valeurs), puis l'éleveur.
