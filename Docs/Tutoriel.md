# Tutoriel : John chez son père Stanley, puis la suite dans la carte principale

Relu le 2026-12-21 (mission de la couvaison : « Faire éclore un œuf », sans touche ; l'ancienne valeur de la scène est remplacée au vol par `EtapeAvecStanley`) ; 2026-11-17 (audit : Stanley assis remis à zéro à chaque scène, [F9] mangeoire sans sac, départ de Walt avant la sauvegarde ;
puis journal de la zone derrière `journalDebug`) ; avant : 2026-11-12.

- Scripts du jeu : `Assets/Ranch/Scripts/Tutoriel/`. Histoire : mémoire « Histoire et tutoriel ».
- Scène du tutoriel de la ferme : `Assets/Ranch/Scenes/Tutoriel.unity` (copie de la carte principale + racine « Tutoriel »).
  Générateurs : `Editor/ConstructeurTutorielCarte.cs` (menu « Ranch > Construire le tutoriel »), `ConstructeurTutorielHill.cs`,
  `ConstructeurChezStanley.cs`.
- Suite du tutoriel (dans `CartePrincipale.unity`) : code éditeur dans **`Assets/Ranch/Editor/Tutoriel/`** (`AjoutDepartApresTutoriel`,
  `AjoutPetitTerrain`, `AjoutSuiteTutoriel`, `AjoutMagasinsSuite`, `AjoutMaisonTerrain`), posée par « Ranch > Mettre à jour la carte
  ouverte » et par « Construire la carte principale » (voir plus bas).

