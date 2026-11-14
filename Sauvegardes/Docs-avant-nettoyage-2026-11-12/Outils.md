# Outils de travail : aller plus vite entre Benjamin, Unity, Blender et Claude

Relu le 2026-10-29 (vérification des équipements, Play rapide, refus du banc sur du vieux code) ; avant : 2026-10-26. Les outils qui ne sont pas du jeu : ils servent à régler, signaler, vérifier et exporter plus vite.
Menu **Ranch > Outils** dans Unity ; scripts dans `Assets/Ranch/Editor/Outils/`, `Tools/` et `Scripts/Systeme/Signalement.cs`.

## 1. Garder les réglages du jeu — RETIRÉ (2026-10-26)

**Retiré à la demande de Benjamin** (« je ne sais pas à quoi ça sert et je ne vois aucune modif » : la fenêtre s'ouvrait en quittant le mode Play
avec des lignes « Poignee › RectTransform.X : 1 → 1 », sans changement). Le script est gardé hors du projet :
`Sauvegardes/Outils-retires/GarderReglages.cs` ; le remettre dans `Assets/Ranch/Editor/Outils/` le rebranche. Sans lui, l'atelier de prise en main
(outil 4) ne propose plus d'écrire les poignées dans le prefab en quittant le mode Play. Ce qu'il faisait :

Unity jette tout ce qu'on change en mode Play. Ici, **ce que Benjamin change à la main pendant le jeu** est relevé : un champ dans
l'inspecteur, un objet déplacé dans la vue Scene, une poignée de l'atelier de prise en main (tout ce qui passe par l'annulation
d'Unity : `Undo.postprocessModifications`). L'état que le jeu change tout seul (vitesse, faim…) n'est pas relevé.

- En quittant le mode Play, la fenêtre « Garder les réglages » s'ouvre : une ligne par champ (`objet › Script.champ : avant → après`), une
  case à cocher, et **où l'écrire** : le prefab de l'objet (par défaut le prefab d'origine, le plus profond : la règle « réglé sur son
  propre prefab », voir le seau sur la tête), un prefab intermédiaire, ou la scène. Par défaut la scène si le champ y était déjà réglé à part.
- Un objet créé pendant le jeu (« Cheval(Clone) ») : écrit dans le prefab du même nom sous `Prefabs/`.
- Un champ dont la valeur n'a pas changé est décoché. Un lien vers un objet du jeu ne se garde pas (il n'existe plus) ; un lien vers un
  asset (matériau, son…) se garde.
- La scène est marquée modifiée, pas enregistrée (Ctrl+S). Ctrl+Z annule. La fenêtre se rouvre par « Ranch > Outils > Réglages changés
  pendant le jeu ».
- Les `ScriptableObject` (`ReglagesRanch`) n'en ont pas besoin : Unity les garde déjà.

## 2. Signaler [F11] (`Scripts/Systeme/Signalement.cs`, éditeur et builds de développement)

Quand quelque chose ne va pas en jouant : **F11** fige le jeu, prend une image (960 px, JPG) **avant** d'afficher la fenêtre, relève
l'état et demande une phrase (Entrée : enregistrer ; Échap : annuler). Dans `Logs/Retours/<date_heure>/` : `retour.txt` et `vue.jpg`
(en build de développement : `persistentDataPath/Retours`).

`retour.txt` : la phrase, la scène, le temps et les images/s ; le joueur (position, cap, vitesse, au sol, caméra et inclinaison,
drapeaux bloqués) ; les mains (objet en main, inventaire, brouette, bête menée, monture…) ; ce que vise la caméra (30 m) ; le cheval
monté ou le plus proche (15 m, vitesse) ; les réglages en JSON des scripts `Ranch` de l'objet en main, du visé et du cheval ; les 40
dernières lignes de la console (piles courtes des erreurs).

- Posé tout seul à chaque partie (`RuntimeInitializeOnLoadMethod`), comme la vue F3. Le jeu est figé par `JoueurFigePourMenu`.
- **Pour Claude** : quand Benjamin dit qu'il a signalé, lire le dernier dossier de `Logs/Retours/` (exception à « ne pas lire Logs »).
- Ces dossiers sont à Benjamin : `nettoyer-captures.ps1` n'y touche pas.
- Banc : scénario `OutilSignalement`.

## 3. Vérifier le projet (`Editor/Outils/VerificateurProjet.cs`)

« Ranch > Outils > Vérifier le projet » (prefabs de `Prefabs/`, ScriptableObjects, scènes de `Assets/Ranch` ouvertes à côté en lecture
puis refermées sans rien enregistrer) ; « Vérifier la scène ouverte » (rapide). **Lancé aussi avant chaque essai du banc** dans
l'éditeur (`EssaisDansEditeur.Lancer`). Ne modifie rien. Rapport : la fenêtre (bouton « Voir ») et `Logs/Verification/rapport.txt`.

