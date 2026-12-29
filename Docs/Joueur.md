# Joueur : déplacement, corps, interaction, mains, inventaire, argent

Relu le 2026-12-19 (la course avec une bête seulement) ; 2026-12-08 (journal de l'objet en main : pourquoi la main se vide, début/fin de mini-jeu, objet caché derrière quelque chose) ; 2026-12-04 (le panier ne recule plus dans la caméra ; journal de l'objet en main) ; 2026-12-03 (compteur d'œufs sur la case du panier) ; 2026-12-02 (audit : modèles des objets tenus dans les réglages ; journaux provisoires de [E] retirés) ; 2026-11-12 (fiche allégée : historique retiré).

- Code : `Assets/Ranch/Scripts/Joueur/` (`Joueur`, `CorpsJoueur`, `RacineCorps`, `Interaction`, `Mains`, `InventaireJoueur`, `Argent`, `ChuteJoueur`, `IdentiteJoueur`, `StatutSocial`, `VueDebug`).
- Prefab : `Prefabs/Joueur/Joueur` (Joueur, Mains, Interaction, InventaireJoueur, PoseObjets, CorpsJoueur + « CorpsAnime », la caméra, le seau de départ). Modèle seul : `Prefabs/Joueur/JoueurModele`.

## Règles de Benjamin

- **Les objets tenus sont dans la main** (CLAUDE.md, « Les objets tenus sont dans la main du joueur ») : rien ne flotte devant la caméra ; chaque objet a son point de prise sur son script ; objet à deux mains = les deux mains dessus par IK. Détail : `Docs/Objets.md`, « Prise en main ».
- **Corps et mains visibles seulement en gameplay de base** : cachés pendant un mini-jeu (`Mains.MiniJeuEnCours`).
- **Aucun texte d'aide** : pas de commandes ni d'invite à l'écran ; la cible est signalée par le viseur entouré.

## Joueur : le déplacement à la première personne

- `CharacterController` obligatoire. Clavier et souris lus directement (nouveau Input System, pas d'asset d'actions). Touches **physiques** : `wKey/aKey/sKey/dKey` = ZQSD en AZERTY, WASD en QWERTY.
- Vitesses : `vitesseMarche` **1,8 m/s sur le prefab** (choix de Benjamin : « on a l'impression qu'il court » ; défaut du script 5), sprint 8 (Maj, en avançant), accroupi 2,2 (`toucheAccroupi` Ctrl, maintenu ou bascule `accroupiMaintenu`, `hauteurAccroupi` 1,1), saut 1,1 m (grâce 0,12 s). On ne se relève pas sous un obstacle.
- Élan au sol sur `courbeDemarrage` / `courbeArret`, virage limité (`vitesseVirage`), en l'air `accelerationAir`.
- Caméra : balancement des pas, roulis, penché de côté, champ élargi en sprint, tassement à l'atterrissage (si enfant du joueur et `RegardBloque` faux).
- Avec une bête qui suit, la course est limitée à `ReglagesRanch.allureAvecBete` (3 m/s, 2026-12-19 ; `Animaux.md`).
- Drapeaux posés par les autres systèmes : `DeplacementBloque` (recalculé par `Interaction`), `RegardBloque` (mini-jeux, menus, PC, cinématiques), `TangagePorte` / `RoulisPorte` / `ChampPorte` (le cheval), `SecousseCamera` (lasso, chute).
- `HauteurYeux`, `Accroupi`, `ReprendreRegard()` (après une cinématique). Dans l'éditeur, un clic gauche recapture le curseur.
- **Piège Ctrl+Z** : accroupi (Ctrl) en avançant (Z) = « Annuler » de l'éditeur, actif en Play. Il défaisait la construction du contrôleur par script → `AjoutModeleJoueur.OublierAnnulations` vide l'historique d'annulation du contrôleur. En jouant dans l'éditeur, Ctrl+Z annule aussi les dernières actions de Benjamin ; piste : une `toucheAccroupi` sans Ctrl dans l'éditeur.

## Corps du joueur (`CorpsJoueur`, racine du prefab `Joueur`)

Le joueur voit son corps en baissant les yeux ; les autres (coop, vue F3) le voient entier.
- Mis en place : « CorpsAnime » (instance de `JoueurModele`, échelle 0,97 : yeux du modèle à la caméra 1,60 m) + `CorpsJoueur`. Copie d'avant : `Sauvegardes/Joueur-avant-corps.prefab`. Retour : supprimer « CorpsAnime » et `CorpsJoueur`.
  (La migration `AjoutCorpsJoueur` est rangée, dans `Sauvegardes/Migrations-rangees/`.)
- **Animation** : vitesse réelle du joueur (dans son repère) → Animator ; saut = quitter le sol à plus de `vitesseSaut` (1,5 m/s).
  Vitesse de lecture = vitesse du joueur / vitesse propre du clip qui joue (`vitesseMarche` 1,53, `seuilCourse` 4 m/s, `vitesseAccroupi` / `vitesseAccroupiCote`), bornée `lectureMin`-`lectureMax` (0,8-2,1 ; le prefab de Benjamin garde 1,8) : au-delà, les pieds glissent plutôt que de pédaler.
- **Tête sous la caméra** : le corps glisse pour que la caméra soit à `cameraDevantTete` (0,10 m) devant l'os de la tête ; en regardant en bas, `avanceRegardBas` × sin(inclinaison) en plus (plus près, on voit l'intérieur du col). Il descend de la `skinWidth` (8 cm), sinon les pieds flottent.
- **Tête invisible pour soi** : tête, chapeau, barbe, lunettes sur le calque « TeteJoueur », retiré du masque de la seule caméra du joueur (calque créé par `AjoutModeleJoueur.AssurerCalqueTete`). Piège : une caméra ne dessine pas l'ombre d'un calque ignoré → au lancement, une copie « (ombre) » de chaque pièce de tête, « ombre seulement », sur le calque d'origine.
- Caché au volant, assis (pas encore de poses) et pendant un mini-jeu.
- **En selle** (2026-12-20, `CorpsJoueurSelle.cs`, assis VALIDÉ) : visible, pose calculée : bassin sur la selle (`Cheval.Dos`), buste penché pour garder la tête derrière la caméra, jambes au large du cheval et de la selle mesurés en montant, main gauche au pommeau, droite sur la cuisse (ou l'objet tenu). Caché le temps de monter et descendre. Journal `Logs/Tests/cavalier.txt`. Agiter la droite et tirer la corde à deux mains : VALIDÉS. À faire : rênes, monter/descendre ; la selle est encore en cubes, sans étriers.
- **Virage sur place** (demande de Benjamin : « si je tourne la souris à gauche, le corps tourne à gauche ») : cap du corps (`lacetCorps`) séparé du regard. À l'arrêt, rien sous `seuilVirage` (50°), seule la tête tourne ; au-delà, `Turn_R` / `Turn_L` (lu à `lectureVirage` 1,2), rotation de racine appliquée par `RacineCorps` (`applyRootMotion`), arrêt sous `finVirage` (8°), garde-fou 4 s. En mouvement, le corps suit le regard (`lissageCorpsEnMarche` 0,1 s). `AlignerCorps()` : face au regard d'un coup (téléportation).
- **Objets tenus** : enfants de `Mains.PointDeTenue` (sous la caméra) ; `CorpsJoueur` amène les poignets sur les points de prise (`PriseEnMain` du prefab de l'objet, une ou deux mains) par IK, et rapproche `PointDeTenue` de l'épaule si la main n'atteint pas (`RapprocherPointDeTenue`). Ce recul s'arrête avant que l'objet sorte de l'image : son centre reste dans les 3/4 de l'image (`PartImageVisible`, selon le champ de vue) et à 0,35 m au moins de la caméra (`DevantCameraMin`) ; 2026-12-04 : en regardant un nid de haut, le panier reculait dans la caméra (puis, avec 0,35 m fixes, sous le bas de l'écran) et disparaissait. Journal de l'objet en main (éditeur) : `Logs/Tests/objet_en_main.txt` (quand il ne se voit plus, pourquoi, et qui l'a bougé en dernier).
- **Journal `Logs/Tests/objet_en_main.txt`, 2026-12-08** (« le panier disparaît quand je veux prendre les œufs ») : quand la main change, la ligne dit où est passé l'ancien objet (case, SORTI DE L'INVENTAIRE, DÉTRUIT) et son dernier mouvement avec qui l'a fait ; une ligne au DÉBUT et à la fin de chaque mini-jeu (place à l'écran, échelle, ce qui le cache) ; nouveaux signalements MAUVAISE TAILLE et CACHÉ DERRIÈRE (pendant un mini-jeu seulement).
- **Main libre (la caresse)** : `MainDroiteSur`, `PaumeVers`, `DoigtsSens`, donnés **à chaque image** : une main s'y pose par IK (`PoserBras`, `OrienterPaume`, `lissageMains`). La droite, ou la gauche si la droite tient un objet à une main ; aucune avec un objet à deux mains.
  Trop loin : le corps s'avance de `avanceMainLibreMax` (0,3 m) au plus. `AtteintMainLibre(point)` : poignet à moins de 6 cm. Utilisé par `Cheval.PoserMainQuiCaresse` (`Elevage.md`).
