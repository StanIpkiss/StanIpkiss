# Éducation des chevaux : conception (rien n'est codé)
> **Une compétence est acquise à 100 %, jamais avant** (Benjamin, 2026-11-05 : le seuil de 70 % dont il est question plus bas n'existe plus : `EducationCheval.Seuil`). Barre toujours verte.
> **Fiche du cheval (2026-11-05)** : chaque compétence a sa phrase, à quoi elle sert (`EducationCheval.Description`, demandé par Benjamin : ce qu'elle apporte, jamais une touche).
> **Séances d'éducation, optimisation invisible (Relu le 2026-11-08)** : `SeanceCorde` et `SeanceTroupeau` ne reconstruisent le texte de l'objectif que quand ce dont il dépend change (phase, en selle, dans la zone, prises, erreurs / ballons rentrés) ; la couleur du trait de la zone n'est écrite que quand le cheval y entre ou en sort. Les matériaux des formes provisoires (objets effrayants, ballons, faux taureau, traits, corde de selle) sont partagés par couleur (`MateriauxPartages`, jamais modifiés ; le ballon rentré prend le matériau vert). Rien ne change à l'écran.
> **Objets des séances en prefabs (Relu le 2026-11-08, Benjamin garde les exercices)** : bâche, drapeau, bidon (`ObjetEffrayant`), faux taureau (`FauxTaureau`), ballon (`BallonTroupeau`) sont des prefabs de `Prefabs/Chevaux/Resources/SeancesCheval` (`ObjetEffrayantBache`, `…Drapeau`, `…Bidon`, `FauxTaureau`, `BallonTroupeau`), créés par « Ranch > Migrations > Chevaux : prefabs des objets des séances » (aussi dans « Mettre à jour les prefabs et les scènes ») avec la forme exacte du code (mêmes méthodes `Construire`), matériaux en assets dans `Genere/Materiaux/SeancesCheval` (un par couleur ; le vert du ballon rentré : `materiauRentre`) ; jamais écrasés. Les séances les chargent par leur nom (`Resources`, rien à lier sur le cheval ni la carrière) ; prefab absent : la forme est faite par code, comme avant. Les traits au sol (cernes, zone de lancer, enclos) restent tracés par code : leur taille vient des réglages de la séance.
> **Piste d'arrêt glissé (2026-11-05)** : cachée et sans verdict pendant la séance d'une autre compétence (`EducationCheval.EnAutreSeanceQue`) ; hors séance, les essais libres restent possibles.

> **Compétences de compétition (2026-11-04)** : Saut, Arrêt glissé, Sprint : les trois seules pour l'instant (le spin et le rollback sont retirés, Benjamin). **Le cow sense est retiré** (Benjamin : le bétail, c'est le ranch ; un cheval de compétition, c'est la compétition) ; le Saut prend sa place (`CompetenceCompetition.Saut`). Il saute toujours, au plus bas sans la compétence (hauteur `sautMaladroit`, retard, réception lourde) ; le niveau amène à toute sa hauteur (`QualiteSaut`). **Séance** (`EducationCheval`, depuis la fiche ; règle de Benjamin) : aller à l'obstacle, puis 3 sauts réussis **d'affilée** sur l'obstacle le plus haut, sans toucher la barre (une erreur finit la séance, sans gain) ; **3 séances réussies = 100 %** (+33 % chacune, `QualiteSaut` = niveau / 100). La barre est posée juste sous sa limite (`BarreDeSeance` : `margeDeLaBarre` 0,75 de ce qu'il saute au mieux à son niveau, lancé à son galop), brille, et reprend sa place à la fin. **Le saut se juge à la hauteur où le cheval passe la ligne de la barre, pas au contact** (le corps physique ignore la barre le temps du saut : il frôlait la barre et tombait dessus, même assez haut). Une barre renversée sans sauter ne compte pas comme une manche. Débogage : curseur « Niveau de saut ». **Pas essayé.**

> **Sprint (2026-11-04, à la place du spin)** : `CourseSprint`, bloc de `Cheval`. Séance depuis la fiche : **une course = une séance** ; 3 séances réussies = 100 % (33 % chacune, rien si ratée). Piste : ovale tracé par `Carriere` au lancement (`margeLice`, `largeurPiste` ; rien dans la scène ni le prefab). Objectif « Se placer sur la ligne de départ », ligne en jaune (`Carriere.SignalerDepart`). Arrivé dessus, le joueur perd les commandes jusqu'au vert (ni avancer, ni reculer, ni tourner, ni sauter) : le cheval s'arrête, se met seul dans le sens de la piste, et le feu rouge s'allume ; une fois à l'arrêt, aligné, [Z] relâché, il passe au vert (`attenteFeu`) ; [Z] avant : faux départ. Puis 2 tours (`nombreTours`) avec des ordres d'allure au hasard (galop surtout, `chanceGalop`) : l'allure doit être atteinte à temps, puis tenue (`tenueGalop`, `tenueLente`, `graceAllure`). Temps pour répondre = (temps physique du cheval + `margeOrdre`) × `aisanceDebutant` 1,3, moins `reductionParPalier` 1 s par palier acquis (séance réussie), jamais sous `tempsMini` 1 s. Hors de la piste : chrono rouge de `chronoHorsPiste` 2 s (revenu à temps, il repart de zéro) ; à 0, course annulée, séance ratée, sans toucher au niveau déjà acquis ; ça ne consomme pas de chance. `erreursPermises` 1 : la 2e erreur d'allure annule la course ; tomber ou descendre la rate. En course, l'endurance ne baisse pas (20 s de galop à ses stats les plus basses, moins que la course) et il tourne assez pour les virages (`margeVirage`). Repère `RepereSprint` : l'ordre écrit en toutes lettres (Pas, Trot, Galop, demandé par Benjamin), le temps en anneau, tours et chances en points. La compétence ajoute `gainGalopSprint` 20 % au galop à 100 %. **Pas essayé.** Débogage : curseur et bouton « Tester le sprint ».

> **ÉLEVAGE RETIRÉ le 2026-11-04 (Benjamin).** Obéissance, Mener, Saut (compétences), leurs séances (`SeanceElevage`, `SeanceMener`, `SeanceSelle`, `SeanceSaut`, `SeanceAmeliorationSaut`), `MiniJeuSelle`, `MenerEnMain`, l'amélioration du saut, le cheval déchaîné, la selle refusée, la désobéissance et la résistance en selle n'existent plus (copies : `Sauvegardes/Elevage-retire-2026-11-04`). Tout ce qui en parle plus bas est de l'histoire. Aujourd'hui : un cheval sauvage se calme (approche), se débourre (rodéo), puis se monte, court et saute, **toutes ses stats au plus bas** (`StatsCheval.auPlusBas` : 20 s de galop, vitesse ×0,7, vie 40 ; saut limité à 78 cm : `sautMaladroit`). Mené à la longe, il suit sans lutter. Les compétences de **compétition** (arrêt glissé…) restent, sans condition d'élevage.


Statut : **réflexion avec Benjamin, 2026-11-01 ; premier exercice codé le 2026-11-02 (l'arrêt glissé, avec ses séances et la fiche du cheval) ; le 2026-10-28,
Benjamin juge la phase « pas du tout » : refus retiré, phase à refaire (voir plus bas)**. On avance petit à petit, un exercice à la fois, en commençant par la
**compétition** ; les deux autres profils sont notés ici pour ne pas les perdre. Voir aussi `Elevage.md` (le débourrage, obligatoire avant l'éducation ; les races ; l'achat), `Chevaux.md` (le cheval, l'écurie, les soins), `MiniJeux.md` (le modèle de mini-jeu).

## L'idée

Le joueur **éduque un cheval pour un type d'acheteur**, puis le vend à celui-ci. L'éducation passe par des **objets** et des **séances actives** : un geste
(un mini-jeu) par exercice. Une fois les exercices d'un profil réussis, **le cheval devient** un cheval de ce profil (par exemple « cheval de compétition ») et peut
être vendu à l'acheteur qui lui correspond.

Décisions de Benjamin (2026-11-01) :
- Éduquer = **séances actives, un geste par objet** (pas un entraînement automatique).
- Pas de commandes d'acheteurs au départ : on **dresse selon le besoin**. Choisir un profil (compétition, particulier, centre équestre), faire les mini-jeux qu'il demande ;
  le cheval en sort avec ce profil.
- Les chevaux : **d'abord par achat**, la naissance au ranch viendra ensuite.
- **On commence par la compétition.** Les trois profils ont chacun leurs quatre compétences (ci-dessous).

## Les trois profils et leurs compétences

Les mots sont ceux de Benjamin ; les explications sont ma lecture (à corriger).

### 1. Cheval de compétition (en premier)
Le modèle est le monde du western (reining, cutting) :
- **Cow sense** : le sens du bétail. Le cheval suit les mouvements d'une vache, la bloque et lui barre la route (cutting). Demande des bêtes dans une carrière.
- **Sliding stop** : l'arrêt glissé. Au galop, il s'arrête net en glissant sur les postérieurs.
- **Le spin** : la pirouette rapide. Il tourne sur place, autour de ses postérieurs.
- **Le rollback** (retiré le 2026-11-04, plus dans le jeu) : l'arrêt suivi d'un demi-tour immédiat sur les hanches, puis il repart dans l'autre sens.

### 2. Cheval pour un particulier (une personne, un cavalier, une écurie)
> **Le principe (2026-11-05)** : il doit FAIRE quelque chose que les autres ne font pas. Le cheval de compétition est le meilleur quand on le pilote ; celui de particulier travaille AVEC le joueur, même sans commande. À venir, proposés : mains libres (il continue seul), rappel au sifflet, retour seul au box, passager en coop.
>
> **Diriger le troupeau (2026-11-05, compilée, pas essayée, ESSAI)** : 3e compétence. Benjamin ne veut ni exiger des bêtes du joueur, ni faire apparaître des animaux, ni utiliser les bêtes d'un voisin ; il doute des ballons : « on teste, après on voit ». **Séance** (`SeanceTroupeau`, `BallonTroupeau`, depuis la fiche, onglet Particulier) : ballons et enclos (tracé jaune, tiré au hasard au fond) dans la carrière dès le lancement, disparus à la fin. Monté, les pousser tous dans l'enclos (`nombresBallons` 3, 4) avant la fin du temps (`durees` 70, 65 s, valeurs de départ ; anneau `RepereCalme`). **Un ballon ne bouge que si le cheval le touche** (Benjamin, 2026-11-05 : « un ballon n'avance pas tout seul » : ils ne fuient plus) : le corps du cheval le pousse à sa vitesse × `poussee`, il roule, le sable le freine (`freinageSable`, `freinageEnclos`), il cogne les autres, rebondit (`rebond`). Le long de la lice, le sable remonte (`margeLice`, `penteLice`) : il redescend et ne s'y coince plus. **2 séances = 100 %** (Benjamin, 2026-11-05 : « 2 session suffit pour cette compétence »). **En jeu** : acquise, la zone où le cheval pousse les vraies bêtes est multipliée par `bonusRabattage` 1,4 (`Cheval.BonusRabattage`). Débogage : curseur et bouton dans « Ranch > Débogage > Élevage ».
>
> **Tenir la corde (2026-11-05, compilée, pas essayée)** : 2e compétence. **En jeu** : une fois acquise (`CordeAcquise`, 3 séances), un bovin pris au lasso peut être confié au cheval : **le joueur vise la selle et fait [E] (monté ou à pied) pour poser la corde ; rien ne se pose tout seul en descendant** (Benjamin, 2026-11-05 ; la selle n'est pas encore un objet à viser : `RegardeLaSelle` regarde sa place sur le dos, à 4 m et 70 cm près). Le lasso quitte l'inventaire, les mains sont libres ; sans cavalier, le cheval reste sur place (`EnSoin`) ; monté, il emmène la bête derrière lui ; elle reste près de lui (`Bovin.chevalQuiTient`). Viser de nouveau la selle, ou [E] sur la bête : la corde revient au joueur. Remonter ne la reprend pas. Sans la compétence, rien ne change : la bête suit le joueur. **Pas fait** : les bêtes sauvages (`BeteSauvage`, pas `ITenuParCheval`), une limite de temps hors séance.
> **Séance** (`SeanceCorde`, `FauxTaureau`, depuis la fiche, onglet Particulier) : le faux taureau est dans la carrière dès le lancement et disparaît à la fin (forme provisoire par code, avec collider). Un lasso est prêté une fois dans la carrière, repris à la fin. Il va de gauche à droite sur son rail dès la 1re séance (`courseRail` 4 m, `vitessesRail` 2, 3, 4 m/s). **Zone de lancer** (Benjamin, 2026-11-05) : **une seule**, un rectangle de traits jaunes au centre vide (trois zones affichées ensemble ne se comprenaient pas), **tracé sur le sable de la carrière dès le lancement** (`tailleZone` 7 × 3 m, `traitZone`). **Il change d'endroit à chaque manche** (Benjamin, 2026-11-05), après une prise ou une erreur, tiré au hasard dans la carrière (`limiteZoneX`, `limiteZoneZ`), à au moins `ecartZones` 4 m du précédent, à une distance du faux taureau qui monte à chaque séance (`distancesZone` 6-9, 9-12, 12-14,5 m ; le lasso porte à 16 m : à la 3e, il peut être hors de portée au bout de son rail). Il passe au vert quand le cheval y est. Il faut y être pour tirer : **le lancer se juge quand il part** (`Lasso.EnVol`), tiré dehors il ne compte pas, même si la boucle passe sur lui ; l'objectif dit « Aller dans la zone ». Le prendre au lasso, en selle, depuis la zone ; **dès la prise, le temps est compté** (`dureesTenue` 8, 7, 6 s, anneau `RepereCalme` sans souris) : viser la selle et poser la corde, descendre, [E] sur lui : une prise. Temps écoulé : une erreur. `prisesAFaire` 3, `erreursPourPerdre` 2. Un lancer raté ne compte pas. 3 séances = 100 %. (Une règle « le prendre en mouvement dès la 2e séance » a été retirée : un refus muet, la boucle retombait sans raison visible ; la vitesse du mannequin suffit.) Mesuré avec 14 s comptées après la descente, mannequin fixe : 7,6 et 3,5 s, jugé trop long (Benjamin, 2026-11-05). Débogage : curseur et bouton dans « Ranch > Débogage > Élevage ».
>
> **2026-11-05** : **la désensibilisation est codée, pas essayée** (`Peur.md` : objets posés dans la carrière le temps de la séance, tension, 3 séances = 100 %). La peur en jeu aussi (`Peur.md` : bruits, écarts, grosse frayeur). **L'immobilité est écartée** (Benjamin, 2026-11-05 : on pourra attacher le cheval). Propositions pour la suite, non validées : Frein d'urgence : un veau coupe la route, réagir à n'importe quelle allure. Bulle à pied : à la longe, marcher, s'arrêter, le faire reculer d'un geste (il dérive, il ne lutte jamais). Le bétail (cow sense retiré de la compétition) aurait sa place ici. Rien de validé hors la peur.
- **Désensibilisation totale** : il reste calme face à tout (bruits, objets, bâches, circulation).
- **L'immobilité absolue** : il reste planté là où on le laisse, sans bouger.
- **Le frein d'urgence** : il s'arrête immédiatement sur ordre, de n'importe quelle allure.
- **Le respect de la bulle à pied** : à pied, il garde sa distance, ne bouscule pas le joueur, ne lui marche pas dessus.

### 3. Cheval de centre équestre
- **Filtrage des aides** : il ne réagit pas aux ordres maladroits d'un débutant, seulement à ceux qui ont un sens.
- **Parasites** : il ignore les gestes parasites (le cavalier qui bouge, qui tire, qui s'agite).
- **La discipline de la file indienne** : il suit le cheval de devant à bonne distance, garde son rang, ne double pas.
- **La polyvalence et l'adaptabilité** : il s'adapte à des cavaliers et des exercices différents.

## Ce que ça veut dire pour le jeu (pistes, à valider)

- Chaque compétence = **un exercice, donc un mini-jeu ou une mécanique de séance**, avec son objet (de la carrière : barres, cônes, repères au sol ; des bêtes pour le cow sense ; une
  longe ou une bâche pour la désensibilisation…). Voir `MiniJeux.md` pour ce qui existe déjà et ce qui n'est pas un mini-jeu.
- Un cheval a, pour son profil en cours, **quatre jauges** (une par compétence) ; elles montent aux séances. Les quatre au niveau voulu : il **devient** un cheval de ce profil.
- Le profil reste dans la tête du joueur au début (pas d'acheteur qui commande) ; la vente viendra après.
- Les soins (faim, soif, santé, propreté, selle) restent la base : un cheval mal soigné s'éduque mal et se vend mal. Idée à valider : fatigue ou moral qui limite les séances
  par jour.
- Le cheval du jeu est aujourd'hui un blockout (cubes) avec un moteur d'animation calculé (`AnimationCheval`) : sliding stop, spin et rollback demandent des **animations et une
  physique de cheval** qui n'existent pas (l'arrêt n'a pas de glisse, pas de pirouette). Il faudra les écrire ou attendre les vrais modèles.

## Réponses de Benjamin (2026-11-01, suite)

- **Mesure de la réussite : un seuil à atteindre** (pas de score cumulé).
- **Cow sense : avec les vaches** (du ranch). Les détails (le geste, comment on les amène) : pas encore décidés.
- **Le vrai modèle de cheval avec son rig n'est pas nécessaire pour commencer** : la logique des exercices (arrêt en tant de mètres, tours sur place, demi-tour après arrêt, suivi d'une vache) se
  prototype avec le cheval actuel. Le modèle avec son rig sert à l'**apparence** (glisse des postérieurs, pirouette, inclinaison) ; liste des animations à demander plus tard : voir ci-dessous.
- Proposition en attente de validation : le joueur **est en selle** et fait lui-même l'exercice avec les commandes du cheval ; le jeu juge le résultat.

### Ce qu'il faudra au rig (à donner à l'artiste, plus tard)
Os des postérieurs et du bassin bien séparés (glisse et pivot), colonne souple (inclinaison dans le spin), cou et tête libres (cow sense : il fixe la vache, tête basse), et des animations :
arrêt glissé, pirouette gauche et droite, demi-tour sur les hanches, marche en suivant une vache (déplacements latéraux). Le blockout actuel calcule déjà les allures, les virages et le saut
(`AnimationCheval`).

## Questions ouvertes pour la compétition (hors arrêt glissé)

1. **Cow sense** : les vaches, oui ; reste à décider si le joueur est à cheval et comment elles sont amenées dans la carrière.
2. **Le geste** : le joueur est **en selle** (il commande avec les touches du cheval : allures, virage, frein) et le mini-jeu juge ce qu'il fait (zones à atteindre, arrêt en moins de
   tant de mètres, tours dans un temps) ? Ou il guide à pied (longe) ?
3. ~~Mesure de la réussite~~ : réglé, un seuil à atteindre.
4. **Fatigue** : combien de séances par jour ? Le cheval se fatigue-t-il (jauge) ou le temps de la journée suffit ?
5. **Achat des chevaux** : un marché avec des chevaux de potentiel différent ? Un prix selon la race ou l'âge ?
6. **Vente** : qui achète les chevaux de compétition (un PNJ de plus, comme le boucher), à quel prix selon leurs scores ?
7. **Séparer** « cheval de compétition » du cheval ordinaire : un nom ou une étiquette dans la fiche du cheval (comme l'affichage de la propreté) ?

## Décisions de game design (2026-11-02)

- **Un niveau qui monte, pas un interrupteur.** Chaque compétence a un **niveau de 0 à 100**. Sans éducation, le cheval fait le mouvement **maladroitement** (il n'est pas interdit) ; chaque exercice réussi
  fait monter le niveau (un exercice raté un peu) et **la qualité du mouvement suit**. Un **seuil** (70) marque « acquis » : c'est ce que l'acheteur vérifiera.
- **Pourquoi** : le cheval sera vendu et monté par quelqu'un d'autre ; sa valeur doit venir de ce que LUI sait faire (son niveau), pas de l'habileté du joueur, qui sert à le faire progresser plus vite.
- **Choisir un profil a un coût (tempérament).** Chaque profil pousse le tempérament du cheval dans un sens (compétition : plus réactif ; centre équestre : plus placide ; particulier : au milieu),
  donc un cheval ne peut pas être parfait partout : on le **spécialise**. À écrire quand les profils divergeront (pas encore codé). Gardé le 2026-11-02, à
  côté de la règle « une seule spécialisation par cheval » (plus bas) ; à améliorer : selon son tempérament, une spécialisation sera plus facile qu'une autre.
- **À venir** : les soins (faim, soif, propreté, santé) influencent l'apprentissage ; un **potentiel** par cheval plafonne chaque compétence ; une **fatigue** limite les séances par jour ; les compétences
  se perdent un peu si on ne les travaille pas. Rien de tout cela n'est codé.

## RÈGLE (Benjamin, 2026-11-02) : une seule spécialisation par cheval

Les trois profils (compétition, particulier, centre équestre) sont des **spécialisations** qui s'excluent. Un cheval qui a des compétences dans une
spécialisation (une ou plusieurs) peut en commencer une autre, mais **toutes ses compétences de la spécialisation d'avant sont supprimées**. Avant, une
fenêtre demande confirmation : « Êtes-vous sûr de vouloir changer de spécialisation ? Toutes les compétences de votre cheval seront supprimées. » (Oui / Non).
Non concernés : l'élevage (Mener, Obéissance, Saut) et l'Amélioration. **Codé le 2026-11-05** entre Compétition et Particulier (`EducationCheval.SpecialisationQuittee`, `ChangerDeSpecialisation`, question Oui / Non sur la fiche, `PlancheCheval.Demander`, qui nomme la spécialisation actuelle, pas les compétences : Benjamin, 2026-11-05) ; le débogage ne pose pas la question. Centre équestre : pas encore. Précisions de Benjamin (2026-11-02) :
- **Un cheval n'a jamais que les compétences de SA spécialisation.** En changer efface **toutes** celles de l'ancienne : les acquises **et celles en
  cours** (quelques % suffisent : niveau > 0, le message s'affiche et ce niveau est remis à 0 ; une séance en cours de l'ancienne est abandonnée).
- **Le tempérament reste** (voir « Décisions de game design ») et sera amélioré : chaque spécialisation aura son tempérament, et selon le tempérament
  du cheval, une spécialisation lui sera plus facile qu'une autre.

## RÈGLE (Benjamin, 2026-10-30) : pas monté avant l'élevage

**CODÉ le 2026-10-30** (`Cheval` > « Pas monté avant l'élevage ») : il faut `obeissancePourMonter` (30 %) d'**Obéissance** (`PeutEtreMonte`). En dessous : la selle en main, [E] sur lui : **il la refuse** (il rue, râle, la selle tombe par terre à côté de lui ; objectif rouge « Il refuse la selle : pas assez d'Obéissance ») ; déjà sellé (débogage, ou d'avant), on monte, mais **il se déchaîne** `dureeDechaine` 2-3,5 s (il trotte en virant au hasard, rue : `ruadeDechaine` 0,6, l'écran du cavalier tremble) puis **éjecte le cavalier** sur le côté (`projectionEjection` 3 m/s de côté, 3,5 vers le haut ; `ChuteJoueur` : il tombe, se relève ; objectif rouge « Il t'a éjecté : pas assez d'Obéissance »). Dans un box, il ne peut que ruer sur place. Banc `MonteSansObeissance` : Obéissance 0, selle refusée (par terre à 1,3 m) ; sellé, monté : déchaîné (jusqu'à 4 m/s), éjecté à 3,9 s ; Obéissance 30 : monté, il garde son cavalier. **Au banc, les chevaux sont élevés par défaut** (`Banc.ChargerScene` : Obéissance 100) ; `ChevalSansCompetences` passe à Obéissance 30 (le plus bas qu'on monte).

« Le cheval, au départ, il ne peut pas être monté. Si le joueur veut mettre une selle sur le cheval, le cheval va s'énerver, il va enlever la selle. Le
joueur ne peut pas monter sur le cheval quand il n'a pas acquis les compétences d'élevage. S'il tente de monter sur un cheval qui n'est pas élevé, il va se
déchaîner, il va courir partout et il va éjecter le joueur. »

- **Seller** un cheval pas encore élevé : il s'énerve et **se débarrasse de la selle** (elle tombe par terre).
- **Monter** un cheval pas encore élevé : il **se déchaîne**, court partout et **éjecte le joueur** (la chute du cavalier existe déjà : `ChuteJoueur`).
- **Précision de Benjamin (2026-10-30)** : **Mener** sert à déplacer le cheval à la longe (c'est fait) ; **Obéissance** sert à pouvoir le **monter** : il
  faut **au moins 30 % d'Obéissance** pour le monter (en dessous : il enlève la selle, et se déchaîne et éjecte qui monte). Et au début, le cheval
  **se manie très mal** : c'est pour ça qu'on fait l'élevage.
- **Rien n'est codé.** À trancher avant : aujourd'hui l'Obéissance ne monte qu'**en le montant** (`gainObeissanceParMinute`) : sous 30 %, on ne pourrait
  donc jamais l'atteindre ; il lui faut sa propre façon de monter avant la selle (un mini-jeu d'élevage, comme Mener ?). Et les chevaux achetés (aujourd'hui
  « déjà débourrés », `Elevage.md`) : à 0 % d'Obéissance comme les autres ?

## RÈGLE (Benjamin, 2026-10-29) : types de chevaux, capacités, et à quoi sert l'entraînement

« Il y aura différents types de cheval. Chaque cheval aura x santé, x endurance, x vitesse. L'entraînement de compétence servira à mettre au maximum leurs
capacités. Par exemple la compétence de mener sert juste au cheval qui écoute le joueur et ne le déstabilise pas. Le reste servira aux compétences. »

Ma lecture (à corriger) :
- **Chaque cheval a des capacités chiffrées** : santé, endurance, vitesse (d'autres pourront venir). Leur **maximum** vient de son **type** (sa race, voir
  `Elevage.md` « Les races » : Quarter Horse rapide sur le sprint, Appaloosa endurant, Shire lent…) et de son potentiel individuel ; un cheval qui arrive
  (acheté ou débourré) est **en dessous** de ce maximum.
- **L'entraînement des compétences l'amène à son maximum** : les compétences travaillées font monter ses capacités jusqu'au plafond de son type, jamais
  au-delà. Deux chevaux de types différents, entraînés à fond, ne se valent donc pas.
- **Mener ne touche pas aux capacités** : elle sert seulement à ce que le cheval **écoute le joueur et ne le déstabilise pas** quand on le mène (codé :
  `MenerEnMain`, `SeanceMener`). Les autres compétences (à venir) serviront aux capacités.
- **Rien n'est codé pour les capacités** : pas de santé/endurance/vitesse par cheval (aujourd'hui `Cheval` a une `Sante` de soins, et des vitesses d'allure
  communes à tous), pas de types. Questions à poser au moment de le faire : quelle compétence fait monter quelle capacité ; l'Obéissance et le Saut
  touchent-ils aussi les capacités ou, comme Mener, seulement le comportement ; la « santé » capacité est-elle la même que la santé des soins ;
  l'endurance remplace-t-elle la fatigue des séances ; où se lisent les capacités (la fiche du box, à côté des soins ?).

**Décisions de Benjamin (2026-11-02)** : les stats d'un cheval sont **Endurance, Vitesse, Vie**.
- **Endurance** = combien de temps il peut courir. **Vide : il ralentit seul** (ne galope plus, repasse au trot puis au pas, souffle) ; elle remonte au pas
  et à l'arrêt. Visible par le comportement, pas de texte.
- **Vitesse** = à quelle allure il peut aller.
- **Vie** = **la santé qui existe déjà** (soins, chutes), avec un **maximum propre à chaque cheval**. Une seule jauge pour le joueur.
- **Maximum de chaque stat = race + morpho** : la race donne la base, la morpho la décale (Athlétique : plus de vitesse ; Robuste : plus de vie et
  d'endurance ; Équilibré entre les deux, comme la planche des morphos). L'entraînement monte le cheval jusqu'à ce maximum.
- **La morpho change avec l'entraînement**, petit à petit (curseur progressif, `MorphologieCheval`) : elle montre ce qu'on a travaillé.
- **Les trois profils donnent les stats, et c'est l'ÉDUCATION qui fait devenir le cheval l'un des trois** (pas fixé à l'achat) : il part Particulier
  (Équilibré) ; dressé Compétition, il devient athlétique, rapide, endurant ; dressé Centre équestre, robuste, endurant, lent. Stats et morpho bougent
  avec le dressage ; les races (QH, Shire…) ne donneront qu'une petite base.

**Nouvelle règle (Benjamin, 2026-11-02, plus tard)** : un cheval **sans spécialisation** a des stats basiques (25 s de galop, vitesse ×0,85 — ×0,75 au départ,
remonté à l'époque où le seuil de l'arrêt glissé était fixe —, vie max 50 ;
morpho Équilibrée) : c'est le départ. **Particulier devient une spécialisation** comme les deux autres (progression `StatsCheval.versParticulier`, qui ne
change pas la morpho ; Compétition et Centre équestre se lisent dans les curseurs de `MorphologieCheval`).

| Profil | Morpho | Endurance | Vitesse | Vie | En jeu |
|---|---|---|---|---|---|
| Sans spécialisation (départ) | Équilibré | – | – | – | **le plus bas** : 20 s de galop, galop ×0,7, vie max 40 (2026-11-04) |
| Compétition | Athlétique | 5/6 | 6/6 | 3/6 | 45 s de galop, galop ×1,3, vie max 90 |
| Particulier | Équilibré | 4/6 | 4/6 | 4/6 | 35 s de galop, galop ×1,0, vie max 100 |
| Centre équestre | Robuste | 6/6 | 2/6 | 6/6 | 60 s de galop, galop ×0,8, vie max 120 |

  Barème validé par Benjamin le 2026-11-02 (50 / 40 / 60 s, ×1,15 / ×1 / ×0,85), puis **réglé par lui en jeu le même jour** (valeurs ci-dessus,
  valeurs par défaut de `StatsCheval`).

## RÈGLE (Benjamin, 2026-10-29) : sans compétences, il est au plus bas

« Quand le cheval n'a pas de compétences, il est vraiment au plus bas : pour sauter il a du mal, pour faire un sliding en arrêt il a du mal aussi. Ça ne veut
pas dire qu'il ne peut pas en faire, mais il le fait pas bien. Et grâce aux compétences, on va pouvoir améliorer tout ça. Au début, quand le joueur manie le
cheval, il va râler, faire des trucs qu'il n'a pas envie. » Un cheval acheté ou qui vient d'être débourré part de 0 partout.

- **Deux compétences de base** (`CompetenceDeBase`, dans `EducationCheval`, `niveauxDeBase` : 0-100, acquis à `seuil` 70), à côté des quatre de compétition ;
  elles montent **sans séance**. `Cheval.Education` pose `EducationCheval` au besoin.
- **Obéissance** (choix de Benjamin : une compétence de base ; désobéissances voulues : il râle, il casse son allure) : monté, sans obéissance, il **râle**
  (`Cheval.Rale` / `PhaseRale`, `dureeRale` 1,6 s : `RaleCheval` sur le modèle animé, après l'animation et le regard, couche les oreilles `ear_1_L/R` de
  55° et fait le geste : la tête se **lève** d'un coup (`leveeTete` 22°), **secoue** (`secousseTete` ±16°, `frequenceSecousse` 5, la tête penche en
  tournant), redescend ; partagé entre `neck_2` (`partEncolure` 0,4) et `head`. **Sons à mettre** sur le prefab Cheval : `sonsRale` (un au hasard à chaque
  râle, jamais deux fois le même de suite, cases vides sautées ; une désobéissance relance le râle même s'il y en a un en cours ; une seule voix à la fois : la précédente
  s'éteint en 80 ms ; sans Doppler) et `sonsDesobeissance` (quand il casse son allure ; vide : un son de râle), `volumeRale` ; source 3D posée à la tête, vides : rien) un toutes
  les 10 à 20 s (`intervalleRales`, 2026-10-29 : avant, au hasard, il râlait plusieurs fois à la suite ; à chaque échéance il râle avec la chance
  (1 − qualité)^1,5, jamais deux râles à moins de 10 s, même en désobéissant), et il **casse son allure** (`desobeissancesParMinute` 6 à 0 au trot, ×1,5 au galop) : du galop au trot ou du trot
  au pas, en tirant d'un côté (`tirageDesobeissance`), `dureeDesobeissance` 1,2-2,5 s, malgré l'ordre. Fréquence × (1 − qualité)^1,5 : acquis, plus rien.
  Il gagne `gainObeissanceParMinute` (5) par minute montée sans désobéir (0 → 70 en ~15 min de selle).
- **Saut** : à 0, il part en retard (`retardSautMaladroit` jusqu'à 0,25 s), saute à `sautMaladroit` (60 %) de la hauteur et se reçoit lourdement
  (`receptionMaladroite` : 75 % de sa vitesse gardée) ; acquis, il saute juste et haut. L'obstacle visé (la barre devant lui à moins de 5 m) est jugé quand son
  corps passe la ligne de la barre : franchi (`gainSautFranchi` 4) ou barre accrochée (`gainSautRate` 1).
- **Arrêt glissé** : il le fait toujours, mais très mal sans éducation (Benjamin, 2026-11-04) : `QualiteGlisse` 0 = glisse rapide, courte et déviée, à peine assise.
- **Mener** (2026-10-29, Benjamin : « se déplacer avec le cheval sans qu'il râle, qu'il interrompe le déplacement… c'est au joueur de faire attention ») :
  troisième compétence de base (`CompetenceDeBase.Mener`, à la fin du tableau ; `Verifier` allonge le tableau sans perdre les niveaux). Elle sert **juste** à
  ce que le cheval écoute le joueur et ne le déstabilise pas (pas aux capacités). Elle joue **partout où il est mené à la longe** (`MenerEnMain`, réglages
  sur le prefab Cheval > « Mener En Main », appliqué par `Longe.Update`). **Fréquence** (Benjamin, 2026-10-30 : « 50 % = 2 fois en 35 s, 60 % = 2 fois en 45 s », tractions ET râles) : une valeur par niveau, réglée sur le Cheval > « Mener En Main » (2026-10-30, à la demande de Benjamin : `parMinuteA0` 7,5, `A30` 4,98, `A50` 3,43, `A60` 2,67, `A70` 1,92, `A100` 0 ; en ligne droite entre deux ; avant : une formule à partir de 0 %) fois par minute chacun, à intervalles réguliers (± `hasardIntervalle` 15 %), les râles entre deux tractions ; **parfait seulement à 100 %** (pas dès l'acquis à 70). Soit : 0 % → 7,5/min (toutes les 8 s) ; 30 % → 5/min ; 50 % → 3,4/min (2 en 35 s) ; 60 % → 2,7/min (2 en 45 s) ; 80 % → 1,2/min ; 90 % → 0,56/min ; 100 % → jamais :
  - **il tire sur la longe** (refonte de Benjamin, 2026-10-29 : remplace « il se plante » et « il ne s'arrête pas ») : de temps en temps
    (à la fréquence ci-dessus), pendant `dureeTraction` (2,5-4 s), il s'arrête, **tête haute et oreilles couchées** (`RaleCheval`
    lit `MenerEnMain.Resiste`), il râle et **recule en tirant** (à `vitesseRecul`, 1 m/s). Au joueur de **faire attention à la distance** : se rapprocher de
    lui pour garder du mou. Tant que la corde **le retient** pendant qu'il tire (`Longe` le sait à l'image : la distance seule restait juste sous 1,5 m), **l'écran
    vibre** (`secousseEcran` 0,4 à 2,5°, `Joueur.SecousseCamera`) (la corde ne change plus de couleur et ne vibre plus : Benjamin, 2026-10-29, « seule la caméra qui bouge + le comportement du cheval suffisent ») ; au bout de
    `secondesAvantArrachage` (2 s), **la longe tombe** (comme lâchée avec [G] : clipsée, elle traîne, on la reprend par la roue). Relâchée, tout redescend
    deux fois plus vite.
  - **il râle** (les mêmes râles qu'en selle ; **son propre réglage** depuis le 2026-10-30, à la demande de Benjamin : `secondesEntreRalesA0` … `A100`, « entre combien et combien de secondes » à chaque niveau de Mener, au hasard entre les deux ; entre deux niveaux, la fréquence passe en ligne droite ; (0, 0) : plus de râle ; au départ le rythme des tractions : 0 % 6,8-9,2 s, 30 % 10,2-13,8, 50 % 14,9-20,1, 60 % 19,1-25,9, 70 % 26,6-35,9, 100 % jamais ; 2 s au plus près l'un de l'autre) et à chaque râle **il tire la tête** : la corde plus tendue que `tensionCoupDeTete`
    (97 %) prend un **à-coup** (la jauge monte d'un coup à `partCoupDeTete`, 50 % : l'écran vibre) mais **ne tombe jamais sans
    prévenir** (retour de Benjamin, 2026-10-29 : « aucun feedback que la longe allait lâcher » : ce coup de tête la faisait tomber d'un coup, sans rien
    avant). Seule la jauge pleine, après l'avertissement, la fait tomber.
  - **Le mini-jeu** (`SeanceMener`, réglages sur le rond : RondDebourrage > « Travail En Main ») se **lance depuis la pancarte du box** : section **ÉLEVAGE**
    de la fiche, clic sur **Mener** → la séance est **préparée** (la ligne dit « prête », la fiche se raccroche) et **démarre d'elle-même** quand le joueur
    mène ce cheval à la longe dans le rond (lui et le cheval dedans) ; la ligne dit alors « en cours » ; un nouveau clic sur Mener l'abandonne. **3 manches de
    10 s à la suite, il faut les réussir toutes** (Benjamin) : le joueur fait des tours avec le cheval sans le lâcher ; le temps de la manche ne court que
    pendant qu'il marche (`vitesseMarche` 0,5 m/s ; `dureeManche` 10 s) **et n'est pas collé au cheval** : le corps du joueur à moins de `distanceTropPres` (0,7 m, sur le Cheval > « Mener En Main ») de l'anneau du licol, le cheval **recule** pour garder ses distances et ce temps ne compte pas (Benjamin, 2026-10-30 : « si le joueur ne fait que marcher sur le cheval, il gagne à tous les coups » ; mesuré avant, banc `MenerCollant` : collé 60 s, 7 tractions, 0 chute de longe, une manche gagnée ; après : 60 s « trop près », recul 1 m/s, aucune manche gagnée ; une séance normale se gagne toujours, `MenerPaliers`). Il faut donc rester à la bonne distance : trop près, rien n'avance ; trop loin quand il tire, la longe tombe. **3e retour (2026-10-30)** : « si je ne bouge pas et que le cheval se débat, rien ne se passe » (mesuré, banc `MenerCollant` partie immobile : 3 tractions, corde tendue 6,9 s, jauge 92 % au plus, 0 chute, joueur pas bougé) → pendant qu'il tire, la corde est tendue dès 90 % de sa longueur, **il ne lâche pas tant qu'elle est tendue** et **il entraîne le joueur** vers lui (`vitesseEntraine` 0,7 m/s, Longe déplace le joueur). Après : immobile 30 s, entraîné de 2,1 m, écran jusqu'à 3,3°, jauge 100 %, longe tombée ; le joueur qui se rapproche gagne toujours sa séance (`MenerPaliers`). **2e retour de Benjamin (2026-10-30)** : « si j'avance face au cheval, le joueur ne peut jamais perdre » (il reculait tout droit, la corde jamais tendue) → le joueur qui arrive sur lui (corps à moins de `distanceEcart` 1,3 m de l'anneau, en s'approchant à plus de `vitesseApproche` 0,6 m/s) le fait **s'écarter d'un côté** (gauche ou droite au hasard, `dureeEcart` 1,5-2,5 s, au trot : `allureEcart`), tête haute ; corde tendue pendant l'écart = comme une traction. Mener < 100 % seulement. **Pas encore suffisant** (banc `MenerCollant`, joueur qui avance face à lui en restant juste hors de « trop près ») : 60 s, 14 écarts, 7 tractions, **0 chute**, 2 manches gagnées (32 s « trop près ») : en le suivant toujours vers la tête, la corde ne reste pas tendue 2 s. Pistes en attente de Benjamin : l'écart d'abord en pas de côté (pas un demi-tour sur place), plus long, ou la jauge qui monte plus vite pendant l'écart ; arrêtées à la limite des 2 cycles. Raté : longe tombée ou lâchée, le cheval ou le joueur sorti du rond, manche de
    plus de `dureeMaxManche` (60 s). **Raté, le joueur resté dans le rond : le mini-jeu recommence** à la première manche (Benjamin, 2026-10-29) dès qu'il
    mène de nouveau le cheval (la longe tombée se reprend par la roue ; les points restent rouges 1,2 s) ; ce que l'essai raté a rapporté est gardé.
    Sorti du rond (pendant une manche, une pause ou l'attente), c'est fini. **Réussie sans aucune erreur** (pas une manche ratée, pas de recommencement) : **Mener saute au palier suivant, 0 → 30 → 70 → 100** (Benjamin, 2026-10-30 ; `paliers`, jamais moins que le gain ordinaire : de 45 %, 75 %) ; **avec des erreurs**, les gains ordinaires : +6 par manche réussie, +1 par ratée, +12 si les trois sont réussies (0 → 70 : environ
    trois bonnes séances). **Après une séance réussie, un temps d'attente** avant d'en refaire une sur ce cheval (`attenteMinutes` 5, minutes réelles hors pause ; `EducationCheval.AttenteRestante`, non sauvegardé) : la ligne Mener de la fiche affiche le temps qui reste (« 4:32 », en couleur) à côté du % (Benjamin, 2026-10-30), et ne se clique pas. Pas de fatigue (pas encore). **Sans texte** : en bas de l'écran un anneau doré qui se remplit avec la manche, au-dessus un point
    par manche (gris à faire, blanc en cours, vert réussie, rouge ratée) ; l'anneau s'éclaire en vert à chaque manche réussie, en rouge à une faute.
  - Banc `TravailEnMain` (rond de BacASable, cheval le plus proche amené dedans, joueur qui tourne à 3,5 m du centre sans s'arrêter) : partie 0, la fiche
    (ouverte sur un box, tout tient sur la planche, clic sur Mener → séance en attente, fiche raccrochée). Mener 0, attentif (il se rapproche quand le cheval
    tire) 40 s : il a tiré 1 fois, recule (−1 m/s), tête levée 22°, longe gardée ; sans attention 30 s : tombée 2 fois, la jauge à 100 % et l'écran
    secoué jusqu'à 3,4° avant, plus de secousse après. Mener 100 : séance préparée → démarrée seule dans le rond, 3 manches réussies en 34 s, il ne tire
    plus. Mener 0, sans attention : séance ratée (longe tombée), Mener +1. Après les deux corrections (coup de tête, recommencement) : la longe n'est
    jamais tombée sans avertissement juste avant (jauge > 80 % et écran qui vibre, sur 3 essais du banc) ; ratée dans le rond, longe reprise → recommence
    à la manche 1 ; joueur sorti → fini (pendant la pause aussi : corrigé). Le banc A/B dépend du hasard des tractions : au dernier essai, B (30 s sans
    attention) n'a eu qu'une traction courte (corde à 40 %), pas de chute. Fréquence mesurée au banc (2026-10-30, partie E, joueur attentif) : 50 %, 35 s : 2 tractions, 2 râles ; 60 %, 45 s : 2 et 2. Non joué par Benjamin ; l'anneau de la séance n'a pas été vu en image.
- **Départ au milieu du rond** (2026-10-30, Benjamin : « dès qu'il rentre il a la mission, faudrait qu'il l'emmène plus vers le milieu » : collé à la clôture, la caméra de la selle tombait dans un poteau) : une séance d'élevage préparée (ou ratée) ne démarre (ou ne recommence) que quand le cheval mené est à moins de `rayonDepart` (2,5 m) du centre du rond ; un **cerne jaune au sol** le montre, et l'objectif dit « Mener le cheval au milieu du rond ». En **surbrillance** depuis le 2026-10-30 (« on ne le voit pas trop ») : trait jaune vif de 16 cm qui pulse, halo large et doux autour, disque très léger dedans, non éclairés (pas assombris à l'ombre). Compilé, pas vu en image. Banc `MenerPaliers` : cheval mené près du centre, la séance démarre.
- **Obéissance : le mini-jeu « accepter la selle »** (2026-10-30, choix de Benjamin : accepter la selle, à la souris, attendre sans bouger, avec couverture ;
  `SeanceSelle` + `MiniJeuSelle` ; réglages sur le rond : RondDebourrage > « Accepter La Selle »). But : **30 % d'Obéissance pour pouvoir monter le
  cheval** (la règle de la monte n'est **pas encore codée**). Même séance que Mener (base commune `SeanceElevage` : préparée depuis la fiche, ligne
  **Obéissance** de la section ÉLEVAGE, elle démarre quand le joueur mène le cheval à la longe dans le rond ; 3 manches à la suite ; sans erreur : paliers
  0 → 30 → 70 → 100 ; attente ; recommence si ratée dans le rond). **Une manche** : la caméra se cadre sur le flanc du cheval, du côté du joueur ; à la
  souris (même base que le licol et la longe, `MiniJeuMousqueton`), on pose **dans l'ordre** la **couverture** sur le dos, la **selle** dessus, puis on
  attrape la **sangle** qui pend sous le ventre et on la boucle sur le flanc (seule la pièce suivante a son cerne jaune ; sa place pulse). Les pièces sont
  prêtées par le mini-jeu (pas besoin d'avoir une selle) et disparaissent à la fin : le cheval n'est pas sellé. **Il s'agite** (`agitationsParMinuteA0`
  … `A100` par niveau d'Obéissance, `dureeAgitation` 1,5-3 s) : tête haute, oreilles couchées (`Cheval.Agite`, lu par `RaleCheval`), il râle ;
  le joueur doit **attendre sans bouger** : bouger la pièce tenue (plus de `vitesseMouvement` 0,12 m/s pendant `toleranceMouvement` 0,25 s) ou en poser
  une pendant qu'il s'agite = **il fait tout tomber** (manche ratée, `Faute.SelleTombee`) ; [E] quitte (`Faute.Abandon`).
  Banc `AccepterLaSelle` : chaque pièce et sa place dans l'image ; Obéissance 30, joueur qui s'immobilise quand il s'agite : 3 manches, 30 → 70 % ;
  Obéissance 0, joueur qui bouge pendant qu'il s'agite : tout tombe (SelleTombee). Premier cadrage : pièces trop près de la caméra, elles cachaient le dos
  (corrigé : plus bas, devant l'épaule et la croupe). **La sangle** (2026-10-30, Benjamin : « on ne voit pas la sangle ») : elle pendait sous le ventre, cachée par lui, et l'anneau de la séance (en bas au milieu de l'écran) était pile dessus : elle pend maintenant du côté du joueur, en dehors du ventre (`Droite` × 0,45, 0,78 m sous la selle), en cuir clair, plus large (`largeurSangle` 0,08) ; l'anneau des séances d'élevage est passé **en bas à droite**. Vu au banc : la sangle, sa boucle et son cerne jaune se voient. **La sangle traversait le cheval** (2026-10-30, Benjamin : « quand je veux l'attacher elle traverse le cheval ») : elle allait en ligne droite du dessous du ventre au bout tenu. Maintenant elle **épouse le ventre** : la vraie coupe du tronc est relevée sur la peau au début du mini-jeu (`ProfilDuTronc` : les sommets du maillage « Corps » à ±8 cm de la place de la selle, le plus loin tous les 5°) ; la sangle part de l'autre flanc, passe sous le ventre à 2,5 cm de la peau jusqu'en face du bout, puis va droit au bout ; la boucle (`SurLeTronc(10°)`) et la sangle qui pend (`SurLeTronc(300°)`) sont juste dehors ; rien de tenu n'entre dans cette coupe (`Garder`). Un cercle de 0,33 m deviné entre-temps était trop petit (tout passait dans le cheval). Vu au banc : sangle tenue près de la boucle, dehors, le long du flanc et sous le ventre. Non joué par Benjamin. Les pièces sont des blocs provisoires (couverture : un pavé bleu ; la selle :
  une copie du prefab).
- **Selle : plus de mouvements et d'actions** (2026-10-30, Benjamin : « c'est trop facile, il faudrait plus de mouvement du cheval et plus d'actions » ; ses
  choix : il se décale, il secoue le dos, il gonfle le ventre ; le calmer). Au rythme de ses agitations (`agitationsParMinute`, plus souvent sans
  Obéissance ; le premier de chaque sorte tombe entre 20 et 60 % de l'intervalle, une manche ne durant que 10 à 20 s) :
  - **il se décale** (`decalagesParAgitation` 1, `distanceDecalage` 0,3-0,6 m en `dureeDecalage` 0,7 s) : en avant, en arrière ou à l'opposé du
    joueur, jamais sur lui ; les places des pièces bougent avec lui (glissé : pas de clip de pas de côté) ;
  - **coup de dos** (`coupsDeDosParAgitation` 0,5, `forceCoupDeDos` 0,5 : `Cheval.Ruade`, l'arrière monte) : tant que la sangle n'est pas bouclée,
    la dernière pièce posée (la selle, sinon la couverture) glisse et retombe : il faut la reposer (son objectif revient) ;
  - **il gonfle le ventre** : la sangle bouclée se **serre en `crans` (3) fois** : un clic sur la boucle quand il **relâche** le ventre (`dureeRelache`
    0,8-1,3 s ; gonflé `dureeGonfle` 1,2-2 s : la sangle est poussée de 4 cm, et pas serrée, elle baille) ; cliquer quand il gonfle (ou s'agite) l'agace :
    il s'agite. Objectif « Serrer la sangle quand il relâche le ventre (k/3) » ; le mini-jeu ne finit qu'une fois serrée (`PeutFinir` de la base) ;
  - **le calmer** : un clic sur l'encolure pendant qu'il s'agite (`calmeParCaresse` 0,8 s de moins, `rayonCaresse` 130 px) ; objectif « Ne pas bouger,
    le calmer : il s'agite ».
  - **Il prévient avant de s'agiter** (2026-10-30, Benjamin : « aucun feedback quand le cheval va s'agiter ; j'avais la selle, au moment où je lâche il s'agite, le point est annulé ») : pendant `dureeAnnonce` (1,2 s), oreilles couchées, tête haute, il râle (son et coup de tête), l'objectif « Il s'agite : ne plus bouger, le calmer » s'affiche ; pendant ce temps poser ou bouger ne fait **rien** tomber (`Annonce`) ; ensuite seulement (`Agite`), bouger ou poser fait tout tomber. Banc : couverture lâchée pendant l'annonce → posée, rien ne tombe ; puis, agité pour de bon, la selle bougée → tout tombe.
  - Fréquences d'agitation montées à 12 / 9 / 7 / 6 / 4 / 0 par minute (0 / 30 / 50 / 60 / 70 / 100 %) : avant (6 / 4,5 / 3,5 / 3 / 2), mesuré au banc,
    rien ne se passait dans une manche. **Le rond de BacASable garde les anciennes valeurs enregistrées** (6 / 4,5…) : à changer à la main (rond >
    Accepter La Selle) pour les nouvelles.
  - Banc `AccepterLaSelle` (fréquences du script le temps de l'essai) : Obéissance 30, joueur attentif (caresse quand il s'agite, serre quand il relâche) :
    3 manches réussies en 22 s, 3 agitations, 9 caresses, 3 pas de côté, 3 coups de dos, 9 crans, 30 → 70 % ; Obéissance 0, qui bouge quand il s'agite :
    tout tombe. Non joué par Benjamin.
- **Obéissance, 2e version (2026-10-30)** — Benjamin : « ça ne va toujours pas ; on enlève la mécanique où il ne faut pas bouger. Le joueur devra préparer le
  cheval, une fois fait il le fait marcher dans le rond et le cheval voudra se débattre : clic gauche plein de fois, même système que pour attraper un animal ;
  réussi, il passe ; raté, il doit refaire. » **Ce qui précède sur l'agitation (ne pas bouger, il prévient, le calmer) est retiré.** Une manche
  (`SeanceSelle`, trois étapes, `EtapeDeLaManche`) :
  1. **Seller** (`MiniJeuSelle`) : couverture, selle, sangle, puis les **crans** de sangle quand il relâche le ventre (gonflé : rien, il râle) ; il **bouge**
     (pas de côté, coups de dos qui font glisser la dernière pièce posée), au rythme `agitationsParMinuteA0` … (le nom est resté) ; rien ne fait tout
     tomber. Sellé, la couverture et la selle **restent sur son dos** jusqu'à la fin de la manche.
  2. **Le faire marcher dans le rond** (objectif) : `marcheAvantDebat` 2-4 s de marche, la longe en main (longe tombée : manche ratée).
  3. **Il se débat** (objectif « Le maîtriser : il se débat ») : il rue (`Cheval.Ruade` en vagues, `forceDebat` 0,45), tête haute, il râle, l'écran
     tremble (`secousseDebat` 1,5°), il reste sur place ; une **maîtrise** (l'anneau de la séance, de 60 à 100 %) part de `maitriseDepart` 0,35, chaque
     **clic gauche** +`gainParClic` 0,06, elle baisse de `perteParSecondeA0` 0,35/s (Obéissance 0) à `perteParSecondeA100` 0,12/s ; pleine : manche
     réussie ; vide ou après `dureeMaxDebat` 15 s : **ratée** (`Faute.NonMaitrise`) : le mini-jeu recommence (on reste dans le rond).
  Banc `AccepterLaSelle` : Obéissance 30, 8 clics/s : 3 manches réussies, 30 → 70 % (3 pas de côté, 2 coups de dos, 9 crans, 84 clics) ; Obéissance 0, sans
  cliquer : manche ratée (NonMaitrise), à refaire, puis le cheval et l'écran se calment. Non joué par Benjamin.
- **Obéissance, 3e retour (2026-10-30)** — Benjamin : « enlève la mécanique de la sangle, le joueur doit juste l'accrocher ; quand il se débat, il doit plus
  bouger pour que le joueur le suive en cliquant ; j'ai perdu en cliquant sans comprendre pourquoi, il faut un feedback ». Donc :
  - **Sangle** : elle s'accroche, c'est tout (crans et ventre gonflé retirés ; objectif « Accrocher la sangle »).
  - **Il se débat en bougeant** (`MenerEnMain.CommencerDebat` / `FinirDebat`, appliqué par la longe) : il part vers un point à l'**opposé du joueur**
    (±70°, à `distanceDebat` 2,5-4,5 m de lui, dans le rond), en change toutes les `changementDebat` 1,2-2,2 s, au trot (`allureDebat`) ; la longe
    tendue (90 %), il **entraîne le joueur** (`vitesseEntraine`) : il faut le suivre ; la longe ne tombe pas pendant le débat (lâchée : ratée).
  - **Retour visuel** : une **jauge de maîtrise** au milieu de l'écran, sous le viseur (rouge quand elle va lâcher, et elle clignote ; jaune puis verte vers
    le but ; elle sursaute à chaque clic) ; raté : l'objectif passe **en rouge avec une croix et la raison** (`Objectifs.Echouer` : « Il s'est échappé :
    cliquer plus vite », « Trop long : il ne s'est pas calmé », « la longe est tombée »).
  - **Jauge adoucie** : `gainParClic` 0,07, `perteParSecondeA0` 0,2, `A100` 0,1, `dureeMaxDebat` 20 s (avant 0,06 / 0,35 / 15 s : il fallait 6
    clics par seconde rien que pour la tenir à Obéissance 0) : 3 clics par seconde la tiennent, 5 la remplissent en 8 s. **Le rond de BacASable garde
    peut-être les anciennes valeurs** (champs déjà enregistrés) : à vérifier sur le rond > Accepter La Selle.
  - **Fenêtre de débogage** : ses curseurs réécrivaient leur niveau à chaque image et annulaient le gain d'une séance (Obéissance restée à 30 au banc) ;
    corrigé : ils n'écrivent que quand on les bouge.
  - Banc `AccepterLaSelle` : Obéissance 30, 8 clics/s : 3 manches, 30 → 70 %, il s'éloigne jusqu'à 2,3 m en se débattant, la jauge est à l'écran ;
    Obéissance 0 sans cliquer : manche ratée, à refaire, le cheval et l'écran se calment, la jauge s'en va, l'objectif en rouge avec sa raison. Vue du
    débat : la caméra du joueur du banc très près du cheval (il marchait collé à lui juste avant) : à voir en jeu. Non joué par Benjamin.
- **Interface des séances d'élevage (2026-10-30, Benjamin)** : « le cercle remplace la barre où le cheval se débat ; les 3 petits points, dans la phrase
  d'objectif à la place du 1/3 ». L'**anneau** de la séance est **sous le viseur** (plus en bas à droite) ; `AnneauVisible` : Mener, pendant ses manches ;
  la selle, **seulement pendant le débat**, où il est la **jauge de maîtrise** (`CouleurAnneau` : rouge qui clignote sous 25 %, puis jaune, vert ;
  `SautAnneau` : il sursaute à chaque clic) ; la barre est retirée. L'éclat vert ou rouge d'une manche finie le montre 0,6 s. Les **points des manches**
  sont **dans l'objectif** (« Seller le cheval et le maîtriser • • • », vert réussie, rouge ratée, blanc en cours, gris à faire), une seule ligne pour la
  séance, cochée à la fin. **Ordre des pièces** (« la selle ne se pose pas avant la couverture ») : une pièce ne se pose que si celle d'avant est en place
  (`MiniJeuMousqueton.Lacher` vérifie `PeutSaisir`) : avant, la couverture tombée d'un coup de dos pendant qu'on tenait la selle laissait poser la
  selle seule. Banc `AccepterLaSelle` : tout passe (30 → 70 %, débat et raté) ; vue : l'anneau sous le viseur, les points dans l'objectif.
- **La difficulté monte au fil des 3 manches** (2026-10-30, Benjamin : « il faut que la difficulté monte au fur et à mesure », au fil des manches) : `SeanceSelle.Reglages.difficulteParManche` (1 ; 1,35 ; 1,7 ; au-delà, la dernière) multiplie, pour la manche en cours (`Difficulte`), le rythme de ses mouvements pendant qu'on le selle (`MiniJeuSelle.Lancer`), et pendant le débat la maîtrise perdue par seconde, la force de ses ruades (plafonnée à 1) et la vitesse à laquelle il change de direction. Banc `AccepterLaSelle` (8 clics/s) : les 3 manches passent, il a fallu 62 clics en tout (48 sans ce facteur).
- **Sellé une seule fois par séance** (2026-10-30, Benjamin : « enlève la mécanique de mettre les objets ; le joueur doit le faire une fois, ensuite il fait le reste 3 fois ») : la préparation (couverture, selle, sangle) ne se fait qu'à la **première manche** ; les pièces restent sur son dos jusqu'à la fin de la séance (`SeanceSelle.Selle`) ; les manches 2 et 3, et après un raté, commencent à **la marche** puis le débat. Objectif : « Le seller, puis le maîtriser • • • ». Banc `AccepterLaSelle` : 3 manches réussies, sellé 1 fois.
- **Des objectifs, pas des actions** (2026-10-30, Benjamin : « tu es pas obligé de TOUT noter en objectif ») : retirés « Poser la couverture / la selle », « Accrocher la sangle », « Le faire marcher dans le rond », « Le maîtriser et le suivre » (le cerne jaune et le cheval montrent le geste). Restent : « Mener le cheval au milieu du rond », la ligne de la séance avec ses points, « Ramener le cheval au milieu du rond, à la longe » après un raté. Puis (« un objectif c'est quelque chose que le joueur doit accomplir et finir ») : plus aucune ligne rouge qui explique (raté de manche, « Il refuse la selle », « Il t'a éjecté ») ; le point rouge de la manche et le comportement du cheval le montrent.
- **NOUVELLE RÈGLE des compétences d'élevage (2026-10-30, Benjamin : « pour acquérir une compétence ça se fait en 3 fois : 1 fois 30 %, 2 fois 70 %, 3 fois 100 % ; si le joueur fait une erreur il doit recommencer les 3 essais dans le rond »)** : le niveau ne monte QUE par paliers ; chaque séance réussie (ses 3 manches réussies) fait passer au palier suivant (`ReglagesSeance.paliers` 30 / 70 / 100, `SeanceElevage.NiveauApres`) ; une erreur ne rapporte rien et fait recommencer les 3 manches (le joueur resté dans le rond) ; les anciens gains (par manche, par échec, bonus) sont supprimés. Entre deux séances réussies, le temps d'attente (`attenteMinutes`). Le niveau acquis n'est jamais reperdu.
- **Saut : sortir de la carrière n'est pas une faute** (2026-10-30, signalement F11 : la lice sautée, le cheval à 10 m dehors, la séance comptée ratée) : `SeanceSaut.DansLeLieu` ne fait plus finir la séance ; hors de la carrière (ou cavalier à terre), la manche attend qu'il revienne et son temps repart. Un saut ne compte que sur LA barre de la séance, parti et arrivé dans la carrière à moins de 7 m d'elle, par-dessus (sinon la console dit « saut PAS compté » et pourquoi).
- **SAUT : prérequis et AMÉLIORATION (Benjamin, 2026-10-30)** : « pour acquérir la compétence de saut, il faut Mener et Obéissance à 100 %. Chaque cheval a un saut max ; au début il est au plus bas ; une catégorie Amélioration dans Éducation avec Amélioration saut ; chaque séance réussie sans faute gagne un % ; ratée une fois, il faut attendre ; à 100 % il atteint son max. »
  - Saut (élevage) : grisé sur la fiche et refusé (`SeanceSaut.PrerequisSaut`) tant que Mener et Obéissance ne sont pas à 100 ; un clic dit « Il faut d'abord Mener et Obéissance ».
  - Saut max : `Cheval.hauteurBarreMax` (1,30 m, « Saut max » dans ChevalCompetences), la plus haute barre passée à 100 % ; au plus bas, 0,95 m (`BarreDeBase`). `BarreA(niveau)` ; le saut gagne `BonusSaut` = BarreA − 0,95 m de hauteur.
  - `EducationCheval` : `enum Amelioration { Saut }`, `niveauxAmelioration`, attentes à part.
  - Fiche : 4e onglet **Amélioration** (Compétition et Amélioration se cliquent), ligne Saut : %, barre, « 1,04 m / max 1,30 m », « max » à 100 %, grisée sans le Saut acquis.
  - `SeanceAmeliorationSaut` (dérive de SeanceSaut ; hooks de la base : `NiveauDuCheval`, `NiveauApresReussite`, `FaireProgresser`, `LancerAttente`, `AttenteActuelle`, `AuMaximum`, `PrerequisOk`, `EstAmelioration`, `ErreursComptees`) : même mini-jeu (carrière, monté, 3 sauts du vertical en jaune), la **barre posée au niveau visé** (`ObstacleSaut.PoserHauteur`, taquets compris, remise à la fin), **aucune faute permise** (une faute : ratée + attente), réussie : +`gainAmelioration` (25 %, Carriere > Saut).
  - Banc `SeanceSautCarriere` partie 1 bis (Mener 50 : refusée) et 4 (amélioration 0 : barre 0,95 → 1,04 m, 3 sauts de 1,33 m sans faute, 0 → 25 %, barre remise à 0,95) : tout passe. Débogage : curseur « Amélioration saut », bouton « Tester Amélioration saut ».
- **SAUT (règle de Benjamin, 2026-10-30)** : « de base le cheval ne peut pas sauter ; pour sauter il faut acquérir la compétence. Un mini-jeu dans la carrière : sauter la rambarde sans la toucher ; touchée, elle tombe et il doit recommencer ; 2 erreurs permises ; s'il rate, il recommence à la prochaine session. » Choix : hors séance, il ne saute qu'**acquis (100 %)** ; 3 sauts par séance ; échec = attente aussi ; lancement depuis la fiche du box ou la **pancarte de la carrière**.
  - `Cheval.PeutSauter` : Saut à 100, ou sa `SeanceSaut` en cours. Sinon [Espace] le fait râler, et devant la barre il **s'arrête** (même au galop : `barreDevant` dans `DistanceLibre`, plus de « fonce »). Plus de gain de Saut en sautant (`gainSautFranchi`/`Rate` retirés) ; `qualiteSautEnSeance` (0,8) : en séance il saute assez haut si le cavalier part au bon moment (1,14 m mesurés, barre à 0,95).
  - `SeanceSaut` (base `SeanceElevage`, généralisée : le lieu, le départ et les erreurs sont des hooks ; `ErreursPermises`, `Finir(…, attenteMemeRatee)`) : démarre quand le joueur est **monté sur ce cheval dans la carrière** ; une manche = sauter le vertical (cerne jaune au pied de la barre) sans la toucher (`Cheval.SautJuge`) ; barre touchée ou manche trop longue (`dureeMaxManche` 60 s) = une erreur (croix rouge × dans l'objectif), la barre est remise et la manche se refait ; 3e erreur : ratée + attente. Réglages : `Carriere` > Saut (composant `Carriere`, emprise 36 × 20 m). Objectifs : « Entrer dans la carrière, à cheval », « Sauter la barre sans la toucher • • • ».
  - Prefabs : composant `Carriere` et pancarte `PancarteCarriere` (script `PancarteRond`, généralisé à tout `IEnclos`) sur le prefab `Carriere` : **migration « Chevaux : séance de saut (carrière et sa pancarte) » à lancer**. Débogage : « Tester Saut (carrière) ».
  - Banc `SeanceSautCarriere` : 1) Saut 0 hors séance : 0 m de saut, il s'arrête à 1,4 m de la barre, elle reste en place, il râle ; 2) séance (Espace à 3 m, au galop) : 3 sauts de 1,14 m sans toucher, Saut 0 → 30, attente 5 min. 3) sans sauter (au trot) : 3 barres touchées → séance ratée, Saut inchangé, attente 5 min. **Une chute n'est pas une erreur** (Benjamin, 2026-10-30 : « il perd seulement s'il touche la barre ») : cavalier par terre, la manche attend qu'il remonte (son temps repart de zéro), et le cavalier projeté hors de la lice ne fait pas sortir de la séance. **Ce qu'il faut sauter** : pendant toute la séance la barre pulse en jaune (`ObstacleSaut.Surligner`) et le cerne jaune est à son pied. À reprendre : au banc, le cheval chute à chaque passage vers 16 m (2 m avant la lice du fond), même au trot après la barre prise : cause pas trouvée.
- **DÉFINITIONS (Benjamin, 2026-10-30) : MENER = se laisser DIRIGER par le joueur, à pied (longe) comme monté. OBÉISSANCE = se laisser MONTER.** Monté : Obéissance seule acquise, il se laisse monter mais résiste aux ordres et le montre à chaque fois ; Obéissance ET Mener acquises, il est totalement normal.
  - `Cheval.ResisterAuxOrdres` : à chaque ordre (nouveau virage, allure plus vive, arrêt), chance `Resistance` = `resisterA0` (1) × (1 − Mener/100) qu'il résiste `dureeResistance` (0,7-1,4 s) : virage à `virageEnResistant` (15 %), il garde son allure, il continue au lieu de s'arrêter ; **et il râle à chaque fois** (son, tête, oreilles ; au plus un râle par durée de râle). `Dressage` = le plus bas d'Obéissance et de Mener : il règle les allures cassées et les râles sans raison.
  - **L'Obéissance ne monte plus en le montant** (`gainObeissanceParMinute` retiré) : seulement par les séances.
  - Banc `ChevalSansCompetences` partie 2 (le cavalier remis en selle avant chaque mesure ; 40 s de trot, D une demi-seconde sur deux) : Obéissance seule : 29 ordres refusés, 16 râles, 2 allures cassées, 674° tournés ; Obéissance + Mener : 0, 0, 0, 1707°. Restent en échec, sans lien : 1b (animation de galop trop lente 4 s) et 3 (au trot, la barre tombe même acquis), déjà connus.
- **Mener : la manche se validait toute seule** (2026-10-30) : être ENTRAÎNÉ par le cheval (0,7 m/s, au-dessus du seuil de marche 0,5) comptait comme marcher ; le temps ne court plus pendant `MenerEnMain.Entraine`.
- **Acquis à 100 %** (2026-10-30, Benjamin) : une compétence d'élevage à 100 % s'écrit « acquis » (doré) sur la fiche et ne se lance plus (`SeanceElevage.Acquise`, refusée par `PreparerDe`). Le **cerne jaune** du milieu du rond était sous le sable (sable à 5 cm, cerne à 3,5 cm) : il se pose maintenant sur le dessus du sol du rond (`SolDuRond`, rayon vers le bas sur les colliders du rond). Les séances se lancent aussi depuis la **pancarte du rond** (`PancarteRond`, voir `Pancartes.md`).
- **Pas élevé, pas d'éducation** (2026-10-30, Benjamin) : `EducationCheval.Eleve` = Mener, Obéissance et Saut tous à `niveauEleve` (70, réglable) ; sinon la section ÉDUCATION de la fiche est couverte d'une zone grise « Cheval non élevé », ne se clique pas, et `DemarrerSeance` refuse. Au banc, les chevaux non sauvages ont toutes les compétences d'élevage à 100 (`Banc.ChargerScene`).
- **La fiche du cheval a deux sections** (2026-10-29, `PlancheCheval`) : **ÉLEVAGE** (les compétences de base : Mener, Obéissance, Saut, une petite ligne
  chacune avec sa barre et son % ; seule Mener a son mini-jeu et se clique ; on la remplira au fur et à mesure) puis **ÉDUCATION** (l'ancienne catégorie
  « ÉLEVAGE », renommée : onglets Compétition / Particulier / Centre équestre). Les jauges des soins sont serrées (17 au lieu de 22) pour faire la place.
- Banc `ChevalSansCompetences` (monté, vraies touches) : obéissance 0, 40 s au trot en rond : 2 à 4 allures cassées, 7 à 9 râles, oreille couchée de 8 cm
  vers l'arrière, obéissance 0 → 2,7 ; acquise : 0 désobéissance, 0 râle. Saut au trot vers le vertical (barre à 90 cm) : maladroit 0,62 m, la barre tombe,
  saut +1 ; acquis 0,98 m… **mais la barre tombe aussi** : au trot, la hauteur est réduite d'un quart (règle d'avant : le vertical se passe au galop) ; l'essai
  devra le prendre au galop. Non joué par Benjamin. Pas encore : afficher l'obéissance et le saut sur la fiche du cheval.
  2026-10-29 : geste du râle mesuré (tête levée 22°, secousse de −15° à +15°). Le banc enchaîne 25 s au galop en rond (obéissance 0) avant la partie saut,
  et le cavalier n'est plus en selle à la partie saut (« monté False ») : à reprendre (galop en ligne droite, ou remonter avant le saut).

## ⚠ Le refus est retiré (2026-10-28) — la phase d'éducation est à refaire

Benjamin : « l'éducation ne va pas du tout. Pour monter un cheval, le joueur doit passer par la phase d'apprivoiser (débourrage). Ensuite les compétences,
c'est autre chose. » **Plus aucun refus** : `ChanceDeRefus`, `refusMaximum`, `Cheval.EnRefus`, `dureeRefus`, `freinDuRefus`, `ResultatGlisse.refus` et la
tête qui secoue (`AnimationCheval`) sont supprimés ; la fiche dit « maladroit » / « en progrès » / « maîtrisé ». Ce qui reste en attendant la refonte : le
niveau 0-100, la qualité de la glisse qui suit le niveau (`QualiteGlisse` : maladroite à parfaite), les séances, la fatigue. Ce qui suit dans cette section
décrit l'ancienne règle (historique).

## La règle commune à chaque compétence (2026-11-02, ANCIENNE : le refus est retiré)

Benjamin : **un cheval non éduqué ne doit pas être bon. Il refuse parfois, et son mouvement est complètement nul ; c'est pareil pour chaque compétence cible** (arrêt glissé, spin, rollback, cow sense).

- `EducationCheval.Qualite(c)` : 0 (aucune éducation) à 1 (**acquise** : niveau ≥ `seuil`) ; c'est le niveau divisé par le seuil. Acquise = parfaite, plus aucun refus.
- `EducationCheval.ChanceDeRefus(c)` = `refusMaximum` (0,7) × (1 − qualité)^1,5 : un cheval jamais éduqué refuse 7 fois sur 10 ; à mi-chemin du seuil, environ 25 % ; acquise, 0. Un cheval sans composant
  d'éducation compte comme jamais éduqué (`ChanceDeRefusSansEducation`).
- **Un refus** : le cheval ne tient pas compte de l'ordre un instant (le frein ne ralentit plus qu'à 20 %, 0,9 à 1,6 s), la tête haute qui secoue ; l'essai est **raté d'office** (message : « le cheval refuse : il n'est pas
  assez éduqué ») et, en séance, il compte comme un essai.
- **Le mouvement lui-même** a une qualité qui suit la même règle (voir « l'arrêt glissé » plus bas pour ce que ça donne). Chaque nouvelle compétence doit donc écrire : sa version nulle, sa version parfaite, sa
  chance de refus par `Qualite`, et sa réaction visible de refus.

## Les séances et la fiche du cheval (2026-11-02, après le premier test)

Benjamin : il manquait de quoi gérer le cheval et suivre son avancement, et passer une compétence doit être **un mini-jeu** avec un début et une fin.

- **La fiche du cheval** (`FicheCheval`, qui hérite de `Pancarte`, + `PlancheCheval`) : un porte-fiche accroché à la façade de **chaque box** (à gauche de la porte, côté allée ; prefab `Chevaux/FicheCheval`,
  visible porte fermée). **[E] prend la pancarte en main** (comme celle d'un pâturage) et **la fiche est écrite sur la planche elle-même, cliquable à la souris** : un seul design, pas de menu à part.
  La souris est libérée et le regard figé pendant qu'on la tient. Contenu de la planche (300 × 420) : le titre (« Cheval », ou « Cheval de compétition »), quatre petites jauges (soif, faim, santé,
  propreté, colorées vert / orange / rouge), la fatigue, puis « Éducation : compétition » avec une ligne par compétence (le nom, le niveau en % et en barre, dorée une fois acquise). La ligne de l'**arrêt
  glissé** s'éclaire sous la souris et se **clique** pour lancer une séance (« séance 2/5 » pendant qu'elle dure : un clic l'abandonne) ; cow sense, spin et rollback sont grisés « bientôt ». Les refus
  (« trop fatigué ») s'écrivent sous les lignes. [E] ou Échap raccroche la pancarte ; lancer une séance aussi. Pas d'invite « Remettre la pancarte » par-dessus. Si le cheval part du box ou qu'on le monte, la
  pancarte se raccroche. Les clics sont testés sur la place des lignes à l'écran (`RectTransformUtility`), sans EventSystem.
  - *Mise en page (2026-11-02)* : la planche **reste tenue en main** pendant qu'on la lit (qui flotte doucement comme portée à deux mains), (un peu penchée, `InclinaisonLecture` 10°) et **se lève** devant la caméra (à 0,5 m, 1,15 fois plus grande) ; toute l'interface du joueur est cachée pendant ce temps (argent, heure, inventaire, boussole, viseur : `InterfaceJeu.Masquer(true/false)`, un compteur qui ne touche pas aux réglages). **La caméra du joueur passe en plongée** : `FicheCheval` la monte de 0,3 m et l'abaisse de 24° vers la fiche (0,45 s, en douceur ; constantes `HausseCamera`, `AbaissementRegard`) et la remet comme avant à la fin ; le regard reste bloqué tant qu'elle n'est pas revenue pour être lisible en entier ; elle reprend sa pose ensuite ; encre plus foncée, textes plus gros
    et gras. Les compétences sont rangées dans une **catégorie « ÉLEVAGE »** (renommée « ÉDUCATION » le 2026-10-29 : ÉLEVAGE est maintenant la section des compétences de base, voir plus haut) avec des **onglets** : *Compétition* (ouvert), *Particulier* et *Centre équestre* (grisés, plus tard). Chaque compétence
    affiche son niveau et un mot : **maladroit** (< 25 %), **en progrès**, **maîtrisé** (acquis).
- **Une séance** se lance **depuis la fiche, par un clic sur la compétence** (la fiche se ferme alors, la pancarte est raccrochée, on peut monter) : `EducationCheval.DemarrerSeance`. Refusée si le cheval est trop fatigué (> `fatigueMax` 65). Le joueur monte et va sur la
  piste ; **3 manches** (`manchesParSeance`), **il faut les 3** (`manchesAReussir` ; Benjamin, 2026-11-02 : avant, 5 essais dont 3 réussis ; champs renommés
  pour que les anciennes valeurs des chevaux ne s'appliquent plus). **L'objectif s'écrit à gauche** (`Objectifs`, comme les séances d'élevage) :
  d'abord **où aller** (« Aller à la piste d'arrêt glissé, dans la carrière », cochée quand le cheval monté est à moins de 6 m de la piste,
  `ExerciceArretGlisse.Contient`), puis « Réussir l'arrêt glissé dans la zone dorée • • • », un point par manche (vert réussie, rouge ratée, blanc en cours, gris à faire) ; coché si les 3 sont
  réussies, sinon en rouge « 2 réussies sur 3 ». La ligne du bas « Séance : … essai 2/5 » et l'annonce « Monte le cheval et rends-toi sur la piste » sont
  retirées (le bilan reste en bas 12 s après la séance). La zone cible s'allume en **vert** (réussi) ou en **rouge** (raté). On peut abandonner la séance depuis la fiche (un clic sur la compétence ; rien n'est gagné).
- **Fin de séance** : le niveau monte (`gainParReussite` 10 par essai réussi, `gainParEchec` 2 par essai raté, `bonusSeanceBonne` 8 si la séance est bonne), le cheval se fatigue (`fatigueParSeance` 35,
  récupération `recuperationParMinute` 2,5), un **bilan** s'affiche 12 s (« Bonne séance : 3 réussis sur 5. Arrêt glissé +38 (niveau 38 %). Le cheval est fatigué. »). Compétence acquise au seuil (70) :
  deux ou trois séances.
- **Hors séance**, un essai sur la piste est **libre** : il dit s'il est réussi, il ne fait rien progresser (et ne fatigue pas).

## Ce qui est codé : l'arrêt glissé (sliding stop), 2026-11-02 (sliding stop), 2026-11-02

**Retour de la glisse (2026-11-02, Benjamin : « pas de feedback pour l'arrêt glissé »)** : rien d'écrit, tout se voit, se sent ou s'entend.
- *Ressenti en selle* (`Cheval`, « Glisse ressentie », refait le 2026-11-04 : Benjamin, « on a du mal à comprendre qu'il glisse », effet vers l'arrière, plus prononcé) : la caméra part
  en arrière (`reculGlisse` 0,45 m) et descend (`descenteGlisse` 0,15 m), le regard bascule vers le haut (`basculeGlisse` 9°) et tremble (`secousseGlisse` 0,9°, `frequenceSecousse` 14),
  le champ se resserre (`champGlisse` 7°). **Sans éducation** (Benjamin, 2026-11-04 : pas de caméra gauche-droite, « comme si le cheval voulait cabrer, légèrement, fluidement »), rien de tout ça : seulement un début de cabrage, le regard monte (`basculeGlisseMaladroite` 8°) et la caméra aussi (`hausseGlisseMaladroite` 0,12 m), en `attaqueGlisseMaladroite` 0,3 s. On passe de l'un à l'autre avec `QualiteGlisse`. Tout suit `CoupGlisse` : monté quelle que soit la durée de la
  glisse (0,08 s éduqué), tenu pendant, puis retour en `dureeRetourGlisse` 0,55 s (`Joueur.DecalagePorte` pour la place de la caméra). `ForceGlisse` ne sert plus qu'au son et aux traces.
- *Traces dans le sable* (`RetourGlisse`, ajouté au cheval s'il manque) : deux traces sous les postérieurs (os `b_leg_5_L/R`), qui restent jusqu'à la glisse
  suivante (on y lit la longueur et la droiture). Son de glisse en boucle `sonGlisse` (volume et hauteur suivent la force) : vide en attendant le pack.
- *Verdict* (`ExerciceArretGlisse`) : la zone **clignote** en vert ou en rouge 2,5 s (`dureeLueur`, `clignotements` 3/s), en séance ET en essai libre ;
  sons `sonReussite` / `sonRate` (à plat, vides en attendant le pack). Les textes « Manche 1/3 : raté, trop court… [mesures] » et « essai libre : lance
  une séance… » sont retirés (les mesures restent dans la console) ; en séance, le point de l'objectif se colore.
- *Souffle au galop* (`SouffleCheval`, ajouté s'il manque) : un souffle par foulée (appui de l'antérieur gauche, `SabotsCheval.Appui`), plus fort quand
  l'endurance baisse ; `souffles` vide en attendant le pack.
- Banc `ChevalGlisseRetour` : glisse de 2,82 m (cheval sans éducation), traces 3,44 / 3,20 m, écartées de 0,56 m, à 1,2 cm du sol ; force jusqu'à 0,79
  puis 0 ; 13 appuis de souffle en 8 s dont ~2 s de mise en route (foulée 0,48 s : un par foulée ; la vérification comptait aussi le départ).
  **Les sons, la caméra en selle et le clignotement ne sont pas vérifiés au banc** (pas de cavalier dans l'essai).

Décisions : le joueur est **en selle** (A), la réussite est **un seuil** de réussites.

- **Le cheval qui glisse** (`Cheval`) : freiné avec [S] (après avoir lâché [Z]) à `partGalopGlisse` (75 % de SON galop, 2026-11-04 : le seuil fixe de 7,5 m/s ne laissait que 0,05 s au cheval de départ, 7,65 m/s, et jamais rien au Centre équestre, 7,2 m/s ; sans glisse, aucun verdict) ou plus, il ne s'arrête pas comme d'habitude : il **glisse** jusqu'à
  l'arrêt (`Glisse`, `freinageGlisse` 6,5 m/s², donc 5 à 6 m depuis le galop). La glisse se termine sous `vitesseFinGlisse` (1,5 m/s, 2026-11-04 : à 0,3 m/s, le joueur relâchait [S] alors qu'il le croyait arrêté, et la manche ratait en pleine zone ; plus le niveau monte, plus la glisse dure) ou si on relâche [S] avant ; `Cheval.GlisseTerminee` (événement statique) donne
  alors d'où elle est partie (position, direction, vitesse), où il s'est arrêté, et s'il est allé jusqu'au bout (`ResultatGlisse`).
- **L'animation** (`AnimationCheval`) : pendant la glisse il **s'assoit** (le corps bascule en arrière de `inclinaisonGlisse`, la croupe descend de `creuxGlisse`), les antérieurs
  sont tendus devant, les postérieurs sous le corps, jarrets pliés, la tête se lève ; sur le sable, la poussière monte en gerbe (`poussiereGlisse`). C'est une pose calculée sur le blockout ; le
  vrai modèle avec son rig la remplacera.
- **La piste** (`ExerciceArretGlisse`, prefab `Chevaux/PisteArretGlisse`, posée dans la carrière : au milieu, de l'entrée vers le fond) : 18 m de long, 4 m de large, une ligne de départ, des repères
  tous les 5 m, une **zone cible dorée de 13 à 16,5 m**. Réussi si le cheval : commence à glisser dans la piste, **à peu près droit** (≤ 20°) ; s'arrête **jusqu'au bout** (sans
  relâcher [S]) **dans la zone**, dans la largeur de la piste. Sinon la console dit pourquoi (trop court, trop loin, de travers, interrompu, sorti de la piste).
- **La progression** (`EducationCheval`, ajouté au cheval à sa première séance) : un **niveau 0-100** par compétence, qui ne monte que pendant une séance (voir plus haut) ; `seuil` 70 :
  « Compétence acquise ! ». La fiche du box l'affiche (la fiche qui s'affichait en visant le cheval est retirée depuis le 2026-10-28 : son état est dans la roue d'actions) ; quand les quatre compétences seront acquises : « Cheval de compétition ». Non sauvegardé,
  comme le cheval.
- **L'arrêt glissé selon le niveau** (`Cheval.QualiteGlisse`, la qualité figée au début du freinage) : un cheval **sans éducation** fait quand même un vrai arrêt glissé, mais vite et peu (Benjamin, 2026-11-04 ; il ne refuse pas) : `freinageGlisseNovice` 10 m/s² (environ 0,7 s et 2,7 m depuis le galop de départ), il **dévie** jusqu'à 45°/s et s'assoit à peine. Le balancement gauche-droite et les à-coups essayés le même jour sont retirés (« un non avec la tête », trop rapide, pas naturel).
  **La pose sur le vrai modèle** (`ChevalAnimation`, section « Arrêt glissé », pas de clip) : il quitte le galop pour la pose debout (`fonduGlisse` 0,2 s), les sabots plantés il file sur son élan, et le modèle bascule en arrière autour des postérieurs (`pivotGlisse`), de `basculeGlisseNovice` 6° à `basculeGlisseAcquise` 13° selon `QualiteGlisse` ; il se relève en `releveGlisse` 0,45 s. Avec l'éducation, il glisse plus longtemps (jusqu'à `freinageGlisse` 6,5 m/s²) et droit ; acquis (≥ 70 %), il est parfait. La zone cible étant fixe, le joueur doit **adapter l'endroit où il
  freine** à mesure que le cheval progresse. La fiche le dit en mots à côté du niveau : « refuse souvent » (< 25 %), « hésitant » (< 50 %), « en progrès », « maîtrisé ».
- **Débogage** : « Ranch > Débogage > Élevage », section « Compétition » : case « Arrêt glissé acquis » et curseur du niveau, sur le cheval monté (voir `Outils.md`).
- **Migration** : « Ranch > Migrations > Chevaux : exercice d'arrêt glissé et fiches des box » ajoute la piste au prefab de la carrière et une fiche au prefab des box (sans effet si déjà fait).
- **À régler en jouant** : la zone (`zoneCible`), la vitesse minimale, la glisse (`freinageGlisse`), la longueur de la piste. Le cheval met environ 10 m à atteindre le galop : si la piste est trop
  courte pour arriver au galop et freiner, on peut prendre de l'élan avant l'entrée de la carrière.

## Prochaine étape

Essayer l'arrêt glissé et régler la zone et la glisse avec Benjamin. Ensuite, un exercice à la fois : le **spin** (tourner sur place un nombre de tours dans un temps), puis le **rollback** (arrêt
puis demi-tour sur les hanches), puis le **cow sense** (il demande des vaches).

## Lancer une compétence pendant une séance (2026-11-05)

Cliquer une autre compétence pendant une séance pose la question (`PlancheCheval.Demander`) : Oui abandonne la séance en cours et lance la nouvelle, Non ne change rien. Cliquer la compétence en cours l'abandonne toujours sans question. Si le clic change aussi de spécialisation, seule la question de spécialisation est posée.
