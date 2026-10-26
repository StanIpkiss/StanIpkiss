# Éducation des chevaux : conception (rien n'est codé)

Statut : **réflexion avec Benjamin, 2026-11-01 ; premier exercice codé le 2026-11-02 (l'arrêt glissé, avec ses séances et la fiche du cheval)**. On avance petit à petit, un exercice à la fois, en commençant par la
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
- **Le rollback** : l'arrêt suivi d'un demi-tour immédiat sur les hanches, puis il repart dans l'autre sens.

### 2. Cheval pour un particulier (une personne, un cavalier, une écurie)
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
  donc un cheval ne peut pas être parfait partout : on le **spécialise**. À écrire quand les profils divergeront (pas encore codé).
- **À venir** : les soins (faim, soif, propreté, santé) influencent l'apprentissage ; un **potentiel** par cheval plafonne chaque compétence ; une **fatigue** limite les séances par jour ; les compétences
  se perdent un peu si on ne les travaille pas. Rien de tout cela n'est codé.

## La règle commune à chaque compétence (2026-11-02)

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
    et gras. Les compétences sont rangées dans une **catégorie « ÉLEVAGE »** avec des **onglets** : *Compétition* (ouvert), *Particulier* et *Centre équestre* (grisés, plus tard). Chaque compétence
    affiche son niveau et un mot : **maladroit** (< 25 %), **en progrès**, **maîtrisé** (acquis).
- **Une séance** se lance **depuis la fiche, par un clic sur la compétence** (la fiche se ferme alors, la pancarte est raccrochée, on peut monter) : `EducationCheval.DemarrerSeance`. Refusée si le cheval est trop fatigué (> `fatigueMax` 65). Le joueur monte et va sur la
  piste ; les **5 essais** (`essaisParSeance`) comptent, **3 réussis** (`reussitesVisees`) font une bonne séance. Le texte du bas montre « Séance : Arrêt glissé    essai 2/5    réussis 1/3 » en selle ; la zone
  cible s'allume en **vert** (réussi) ou en **rouge** (raté). On peut abandonner la séance depuis la fiche (un clic sur la compétence ; rien n'est gagné).
- **Fin de séance** : le niveau monte (`gainParReussite` 10 par essai réussi, `gainParEchec` 2 par essai raté, `bonusSeanceBonne` 8 si la séance est bonne), le cheval se fatigue (`fatigueParSeance` 35,
  récupération `recuperationParMinute` 2,5), un **bilan** s'affiche 12 s (« Bonne séance : 3 réussis sur 5. Arrêt glissé +38 (niveau 38 %). Le cheval est fatigué. »). Compétence acquise au seuil (70) :
  deux ou trois séances.
- **Hors séance**, un essai sur la piste est **libre** : il dit s'il est réussi, il ne fait rien progresser (et ne fatigue pas).

## Ce qui est codé : l'arrêt glissé (sliding stop), 2026-11-02 (sliding stop), 2026-11-02

Décisions : le joueur est **en selle** (A), la réussite est **un seuil** de réussites.

- **Le cheval qui glisse** (`Cheval`) : freiné avec [S] (après avoir lâché [Z]) à `vitesseMinGlisse` (7,5 m/s, le galop) ou plus, il ne s'arrête pas comme d'habitude : il **glisse** jusqu'à
  l'arrêt (`Glisse`, `freinageGlisse` 6,5 m/s², donc 5 à 6 m depuis le galop). La glisse se termine à l'arrêt ou si on relâche [S] ; `Cheval.GlisseTerminee` (événement statique) donne
  alors d'où elle est partie (position, direction, vitesse), où il s'est arrêté, et s'il est allé jusqu'au bout (`ResultatGlisse`).
- **L'animation** (`AnimationCheval`) : pendant la glisse il **s'assoit** (le corps bascule en arrière de `inclinaisonGlisse`, la croupe descend de `creuxGlisse`), les antérieurs
  sont tendus devant, les postérieurs sous le corps, jarrets pliés, la tête se lève ; sur le sable, la poussière monte en gerbe (`poussiereGlisse`). C'est une pose calculée sur le blockout ; le
  vrai modèle avec son rig la remplacera.
- **La piste** (`ExerciceArretGlisse`, prefab `Chevaux/PisteArretGlisse`, posée dans la carrière : au milieu, de l'entrée vers le fond) : 18 m de long, 4 m de large, une ligne de départ, des repères
  tous les 5 m, une **zone cible dorée de 13 à 16,5 m**. Réussi si le cheval : commence à freiner dans la piste, **au galop** (≥ 7 m/s), **à peu près droit** (≤ 20°) ; s'arrête **jusqu'au bout** (sans
  relâcher [S]) **dans la zone**, dans la largeur de la piste. Sinon un message dit pourquoi (trop court, trop loin, pas assez vite, de travers, interrompu, sorti de la piste).
- **La progression** (`EducationCheval`, ajouté au cheval à sa première séance) : un **niveau 0-100** par compétence, qui ne monte que pendant une séance (voir plus haut) ; `seuil` 70 :
  « Compétence acquise ! ». La fiche du cheval qu'on vise affiche « Arrêt glissé : 40 % » (puis « acquis ») ; quand les quatre compétences seront acquises : « Cheval de compétition ». Non sauvegardé,
  comme le cheval.
- **L'arrêt glissé selon le niveau** (`Cheval.QualiteGlisse`, la qualité figée au début du freinage) : un cheval **sans éducation** refuse 7 fois sur 10 ; quand il accepte, sa glisse est **nulle** : il freine
  presque d'un coup (`freinageGlisseMaladroit` 14 m/s², environ 2,9 m depuis le galop), **dévie** jusqu'à 45°/s, **se balance** d'un côté à l'autre (±7°) et s'assoit à peine. Avec l'éducation, il refuse
  de moins en moins, glisse plus loin (jusqu'à `freinageGlisse` 6,5 m/s², 6 m), droit, et s'assoit à fond ; acquis (≥ 70 %), il est parfait. La zone cible étant fixe, le joueur doit **adapter l'endroit où il
  freine** à mesure que le cheval progresse. La fiche le dit en mots à côté du niveau : « refuse souvent » (< 25 %), « hésitant » (< 50 %), « en progrès », « maîtrisé ».
- **Migration** : « Ranch > Migrations > Chevaux : exercice d'arrêt glissé et fiches des box » ajoute la piste au prefab de la carrière et une fiche au prefab des box (sans effet si déjà fait).
- **À régler en jouant** : la zone (`zoneCible`), la vitesse minimale, la glisse (`freinageGlisse`), la longueur de la piste. Le cheval met environ 10 m à atteindre le galop : si la piste est trop
  courte pour arriver au galop et freiner, on peut prendre de l'élan avant l'entrée de la carrière.

## Prochaine étape

Essayer l'arrêt glissé et régler la zone et la glisse avec Benjamin. Ensuite, un exercice à la fois : le **spin** (tourner sur place un nombre de tours dans un temps), puis le **rollback** (arrêt
puis demi-tour sur les hanches), puis le **cow sense** (il demande des vaches).
