# Élevage du cheval : du sauvage au cheval éduqué (conception ; l'approche est codée)

Statut : **réflexion avec Benjamin, 2026-11-02 ; la première étape du débourrage (l'APPROCHE) est codée le 2026-11-03**, le reste n'existe pas encore (sauf ce qui est dit « existe déjà »). Complète `Education.md` (l'éducation pour la compétition, le particulier,
le centre équestre), `Chevaux.md` (le cheval, l'écurie, les soins), `Animaux.md` (`BeteSauvage`, le lasso).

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
| 4 | **Carrière** | l'éducation de compétition (arrêt glissé, spin, rollback) | oui (bac à sable, pas encore à acheter) |

Benjamin : **un rond de débourrage à part** (pas la carrière : trop grande, trop chère au départ, et le cheval y fuirait). La carrière et l'écurie deviennent des objets à acheter et à poser (prix dans
`ReglagesRanch`, emprise pour le PC) ; le rond est un nouvel objet. Le cheval capturé au lasso est mené au rond.

## Le débourrage (à écrire un geste à la fois)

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

Un cheval **stressé** (peur) fait reculer la confiance ; la méthode compte (approcher trop vite l'effraie). Il garde la règle de l'éducation : **sans débourrage, il refuse et il est maladroit** (même règle
que pour chaque compétence, voir `Education.md`).

Ce qui existe déjà et servira : le lasso (capturer, `BeteSauvage`), la selle (objet tenu, `Selle`), la brosse (accessoire), le tuyau d'arrosage (soins), la longe n'existe pas encore, monter (`Cheval`).

## Ce qui est codé : l'approche (étape 1), 2026-11-03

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
  pistolet, les touffes s'effacent exactement où elle passe (trous dans la texture), les cases de la partie se démêlent (97 % pour finir), le pourcentage est dans la consigne (« Partie 2/4 : le dos (35 %) »), une pause, la partie suivante. On commence du côté où se tient
  le joueur. Pas d'eau. [E] quitte (ce qui est brossé reste brossé). Le progrès est celui des cases : il ne dépend jamais de ce que la brosse a réellement touché.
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
- Sur le cheval : **Caresser** (une main dessinée par code, `IconesRoue.Main`), **Monter** (ou **Seller** si on tient la selle ; l'image de la selle), et **Brosser** (l'image de la brosse tenue) seulement quand on tient la brosse.
- Une caresse lancée par la roue (`Debourrage.CommencerSoin`) dure jusqu'à ce qu'on l'arrête : [E] (l'invite dit « Arrêter »), Échap, ou s'éloigner. Un cheval hors débourrage se laisse caresser 3 s, immobile, détendu.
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
