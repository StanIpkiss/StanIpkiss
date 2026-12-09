# Éducation des chevaux : compétences de compétition et de particulier

Relu le 2026-12-09 (missions de chevaux codées) ; 2026-12-02 (audit : vente refusée d'un cheval sellé, cheval vendu retiré au chargement, gardes des séances communes `RefusCommun`) ; 2026-11-17 (objectif unique de la séance de la corde) ; avant : 2026-11-12

Voir aussi : `Elevage.md` (du sauvage au cheval monté : approche, rodéo, licol, longe, races), `Peur.md` (désensibilisation, peur en jeu), `Chevaux.md` (le cheval, l'écurie, les soins), `MiniJeux.md`.

## En bref

- Le joueur **spécialise** un cheval (Compétition ou Particulier ; Centre équestre pas encore) par des **séances actives** (un geste par compétence), lancées depuis la **fiche du box**. Le but final : le vendre à l'acheteur de son profil.
- **La vente (2026-12-02, compile, pas vue en jeu)** : `Commerces/AcheteurChevaux`, deux acheteurs posés par Benjamin (« Poser l'acheteur
  de chevaux de compétition / de particulier ici »). Sa boutique montre les chevaux du joueur à moins de `rayonAcheteurChevaux` (30 m) ;
  prix (× le palier de renommée du joueur depuis le 2026-12-08, `VentesParPalier.md`) = (`prixBaseChevalVendu` 1 500 + `prixParCompetence` 2 000 × compétences ACQUISES de son profil) × l'état (`facteurEtatCheval` 0,5
  à 1,15 : moyenne des jauges marquées « état », Jauge.etat : faim, soif, santé, propreté, pas l'endurance ; et pelage brossé) ; FICTIFS.
  Refusé : monté dessus, sellé (« Enlève d'abord la selle de … » : la selle partait avec lui), ou en séance. Vendu : longe détachée, le
  cheval part ; un cheval DE LA SCÈNE vendu est noté (`Sauvegarde.NoterChevalVendu`, `Partie.chevauxVendus`) et retiré au chargement (il
  revenait à son état de départ). Décidé par Benjamin : plusieurs acheteurs selon le profil ; le prix suit les compétences et l'état (pas la race,
  pas les stats).
- **Une compétence est acquise à 100 %, jamais avant** (Benjamin, 2026-11-05 : le seuil de 70 % n'existe plus, `EducationCheval.Seuil` = 100). Barre toujours verte.
- Sans compétence, le cheval fait quand même le mouvement, **mal** (il ne refuse jamais) ; le niveau 0-100 améliore la qualité du mouvement.
- Pas de condition d'élevage : tout cheval non sauvage peut faire des séances.

## Retiré (ne pas refaire)

- **Élevage par stats retiré le 2026-11-04** (Benjamin) : compétences de base Obéissance, Mener, Saut d'élevage ; `SeanceElevage`, `SeanceMener`, `SeanceSelle`, `SeanceSaut`, `SeanceAmeliorationSaut`, `MiniJeuSelle`, `MenerEnMain`, onglet Amélioration, cheval déchaîné, selle refusée, désobéissance, résistance aux ordres, « Cheval non élevé ». Copies : `Sauvegardes/Elevage-retire-2026-11-04/`. Aujourd'hui un cheval débourré monte, court et saute, stats au plus bas ; mené à la longe, il suit sans lutter.
- **Refus retiré le 2026-10-28** : le cheval ne refuse plus un ordre faute d'éducation (plus de `ChanceDeRefus`).
- **Cow sense retiré** (le bétail, c'est le ranch, pas la compétition) ; **spin et rollback retirés** (2026-11-04). **Immobilité** écartée du profil Particulier (on pourra attacher le cheval).
- Les degrés « maladroit / en progrès / maîtrisé » sur la fiche sont retirés (2026-11-05).

## Code

- `Chevaux/EducationCheval.cs` : niveaux (`niveaux[]` dans l'ordre Saut, ArretGlisse, Sprint ; `desensibilisation`, `tenirCorde`, `troupeau`), séances, fatigue, spécialisation. Ajouté au cheval à la première séance ou quand on le monte ; **non sauvegardé**.
  - `enum CompetenceCompetition { Saut, ArretGlisse, Sprint }`, `enum Specialisation { Competition, Particulier }`.
  - `Nom(c)`, `Description(c)` + constantes `DescriptionDesensibilisation/Corde/Troupeau` : la phrase de la fiche, ce que la compétence apporte (jamais une touche).
  - `Qualite(c)` = niveau / 100 ; `Acquise(c)` ; `EstDeCompetition` (les trois à 100).
  - `EnAutreSeanceQue(c)` : la piste d'arrêt glissé est cachée et sans verdict pendant la séance d'une autre compétence.
- `Chevaux/ChevalCompetences.cs` (partie de `Cheval`) : saut maladroit, saut ressenti, râle, sprint, rodéo. `Chevaux/ChevalPeur.cs` : tenir la corde, rabattage.
- `Chevaux/ExerciceArretGlisse.cs`, `RetourGlisse.cs`, `SouffleCheval.cs`, `CourseSprint.cs`, `Carriere.cs`, `ObstacleSaut.cs`, `SeanceCorde.cs`, `FauxTaureau.cs`, `CordeDeSelle.cs`, `SeanceTroupeau.cs`, `BallonTroupeau.cs`, `SeanceDesensibilisation.cs`, `ObjetEffrayant.cs`, `MateriauxPartages.cs`.
- UI : `Chevaux/FicheCheval.cs` + `UI/PlancheCheval.cs` (la fiche), `UI/RepereSprint.cs`, `UI/RepereCalme.cs` (anneau de temps).
- Débogage : « Ranch > Débogage > Élevage (tester une compétence) » (`Editor/Outils/DebogageElevage.cs`) : curseurs de niveau et boutons « Tester … » par compétence ; ne pose pas la question de spécialisation.

## La fiche du cheval (`FicheCheval`, `PlancheCheval`)

- Porte-fiche sur la façade de chaque box (prefab `Chevaux/FicheCheval`). [E] la prend en main ; la fiche est dessinée sur la planche, cliquable à la souris (clics testés par `RectTransformUtility`, sans EventSystem). Style : `Docs/Pancartes.md` et la mémoire « style de la fiche » (papier sur planchette, caméra en plongée, HUD caché).
- Contenu : jauges de soins, fatigue, puis onglets **Compétition** / **Particulier** / Centre équestre (grisé). Chaque ligne : nom, %, barre, description ; acquise = coche, ne se clique plus.
- Un clic sur une compétence lance sa séance (la fiche se raccroche) ; un clic sur la compétence en cours l'abandonne sans question.
- Cliquer une autre compétence pendant une séance : question Oui / Non (`PlancheCheval.Demander`) ; Oui abandonne et lance la nouvelle. Si le clic change aussi de spécialisation, seule la question de spécialisation est posée.
- Le cheval doit être dans le box, pas sauvage, pas monté.

## Séances : règles communes

- **Sauvegarde** (2026-11-26, « très important ») : une séance en cours est sauvée et reprend au chargement, avec ce qui était fait
  (`EducationCheval.Sauver` / `ReprendreSeance`, `Avancee` / `Reprendre` de chaque séance de particulier ; détail dans `Systeme.md`).

- Lancées depuis la fiche ; l'objectif s'écrit à gauche (`Objectifs`) : d'abord où aller, puis la ligne de la séance avec un point par manche (vert réussie, rouge ratée, blanc en cours, gris à faire), cochée si réussie, sinon en rouge avec le compte.
- **Fatigue** (`fatigueParSeance` 35, refus au-dessus de `fatigueMax` 65, `recuperationParMinute` 2,5).
- **Saut et Sprint** : en série, une erreur finit la séance sans gain ; **3 séances réussies = 100 %** (+33 % chacune).
- **Arrêt glissé** : encore l'ancien barème (`manchesParSeance` 3, `manchesAReussir` 3, `gainParReussite` 10, `gainParEchec` 2, `bonusSeanceBonne` 8). À aligner sur les autres si Benjamin le veut.
- Bilan en bas 12 s après la séance. Les objets des séances apparaissent au lancement et disparaissent à la fin.
- **Objets des séances en prefabs** (Benjamin garde les exercices) : `Prefabs/Chevaux/Resources/SeancesCheval/` (`ObjetEffrayantBache`, `…Drapeau`, `…Bidon`, `FauxTaureau`, `BallonTroupeau`), matériaux dans `Genere/Materiaux/SeancesCheval` (un par couleur, `materiauRentre` pour le ballon rentré). Chargés par nom (`Resources`) ; prefab absent : forme faite par code. Jamais écrasés. Les traits au sol restent tracés par code (taille dans les réglages de la séance).
- Optimisation : `SeanceCorde` / `SeanceTroupeau` ne refont le texte de l'objectif que si ce dont il dépend change ; matériaux partagés par couleur (`MateriauxPartages`, jamais modifiés).

## Spécialisation (règle de Benjamin, 2026-11-02)

- Une seule par cheval. En changer **efface toutes les compétences de l'ancienne** (acquises et en cours, dès niveau > 0) et abandonne la séance en cours.
- Question Oui / Non avant (`EducationCheval.SpecialisationQuittee`, `ChangerDeSpecialisation`, `PlancheCheval.Demander`) ; elle nomme la spécialisation actuelle, pas les compétences.
- Codé entre Compétition et Particulier ; Centre équestre pas encore.
- Idée gardée, pas codée : chaque spécialisation pousse le tempérament (compétition plus réactif, centre équestre plus placide) ; selon son tempérament, une spécialisation sera plus facile.

## Stats et spécialisation (`StatsCheval`, `MorphologieCheval`)

Stats : **Endurance** (vide : il ralentit seul, remonte au pas et à l'arrêt, pas de texte), **Vitesse**, **Vie** (= la santé des soins, avec un max par cheval). Max = race (petite base) + morpho ; la morpho suit l'entraînement (`MorphologieCheval`, progressif). Valeurs par défaut de `StatsCheval`, réglées en jeu par Benjamin :

| Profil | Morpho | Galop tenu | Vitesse galop | Vie max |
|---|---|---|---|---|
| Sans spécialisation (`auPlusBas`) | Équilibré | 20 s | ×0,7 | 40 |
| Compétition | Athlétique | 45 s | ×1,3 | 90 |
| Particulier (`versParticulier`, ne change pas la morpho) | Équilibré | 35 s | ×1,0 | 100 |
| Centre équestre | Robuste | 60 s | ×0,8 | 120 |

## Compétition

### Saut (`CompetenceCompetition.Saut`)
- Il saute toujours ; sans la compétence, au plus bas : `sautMaladroit` (hauteur), `retardSautMaladroit`, `receptionMaladroite` (dans `ChevalCompetences`). Le niveau amène à toute sa hauteur (`QualiteSaut`).
- Séance : aller à l'obstacle, puis **3 sauts réussis d'affilée** sur l'obstacle le plus haut, sans toucher la barre.
- La barre est posée juste sous sa limite (`BarreDeSeance` : `margeDeLaBarre` 0,75 de ce qu'il saute au mieux, lancé au galop), brille, et reprend sa place à la fin.
- **Piège** : le saut se juge à la hauteur où le cheval passe la ligne de la barre, pas au contact (le corps physique ignore la barre le temps du saut ; sinon il la frôlait et tombait dessus). Une barre renversée sans sauter ne compte pas.
- Saut ressenti (caméra) : `regardSaut`, `hausseSaut`, `descenteReception`, `plongeReception`, `dureeReception`.
- **Pas essayé.**

### Arrêt glissé (`ExerciceArretGlisse`)
- **La glisse** (`Cheval`) : freiner avec [S] (après avoir lâché [Z]) au-dessus de `partGalopGlisse` 75 % de **son** galop (un seuil fixe ne laissait aucune glisse aux chevaux lents). Il glisse (`freinageGlisse` 6,5 m/s² éduqué, `freinageGlisseNovice` 10 sans éducation, qui dévie et s'assoit à peine) jusqu'à `vitesseFinGlisse` 1,5 m/s (plus bas, le joueur relâchait [S] trop tôt) ou si on relâche [S]. `Cheval.GlisseTerminee` (événement statique, `ResultatGlisse`). Qualité figée au début du freinage (`QualiteGlisse`).
- **La pose** (`ChevalAnimation`, section « Arrêt glissé », pas de clip) : pose debout (`fonduGlisse`), bascule arrière autour de `pivotGlisse`, de `basculeGlisseNovice` 6° à `basculeGlisseAcquise` 13°, relevée en `releveGlisse`. Balancement gauche-droite refusé (« un non avec la tête »).
- **Ressenti en selle** (`Cheval`, « Glisse ressentie ») : éduqué, caméra en arrière (`reculGlisse`), plus bas (`descenteGlisse`), regard qui bascule (`basculeGlisse`), tremble (`secousseGlisse`, `frequenceSecousse`), champ resserré (`champGlisse`). Sans éducation (Benjamin : pas de caméra gauche-droite) : un début de cabrage fluide (`basculeGlisseMaladroite`, `hausseGlisseMaladroite`, `attaqueGlisseMaladroite`). Retour en `dureeRetourGlisse`.
- **Retours** : traces dans le sable sous les postérieurs (`RetourGlisse`, os `b_leg_5_L/R`, jusqu'à la glisse suivante), son `sonGlisse` ; souffle par foulée au galop (`SouffleCheval`, `souffles`) ; la zone clignote vert ou rouge (`dureeLueur`, sons `sonReussite` / `sonRate`). Sons vides en attendant le pack. Aucun texte (les mesures vont dans la console).
- **La piste** (prefab `Chevaux/PisteArretGlisse`, dans la carrière) : 18 × 4 m, zone cible dorée de 13 à 16,5 m. Réussi : glisse commencée dans la piste, à peu près droite (≤ 20°), menée jusqu'au bout, arrêt dans la zone et dans la largeur. Hors séance : essai libre, verdict sans progrès.
- **À régler en jouant** : la zone (`zoneCible`), la glisse, la longueur de la piste. **Pas essayé par Benjamin dans sa forme actuelle.**

### Sprint (`CourseSprint`, bloc de `Cheval`)
- Une course = une séance ; 3 séances réussies = 100 %.
- Piste ovale tracée par `Carriere` au lancement (`margeLice`, `largeurPiste` ; rien dans la scène ni le prefab).
- Objectif « Se placer sur la ligne de départ » (ligne jaune, `Carriere.SignalerDepart`). Dessus, le joueur perd les commandes : le cheval s'arrête, s'aligne, feu rouge ; à l'arrêt, aligné, [Z] relâché, vert (`attenteFeu`) ; [Z] avant = faux départ.
- 2 tours (`nombreTours`), ordres d'allure au hasard (surtout galop, `chanceGalop`) à atteindre à temps puis tenir (`tenueGalop`, `tenueLente`, `graceAllure`). Temps pour répondre = (temps physique + `margeOrdre`) × `aisanceDebutant` 1,3 − `reductionParPalier` 1 s par palier acquis, jamais sous `tempsMini` 1 s.
- Hors piste : chrono rouge `chronoHorsPiste` 2 s ; à 0, course annulée (sans perte du niveau acquis). `erreursPermises` 1 ; tomber ou descendre = ratée.
- En course l'endurance ne baisse pas et il tourne assez (`margeVirage`).
- `RepereSprint` : l'ordre en toutes lettres (Pas, Trot, Galop : demandé par Benjamin), temps en anneau, tours et chances en points.
- Acquise : `gainGalopSprint` +20 % au galop.
- **Pas essayé.**

## Particulier

Principe (Benjamin, 2026-11-05) : il fait ce que les autres ne font pas ; il travaille **avec** le joueur, même sans commande.

### Désensibilisation
Codée, pas essayée : voir `Peur.md` (`SeanceDesensibilisation`, `ObjetEffrayant`, 3 séances = 100 %).

### Tenir la corde (`SeanceCorde`, `FauxTaureau`, `CordeDeSelle`)
- **En jeu** (acquise, `CordeAcquise`) : un bovin pris au lasso peut être confié au cheval : viser la selle et [E] (monté ou à pied) pose la corde ; **rien ne se pose tout seul en descendant** (Benjamin). `RegardeLaSelle` vise la place de la selle (4 m, 70 cm près). Mains libres ; sans cavalier le cheval reste sur place (`EnSoin`) ; monté, il emmène la bête (`Bovin.chevalQuiTient`). Viser la selle ou [E] sur la bête : la corde revient. Sans la compétence, la bête suit le joueur.
- **Séance** : faux taureau sur son rail (`courseRail` 4 m, `vitessesRail` 2/3/4 m/s), lasso prêté puis repris.
- **Une seule zone de lancer** (trois ne se comprenaient pas) : rectangle de traits jaunes (`tailleZone` 7 × 3 m, `traitZone`), qui **change d'endroit à chaque manche** (`limiteZoneX/Z`, `ecartZones` 4 m, `distancesZone` 6-9 / 9-12 / 12-14,5 m ; le lasso porte à 16 m). Verte quand le cheval y est. **Le lancer se juge quand il part** (`Lasso.EnVol`) : tiré hors zone, il ne compte pas.
- Dès la prise, temps compté (`dureesTenue` 8/7/6 s, anneau `RepereCalme`) : poser la corde sur la selle, descendre, [E] sur lui = une prise. `prisesAFaire` 3, `erreursPourPerdre` 2 ; un lancer raté ne compte pas. 3 séances = 100 %.
- Objectif : un seul but pour toute la séance, « Immobiliser le faux taureau » (un point par prise, un rouge par erreur), coché quand la séance est réussie ; plus d'étapes écrites (Benjamin, 2026-11-17) : la zone jaune/verte, le viseur sur la selle, l'anneau du temps et [E] sur le faux taureau les montrent. À surveiller : rien ne dit de descendre après la prise ; si un joueur bloque là, proposer un repère visuel à Benjamin.
- Refusé : « le prendre en mouvement dès la 2e séance » (refus muet incompréhensible).
- **Pas fait** : bêtes sauvages (`BeteSauvage` n'est pas `ITenuParCheval`), limite de temps hors séance. **Pas essayé.**

### Diriger le troupeau (`SeanceTroupeau`, `BallonTroupeau`) — essai
- Benjamin ne veut ni exiger des bêtes du joueur, ni en faire apparaître, ni prendre celles d'un voisin ; il doute des ballons : « on teste, après on voit ».
- Séance : ballons et enclos jaune (au hasard au fond de la carrière). Monté, les pousser tous dedans (`nombresBallons` 3, 4) avant la fin du temps (`durees` 70, 65 s ; anneau `RepereCalme`). **2 séances = 100 %**.
- **Un ballon ne bouge que si le cheval le touche** (Benjamin) : poussé à sa vitesse × `poussee`, freiné par le sable (`freinageSable`, `freinageEnclos`), rebondit (`rebond`) ; le long de la lice le sable remonte (`margeLice`, `penteLice`) pour qu'il ne s'y coince pas.
- En jeu, acquise : la zone où le cheval pousse les vraies bêtes × `bonusRabattage` 1,4 (`Cheval.BonusRabattage`).
- **Pas essayé.**

### Idées non validées
Frein d'urgence (un veau coupe la route), bulle à pied (à la longe, le faire reculer d'un geste), mains libres, rappel au sifflet, retour seul au box, passager en coop.

## Centre équestre (rien de codé)
Filtrage des aides (ignore les ordres maladroits), parasites (ignore les gestes du cavalier), file indienne (garde son rang), polyvalence.

## Missions de chevaux (codé le 2026-12-09, à essayer)

**Le code** (`Economie/CommandesChevaux.cs`, comme `CommandesBetes`) :
- Clients `ReglagesRanch.clientsChevaux` : « Le ranch du fleuve » et « Le ranch des Reed » (spécialité particulier ; on vend à
  **l'éleveur de leur ranch**, posé à l'enclos de livraison des bêtes : `lieu` = nom du client des bêtes) et « L'acheteur de
  compétition » (`@competition` : l'acheteur de chevaux de compétition de la carte). Tous demandent le **« Permis pour les chevaux »**
  (1 500 $, renommée 40, dans `permisVente`). Le centre équestre n'est pas branché (rien dans la carte).
- La demande, **un cheval** : 1★ au moins une compétence, n'importe laquelle (les 6) ; 2★ en plus sa race (une fois sur deux) OU une
  compétence précise de la spécialité du client ; 3★ sa race + les 3 compétences de la spécialité + en pleine forme
  (`etatPleineFormeCheval` 0,9 : l'état de `AcheteurChevaux.Etat`, jauges et pelage brossé).
- Le prix, fixé à l'offre : `max(prix de la race chez l'éleveur — de toutes les races si elle n'est pas demandée —, (prixBaseChevalVendu
  + compétences demandées × prixParCompetence) × facteurEtatCheval.y)` × `bonusChevauxParEtoiles` (1,15 / 1,25 / 1,40) × palier. Délai
  `joursChevauxParEtoiles` (1 / 3 / 7 jours). Offres : une de chaque niveau par palier atteint et coché (comme les bêtes), un client =
  une commande à la fois ; `heuresPourAccepterChevaux` 6 h, `heuresEntreCommandesChevaux` 3 h ; renommée +4 / −2 (comme les bêtes,
  pas fixés avec Benjamin).
- Livrer : amener le cheval à moins de `rayonAcheteurChevaux` (30 m) du client (à la longe, ou dans le van garé là), lui parler, « sa
  boutique » : groupe **« Commande »**, chaque cheval amené au prix de la commande, grisé avec la raison s'il ne convient pas. Vendu :
  payé, commande réussie. L'éleveur d'un ranch ouvre cette vente (`EleveurAcheteur.OuvrirVente` : un `AcheteurChevaux` « commandes
  seulement » posé sur lui) quand on n'a pas amené de bovin.
- Téléphone : cartes dans l'appli « Commandes » ; un client qui s'ouvre écrit ; un client qui attend le permis l'écrit (`BureauDuComte`,
  seulement si le joueur a un cheval). Sauvé : `Partie.commandesChevaux`. Journal `Logs/Tests/commandes_chevaux.txt`. [F8] > Vendre >
  Missions. Essai : « TOUT LANCER : les missions de chevaux (carte de debug) » : achète le « Ranch de la prairie » (135 × 130 m) et y
  pose, comme au PC, une écurie (chevaux d'essai dans les box, râteliers et bacs pleins), une carrière et une grange pleine de foin,
  sur les places les plus plates ; van garé à la route la plus proche ; relancé sur une partie sauvée, ne repose rien.

Validé par Benjamin le 2026-12-09 :
- Comme les missions de bêtes : ouvertes par un **permis pour les chevaux** (« similaire aux autres permis ») ; sans permis, la vente
  directe aux deux acheteurs reste ouverte.
- **Les étoiles = la précision de la demande** : 1★ « juste une compétence, n'importe laquelle » (2026-12-09 ; avant : n'importe quel
  cheval, mais acheter puis revendre tout de suite rapportait sans dresser) ; 2★ une précision en plus
  (« une race spécifique », « un cheval avec une compétence ») ; « plus on monte, plus c'est précis, il demande plus de choses ».
- Le nombre de chevaux reste petit au début (4 box, un cheval demande du temps : « on peut pas demander direct 10 chevaux »).
- **Les clients, pour l'instant** : les ranchs voisins (« quelqu'un qui a un terrain avec des chevaux » : ranch du fleuve, Reed),
  **un centre équestre à côté de l'école** (sa « zone avec les chevaux », rien n'existe encore) et l'acheteur de compétition. Pas les
  habitants du quartier (« que des petites maisons, aucune place pour un cheval »).
- **Chiffres** (tableau Google « equilibrage_ranch », onglet **« Chevaux »**, créé le 2026-12-09 ; codés tels quels) :
  valeur du cheval en mission = le plus haut de son prix d'achat (sa race) et de sa vente directe ; prix = valeur × bonus 1,15 / 1,25 /
  1,40 (1★ / 2★ / 3★) × prix du palier ; délais 1 / 3 / 7 jours ; 1 cheval par mission ; permis 1 500 $, renommée 40. Règle de
  Benjamin : une mission ne fait jamais perdre d'argent par rapport à l'achat (« plus que le prix d'achat, un peu plus quand même »).
- À décider : quand on demande plus d'un cheval, le détail du 3★, prix et chiffres du permis.

## Reste à faire / à décider

- Essayer en jeu : saut, arrêt glissé, sprint, corde, troupeau, désensibilisation.
- Arrêt glissé : aligner sa progression sur « 3 séances = 100 % » ?
- La vente (qui achète, à quel prix), l'étiquette « cheval de compétition » sur la fiche.
- Idées pas codées : les soins qui influencent l'apprentissage, un potentiel par cheval, une fatigue par jour, des compétences qui se perdent sans travail.
- Centre équestre : spécialisation et compétences.