- **Viser accroupi** (2026-12-28, « la caméra est buggée […] elle va vers trop le bas » ; à voir en jeu) : les yeux montent de 0,90 à 1,07 m (`Joueur.HausseVisee`) ; touché, la vue ne plonge plus en visant, et accroupi le geste « Hit » (fait debout) ne joue plus (`PoingsJoueur`).
- **Défauts connus** : accroupi, pose basse (yeux à 0,90 m) ; si trop bas, monter `hauteurAccroupi` et relever `A_BASSIN` / `A_PENCHE` dans `animations_joueur.py`. Accroupi, le corps dépasse derrière le CharacterController (~0,4 m). Pas de côté : `Strafe_L/R` est un pas chassé à 0,68 m/s mélangé à la course de côté ; il faudrait un pas de côté marché (~1,6 m/s).

## Modèle animé (pack « Modular Man »)

- Dossier `Assets/Ranch/Modeles/Joueur/` : `Joueur.fbx` (une tenue, squelette Unreal 87 os, rig **Humanoid**, tête à 1,55 m, face à +Z, 16 formes du visage), `Joueur_Couleurs.png` (palette 128 px, filtre Point, sans mipmaps), matériau `Genere/Materiaux/JoueurCouleurs` (URP Lit, le FBX arrive en chrome).
- Contrôleur : **`JoueurCorps.controller`** (l'ancien `Joueur.controller` n'est plus utilisé, à supprimer).
- Import / préparation : `Assets/Ranch/Editor/Outils/AjoutModeleJoueur.cs`, menu « Ranch > Outils > Joueur : importer le modèle animé (Modular Man) » (relançable ; lancé seul si le prefab manque ; ne remplace jamais matériau, contrôleur ni prefab existants).
  `PreparerSiBesoin` (à chaque chargement des scripts) complète le contrôleur s'il manque le déplacement (`ReglerDeplacement`, `CompleterAnimations`), le reconstruit dans le même fichier s'il est vide, rebranche `JoueurModele` (`RebrancherPrefab`). Jamais recréé si le fichier existe (`ControleurExistant`), enregistrement par `SaveAssetIfDirty`.
  `CorpsJoueur` vérifie au lancement les paramètres : sinon une erreur claire et le corps immobile.
