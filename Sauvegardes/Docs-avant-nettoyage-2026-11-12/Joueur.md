# Joueur : déplacement, interaction, mains, inventaire, argent

Dossier : `Assets/Ranch/Scripts/Joueur/` (`Joueur`, `Interaction`, `Mains`, `InventaireJoueur`, `Argent`).
Prefab : `Prefabs/Joueur/Joueur` (Joueur, Mains, Interaction, InventaireJoueur, PoseObjets, la caméra, le seau de départ).
Relu le 2026-10-28 (fiche des bêtes retirée de l'interaction ; `ChuteJoueur`) ; avant : 2026-10-26 (ajouts : modèle animé du joueur, corps du joueur).

## Joueur — le déplacement à la première personne

- `CharacterController` obligatoire. Clavier et souris lus directement (nouveau Input System, pas d'asset d'actions).
  Touches **physiques** : `wKey/aKey/sKey/dKey` = ZQSD en AZERTY, WASD en QWERTY.
- Marche 5 m/s, sprint 8 (Maj, seulement en avançant), accroupi 2,2 (Ctrl, maintenu ou bascule : `accroupiMaintenu`),
  saut 1,1 m (Espace, temps de grâce 0,12 s après avoir quitté le sol). On ne se relève pas sous un obstacle.
- Au sol, la vitesse suit un « élan » le long de deux courbes (`courbeDemarrage`, `courbeArret`) ; changement de
  direction limité (`vitesseVirage`), demi-tour = freiner puis repartir. En l'air : `accelerationAir`.
- Caméra : balancement des pas, roulis, penché en pas de côté, champ de vision élargi en sprint, tassement à
  l'atterrissage. Animée seulement si elle est enfant du joueur et que `RegardBloque` est faux.
- Drapeaux posés par les autres systèmes :
  - `DeplacementBloque` — recalculé chaque image par `Interaction` (geste, véhicule, monture, pancarte, siège) ;
  - `RegardBloque` — mini-jeux, menus, PC, cinématiques ;
  - `TangagePorte`, `RoulisPorte`, `ChampPorte` — ce que ressent le cavalier (Cheval) ;
  - `SecousseCamera` — une bête sauvage tire sur le lasso.
- `HauteurYeux`, `Accroupi`, `ReprendreRegard()` (après une cinématique qui a tenu la caméra : le corps prend le cap
  de la caméra et repart à l'arrêt).
- Dans l'éditeur, un clic gauche recapture le curseur (sauf si `RegardBloque`).

## Mains — l'état central : « qu'est-ce que le joueur tient ? »

Une seule chose à la fois. Chaque objet du jeu décide de ce qu'il propose en lisant `Mains`.

| Champ | Contenu |
|---|---|
| `Recipient` | le seau ou la bonbonne en main ; sinon le seau de départ, où qu'il soit (`EnMain` faux) |
| `Brouette` | la brouette poussée |
| `BeteMenee` | le bœuf mené au licol (ou au lasso) |
| `PouleTenue` | la poule dans les bras |
| `Pancarte` | la pancarte qu'on lit |
| `Vehicule` | le véhicule conduit |
| `Monture` | le cheval monté |
| `Siege` | la chaise à bascule où l'on est assis |
| `Tuyau` | le tuyau de la voiture citerne |
| `MiniJeuEnCours` | un geste en cours (plus de `Consigne` : aucune commande à l'écran depuis le 2026-10-28) |
| `MenuOuvert` | un menu de PNJ ou flottant est ouvert (la barre d'inventaire reste visible) |

- `Occupe` = `MiniJeuEnCours` ou `Recipient.Occupe` : pas d'autre interaction ni de déplacement.
- `LibererRecipient`, `LibererBrouette` : phrases prêtes pour les refus (« Range le seau [1] ou pose-le [G] »).
- Accès : `Joueur`, `Inventaire`, `CameraJoueur`.
- Erreur au lancement si `seauDeDepart` ou `inventaire` ne sont pas liés.

## Interaction — la boucle de chaque image (ordre de priorité)

1. Calcule `Joueur.DeplacementBloque`.
2. Une seule action possible, [E] : pancarte en main (la remettre), au volant (descendre), assis (se lever), à cheval (descendre si
   `PeutDescendre` ; en bas, seulement le texte d'une séance d'éducation). **Rien n'est écrit** (règle du 2026-10-28).
2b. [G] sur un cheval sellé visé, mains vides : `Cheval.Desseller` (la selle revient en main), puis rien d'autre cette image.
3. [G] (`toucheLacherSeau`, si `ActionsJoueur.Poser` et pas occupé) : poser la poule (peut être refusé), sinon lâcher
   la bête menée, sinon la brouette, sinon l'`ObjetTenu` en main, sinon le récipient.
4. Rayon depuis la caméra : un `IInteractif` à moins de `porteeInteraction` (3 m) devient la cible (filtrée par `ActionsJoueur`). Plus de fiche
   de la bête visée (retirée le 2026-10-28, avec `porteeInspection`) : son état est dans sa roue d'actions (`Animal.ActionsRoue`). En selle, les jauges
   du cheval sont en bas à droite (`InterfaceJeu.AfficherMonture`, appelé en tête d'`Update`).
5. Poule dans les bras : seulement [G] la poser (ou [E] dans un véhicule qui transporte des poules).
6. Geste en cours : rien d'autre.
7. Objet à poser en main (`ObjetAPoser`) : `PoseObjets.Gerer` prend la main (sauf si on vise un rangement, pour l'y
   ranger).
8. Tuyau en main : `TuyauCiterne.GererEnMain`.
9. Rien visé : rien (plus d'ordre au chien : le joueur oriente les bêtes en les poussant, voir `Animaux.md`).
10. Sinon : commerce fermé ? → `Decrire` (son `peutAgir` entoure le viseur : `InterfaceJeu.Viser` ; son texte n'est pas affiché) → [E] → `Interagir`.
    Une cible à roue d'actions (`IActionsRoue` : toutes les bêtes) entoure toujours le viseur ; [E] agit au relâché, l'appui long ouvre la roue.

Retrouve l'`InterfaceJeu` de la scène si le lien est perdu ; sans interface, se désactive avec une erreur.

## InventaireJoueur — 6 cases

- Touches 1 à 6 (et pavé numérique). La touche de la case en main la range (mains libres) ; une autre touche range
  l'objet en main et sort celui de sa case. `CaseEnMain`, `EnMain`, `Cases`.
- API : `CasesLibres`, `APlace`, `Contient`, `Touche(objet)`, `Possede(type)` (inventaire, rangements, employés,
  posé dans le monde), `Choisir(i)`, `Prendre(objet)` (ramassé dans le monde → case libre, en main),
  `Ajouter(objet, eclairer)` (acheté → rangé, case verte 1,5 s), `Remplacer(i, objet)` (menu d'un rangement),
  `Retirer(objet)` (posé, installé ou consommé), `Restaurer(objets, enMain)` (sauvegarde), `Annoncer(message)`.
- Fabrique `Nouveau(type, niveau)` :
  - seau, bonbonne → copie de `modeleSeau` / `modeleBonbonne` ; brouette → copie de `modeleBrouette` ;
  - panier, cigarette, lasso → copie d'un exemplaire de la scène (`Tous[0]`), sinon (éditeur seulement) du prefab ;
  - sac de graines → prefab des réglages, sinon un sac de la scène, sinon (éditeur) le prefab ;
  - le reste → `new ObjetAPoser(type, niveau)`.
- `Image(objet)` : l'image d'un `ObjetTenu`, sinon les sprites du composant (seau, bonbonne, brouette, abreuvoirs,
  râtelier) ou des réglages (abreuvoirs et mangeoires de poulailler).
- Barre visible si `ActionsJoueur.Inventaire`, pas au volant, et pas pendant un geste (sauf menu ouvert). À cheval,
  l'inventaire reste utilisable (prendre le lasso). Plus de texte au-dessus de la barre (nom, touches, œufs du panier, kg du sac, aide et jauge
  du lasso : retirés le 2026-10-28) ; l'image de la case suffit.
- Bloqué si les mains tiennent la pancarte, une poule ou le tuyau ; avec une bête menée, on ne peut pas sortir un
  autre objet.
- Débogage : `deboguerCases` + `casesDebogage` (type, remplissage) appliqués au lancement et à chaque modification en
  Play. `IgnorerDebogage()` : le tutoriel les coupe. `Remplir(objet, part)` (statique) : eau d'un récipient, graines
  d'un sac, œufs d'un panier ; aussi utilisé par le débogage des rangements.
  Selle, tuyau, brosse, licol, longe (2026-10-30 : avant, `Nouveau` en faisait de simples objets à poser, qui ne marchaient pas) :
  `NouvelObjetTenu`, une copie de leur prefab (`Assets/Ranch/Prefabs/Objets`, dans l'éditeur) ou d'un exemplaire libre posé dans la scène.
- `RetrouverBarre()` : si les liens vers la barre sont perdus, retrouve l'objet « Inventaire » (Case1…Case6, Image,
  EnMain) de l'interface au lancement.

## La main libre de CorpsJoueur (la caresse, 2026-10-28)

`CorpsJoueur.MainDroiteSur` (point, monde), `PaumeVers` et `DoigtsSens`, donnés **à chaque image** (oubliés après) : une main va s'y poser par l'IK du bras
(`PoserBras`), paume vers `PaumeVers`, doigts le long de `DoigtsSens` (sinon de l'épaule vers la cible) (`OrienterPaume` : la paume, dans le repère de la
main, est doigts × pouce pour la droite, l'inverse pour la gauche ; le repli des doigts de la pose de repos donne une main à l'envers), en douceur (`lissageMains`). La **droite**, ou la **gauche** si la
droite tient un objet à une main (cigarette, lasso…) ; aucune avec un objet à deux mains. Trop loin pour le bras (le joueur ne peut pas se coller au cheval,
les deux corps physiques l'en empêchent), **le corps s'avance** vers la cible à l'horizontale, `avanceMainLibreMax` (0,3 m) au plus, sous la caméra (la tête
n'est pas dans la vue du joueur ; les autres le voient se pencher). `AtteintMainLibre(point)` : la main touche vraiment (posée, poignet à moins de 6 cm de sa
cible à l'image d'avant). Utilisé par `Cheval.PoserMainQuiCaresse` (voir `Elevage.md`, la caresse). Banc : `JoueurCaresse`.

## ChuteJoueur — le joueur renversé (2026-10-28)

`ChuteJoueur.Renverser(joueur, vitesse, auSol, auSolMin, auSolMax)` : le CharacterController est coupé, une capsule physique (Rigidbody 80 kg) le lance à
`vitesse`, la caméra se renverse puis se redresse (`SecousseCamera`) ; immobile `auSol` s (au moins `auSolMin`, au plus `auSolMax`), il se relève sur le sol
et le contrôleur reprend. `AuSol` : vrai pendant ce temps (pas de second renversement). Posé tout seul sur le joueur. Servi par la chute du cheval
(`ChuteCheval`, le cavalier projeté) et la ruade d'un cheval pas débourré (`Debourrage`). Pas encore de vie : il tombe, c'est tout.

## IdentiteJoueur — le nom du joueur (2026-11-09)

Composant sur le joueur (un par joueur, prêt pour la coop), posé tout seul s'il manque (`IdentiteJoueur.De(mains)`), nom par défaut
« John », appellation « monsieur » (dite par un PNJ qui ne le connaît pas encore). Lu par les dialogues des PNJ (mot JOUEUR,
voir Pnj.md). Choisi par le joueur (décision de Benjamin) : l'écran pour le taper
et sa sauvegarde avec la partie restent à faire.

## StatutSocial — la réputation du joueur (2026-11-10)

Composant sur le joueur (un par joueur), 0 à 100, posé tout seul s'il manque : voir `StatutSocial.md`.

## Argent (classe statique, pas un objet de la scène)

- `Solde`, `BilanJournee` (gagné moins dépensé depuis le matin).
- `Ajouter(montant)`, `Depenser(montant)` (faux et rien dépensé s'il n'y a pas assez), `Preter(montant)` (hors
  bilan), `Restaurer(montant, bilan)`, `FinirJournee()` (rend le bilan et le remet à zéro).
- Solde de départ lu au premier usage de la partie (via `ReglagesRanch.Charges`) : `argentDepartBacASable` si la scène
  s'appelle « BacASable », sinon `argentDepart`. Repart de zéro à chaque Play.
- Affiché en haut de l'écran par `InterfaceJeu`.

## Modèle animé du joueur (pack « Modular Man », 2026-10-26, pas encore branché)

Le corps du joueur, pour la coop (les autres le voient) : prefab à part `Prefabs/Joueur/JoueurModele`, le prefab `Joueur` n'est pas touché.

- **Dossier** `Assets/Ranch/Modeles/Joueur/` : `Joueur.fbx` (une tenue : tête, torse, jambes, chaussures, chapeau, barbe, lunettes ; squelette Unreal de 87 os ; 27 clips à 30 i/s ; 16 formes du visage), `Joueur_Couleurs.png` (palette 128 × 128, filtre Point, sans mipmaps), `JoueurCorps.controller` (l'ancien `Joueur.controller` n'est plus utilisé). Matériau `Genere/Materiaux/JoueurCouleurs` (URP Lit, métal 0, lissé 0,15 : le FBX arrive en chrome, il est remplacé). Migration « Ranch > Migrations > Joueur : importer le modèle animé (Modular Man) » (`Editor/Migrations/AjoutModeleJoueur.cs`, relançable, lancée seule si le prefab manque, et par le banc avant ses essais ; ne remplace jamais le matériau, le contrôleur ou le prefab existants).
- **Rig Humanoid** (Avatar depuis le modèle) : les clips d'un autre personnage Humanoid (Mixamo, Asset Store) se joueront dessus. Taille : tête à 1,55 m, face à +Z.
- **Clips** (nom Unity « root|<nom> ») : du pack : `Idle`, `Walk_1` (≈ 1,5 m/s), `Walk_cargo` (porter), `Run_1`, `Jump`, `Crouch`, `Crouch_idle`, `Take_floor`, `Take_table_L/R`, `Give_away_L/R`, `Button_Push_L/R`, `Fixing`, `Hit`, `Dying_1`, `Fight_idle_1`, `Jab_1`, `Punch_1`, `Leg_kick` ; faits sous Blender : `Walk_Back` (la marche à l'envers), `Strafe_L/R` (pas de côté, 0,68 m/s), `Fall` (en l'air), `Turn_L/R` (quart de tour de 90° en 0,87 s, tête puis buste puis bassin, bras qui traînent), `Strafe_Run_L/R` (Run_1, hanches tournées de 90° vers le côté, buste et tête tournés devant), `Run_Back` (Run_1 à l'envers, buste redressé), `Crouch_Low` (accroupi « qui se faufile » : bassin 0,54 m, buste penché ~51°, genou 109°, pieds rapprochés, yeux à 0,92 m pour la caméra accroupie du jeu à 0,90 m ; la v1, bassin 0,40 m et pieds écartés, marchait « comme un canard »), `Crouch_Walk` / `Crouch_Walk_Back` (pas courts et rapides, hanches qui tournent : 1,33 m/s), `Crouch_Strafe_L/R` (0,97 m/s). En boucle : tous sauf les gestes (Jump, Turn, Take, Give, Button, Hit, Dying, Crouch, coups) (la dernière image = la première : ne pas la retirer). Tous sont **sur place** (racine cuite dans la pose) SAUF `Turn_L/R` : leur rotation sort en mouvement de racine, il faudra `applyRootMotion` (ou `OnAnimatorMove`) pendant un quart de tour, sinon le corps ne tourne pas.
- **`Joueur.controller`** : un état par clip (pour les essais), plus le **déplacement** (`AjoutModeleJoueur.ReglerDeplacement`) : paramètres `Avant`, `Cote` (m/s dans le repère du joueur), `Accroupi`, `AuSol`, `EnLAir` (s), `Saute` ; états `Deplacement` (par défaut : mélange 2D, Idle au centre ; marches à leur vitesse propre : Walk_1 à 1,53 m/s, Walk_Back à −1,53, Strafe_L/R à ±0,68 ; courses à 2,5 m/s, le `seuilCourse` : Run_1, Run_Back, Strafe_Run_L/R : à la marche du jeu, 3 m/s, on joue la course pure ralentie, pas un mélange de deux façons de marcher qui fait glisser les pieds), `Accroupi` (mélange : Crouch_Low au centre, Crouch_Walk à ±1,36, Crouch_Strafe à ±0,99 ; ajouté par `CompleterAnimations`, relancé seul quand le FBX a des clips neufs), `Saut` (Jump, entré à l'image 15 où les pieds décollent, lu à 0,7 pour durer le saut du jeu), `Chute` (Fall, après 0,25 s en l'air ou en fin de saut encore en l'air).
- **Vitesses propres des clips** (pied posé, mesurées sous Blender) : Walk_1 1,53 m/s, Run_1 3,88, Walk_Back 1,53, Strafe 0,68.

## Corps du joueur (première personne, 2026-10-26)

Le joueur voit son corps en baissant les yeux ; ses mains ne tiennent pas encore les objets (étape suivante).

- **Mise en place** : migration « Ranch > Migrations > Joueur : mettre le corps animé dans le prefab Joueur » (`Editor/Migrations/AjoutCorpsJoueur.cs`, lancée seule une fois par machine à la demande de Benjamin — passée chez lui le 2026-10-26 —, relançable depuis le menu ; copie du prefab d'avant dans `Sauvegardes/Joueur-avant-corps.prefab`). Elle pose « CorpsAnime » (instance de `JoueurModele`) sous la racine, à l'échelle qui met les yeux du modèle à la hauteur de la caméra (1,64 m → caméra 1,60 m : 0,97), et ajoute `CorpsJoueur`. Rien d'autre du prefab n'est touché. Retour en arrière : supprimer « CorpsAnime » et `CorpsJoueur`, ou restaurer la copie.
- **`CorpsJoueur`** (`Scripts/Joueur/CorpsJoueur.cs`, racine du prefab `Joueur`) : la vitesse réelle du joueur (déplacement d'une image à l'autre, dans son repère) va à l'Animator ; saut = quitter le sol en montant à plus de `vitesseSaut` (1,5 m/s). **Vitesse de lecture** = vitesse du joueur / vitesse propre de l'animation qui joue (chaque direction pèse selon sa part ; entre marche et `seuilCourse`, la vitesse propre va de celle de la marche à celle de la course ; accroupi : `vitesseAccroupi` / `vitesseAccroupiCote`), bornée à `lectureMin`-`lectureMax` (0,8-2,1 ; le prefab Joueur de Benjamin a gardé 1,8, la valeur d'avant) : au-delà, les pieds glissent plutôt que de pédaler. **La tête reste sous la caméra** : après l'animation, le corps glisse horizontalement pour que la caméra soit à `cameraDevantTete` (0,10 m) devant l'os de la tête, quoi que fasse l'animation (course penchée, accroupi) ; en baissant les yeux, la caméra avance encore de `avanceRegardBas` × sin(inclinaison) (0,20 m à la verticale, comme la tête qui se penche : on voit le devant du torse, les mains, les pieds, pas l'intérieur du col — essais au banc à 0,10 / 0,20 / 0,30) ; et il descend de la marge (`skinWidth`, 8 cm) du CharacterController, sinon les pieds flottent. **La tête** (tête, chapeau, barbe, lunettes) est sur le calque « TeteJoueur », retiré du masque de la seule caméra du joueur : les autres caméras (vue F3, coop) la voient ; le calque est ajouté au projet par l'éditeur (`AjoutModeleJoueur.AssurerCalqueTete`, emplacement 8 ou le premier libre) ; sans lui, la tête ne projette que son ombre. Une caméra ne dessine pas l'ombre d'un calque qu'elle ignore : au lancement, `CorpsJoueur` ajoute à chaque pièce de tête une copie « (ombre) » (même maillage, mêmes os, « ombre seulement », sur le calque d'origine) pour que l'ombre du joueur garde sa tête dans sa propre vue (vérifié au banc par la configuration ; l'ombre elle-même ne se voit pas dans la scène du banc). Caché à cheval, au volant, assis (pas encore de poses) et **pendant un mini-jeu** (`Mains.MiniJeuEnCours` ; règle de Benjamin : le corps et les mains visibles, c'est pour le gameplay de base, pas les mini-jeux).
- **Marche (2026-10-26, choix de Benjamin : « on a l'impression qu'il court »)** : `vitesseMarche` du Joueur 3 -> 1,8 m/s (Walk_1 va à
  1,53 ; à 3 m/s c'était la course ralentie) ; la course pure passe à 4 m/s (`seuilCourse` de CorpsJoueur et positions des courses dans le
  mélange : à 2,5, la marche à 1,8 contenait 28 % de course). Mesuré : marche lue à ×1,0, glissement 0,19 m/s ; recul 0,21 ; **pas de côté
  1,57 m/s** (Strafe_L/R, pas chassé à 0,68 m/s, mélangé à la course de côté : il faudrait un pas de côté marché plus rapide, ~1,6 m/s) ;
  sprint 1,40 (lectureMax du prefab encore à 1,8). `CorpsJoueur.AlignerCorps()` : le corps face au regard d'un coup (après une téléportation).
- **Virage sur place** (2026-10-26, demande de Benjamin : « si je tourne la souris à gauche, le corps tourne à gauche ») : le cap du corps (`lacetCorps`) est séparé de celui du regard (la racine, que la souris tourne ; « CorpsAnime » est tourné de la différence). À l'arrêt, le corps ne suit pas tant que l'écart reste sous `seuilVirage` (50°) : seule la tête (la caméra) tourne. Au-delà : pas de rotation `Turn_R` / `Turn_L` (fondu 0,15 s, lu à `lectureVirage` 1,2) ; sa rotation de racine (le quart de tour) tourne le corps via `RacineCorps` (posé au lancement sur l'objet de l'Animator, `applyRootMotion` vrai, rien d'autre ne bouge : les autres clips sont sur place) ; arrêté dès que l'écart est sous `finVirage` (8°), répété s'il reste du chemin, garde-fou 4 s. En bougeant depuis plus de 0,1 s (marche, accroupi, en l'air), le corps suit le regard en `lissageCorpsEnMarche` (0,1 s). Banc (dans l'éditeur de Benjamin) : +30° à l'arrêt -> le corps ne bouge pas ; +90° -> Turn_R, corps face au regard en 0,45 s, retour à `Deplacement`.
- **Mesures du banc** (scénario `JoueurCorps`, marche 3 m/s, sprint 8, accroupi 2,2 du prefab) : caméra à 0,10 m (±0,01) devant la tête dans toutes les allures, et aux yeux en hauteur (debout 0,17-0,26 m au-dessus de l'os de la tête avec le rebond des pas, accroupi 0,10-0,12) ; orteils au sol (−2 à +0,7 cm) ; glissement des pieds posés : marche 0,32 m/s, recul 0,38, pas de côté 0,42 (3,18 avec l'ancien pas chassé seul, 1,64 avec le mélange marche/course), sprint 1,38 (lecture plafonnée à 1,8 : ~0 à 2,1), accroupi : marche 0,09, de côté 0,87 (même plafond). Distance caméra-tête essayée à 0,10 / 0,04 / −0,02 m : à 0,10 on voit le devant du torse, les mains et le bout des chaussures ; plus près, l'intérieur du col.
- **LA cause de « l'accroupi casse tout » (2026-10-26)** : s'accroupir (Ctrl) en avançant (Z en AZERTY) = **Ctrl+Z = « Annuler » de l'éditeur, actif aussi en mode Play**. La construction du contrôleur par script (AddParameter, AddState…) était dans l'historique d'annulation : chaque pas accroupi la défaisait, jusqu'à vider le contrôleur (diagnostic `CorpsJoueur DIAGNOSTIC` : « paramètres=0, 0 clips, accroupi=True »). Le banc ne le voyait pas (ses touches vont au jeu, pas à l'éditeur). Correction : `AjoutModeleJoueur.OublierAnnulations` efface l'historique d'annulation du contrôleur après chaque construction et à chaque chargement des scripts. Attention : en jouant dans l'éditeur, Ctrl+Z annule aussi les dernières actions de Benjamin dans l'éditeur (hors jeu compilé) ; piste : une touche d'accroupi sans Ctrl dans l'éditeur (`toucheAccroupi` du Joueur).
- **Contrôleur neuf `JoueurCorps.controller`** (2026-10-26) : chez Benjamin, malgré les réparations du fichier, chaque partie jouait un `Joueur.controller` sans paramètres (une copie vide restée en mémoire depuis qu'il avait été écrasé pendant un import, alors qu'il était ouvert dans l'onglet Animator). Le modèle joue maintenant un contrôleur neuf, créé et rebranché sur `JoueurModele` par `PreparerSiBesoin` (`RebrancherPrefab`) ; l'ancien `Joueur.controller` n'est plus utilisé (à supprimer). `CorpsJoueur` vérifie au lancement que son contrôleur a les paramètres du déplacement : sinon UNE erreur claire et le corps reste immobile (au lieu de milliers de « Parameter does not exist »).
- **Contrôleur** : si `JoueurCorps.controller` n'a pas le déplacement (créé par une version d'avant), `AjoutModeleJoueur.PreparerSiBesoin` (à chaque chargement des scripts, une fois Unity sorti de compilation, d'import et du mode Jeu, et avant le banc) le complète ; s'il est VIDE (aucun état), il est reconstruit dans le même fichier (les prefabs gardent leur lien). Chez Benjamin le 2026-10-26, il s'est retrouvé vide (« toutes les animations cassent », « Parameter does not exist » dans la console) : pendant une réimportation, Unity ne rendait pas le contrôleur, le script en recréait un vide par-dessus et les modifications suivantes se perdaient. Désormais : jamais recréé si le fichier existe (`ControleurExistant`), enregistrement explicite (`SaveAssetIfDirty`).
- **Défauts connus** : accroupi, la pose reste basse pour que les yeux soient à la caméra du jeu (0,90 m) ; si c'est trop bas, monter `hauteurAccroupi` du Joueur et relever `A_BASSIN` / `A_PENCHE` dans `animations_joueur.py`. Accroupi, le corps dépasse derrière le CharacterController (~0,4 m : la tête est en avant, le corps recule sous la caméra). Les objets tenus flottent devant la caméra, sans les mains (étape 2).
- **Manque** : la marche accroupie (le pack n'en a pas, le joueur se déplace accroupi à 2,2 m/s).
- **Refaire / exporter** : Blender `D:\Blender\Projects\MyRanch\Personnages\Personnages.blend` ; clips faits par `Scripts/animations_joueur.py` (un clip refait garde l'ancien en « nom_v1 ») ; export : `blender -b <copie>.blend --python Scripts/export_unity.py` (écrit le FBX et la palette ici, sans toucher aux `.meta` ; il retire les « _v1 » et les actions de visage). Ne pas renommer les clips.
- **Banc** : scénario `JoueurModele` (Avatar, taille, sens, pieds jamais sous le sol, quarts de tour de ±90°).

## Vue de débogage à la troisième personne

`Scripts/Joueur/VueDebug.cs` (éditeur et builds de développement seulement : `#if UNITY_EDITOR || DEVELOPMENT_BUILD`) : [F3] allume ou éteint une caméra placée derrière ce qu'on suit, dans le sens où le joueur regarde (la souris fait le tour) ; molette : distance (1,5 à 25 m). Elle suit le cheval monté, sinon le cheval le plus proche à moins de 15 m, sinon le joueur ; elle se rapproche si le décor est entre elle et sa cible. Le jeu tourne normalement (la caméra du joueur reste active en dessous). Elle se crée toute seule au lancement (`RuntimeInitializeOnLoadMethod`) : rien dans les scènes.
