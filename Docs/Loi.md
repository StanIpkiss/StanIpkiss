# La loi : délits et témoins

Relu le 2026-11-17 (audit : `Delits.EnCours` vidé à chaque scène chargée ; le promeneur ne disparaît plus le soir) ; avant : 2026-11-14 (création, demande de Benjamin : « un système de témoin, qui va servir pour un meurtre, etc. » ; « un PNJ qui fait sa
vie, et s'il voit le joueur il passe un coup de fil »). Codé, compile ; pas vu en jeu. Premier délit branché : le vol de voiture des Reed
(`VolReed.md`). Le shérif (qui arrive après l'appel) : plus tard.

## Le principe (comme les bruits, `Peur.md`)

La SOURCE déclare le délit sans savoir qui est là ; chaque PNJ décide seul s'il le voit. Jamais de code qui vise un témoin.

## Les classes (`Scripts/Loi`)

- **`Delit`** (sérialisé, réglé sur la source) : `genre` (`GenreDelit` : Vol, VolVoiture, Agression, Meurtre ; toujours ajouter à la
  fin), `clanVictime`, `perteStatut` (perdu chez ce clan quand c'est dénoncé), `bruit` (12 m : plus près, un témoin l'ENTEND et se
  retourne, même dos à l'auteur ; 2026-11-14, mesure : sur 4 habitants, 3 tournaient le dos au vol, à 143°, 123° et 169°).
- **`Delits`** (statique) : `Commencer(delit, auteur, objet)` → un `ActeDelit` en cours jusqu'à `Finir()` (forcer une portière, s'enfuir) ;
  `Ponctuel(delit, auteur, durée)` (un coup de feu, plus tard) ; `EnCours` ; `Denoncer(acte, témoin)` (une fois par acte : le statut du
  clan victime baisse, `Denonces` compte, l'événement **`Denonce`** prévient le reste du jeu : le shérif, plus tard). Une scène qui en
  remplace une autre (fin du tutoriel, [F10] > Charger) vide `EnCours` (sans `Fini`) ; `Denonces` et les affaires connues restent.
- **`TemoinPnj`** : posé tout seul sur chaque PNJ habillé au chargement d'une scène (comme `RegardConversation`) et sur les promeneurs.
  Toutes les 0,2 s, il regarde les délits en cours :
  - il **voit** l'auteur à moins de `distanceVueJour` (35 m) / `distanceVueNuit` (12 m ; la nuit de 20 h 30 à 6 h), dans son
    **champ** (75° de chaque côté de son avant RÉEL, `OrientationPnj`) ou tout près (`distanceRemarque` 4 m, il l'entend), **sans rien
    entre eux** (un rayon des yeux au torse : le premier obstacle doit être l'auteur ou ce qu'il vole) ;
  - vu pendant `tempsPourReconnaitre` (0,6 s) : il s'**arrête** et se **tourne** vers l'auteur (`CorpsPnj.Suspendre`, `FaireFace`), sort
    son **téléphone** et appelle (`GestePnj.Telephoner` : la main droite à l'oreille, un petit pavé sombre dans la main, la tête vers
    l'auteur) ; sans squelette (capsule), l'appel se fait sans geste ;
  - pendant l'appel, une **icône** flotte au-dessus de sa tête (`IconeAppel`, 2026-11-14, Benjamin : « aucun feedback du témoin qui
    appelle ») : un rond rouge sombre, un téléphone blanc qui sonne (`IconesBoucher.Telephone`, dessiné par code), tourné vers la caméra,
    qui bat ; plus grand de loin (jusqu'à ×4) ;
  - l'appel fini (`dureeAppel` 6 s) : **dénoncé** ; il reprend sa vie (`CorpsPnj.Reprendre`). `appelle` décoché : il voit, ne dit rien.
  - `Occupe` / `OccupeDe(t)` : sa routine attend pendant l'appel.

## Le promeneur (`_Sandbox/VieDesPnj/Scripts/FlanerPnj.cs`)

Un PNJ qui fait sa vie dehors : il va d'un trottoir de maison à un autre (quartier résidentiel, `QuartierResidentiel.Trottoir`) dans
`rayonPromenade` (45 m) de son départ, ailleurs vers un point libre au hasard ; s'arrête `pause` (4 à 12 s) ; chemin par `Chemin` (A*) ;
ordres à `CorpsPnj`. Attend pendant un appel, un geste, une conversation. Prefab : **Ranch > PNJ > Créer le prefab
PromeneurResidences** (capsule, « Parler », `FlanerPnj`, `TemoinPnj` ; jamais écrasé) : à habiller et poser sur un trottoir.
- **Il ne disparaît plus** (2026-11-17, Benjamin : « le promeneur ne doit plus disparaître ») : avant, de `heureRentree` (20 h 30) à
  `heureSortie` (7 h), il rentrait à sa porte et n'était plus là (rendus, colliders, témoin coupés). C'est retiré : `FlanerPnj` seul est un
  FIGURANT qui se promène à toute heure (le témoin posé par le vol des Reed, ceux de la scène d'essai). Le promeneur posé dans la carte
  devient un HABITANT (`CerveauPnj`, une vraie maison ouverte) par « Commerçant et promeneur : en faire des habitants » (`Pnj.md`) : son
  `FlanerPnj` est désactivé (flâner est une action de son cerveau, même rayon), ses heures du soir deviennent le créneau « Dormir » de sa
  maison. Un `FlanerPnj` sur un PNJ qui a un cerveau se coupe tout seul.

## Ajouts à la base des PNJ (`Pnj.md`)

- `CorpsPnj` : **suit le sol** en marchant (`suivreSol` : rayon sous lui, marches de moins de 0,45 m) ; `Suspendu`.
- `GestePnj.Telephoner(pnj, regarde, durée, fini)`.
- La ligne de mesure « [Orientation] » est retirée de la Console.

## Les réactions selon le caractère (2026-11-14 ; codé, compile, pas vu en jeu)

Benjamin : « chaque PNJ peut réagir différemment selon ses caractéristiques : appeler, fuir, vouloir confronter, s'en ficher » ;
**validé** : les traits donnent les CHANCES de chaque réaction, un tirage décide.
- **`CaracterePnj`** (`_Sandbox/VieDesPnj/Scripts`) : sur la FICHE (`ProfilPnj.caractere`, « Caractère (0 à 100) ») : `civisme`, `peur`,
  `temperament` (la liste grandira avec ce qui s'en sert). **`CaractereIci`** sur un PNJ posé : son caractère à lui (figurant sans
  fiche, essais) ; lecture de ses chances. `CaracterePnj.De(pnj)` : l'un, sinon l'autre, sinon 50 partout.
- **Chances** (`ChancesTemoin`) : appeler = civisme × (0,5 + peur/200) ; fuir = peur × (1 − tempérament/100) ; confronter =
  tempérament × (1 − peur/100) × (0,3 + 0,7 × civisme/100) ; s'en ficher = 100 − civisme ; ramenées à 100 %. Exemples (civisme/peur/
  tempérament) : honnête (90/50/30) appelle 53 %, fuit 28 % ; dur (70/10/90) confronte 48 %, appelle 29 % ; peureux (50/90/20) fuit
  42 %, appelle 28 % ; je-m'en-foutiste (10/30/40) s'en fiche 72 %.
- **`TemoinPnj`** : vu pendant 0,6 s → un **« ! »** orange au-dessus de sa tête (`IconeAppel.Alerte`), souvenir `vu_delit`, et UNE
  réaction par délit (`reaction` : selon son caractère, ou toujours la même pour un essai) :
  - **appeler** : le téléphone (geste + icône), puis dénoncé ;
  - **fuir** : il COURT (`CorpsPnj.Courir`, la course du contrôleur à Avant = 4 : `MarchePnj`) à `distanceFuite` (18 m) de l'auteur,
    puis reprend sa vie ;
  - **confronter** : il marche jusqu'au joueur (le but le suit) et lui parle avec SON dialogue ; le crochetage s'arrête pendant la
    conversation ; sans dialogue, joueur en voiture ou pas atteint en 12 s : il appelle ; s'il le revoit forcer la même voiture après
    lui avoir parlé : il appelle ;
  - **s'en ficher** : rien (il s'en souvient).
  - (2026-11-14, Benjamin : « un PNJ agressif, dur, peut venir battre le joueur ») **confronter** se partage : avec la chance
    `ChanceSeBattre` = tempérament × (1 − peur/200), il **vient se battre** (le combat : `Combat.md`, `CombattantPnj`) ; s'il le revoit
    recommencer ensuite, il appelle. Sinon il vient lui parler.
- **L'appel** dure 5 s (`ReglagesRanch.dureeAppelTemoin`), puis le délit est dénoncé. Frappé pendant son appel : il lâche l'appel et se
  défend. (Prendre ou faire raccrocher le téléphone : essayé puis **retiré** le 2026-11-14, Benjamin : « on n'a aucun feedback, on reste
  simple ».)
- **La mémoire et la renommée** (2026-11-14, Benjamin : « relier la renommée et la mémoire ») : un témoin qui a vu un délit s'en souvient
  (`vu_delit`) et fait **moins confiance** au joueur (`confiancePerdueTemoin` 10) ; s'il a fui, il en a **peur** (`peurGagneeTemoin` 10).
  Un PNJ frappé : souvenir `frappe_par_joueur`, peur + `peurFrappe` (15), confiance − `confianceFrappe` (20). Ses dialogues le lisent
  (« Sa confiance / Sa peur est d'au moins… », « Il vient de voir le joueur commettre un délit »). Un délit **dénoncé** : **renommée +**
  `renommeeDelitDenonce` (1, une fois par affaire : « un coup qui se sait ») ; un PNJ mis **K.O.** par le joueur : renommée +
  `renommeeBagarreGagnee` (1).
- **Il ne rappelle pas** (Benjamin) : un témoin qui a appelé pour une voiture ne réagit plus à cette voiture.
- Chances de se battre, scène d'essai : honnête 22 %, peureux 11 %, dur 85 %, je-m'en-foutiste 34 %.
- **Cartes de dialogue** (catégorie « Les témoins ») : Si… « Il vient de voir le joueur commettre un délit » (`vient_de_voir_delit`,
  aujourd'hui) ; Faire… « Il appelle pour dénoncer ce qu'il a vu » (`temoin_appelle`, termine le dialogue) ; « Il oublie ce qu'il a vu
  (il ne dénoncera pas) » (`temoin_oublie` : plus d'appel pour cette voiture). À mettre en TÊTE de son dialogue (la situation d'abord).
- **`VoitureVolable`** (`Scripts/Vehicules`) : sur une voiture garée de décor, elle devient une voiture à voler sans mission (son `Delit`
  réglable : clan du propriétaire, perte).

## La scène d'essai

**Ranch > Essais > Scène d'essai des témoins** (« Refaire… » la reconstruit ; `Editor/Outils/SceneEssaiTemoins.cs` ; créée toute seule
une fois si elle manque, quand la scène ouverte est enregistrée ; cliqué en Play, le menu arrête le Play puis l'ouvre) :
`Assets/Ranch/Scenes/Essais/Temoins.unity`, le joueur, l'heure, une voiture à voler au milieu, quatre `PromeneurResidences` qui se promènent
(14 m) avec leur caractère : honnête, peureux, dur, je-m'en-foutiste. L'objet **« Essai des témoins »** (`EssaiTemoins`) : en Play,
refermer la voiture, remettre les témoins à leur place (tout oublié), jour / soir / nuit, et l'état et les chances de chaque témoin.

## La police

Codée puis **retirée** le 2026-11-14 (Benjamin : « on fera le système de police plus tard, on le refera proprement et on se concentrera
dessus »). Ce qui avait été fait (arrivée, poursuite, semer, menottes, poste, amende) est gardé dans `Sauvegardes/Police-retiree/`.

## Pas encore

- Le **shérif** qui arrive après l'appel (validé dans le bloc ★ : « le témoin appelle le shérif, qui arrive »).
- Les autres délits (agression, meurtre, armes) ; les témoins du désert (proposition du brouillon : ils n'appellent pas).
- Faire taire un témoin, l'empêcher d'appeler.