- Paramètres : `Avant`, `Cote` (m/s), `Accroupi`, `AuSol`, `EnLAir`, `Saute`. États : `Deplacement` (mélange 2D : Idle, marches à leur vitesse propre, courses pures à 4 m/s), `Accroupi` (Crouch_Low, Crouch_Walk ±1,36, Crouch_Strafe ±0,99), `Saut` (Jump dès l'image 15, lu à 0,7), `Chute` (Fall après 0,25 s en l'air).
- Clips (« root|<nom> ») : du pack `Idle`, `Walk_1` (1,53 m/s), `Walk_cargo`, `Run_1` (3,88), `Jump`, `Crouch`, `Crouch_idle`, `Take_*`, `Give_away_*`, `Button_Push_*`, `Fixing`, `Hit`, `Dying_1`, coups ; faits sous Blender : `Walk_Back`, `Strafe_L/R` (0,68), `Fall`, `Turn_L/R` (90° en 0,87 s), `Strafe_Run_L/R`, `Run_Back`, `Crouch_Low` (la v1 « marchait comme un canard »), `Crouch_Walk(_Back)` (1,33), `Crouch_Strafe_L/R` (0,97).
  Tous **sur place** sauf `Turn_L/R` (rotation en mouvement de racine). Boucles : la dernière image = la première, ne pas la retirer. **Ne pas renommer les clips.**