Ce qu'il cherche :
- script manquant ;
- lien cassé (vise un objet ou un asset disparu) ;
- **surcharge de prefab orpheline** : un réglage de l'instance qui vise un objet du prefab qui n'existe plus (prefab recréé…), ignoré
  en silence par Unity — la famille du seau sur la tête ; une ligne par instance ;
- lien `[Obligatoire]` vide (attribut `Scripts/Commun/Obligatoire.cs`, à mettre sur un `[SerializeField]` dont le script ne peut pas
  se passer ; posé sur les liens de `Mains`) ;
- plus d'un `Joueur` dans une scène ;
- **enum renuméroté** : `Editor/Outils/EnumsReference.txt` garde le numéro de chaque valeur des enums `Ranch` ; une nouvelle valeur est
  apprise, un numéro changé est une erreur (tout ce qui était réglé ou sauvé change) jusqu'à « Accepter les enums actuels ».

- **équipement du cheval** (2026-10-29, après le licol vide) : chaque prefab de `Prefabs/Chevaux/Equipements` doit avoir des maillages
  **animés** (SkinnedMeshRenderer avec des os ; sinon il ne suit pas les os du cheval, et l'erreur dit si son FBX est importé en Rig « None ») et
  lisibles (Read/Write, en « attention »). Avant chaque essai : seulement ce dossier (rapide) ; « Vérifier le projet » ajoute tous les prefabs :
  un `Licol` sans pièce animée, et la peau « Corps » d'un cheval non lisible (les mini-jeux du mousqueton ne verraient pas la tête).

Pas encore : savoir quelles migrations sont passées dans quelle scène (elles n'en gardent pas la trace).

Trouvé le 2026-10-26 dans `BacASable` : `Mangeoire.RemplissageMangeoire.sonArrachement` (lien cassé) et 4 réglages `emmelement` de
`ChevalADebourrer` orphelins (non corrigés : à voir avec Benjamin).

## 4. Atelier de prise en main (`Editor/Outils/AtelierPriseEnMain.cs`)

L'inspecteur de `PriseEnMain` (voir `Objets.md`) : des poignées dans la vue Scene — **vert** poignet droit, **jaune** direction des
doigts (si « orienter doigts »), **cyan** poignet gauche (objet à deux mains) ; « Pivot local » d'Unity tourne les poignées avec l'objet.

- Le mieux : en jeu, l'objet en main, vue Scene à côté de la vue Game, sélectionner l'objet tenu : la main suit la poignée en direct
  (cinématique inverse de `CorpsJoueur`), l'écart poignet–prise s'affiche en cm (trait rouge dans la vue Scene). L'outil 1, qui proposait
  d'écrire les points dans le prefab en quittant le mode Play, est retiré : noter les valeurs et les reporter hors du jeu.
- Bouton **« Essai au banc »** : lance le scénario ciblé de l'objet (`Joueur` + nom de son script : `JoueurLasso`, `JoueurSeau`…), sinon
  `JoueurObjets` ; un objet sans scénario ciblé le dit (à demander à Claude).

## 5. Pièces du cheval : Blender → Unity

- **Blender** : `Tools/Blender/export_pieces_cheval.py`. Chaque variante est un objet `Piece_<Type>_<Nom>` (ex. `Piece_Criniere_Tressee`)
  pondéré sur `Cheval_RigPack`. Sur une COPIE du .blend :
  `blender -b QuarterHorse1_pretexport.blend --python Tools/Blender/export_pieces_cheval.py [-- Piece_A Piece_B]`.
  Pose de repos (regard et action retirés), un FBX par pièce (maillage + squelette, sans animation : les clips restent dans
  `Cheval.fbx`), mêmes réglages FBX que `export_unity.py` ; copié dans `Assets/Ranch/Modeles/Cheval/Pieces/<Type>_<Nom>.fbx` sans .meta.
  Affiche les triangles et les défauts (pas d'Armature, pas de couche `Col`, groupe de sommets sans os).
- **Unity** : `Editor/Outils/ImportPiecesCheval.cs` (AssetPostprocessor du dossier `Pieces/`) : au premier import seulement, pas
  d'animation ni d'avatar, normales importées, os en Transform ; les matériaux deviennent `ChevalPelage` ou `ChevalCrins` (« crin »,
  « criniere », « queue » dans le nom) sauf remplacement posé à la main ; contrôle (erreur console) : os absents du squelette de
  `Cheval.fbx`, pas de couleurs de sommets, pas de maillage pondéré. « Ranch > Outils > Contrôler les pièces du cheval » relance le contrôle.
- **Rien n'est branché dans le jeu** (assemblage, menu, prix : à décider avec Benjamin).

## 6. Fiches à relire (`Tools/Docs/fiches-a-relire.ps1`)

Pour chaque fiche de `INDEX.md`, compare sa date « Relu le » à la dernière modification des scripts de ses dossiers et liste celles en
retard. Le 2026-10-26 : 19 fiches sur 26.

## 7. Ranger les migrations jouées (`Editor/Outils/RangementMigrations.cs`, 2026-10-27)

« Ranch > Outils > Ranger les migrations jouées » : une fenêtre liste chaque fichier de `Editor/Migrations` avec ses entrées de menu.
On coche celles déjà jouées partout, « Ranger » les sort du projet : fichier et .meta dans `Sauvegardes/Migrations-rangees/` (hors de
Assets : plus compilées, plus dans le menu), rien n'est détruit ; « Remettre » les ramène. Une migration dont un nom (type, méthode, même
privée dans une classe partagée comme `ConstructeurScene`) sert ailleurs est grisée. Ce repérage par le texte n'est pas sûr : le premier
rangement (94 fichiers) a cassé la compilation (`GeometrieTonTerrain`, `LierModelesPoulailler`, `Etape`, `PoserTonTerrainEtLaSuite`
servaient ailleurs) et tout a été remis. Depuis, `GardeCompilation` laisse Unity recompiler après un rangement : en cas d'erreur, les
migrations rangées qui déclarent un nom cité par une erreur reviennent seules (toutes si aucun nom n'est reconnu), jusqu'à ce que ça compile.
Demandé par Benjamin : le menu Migrations était trop long.

## 8. Play rapide (`Editor/Outils/PlayRapide.cs`, 2026-10-29, accord de Benjamin)

« Ranch > Outils > Play rapide (sans rechargement des scripts) » (coché : actif ; activé une fois tout seul, ensuite c'est le menu) : Unity entre en
Play **sans recharger les scripts** (Enter Play Mode Options, Disable Domain Reload ; la scène est toujours rechargée). Un essai du banc
(`LongeBox`) passe de 24 s à 10 s.
- Sans rechargement, les variables `static` des scripts garderaient leur valeur d'un Play à l'autre (argent, pause, tutoriel, listes de bêtes).
  `PlayRapide` relève la valeur de départ de chaque champ static des types `Ranch` juste après le chargement des scripts et la remet à chaque entrée
  en Play et à chaque retour dans l'éditeur ; les collections en lecture seule sont vidées. Exception : ce qui vise un **asset du projet**
  (`ReglagesRanch.Charges`, posé par l'`OnEnable` de l'asset, qu'un Play sans rechargement ne rappelle pas : sans elle, « pas de ReglagesRanch
  chargé, l'argent de départ est à 0 ») est gardé.
- Les abonnements faits au début du Play (`Signalement`, `PoseAutomatique`…) se désabonnent avant de se réabonner : pas de doublon.
- **Pour un nouveau script** : une valeur static qui doit repartir à zéro est prise en charge seule ; une valeur qui doit SURVIVRE à un Play doit
  venir d'un asset, d'un fichier ou d'`EditorPrefs`, comme avec le rechargement. En cas de comportement bizarre au deuxième Play : couper le menu
  pour voir si c'est lui.
- Vérifié : `LongeBox`, `LicolCheval`, `LongeCheval` passent (seule l'erreur connue `CoucheTerrain` reste). `LongeCheval` : le cheval a fait
  7,1 m (7,4 avant) pour 8,8 m : écart non expliqué (pas prouvé dû au Play rapide), la tolérance de l'essai suit maintenant la géométrie de départ.

## 9. Le banc refuse un essai sur du vieux code (2026-10-29)

Si les scripts ne compilent pas, Unity garde l'ancien code et l'essai mentirait (deux fois le 2026-10-29). `EssaisDansEditeur` refuse alors la
demande (`EditorUtility.scriptCompilationFailed`) et écrit les erreurs (relevées par `CompilationPipeline`) dans `etat_editeur.txt` ;
`lancer-dans-editeur.ps1` les affiche et sort avec le code 2. Il refuse aussi de lire un rapport plus vieux que la demande (« l'essai n'a pas
tourné »). Essayé avec un fichier volontairement faux : refusé, erreur `CS1519` affichée.

## 10. Herbe peinte sauvegardée toute seule (`Editor/Outils/SauvegardeHerbePeinte.cs`, 2026-11-10)

Benjamin avait peint de l'herbe et l'a perdue (cause non retrouvée : ni les commandes du jour, ni la saison, qui ne change que la
couleur ; aucune copie n'existait). Hors Play, quand le terrain de la carte (« Relief ») change et que le pinceau est posé depuis 4 s :
le terrain est **enregistré sur le disque** (`Relief.asset`) et **une copie de toute l'herbe** est écrite dans
`Sauvegardes/Herbe-peinte/herbe_<date>.bin.gz` (compressée, les 8 dernières gardées). Première copie dès l'ouverture de la carte s'il
n'y en a aucune. « Ranch > Carte > Sauvegarder l'herbe maintenant » ; « Ranch > Carte > Remettre l'herbe peinte (choisir une copie)… »
(une copie de l'herbe actuelle `avant-remise_…` d'abord, Ctrl+Z marche). Une copie qui ne correspond plus au terrain (taille, nombre
de sortes d'herbe) est refusée.

## 11. Gomme à arbres (`Editor/Outils/GommeArbres.cs`, 2026-11-12)

Les sapins sont des arbres du terrain depuis le 2026-11-10 (`SapinsEnArbresTerrain`) : on ne peut pas les sélectionner, et la gomme du
terrain ne marchait pas chez Benjamin. **Ranch > Carte > Gomme à arbres** : une petite fenêtre (taille du cercle, compteur, « Terminer ») ;
tant qu'elle est ouverte, un cercle rouge suit la souris dans la vue Scene ; clic ou glisser retire tout ce qui est dedans : arbres du
terrain (tous les terrains), leurs capsules (« Arbres du terrain (collisions) »), sapins restés en objets. Ctrl+Z par coup de gomme ;
copie des données de chaque terrain touché dans `Sauvegardes/GommeArbres_<date>/` avant le premier coup ; en fermant, les feuilles
mortes sont recalculées (`CarteFeuillesAutomne`). Alt + clic tourne la vue. **Ne prenait pas les arbres du désert chez Benjamin**
(cause inconnue) → **Ranch > Carte > Retirer tous les arbres du désert** (`Migrations/ArbresHorsDuDesert.cs`) : dans la zone du désert des
Reed (sinon sable + roche rouge), retire arbres du terrain, détails du terrain en sapin, objets à matériau `Ranch/Sapin` ou nommés Sapin…
(leur prefab s'il ne contient que du sapin, sinon le seul sapin, jamais un décor entier), capsules ; copie scène + terrains dans
`Sauvegardes/ArbresDesert_<date>/`, Ctrl+Z, feuilles recalculées ; la console compte chaque sorte (pour savoir ce qu'étaient ces arbres).

## 12. Gizmo au centre (`Editor/Outils/CentrerGizmo.cs`, 2026-11-12)

**Ranch > Carte > Gizmo au centre (sélection, sinon la casse auto)** : le pivot de l'objet sélectionné va au centre de ce qu'il dessine,
posé sur le sol ; ses enfants gardent leur place (rien ne bouge à l'écran) ; Ctrl+Z. Pour les groupes du générateur dont la racine est
restée à l'origine de la scène (la casse auto).

## Pas encore fait

- **Objets décrits par des fiches de données** (un `ScriptableObject` par objet : type, nom, prix, tenu ou posé, prise, image) pour ne
  plus toucher 8 fichiers par objet (recette « objet d'inventaire » de `INDEX.md`) : un remaniement de l'inventaire et de la sauvegarde,
  plan à valider avec Benjamin avant de commencer.

## Débogage de l'élevage (2026-10-30)

« Ranch > Débogage > Élevage (tester une compétence) » (`Editor/Outils/DebogageElevage.cs`), demandé par Benjamin pour tester plus vite : une fenêtre qui sert **en Play**. Le cheval : celui sélectionné dans la scène, sinon le plus proche du rond (pas sauvage). **Acquis** (2026-10-30, Benjamin : « je coche ce qu'il a acquis ») : une case par compétence d'élevage (Mener, Obéissance, Saut) ; cochée = acquise (100 %), décochée = 0 (`EducationCheval.PoserNiveau`) ; un niveau entre les deux s'affiche à côté du nom ; le titre dit si le cheval est élevé. « **Tester Mener** » / « **Tester Obéissance** » : le cheval au milieu du rond, le joueur à côté de sa tête, la selle retirée, le licol mis (pièce du prefab `Objets/Licol`), une longe clipsée et mise en main (ou celle qui traîne reprise), son attente annulée, puis la séance lancée (`SeanceMener` / `SeanceSelle.Lancer`). Pendant une séance : son état et « Arrêter la séance ». « Annuler les temps d'attente ». Rien n'est sauvegardé. Compilé, pas essayé au banc.

Section « Compétition » (2026-11-04) : case « Arrêt glissé acquis » (100 %, décochée : 0) et curseur du niveau, pour voir la glisse en cours d'apprentissage. Le cheval monté est choisi d'office.