Trois choses dans ce système :
1. **Le tutoriel de Stanley** (`MomentTutoriel` et ses étapes) dans Tutoriel.unity.
2. **La suite** (le terrain et les poules), objet `TutorielSuite` dans la carte principale.
3. **L'ancien tutoriel de Walt** (`Tutoriel`, `EtapesTutoriel.cs`, `InterfaceTutoriel`) : plus posé par aucun générateur
   (`ConstruireInterfaceTutoriel` dans `ConstructeurTutoriel.cs` n'est appelée nulle part). Pour mémoire en fin de fiche.

## Le tutoriel de Stanley : déroulé

**L'ORDRE DU TUTORIEL (2026-11-17, Benjamin, version en cours)** (`PoserTutorielChezStanley`) : déposé devant chez Stanley →
conversation (`CinematiqueArrivee`) → **en ville avec Stanley** (`EtapeEnVille` = `EtapeMarche` en mode `achats` : 110 € et
inventaire vidé au départ, John conduit, Stanley assis à côté, finie quand ils sont descendus devant le magasin du PREMIER achat (le seau, la quincaillerie) ; posée par `PoserEnVille`,
sans marchand à part ni vente ; Stanley reste dans le pick-up) → **les achats** (`EtapeAchatSeau`, `Panier`, `Sac`, `Poule` en `partie`
Acheter : la poule dans les bras, puis dans la benne) → **retour DEVANT TON TERRAIN** (`EtapeRetour`, posé par `RetourVersTonTerrain` :
point devant le portail, sans porche, mission « Aller à ton terrain » ; le rappel « remettre la poule dans la benne » seulement avant le
départ) → **Stanley donne les clés de Ton
terrain** (`EtapeTerrain` : `argentRecu` 0, `viderInventaire` décoché) → **le PC** → **les poules** (eau, mangeoire, œufs, couvaison, le
reste) → **les Hill** → la carte principale. Retirés : la vente des œufs, le message de fin. La boutique ne demande plus le terrain
(`MenuBoutiqueTutoriel.TerrainAchete` toujours vrai). À réécrire par Benjamin : les répliques (prototype).

**TOUT LE TUTORIEL DANS SA SCÈNE (2026-11-17, décidé avec Benjamin)** : l'arrivée chez Stanley
→ les étapes de Ton terrain (`TutorielSuite`, copiées de la carte principale et activées dans la copie ; la 1re, `EtapeTerrain`, reliée à
l'arrivée ; `EtapeFinSuite` retirée) : Stanley donne le terrain (son dialogue), PC, achats, poules, œufs, couvaison, vente → les Hill
**à la fin** (conversation sous le porche, enlèvement, visite, titre) → `Sauvegarde.TransmettreA("CartePrincipale")` écrit la partie
du tutoriel comme sauvegarde de la carte principale (même carte, mêmes noms) et la fait relire à son ouverture ; John y commence devant
son terrain (`ArriveeApresTutoriel`, seulement à l'arrivée depuis le tutoriel). **Dans la carte principale, plus aucune étape de
tutoriel** : le groupe `TutorielSuite` s'y coupe tout seul (`EtapeAvecStanley.Awake`). Bouton « TOUT LANCER : la suite » = le tutoriel
repris à `EtapeTerrain` (`SauvegardeTutoriel.PrefixeMoment`). Ensuite : la boucle de jeu et la dette, à décider avec Benjamin.

**RACCOURCI le 2026-11-17** (première version, remplacée) (Benjamin : « le tutoriel fait la même chose deux fois ; les poules, à manger et tout, ça se fait chez le
joueur, sur son nouveau terrain ») : chez Stanley il ne reste que **1 (l'arrivée) → 8 (les Hill) → 9 (la visite)**
(`PoserTutorielChezStanley` : le pick-up de Stanley garé dans sa cour, `PoserEtapesHill(tutoriel, arrivee, arrivee)`). Les étapes 2 à 7
(coffre, mangeoire, eau, œufs, marché, retour) ne sont plus posées (`PoserEtapesPoulailler`, gardé mais plus appelé) : l'apprentissage
des poules se fait une seule fois, dans la carte principale, sur Ton terrain (la suite, plus bas). « Construire le tutoriel » pour
l'appliquer. Les sauvegardes du tutoriel retrouvent leur moment par son nom (les places ont changé).

Chaque moment commence quand le précédent est fini (`precedent.Terminee`). [F9] passe le moment en cours (résultat réglé d'office).
La boussole montre où aller et la mission.

| # | Classe (sous « Tutoriel ») | Ce qui se passe | Réussi quand |
|---|---|---|---|
| 1 | `CinematiqueArrivee` | Trajet en voiture (on regarde), John descend ; Stanley, sur sa chaise à bascule, l'appelle au portail, bise, conversation ; (2026-11-17) Stanley se lève et l'arrivée est finie : plus de « Suivre Stanley au poulailler » (`allerAuPoulailler`, décoché) | la conversation est finie |
| 2 | `EtapeCoffre` | Prendre panier, seau, sac de graines dans le coffre du poulailler ([E] sur le coffre et l'inventaire se débloquent) | objets dans l'inventaire |
| 3 | `EtapeMangeoire` | Remplir la mangeoire (mangeoires vidées au départ) | ≥ `grainesVoulues` (0,5 kg) |
| 4 | `EtapeEauPoules` | Seau à la source, puis dans l'abreuvoir (abreuvoirs vidés au départ) | ≥ 30 % (au plus 70 % d'un seau) |
| 5 | `EtapeOeufs` | Ramasser les œufs | `oeufsAuPanier` (6) |
| 6 | `EtapeMarche` (`EtapeEnCamionnette`) | Camionnette avec Stanley (passager), chez Reed (zone limitée à la route), vendre les œufs | panier vide |
| 7 | `EtapeRetour` (`EtapeEnCamionnette`) | Rentrer, descendre, rejoindre Stanley sous le porche | John près de Stanley |
| 8 | `EtapeHillALaFerme` | **La voiture des Hill = une copie du pick-up de Stanley conduite par `PiloteVehicule`** (la conduite des PNJ, 2026-11-16, Benjamin : « reprends le système où les PNJ conduisent » ; `PreparerPickUp`, `PlaceA`, `RoulerEnPickUp` ; John côté passager en miroir du conducteur ; bloqué > `dureeMaxArrivee` : posé à l'arrêt ; sans pick-up : l'ancien modèle en blocs et `TrajetVoiture`). Conversation ; la voiture des Hill arrive (2026-11-16, Benjamin : « pas de silence, hop, les Hill arrivent ; elle s'arrête juste devant, pas de demi-tour ») : la conversation finie, elle APPARAÎT lancée à `distanceAnnonce` (25 m) de son arrêt et roule EN LIGNE DROITE (axe place de Hill → bout du chemin du plan, devant la barrière) jusqu'à `arretDevantLePorche` (7 m) de la place de Hill ; Stanley l'annonce aussitôt ; `cheminArrivee` ne sert plus qu'à la direction ; bloquée plus de `dureeMaxArrivee` 30 s, posée à son arrêt ; journal `Logs/Tests/tutoriel_hill.txt` ; au départ elle repasse par son point d'apparition puis suit le **réseau routier** (`ItineraireReseau` : `ReseauRoutier.Itineraire`, voie de droite, virages arrondis, comme les PNJ conducteurs) jusqu'à la route la plus proche de l'entrée du domaine, puis les 3 derniers points de `cheminDomaine` (devant l'arche, arche, arrêt) ; avant : les points du plan d'avant la refonte (« il conduit n'importe comment ») ; trajet suivi dans le journal. **[F9] dans cette étape** (2026-11-16) : avant le trajet, il saute la conversation, l'arrivée et la dispute et met John dans la voiture (le trajet se joue) ; pendant le trajet, il le dépose au domaine (`PasserParF9`, surchargeable par toute étape ; le chargement d'une sauvegarde passe toujours l'étape entière). **Point de debug** : à chaque montée dans la voiture, `SauvegardeTutoriel.PointDeDebug` écrit « Départ avec les Hill (debug) » (liste [F10]) ; le bouton « TOUT LANCER : le tutoriel au départ avec les Hill » le recharge (sans fichier : début du moment avec la reprise) ; `Sauve.reprise` + `SauvegardeTutoriel.Reprendre(clé)` : le moment saute à ce point) ; enveloppe ; John se rebelle, gardes ; Hill emmène John | John déposé chez les Hill |
| 9 | `EtapeVisiteHill` | Visite du domaine (arrêts), gardes ; le mot `motDeLaBagarre` dans une réplique de John déclenche la bagarre ; écran noir, titre « DON'T TOUCH MY RANCH » | après `attenteTitre` (4 s), `sceneSuivante` (CartePrincipale) s'ouvre (`LoadSceneInPlayMode` dans l'éditeur) ; vide : le titre reste |

## Les briques

### MomentTutoriel (base de tous les moments)
- Acteurs : `joueur`, `mains`, `ui` (`InterfaceCinematique`), `stanley` (Transform), `vitesseStanley`. `Terminee`, événement `Finie`, `Finir()`.
- `Dire(repliques, ecoute, interruptions, stopSi)` : chaque réplique reste `lecture` + longueur × 0,02 s ; si John part (`ecoute` faux),
  Stanley dit une `interruption`, attend, redit la réplique. `PendantReplique(replique)` : un geste sur une réplique.
- `AttendreEnRappelant(condition, rappels, but, direction)` : rappel si John va ailleurs (`dureeAilleurs`), s'éloigne (`reculRappel`)
  ou traîne (`delaiRappel`) ; au plus un toutes les 4 s ; aucun s'il est occupé ou déjà au but (`AuBut`).
- Déplacements : `Aller(cible)`, `Marcher(qui, cible, vitesse)` (statique, à plat, sur le sol via `TrajetVoiture.HauteurSol`),
  `Ensemble(...)`, `Regarder`, `RegarderJohn`.
- Scènes imposées : `FigerJoueur()`, `LibererJoueur(position, rotation, hauteurYeux)`, `RegarderDepuisSiege(siege, …)`.
- `Replique` : `qui` + `texte` (sérialisable, modifiable dans l'inspecteur).
- Sauvegardes : `Precedent`, `EnCours`, `PasserMaintenant()` (= [F9]).

### Les missions = les OBJECTIFS (2026-11-17, Benjamin : « les missions avec le système de mission actuel, niveau UI »)
- Chaque étape (`EtapeAvecStanley.MontrerObjectif`) et la cinématique d'arrivée montrent leur mission en **objectif** (`Objectifs`, à
  gauche avec sa case, clé `tutoriel:<id>`), cochée en vert à la fin du moment (`MomentTutoriel.Finir`) ; la boussole ne montre plus que
  la flèche (plus de texte dessous). Les touches (« [E] », « [G] ») sont retirées (`SansTouches`) : un objectif ne dit pas quelle touche.
  Pendant le chargement d'une sauvegarde, rien ne s'affiche (les étapes passées d'office : objectif retiré, pas coché).

### EtapeAvecStanley (base des étapes 2 à 9 et de la suite)
- Liens perdus (`joueur`, `mains`, `ui`) : retrouvés au lancement (`MomentTutoriel.RetrouverActeurs`, avertissement dans la console ;
  2026-11-17 : l'étape du terrain de la carte principale les avait perdus et plantait avant de donner les 110 €).
- Champs : `precedent`, `distanceBut`, `mission` (vide = celle de l'étape), répliques `explication`, `rappels`, `fin` (défauts dans
  `Reset()`), `touchePasser` (F9), `seulementApresLeTutoriel`.
- À écrire : `Preparer()`, `Debloquer()`, `Reussie()`, `But`, `Mission`, `Passer()` ; optionnels `BoussoleVisible`, `PeutPasser`,
  `Deroulement()` (défaut : explication → attente avec rappels → fin). `DansLInventaire<T>()`.
- Marche **sans Stanley** (`stanley` vide) : c'est ce qui permet de réutiliser eau, mangeoire et œufs dans la suite.
- `Debloquer()` ne passe qu'une fois par étape (`DebloquerUneFois`) : [F9] ou un chargement ne redonnent pas les 110 € ni ne revident l'inventaire.
- Sans poulailler lié, `But` renvoie la position de John (pas de plantage) ; `EtapeMangeoire.Reussie` est faux. [F9] sur la mangeoire :
  versée depuis le sac en main, le reste (ou tout, sans sac) d'office avec les graines d'un sac de la scène (2026-11-17).

### EtapeEnCamionnette (base de EtapeMarche, EtapeRetour)
Le véhicule (`camionnette`, type `Vehicule`) : depuis le 2026-11-16 le **pick-up 4x4** (portières, roues sur la route, caméra dans
la cabine), posé par « Construire le tutoriel » sous le nom « CamionnetteStanley » (ancienne camionnette si le prefab manque) ; le
pick-up de John (« Pick-up du joueur », copié de la carte) est caché dans le tutoriel.
Stanley monte côté passager : il ouvre la portière passager (pièce ouvrante à droite), **s'assoit** (`PoseAssisePnj`, repère
« AssisePassager » = le volant en miroir + `bassinDepuisVolant`, accroché à la carrosserie), elle se referme ; il se lève et ressort par
elle. Stanley actuel = capsule (`PnjStanley`, sans squelette) : posé debout enfoncé de `bassinDebout` (0,9 m) sous le siège, la tête
à hauteur d'un passager. Sans volant (ancienne camionnette) : caché comme avant (la console le dit) ; la camionnette est `Immobilise` tant qu'il n'est pas monté (au plus tard après `attenteMax`
ou s'il est coincé). Arrivés (`Arrives`), il descend avec John. `GarerEtDescendre(place)` pour [F9].
« Stanley assis / à bord » est commun aux étapes en pick-up (statique) : remis à zéro à chaque Play et à chaque scène chargée (fin du
tutoriel, [F10] > Charger ; 2026-11-17).

### ActionsJoueur (statique)
`Interagir` ([E]), `Inventaire` (1–6), `Poser` ([G]). `ToutBloquer()`, `Permettre(objet)` (débloque [E] pour un objet précis),
`ToutPermettre()`. Remis à « tout permis » à chaque Play. Lu par `Interaction` (`PeutUtiliser`) et `InventaireJoueur`.

### ZoneTutoriel
Tronçons (A → B, demi-largeur) où John devrait aller. **Plus rien ne bloque** (2026-11-16, Benjamin : « enlève la mécanique qui
bloque ») : hors de la zone, Stanley dit seulement de revenir (`rappelsEcart`, toutes les `delaiRemarque` s au plus) ; vaut aussi pour le
domaine des Hill. Avec les routes : TOUTES les routes du réseau (au retour, il prenait une autre rue que le plus court chemin) ; `SuivreLesRoutes` (mis par EtapeMarche et EtapeRetour en activant la zone, 2026-11-16 ; la case de la scène était remise à « non »
par la reconstruction, qui recopie les anciens réglages) : en plus,
le plus court chemin du **réseau routier** (`ReseauRoutier`, les vraies routes) du début du 1er tronçon à la fin du dernier, sur la
demi-chaussée + `margeRoute` (8 m) — les points du plan d'avant la refonte des routes ne collaient plus. Journal :
`Logs/Tests/tutoriel_zone.txt` (chemin trouvé, chaque sortie : où, de combien ; seulement si `journalDebug` est coché sur `ZoneTutoriel`, coupé par défaut depuis le 2026-11-17). Sorti (à pied ou en camionnette), il est ramené et Stanley fait une `remarque`.
Chaque étape l'active et la désactive. `[DefaultExecutionOrder(-50)]`.

### TrajetVoiture (statique)
Voiture scriptée le long de points (`PlacerAuDepart`, `Conduire(voiture, chemin, sArreter, vitesse, virage, freinage, lancee)`).
`HauteurSol` : relief du terrain, puis rayon vers le bas depuis juste au-dessus (vrai sol là où le terrain est troué ou plus haut,
comme chez les Hill ; capsules ignorées ; n'alloue pas). `AuSol(point, défaut)`.

### MarqueurObjectif
Losange jaune au-dessus d'une cible (ancien tutoriel).

## Reconstruire le tutoriel sans perdre les réglages

« Ranch > Construire le tutoriel » recopie CartePrincipale.unity en Tutoriel.unity et pose tout sous « Tutoriel ».
- **Avant**, il relève dans l'ancien Tutoriel.unity tout ce qui est sous « Tutoriel » (valeurs JSON de chaque script, place de chaque
  objet, par chemin) et le remet ensuite. Gardé : répliques, distances, vitesses, points déplacés sous « Tutoriel ». **Perdu** : ce qui
  a été changé ailleurs dans Tutoriel.unity (le faire dans CartePrincipale.unity).
- Tous les points (chemins des voitures, places, arrêts de visite) sont des objets à déplacer dans la vue Scene.
- Si la ferme de Stanley a bougé (`FermeStanleyCarte` comparé à « MaisonStanley ») : points à moins de 30 m de l'ancienne maison
  décalés d'autant, entre 30 et 80 m recalculés, les autres tels quels. Chemins près de la ferme : `ArriveeFermeCarte`,
  `DemiTourFermeCarte` (ConstructeurCartePrincipale) ; zone en camionnette : `RouteStanleyCarte`. Les changer là change la carte, le
  tutoriel et la venue des Hill ensemble.

## Sauvegardes du tutoriel (débogage)

`SauvegardeTutoriel` se pose seul (abonné à `SceneManager.sceneLoaded`) dans la scène qui a la cinématique d'arrivée.
- Une sauvegarde = le moment en cours (premier non `Terminee` dans la chaîne des `Precedent`), argent, jour, heure ; un JSON dans
  `Application.persistentDataPath/tutoriel/`.
- **[F10]** : menu (pause, curseur libre) : Sauvegarder (nom, vide = nom du moment), Charger (liste, Charger/Supprimer), Reprendre.
- Charger : scène rechargée, moments d'avant passés par `PasserMaintenant()` sous écran noir, le moment sauvegardé recommence depuis
  son début. Le générique n'est jamais passé.
- Pas gardés : position exacte de John, ce qu'il tient, l'avancée dans un moment, contenu des mangeoires et paniers.

## Après le tutoriel : arrivée dans la carte principale

- **Essayer** (Outils et debug › Tester, `Editor/Tutoriel/LancerTutoriel.cs`) : « TOUT LANCER : le tutoriel depuis le début » (ouvre
  Tutoriel.unity, Play) et « TOUT LANCER : la suite (arrivée sur Ton terrain) » (ouvre la carte principale, Play, partie neuve).
- **Stanley n'a pas de PC** et sa ferme n'est pas une propriété du joueur (2026-11-17, Benjamin) : outil « Carte › Ferme de Stanley :
  retirer son PC et sa propriété (carte ouverte) » (PC sorti du prefab MaisonStanley, copie dans `Sauvegardes/` ; ZoneRanch de la ferme
  supprimée ; « Zone de ton terrain » en double nettoyées, reste celle du PC de Ton terrain) ; le générateur ne les pose plus. Le terrain
  du joueur = « Ton terrain » (en (3, 97), au bord de la route, ~90 m au sud de la ferme), confirmé par Benjamin.
- La carte ouverte à la fin du tutoriel est une **partie neuve** : la sauvegarde automatique n'est pas relue (`Sauvegarde.PartieNeuve`).

- À la fin du titre, `EtapeVisiteHill` ouvre `CartePrincipale.unity` et lève `ArriveeApresTutoriel.SuiteActive`.
- `ArriveeApresTutoriel` (se pose seul) place John au repère **`DepartChezStanley`** (devant Stanley, dans sa cour, 2026-11-17), sinon
  à **`DepartApresTutoriel`** : devant « Ton terrain », côté route, tourné vers lui. Outil « Carte › Ferme de Stanley : clôture, portail
  et arrivée de John (carte ouverte) » (`ConstructeurChezStanley.cs`) : remet la clôture blanche et son portail (`ClotureFerme`, disparue
  des deux scènes) calés sur `MaisonStanley`, désactive les piquets de la ZoneRanch de la ferme (règle de Benjamin, 2026-11-17 : les
  piquets disent qu'un terrain est à vendre ; terrain clôturé = plus de piquets ; le générateur la pose déjà sans), pose `DepartChezStanley`, relie Stanley à `EtapeTerrain` ; ne refait rien d'existant ; le
  tutoriel (copie de la carte) les reçoit par « Construire le tutoriel » (et l'étape des Hill retrouve sa barrière). Sans repère : avertissement, départ habituel. Repère posé par `AjouterDepartApresTutoriel` (jamais déplacé s'il existe ;
  déplaçable dans la vue Scene).
- **Carte lancée seule** : si la scène a une `EtapeTerrain` mais pas de `CinematiqueArrivee`, `ArriveeApresTutoriel` se pose aussi
  (John au repère) et la suite n'attend pas `SuiteActive` (`EtapeAvecStanley.Start` n'attend que dans la scène de la ferme).

## La suite : le terrain et la boucle de jeu (carte principale)

Objet **`TutorielSuite`**. **Aucun dialogue** (décision du 2026-10-20) : seul le texte sous la boussole (`Boussole.Viser(But, Mission)`)
dit quoi faire ; les répliques des étapes sont vides, les gestes sont expliqués par `mission`, les achats par `EtapeAchat.lieu`.
Les dialogues de Stanley viendront plus tard. [F9] passe l'étape. L'étape en cours est gardée par la sauvegarde de la carte ([F5] ;
au chargement, les étapes d'avant sont passées d'office : voir `Systeme.md`).

Ordre (boucle « gérer / acheter / entretenir / vendre », fixé par `OrdonnerSuiteTutoriel` dans `AjoutMagasinsSuite.cs`) :

| # | Objet / classe | Ce qui se passe | Réussi quand |
|---|---|---|---|
| 1 | `EtapeTerrain` (toujours 1re étape de la suite : `PremiereDeLaSuite`, même case « seulement après le tutoriel » décochée ; terrain « donné » retenu par l'étape, sans dépendre de la pancarte, absente de la carte depuis le 2026-11-17) | John arrive **chez Stanley** (repère `DepartChezStanley`, 2026-11-17), reçoit **110 €** (`argentRecu`), inventaire vidé ; **Stanley parle avec le système de dialogue** (2026-11-17 : `DialoguePnj` sur Stanley, graphe `Dialogues/Graphes/StanleyTonTerrain.asset` créé par l'outil « Carte › Dialogue de Stanley : il donne Ton terrain », jamais écrasé ; il aborde John à `distanceAbord` 5 m, une fois ; la carte Faire… « Donner Ton terrain au joueur » (`donner_terrain`) le donne ; PAS de condition « déjà donné » (Benjamin : « c'est Stanley qui lui donne », la carte Si… de la 1re version est retirée par l'outil ; `terrain_donne` reste sans étiquette pour l'ancien .yarn) ; fermé avant : [E] sur Stanley, mission « Parler à Stanley » ; `DialoguesTutoriel`, catégorie « Le tutoriel » ; retiré du Stanley du tutoriel à sa construction ; sans dialogue sur Stanley : les répliques `paroles` de l'inspecteur) puis **lui donne le terrain d'en face** (plus d'achat, plus de pancarte, pas de Fox pour celui-là) : la clôture monte, la maison sort du sol (`PanneauTerrain.AcheterGratuitement`, pancarte cachée : `aVendre` décoché) ; sans Stanley relié : donné tout de suite | le terrain est à lui |
| 2 | `EtapeRegarderPC` | Entrer dans la maison, ouvrir puis fermer le PC | `PosteDeGestion.AEteOuvert` |
| 3-5 | `EtapeAchatSeau`, `EtapeAchatPanier` (quincaillerie), `EtapeAchatSac` (Reed) | partir acheter en ville | l'objet est dans l'inventaire |
| 6 | `EtapeAchatPoule` | acheter une poule chez Reed et la poser dans le poulailler [G] | une poule vit dans le poulailler |
| 7 | `EtapeEau` (`EtapeEauPoules`) | seau à la source, dans l'abreuvoir | l'abreuvoir a de l'eau |
| 8 | `EtapeMangeoire` | verser le sac dans la mangeoire | graines dans la mangeoire |
| 9 | `EtapeOeufs` | 6 œufs déposés au début (`oeufsAuDepart`), en prendre 3 (`oeufsAuPanier`) | 3 au panier |
| 10 | `EtapeCouvaison` | faire éclore un œuf (panier en main, nid vide, [E]) | un œuf couve ou un poussin est né |
| 11 | `EtapeOeufsReste` (`EtapeOeufs`) | prendre le reste (`oeufsAuPanier` 5, `oeufsAuDepart` 0) | 5 au panier |
| 12 | `EtapeVendreOeufs` | vendre les œufs chez Reed (`Objet.Oeuf`, `prixOeuf`) ; tant qu'elle n'est pas finie, la boutique ne propose que ça | œufs vendus |
| 13 | `EtapeFinSuite` | message de fin 6 s | — |

- Budget : poule 40 + sac 10 + panier 10 + seau 50 = 110 € = `argentRecu` (le terrain est offert).
- **Horaires** (`HorairesTutoriel`) : la suite commence à `heureDepart` des réglages, le temps n'est pas bloqué. Magasin fermé
  (`HorairesOuverture`) : la mission d'achat ou de vente devient « Aller dormir [E] », la boussole mène au lit ; dormir rouvre les magasins.

### Les deux magasins de la ville
`MettreAJourSuiteTutoriel` (`AjoutMagasinsSuite.cs`) : un `MenuBoutiqueTutoriel` (`Scripts/UI`) par PNJ, avec `vend` et `titreMagasin` :
- Reed, devant « REED FEED & SUPPLY » (`MarchandAlimentation`, `MenuBoutiqueAlimentation`) : poule, sac de 5 kg, rachat des œufs.
- Quincaillerie, devant « BECKWOOD HARDWARE » (`MarchandMateriel`, `MenuBoutiqueMateriel`) : panier, seau.
- Articles grisés tant que le terrain n'est pas à John (`TerrainAchete` : pancarte achetée, OU donné par Stanley — `EtapeTerrain.TerrainDonne`,
  2026-11-17 : la pancarte n'existe plus dans la carte, la boutique refusait tout pour toujours ; sans étape du terrain : pas de restriction). La boutique ne vend pas le terrain.
- Achat impossible à donner (modèle absent) : remboursé (`Argent.Rembourser`, `Produit.donnerOuEchoue`).
- Reposés là où étaient les anciens marchands (ne reviennent pas à une place calculée). Relancer `MettreAJourSuiteTutoriel` **remplace
  les textes** des étapes (plus de dialogue).
- **Piège** (panneau de commerce affiché au lancement, `MenuPnj.Awake` qui plante) : les rôles du PNJ (`RoleDuPnj`) modifient le prefab
  et remettent l'instance à jour, ce qui efface les liens déjà posés. Toujours **ajouter les rôles d'abord, puis faire les liens**.
  `ReparerBoutiqueTutoriel` (= `MettreAJourSuiteTutoriel`) refait panneau et liens sans rien déplacer.

## « Ton terrain » : la petite propriété (`AjoutPetitTerrain.cs`)

- Petite propriété de 24 × 20 m (`LargeurPetiteProprio`, `ProfondeurPetiteProprio`, `RetraitPetiteProprio`) calculée depuis le repère
  `DepartApresTutoriel` et la route la plus proche (`CalculerTonTerrain`) : piquets tous les 4 m (`PoserPiquet` de ConstructeurScene,
  bois et tête centrés, posés au sol), ouverture devant le **chemin d'entrée** (« Chemin d'entrée du terrain », tronçons de 2 m, du vrai
  bord de route `bordDeRoute` à l'entrée du poulailler), poulailler `PoulaillerPetit` (entrée vers le chemin, à 4 m du bord), source,
  pancarte. Les tailles des propriétés restent à décider.
- **Sur l'herbe** : `LireChausseeAutour` lit les triangles des maillages « Ruban… » / « Jonction… » du groupe « Routes » (rayon
  `RayonLectureRoutes`), `DistanceALaChaussee` ; la façade s'éloigne mètre par mètre jusqu'à ce que tout le contour soit à
  `DegagementRoute` (5 m) de la route. (L'axe de la route ne suffisait pas : la chaussée s'évase aux carrefours.)
- **Ne change pas à chaque mise à jour** : `CompleterTonTerrain` ne redessine rien si piquets, clôture et chemin existent (il relie
  seulement clôture, pancarte et piquets) ; sinon il appelle `RefaireTonTerrain`.
- **Ce que Benjamin déplace reste** : chaque objet posé garde en mémoire (EditorPrefs, par scène) sa place de pose ; seuls ceux encore
  à leur place calculée sont remis, le journal liste les autres. Piquets et chemin sont toujours redessinés d'après le repère.
- Menus (`Ranch > Carte > …`) :
  - « Ton terrain : garder mes emplacements » (`GarderEmplacementsTonTerrain`) : mémorise centre et sens de la propriété et **fige**
    poulailler, source, pancarte ; le redessin se fait à cet endroit (`LireGeometrieGardee`).
  - « Ton terrain : garer le pick-up du joueur devant (carte ouverte) » (2026-11-18, Benjamin : « le joueur doit avoir un véhicule » ;
    le pick-up n'était plus dans la carte) : « Pick-up du joueur » à 6 m à droite du repère `DepartApresTutoriel`, garé de travers ;
    déjà posé, il y est déplacé (même pose que « Poser le pick-up du joueur ici », `PoserPickUpJoueurA`). Puis Ctrl+S.
  - « Ton terrain : tout remettre à la place calculée (écrase mes déplacements) » (`ToutRemettreTonTerrain`) : oublie les emplacements
    gardés et recalcule tout (annulable).
  - Il n'y a plus de menu « refaire la petite propriété » ni « clôture sur les piquets » : `RefaireTonTerrain` est appelée par la mise à
    jour quand la propriété manque. (Le message console de `CompleterTonTerrain` cite encore l'ancien menu.)

### Clôture et pancarte
- **En jeu, posée dès le lancement** (`ClotureTerrain.poseeAuLancement`, coché par défaut, 2026-11-17 : « aucune barrière » : dans le
  tutoriel le terrain n'est jamais donné) : `Start` → `Former(immediat)`, clôture + portail, dans les deux scènes.
- **Clôture posée sur la carte** (2026-11-17, Benjamin : « mets les clôtures du terrain ») : outil « Carte › Ton terrain : la clôture
  sur la carte (carte ouverte) » (et le générateur) : `ClotureTerrain.ConstruireDansLaCarte` construit poteaux et lisses sur les piquets
  dans la scène, avec le portail, cache les piquets ; `construiteDansLaCarte` : en jeu elle est déjà là (Awake ne cache rien, Former ne
  fait rien). Relançable (elle suit des piquets déplacés).
- **Portail** (2026-11-17, Benjamin : « ajoute les clôtures du terrain au joueur avec une barrière ») : « Portail du terrain », dans
  l'ouverture de la clôture d'après les piquets VISIBLES (`OuvertureDesPiquets` : paire de piquets voisins écartés de plus de 6 m, la plus
  proche du chemin d'entrée ; d'abord posé au milieu du côté route du repère des piquets : il tombait au milieu du terrain, le bois des
  piquets étant décalé de leur repère) ; « la clôture sur la carte » le repose toujours : deux « PoteauPortail » sombres (`LargeurPortail` 4 m) et la
  barrière de pâturage (prefab Barriere, gonds à droite, comme chez Stanley). Posé par le générateur (`PoserPortailTonTerrain`) et par
  l'outil « Carte › Ton terrain : portail de la clôture (carte ouverte) » (remplacé s'il existe). `ClotureTerrain.portail` : caché au
  lancement, montré quand la clôture se forme ; chaque poteau est relié par deux lisses au piquet le plus proche (≤ `ecartMaxLisses`).
- `PanneauTerrain` (`Scripts/Commerces`, `IInteractif` sur la pancarte) : `Prix`, `Achete`, `AcheterGratuitement()` (le don de Stanley,
  [F9], la sauvegarde). `aVendre` décoché (par défaut depuis le 2026-11-16) : pancarte invisible et non visable.
- `ClotureTerrain` (sur « Cloture du terrain », lié aux piquets « Piquets Ton terrain » et au matériau « ClotureBlanche ») : ses
  propres réglages (matériau, poteau, lisses, `ecartMaxLisses` 6 m, `delaiEntreSections`, `dureeMontee`). À l'achat, `Former()`
  construit **un poteau enfant de chaque piquet** à sa position réelle du moment (`ConstruireSurLesPiquets`), relie deux piquets
  voisins ≤ 6 m par deux lisses (pas de lisse sur un grand trou : route, chemin), cache bois et tête des piquets
  (`CacherLesPiquets`) et fait monter les sections une à une. Un piquet déplacé à la main : la clôture suit sans rien relancer.
  Anciens piquets décalés : signalé en console, pose sur le bois visible.
- La maison du terrain (lit + PC) : voir `Docs/Ferme.md` (`MaisonDuTerrain`, `PoserMaisonDuTerrain`). **Visible sur la carte** depuis le
  2026-11-17 (Benjamin : « il manque la petite maison, mets-la sur la carte ») : plus posée cachée ; outil « Carte › Ton terrain : la
  petite maison sur la carte (carte ouverte) » pour une carte déjà faite ; déjà visible, `Livrer` ne la fait pas sortir du sol.

## Comment la suite est posée

- `ConstructeurScene.PoserTonTerrainEtLaSuite()` (`Editor/Tutoriel/TonTerrainEtLaSuite.cs`) : `AjouterDepartApresTutoriel` →
  `CompleterTonTerrain` → `PoserSuiteTutoriel` → `PoserMaisonDuTerrain`. Appelée par « Ranch > Mettre à jour la carte ouverte » et par
  « Construire la carte principale ». Chaque étape laisse en l'état ce qui est déjà posé.
- `PoserSuiteTutoriel` (`AjoutSuiteTutoriel.cs`) : poulailler, source, pancarte, `TutorielSuite` et ses étapes.
- `PoserBoucleDeJeuTutoriel` (`AjoutMagasinsSuite.cs`) = `MettreAJourSuiteTutoriel` + `PoserMaisonDuTerrain` ; plus de menu séparé.
- Les anciens menus « Ranch > Migrations > Tutoriel : … » et « Ton terrain : clôture / refaire / la maison de départ » sont retirés
  (2026-11-12) : tout passe par « Mettre à jour la carte ouverte » et le générateur.

## L'ancien tutoriel (Walt) : pour mémoire

`Tutoriel` joue des `EtapeTutoriel` (classes simples dans `EtapesTutoriel.cs`) : eau, nourrir, foin, vêlage, vente du veau, parcelle,
achat d'un veau, troupeau et chien, arrivée de Beck. Il fige l'heure, coupe reproduction et évasions, rend les bêtes immortelles
(drapeaux statiques de `Bovin`), impose les prix (`MarchandFoin.ImposerPrix`, `VenteParcelle.ImposerPrix`, `MenuMarche.ImposerPrixVeaux`,
`Acheteur.ImposerPrix`). [F9] (`touchePasserEtape`) ; Walt avance l'argent qui manque (`Argent.Preter`). Le départ (argent, grange,
vache) est réglé dans son `Start` (`DefaultExecutionOrder(1000)` : après les autres Start), une image AVANT que `Sauvegarde` relise son
fichier : une partie reprise gagne toujours (2026-11-17 ; avant, les deux tombaient dans la même image). Réglages encore dans
ReglagesRanch (section Tutoriel).