- Refaire / exporter : `D:\Blender\Projects\MyRanch\Personnages\Personnages.blend` ; clips par `Scripts/animations_joueur.py` (l'ancien gardé en « nom_v1 ») ; export `blender -b <copie>.blend --python Scripts/export_unity.py` (retire les « _v1 » et les actions de visage, ne touche pas aux `.meta`). Export seulement sur décision de Benjamin.

## Mains : « qu'est-ce que le joueur tient ? »

Une seule chose à la fois ; chaque objet décide de ce qu'il propose en lisant `Mains`.

| Champ | Contenu |
|---|---|
| `Recipient` | seau ou bonbonne en main ; sinon le seau de départ, où qu'il soit |
| `Brouette` | la brouette poussée |
| `BeteMenee` | le bœuf mené au licol ou au lasso |
| `PouleTenue` | la poule dans les bras |
| `Pancarte` | la pancarte qu'on lit |
| `Vehicule` / `Monture` / `Siege` | véhicule conduit / cheval monté / chaise à bascule |
| `Tuyau` | le tuyau de la citerne |
| `MiniJeuEnCours` | un geste en cours |
| `MenuOuvert` | un menu de PNJ ou flottant (la barre d'inventaire reste visible) |

- `PointDeTenue` : où s'accrochent les objets tenus (voir « Corps »).
- `Occupe` = `MiniJeuEnCours` ou `Recipient.Occupe`. `LibererRecipient`, `LibererBrouette` : phrases de refus.
- Accès : `Joueur`, `Inventaire`, `CameraJoueur`. Erreur au lancement si `seauDeDepart` ou `inventaire` ne sont pas liés.

## Interaction : la boucle de chaque image (ordre de priorité)

1. Calcule `Joueur.DeplacementBloque`.
2. Une seule action possible, [E], sans texte : pancarte en main (la remettre), au volant (descendre), assis (se lever), à cheval (descendre si `PeutDescendre`).
3. [G] sur un cheval sellé visé, mains vides : `Cheval.Desseller` (la selle revient en main), puis rien d'autre.
4. [G] (`toucheLacherSeau`, si `ActionsJoueur.Poser` et pas occupé) : poser la poule, sinon lâcher la bête menée, sinon la brouette, sinon l'`ObjetTenu`, sinon le récipient.
5. Rayon depuis la caméra : un `IInteractif` à moins de `porteeInteraction` (3 m) devient la cible (filtrée par `ActionsJoueur`). Plus de fiche de bête visée ; son état se lit sur la pancarte (l'« État » de la roue est supprimé). Ses actions : `Animal.ActionsColonne` (la colonne de [E]). En selle, jauges du cheval en bas à droite (`InterfaceJeu.AfficherMonture`).
6. Poule dans les bras : seulement [G] la poser (ou [E] dans un véhicule à poules).
7. Geste en cours : rien d'autre.
8. `ObjetAPoser` en main : `PoseObjets.Gerer`, au clic gauche (sauf si on vise un rangement).
9. Tuyau en main : `TuyauCiterne.GererEnMain`, au clic gauche.
10. Sinon : commerce fermé ? → `Decrire` (`peutAgir` entoure le viseur, `InterfaceJeu.Viser` ; son texte n'est pas affiché) → [E] → `Interagir`.
    Cible à plusieurs actions (`IActionsColonne`, toutes les bêtes) : viseur entouré ; [E] ouvre la colonne des actions (`ChoixActions`), molette, [E] fait l'action ; une seule action : [E] la fait tout de suite, sauf un objet à prendre (colonne, 2026-12-16).
    Ce qu'on vise s'utilise avec l'objet tenu (seau, graines, panier, brouette…) : clic gauche, plus [E] (`SUtiliseAvecLObjetTenu`).
- Le chien est supprimé, et le sifflet [U] aussi (2026-12-19, retiré à la demande de Benjamin).
- Retrouve l'`InterfaceJeu` si le lien est perdu ; sans interface, se désactive avec une erreur.

## InventaireJoueur : 6 cases

- Un panier montre ses œufs au centre de sa case, en blanc taille 23 sur une pastille foncée : « œufs/contenance » ; aussi dans les cases des coffres et rangements (`InventaireJoueur.MettreCompteur`, appelé par `MenuStockage`) (ex. 4/12), créé en jeu (2026-12-03).
- Touches 1 à 6 (et pavé). La touche de la case en main la range ; une autre range l'objet en main et sort le sien. `CaseEnMain`, `EnMain`, `Cases`.
- API : `CasesLibres`, `APlace`, `Contient`, `Touche(objet)`, `Possede(type)` (inventaire, rangements, employés, monde), `Choisir(i)`, `Prendre(objet)`, `Ajouter(objet, eclairer)` (case verte 1,5 s), `Remplacer(i, objet)`, `Retirer(objet)`, `Restaurer(objets, enMain)`, `Annoncer(message)`.
- Fabrique `Nouveau(type, niveau)` : seau, bonbonne, brouette → copie de `modeleSeau` / `modeleBonbonne` / `modeleBrouette` ; panier, cigarette, lasso → copie d'un exemplaire de la scène, sinon (éditeur) du prefab ; sac de graines → prefab des réglages ; selle, tuyau, brosse, licol, longe → `NouvelObjetTenu` (copie du modèle des réglages `ReglagesRanch.modelesObjetsTenus`, rempli tout seul depuis `Prefabs/Objets` dans l'éditeur — audit 2026-12-02 : hors éditeur, il n'y avait pas de prefab ; sinon d'un exemplaire libre de la scène) ; le reste → `new ObjetAPoser(type, niveau)`.
- `Image(objet)` : image de l'`ObjetTenu`, sinon sprites du composant ou des réglages.
- Barre visible si `ActionsJoueur.Inventaire`, pas au volant, pas pendant un geste (sauf menu ouvert). Utilisable à cheval (le lasso). **Aucun texte au-dessus de la barre** : l'image suffit.
- Bloqué si les mains tiennent la pancarte, une poule ou le tuyau ; avec une bête menée, pas d'autre objet.
- Débogage : `deboguerCases` + `casesDebogage` (appliqués au lancement et en Play) ; `IgnorerDebogage()` (le tutoriel) ; `Remplir(objet, part)` (statique).
- `RetrouverBarre()` : retrouve l'objet « Inventaire » (Case1…Case6) si les liens sont perdus.

## ChuteJoueur : le joueur renversé

- `ChuteJoueur.Renverser(joueur, vitesse, auSol, auSolMin, auSolMax)` : CharacterController coupé, capsule physique (80 kg) lancée, caméra renversée puis redressée ; il se relève après `auSol` s. `AuSol` : pas de second renversement. Posé tout seul.
- Appelé par `ChuteCheval` (cavalier projeté) et `ChevalCompetences` (éjection). Pas de vie : il tombe, c'est tout.

## IdentiteJoueur, StatutSocial

- `IdentiteJoueur` (un par joueur, posé seul : `IdentiteJoueur.De(mains)`) : nom par défaut « John », appellation « monsieur ». Lu par les dialogues (mot JOUEUR, `Pnj.md`). Choisi par le joueur (décision de Benjamin) : **écran de saisie et sauvegarde à faire**.
- `StatutSocial` (0 à 100, un par joueur, posé seul) : voir `StatutSocial.md`.

## Argent (classe statique)

- `Solde`, `BilanJournee`. `Ajouter`, `Depenser` (faux si pas assez), `Preter` (hors bilan), `Restaurer(montant, bilan)`, `FinirJournee()`.
- Départ (via `ReglagesRanch.Charges`) : `argentDepartBacASable` dans « BacASable », sinon `argentDepart`. Repart de zéro à chaque Play. Affiché en haut par `InterfaceJeu`.

## Vue de débogage [F3] (`VueDebug.cs`)

- Éditeur et builds de développement seulement. Caméra derrière le cheval monté, sinon le cheval le plus proche (< 15 m), sinon le joueur ; souris pour tourner, molette 1,5 à 25 m ; se rapproche si le décor gêne. Créée seule au lancement (`RuntimeInitializeOnLoadMethod`).

## Reste à faire

- Poses au volant, assis (corps caché pour l'instant) ; à cheval : les rênes, monter et descendre.
- Pas de côté marché (~1,6 m/s).
- Écran du nom du joueur et sa sauvegarde.
- Supprimer `Joueur.controller` (inutilisé).
