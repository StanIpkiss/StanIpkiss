# Tutoriel : John chez son père Stanley (et l'ancien tutoriel de Walt)

Dossier : `Assets/Ranch/Scripts/Tutoriel/`. Scène : `Assets/Ranch/Tutoriel.unity` (une copie de la carte principale
+ un objet racine « Tutoriel »). Générateurs : `ConstructeurTutorielCarte` (menu « Ranch > Construire le tutoriel »),
`ConstructeurTutorielHill`. Histoire : mémoire « Histoire et tutoriel ».
Relu le 2026-10-19 (sauvegardes du tutoriel pour déboguer) ; avant : 2026-10-16 (la ferme peut bouger : les points du tutoriel la suivent).

Il y a **deux systèmes** dans ce dossier :
1. **Le tutoriel actuel**, celui de Stanley : `MomentTutoriel` et ses étapes, dans Tutoriel.unity.
2. **L'ancien tutoriel de Walt** : `Tutoriel` + `EtapesTutoriel.cs` + `InterfaceTutoriel`. Plus aucun générateur ne le
   pose (`ConstruireInterfaceTutoriel` n'est appelée nulle part). Ses réglages restent dans ReglagesRanch (section
   Tutoriel), ainsi que les « prix imposés » des commerces et les drapeaux statiques de `Bovin`.

## Le tutoriel de Stanley : déroulé

Chaque moment commence quand le précédent est fini (`precedent.Terminee`). [F9] passe le moment en cours (le résultat
est réglé d'office). La boussole montre où aller et la mission.

| # | Classe (objet sous « Tutoriel ») | Ce qui se passe | Réussi quand |
|---|---|---|---|
| 1 | `CinematiqueArrivee` | Trajet en voiture (on regarde, on ne bouge pas), John descend devant la ferme ; Stanley, sur sa chaise à bascule, l'appelle au portail ; il vient lui faire la bise ; conversation ; Stanley va devant le poulailler | John rejoint Stanley devant le poulailler |
| 2 | `EtapeCoffre` | Prendre le panier, le seau et le sac de graines dans le coffre du poulailler ([E] sur le coffre et l'inventaire se débloquent) | les objets sont dans l'inventaire |
| 3 | `EtapeMangeoire` | Remplir la mangeoire avec le sac (couper, verser) ; mangeoires vidées au départ | ≥ `grainesVoulues` (0,5 kg) |
| 4 | `EtapeEauPoules` | Remplir le seau à la source, le verser dans l'abreuvoir des poules ; abreuvoirs vidés au départ | ≥ 30 % (au plus 70 % d'un seau) |
| 5 | `EtapeOeufs` | Ramasser les œufs (les nids en reçoivent assez) | `oeufsAuPanier` (6) dans le panier |
| 6 | `EtapeMarche` (`EtapeEnCamionnette`) | Prendre la camionnette avec Stanley (il monte côté passager), aller chez Reed (zone limitée à la route), vendre les œufs | panier vide |
| 7 | `EtapeRetour` (`EtapeEnCamionnette`) | Rentrer à la ferme, descendre, rejoindre Stanley sous le porche | John près de Stanley au porche |
| 8 | `EtapeHillALaFerme` | Conversation sous le porche ; la voiture des Hill arrive ; Hill réclame, Stanley donne une enveloppe ; John se rebelle, les gardes s'interposent ; Hill emmène John dans sa voiture | John déposé au domaine des Hill |
| 9 | `EtapeVisiteHill` | Hill fait visiter son domaine (arrêts), les gardes suivent John ; John l'insulte et le frappe (le mot `motDeLaBagarre` dans une réplique de John la déclenche), les gardes le jettent à terre ; Hill parle puis s'en va ; écran noir, musique, titre « DON'T TOUCH MY RANCH » | fin (générique), puis `sceneSuivante` (la carte principale, `Assets/Ranch/CartePrincipale.unity`) s'ouvre après `attenteTitre` (4 s) ; vide : le titre reste (ouverture par `LoadSceneInPlayMode` dans l'éditeur) |

## Les briques

### MomentTutoriel (base de tous les moments)
- Acteurs : `joueur`, `mains`, `ui` (InterfaceCinematique), `stanley` (Transform), `vitesseStanley`.
- `Terminee`, événement `Finie`, `Finir()` (efface la boussole).
- `Dire(repliques, ecoute, interruptions, stopSi)` : chaque réplique s'écrit puis reste le temps de la lire
  (`lecture` + longueur × 0,02 s) ; si `ecoute` devient faux (John est parti), Stanley dit une des `interruptions`,
  attend son retour et redit la réplique coupée. `PendantReplique(replique)` : un geste au moment d'une réplique.
- `AttendreEnRappelant(condition, rappels, but, direction)` : tant que la condition n'est pas remplie, si John marche
  ailleurs (`dureeAilleurs`), s'éloigne du but (`reculRappel`) ou traîne (`delaiRappel`), Stanley dit le rappel suivant
  (au plus un toutes les 4 s). Pas de rappel s'il est occupé (geste, menu) ou déjà au but (`AuBut`).
- Stanley et les PNJ : `Aller(cible)`, `Marcher(qui, cible, vitesse)` (statique ; il avance à plat et reste sur le sol : `TrajetVoiture.HauteurSol`, la hauteur de la cible ne compte pas), `Ensemble(...)` (plusieurs
  déplacements à la fois), `Regarder`, `RegarderJohn`.
- Scènes imposées : `FigerJoueur()` (tous les Joueur désactivés, contrôleur coupé), `LibererJoueur(position, rotation,
  hauteurYeux)`, `RegarderDepuisSiege(siege, …)` (assis en voiture : la souris tourne la tête dans la limite du cou).
- `Replique` : `qui` + `texte` (sérialisable : les répliques se modifient dans l'inspecteur).

### EtapeAvecStanley (base des étapes 2 à 9)
- Champs : `precedent`, `distanceBut`, `mission` (vide = celle de l'étape), répliques `explication`, `rappels`, `fin`
  (valeurs par défaut dans `Reset()` de chaque étape), `touchePasser` (F9).
- À écrire : `Preparer()` (au lancement, une image après : vider les mangeoires…), `Debloquer()` (ce qui devient
  utilisable), `Reussie()`, `But`, `Mission`, `Passer()` ; optionnels `BoussoleVisible`, `PeutPasser` (pas au milieu
  d'un geste), `Deroulement()` (par défaut : explication → attente avec rappels → fin).
- `DansLInventaire<T>()`.

### EtapeEnCamionnette (base de EtapeMarche, EtapeRetour)
Stanley marche jusqu'à la portière passager et monte (caché) ; la camionnette est `Immobilise` tant qu'il n'est pas
monté (« Attends-moi, fiston ! ») ; il monte au plus tard après `attenteMax` ou s'il est coincé. Arrivés (`Arrives`),
quand John descend, Stanley descend aussi. `GarerEtDescendre(place)` pour [F9].

### ActionsJoueur (statique)
- `Interagir` ([E]), `Inventaire` (touches 1–6 et barre), `Poser` ([G] et la pose d'objets). `ToutBloquer()` au début
  de la cinématique, `Permettre(objet)` débloque [E] pour un objet précis (la barrière de la cour, le coffre, la source,
  le versement, la camionnette, le marchand…), `ToutPermettre()`. Remis à « tout permis » à chaque Play (hors
  tutoriel, tout est permis).
- Lu par `Interaction` (`PeutUtiliser`) et `InventaireJoueur`.

### ZoneTutoriel
Des tronçons (A → B, demi-largeur) où John peut aller (la cour et la route jusqu'au magasin, le domaine des Hill…). Sorti
(à pied ou en camionnette), il est ramené là où il était encore dedans et Stanley fait une `remarque`. Désactivée,
elle ne retient rien : chaque étape l'active et la désactive. `[DefaultExecutionOrder(-50)]`.

### TrajetVoiture (statique)
Fait rouler une voiture scriptée le long de points (`PlacerAuDepart`, `Conduire(voiture, chemin, sArreter, vitesse,
virage, freinage, lancee)`), posée sur le sol (`HauteurSol` : le relief du terrain, puis un rayon vers le bas depuis juste au-dessus du relief qui trouve le vrai sol là où le terrain est troué ou plus haut que ce qu'on foule, comme au domaine des Hill ; capsules des personnages ignorées). Utilisée pour la voiture qui dépose John et celle des
Hill.

### MarqueurObjectif
Losange jaune qui flotte au-dessus d'une cible (ancien tutoriel).

## Reconstruire le tutoriel sans perdre les réglages

« Ranch > Construire le tutoriel » recopie CartePrincipale.unity sous le nom Tutoriel.unity, puis pose tout sous
« Tutoriel ». **Avant**, il relève dans l'ancien Tutoriel.unity tout ce qui est sous « Tutoriel » (valeurs de chaque
script en JSON, place de chaque objet, par chemin) et le remet ensuite (les liens vers la scène restent ceux du nouveau).
Donc : les répliques, distances, vitesses et points déplacés sous « Tutoriel » sont gardés ; ce qui a été changé
ailleurs dans Tutoriel.unity est perdu (le faire dans CartePrincipale.unity). Tous les points (chemins des voitures,
places, arrêts de la visite) sont des objets de la scène qu'on déplace dans la vue Scene.

Si la ferme de Stanley a bougé entre deux constructions (`FermeStanleyCarte`, comparé à la place de « MaisonStanley »
dans l'ancien tutoriel) : les points à moins de 30 m de l'ancienne maison la suivent (décalés d'autant), ceux entre 30
et 80 m (la route autour) prennent leur nouvelle place calculée, les autres reviennent tels quels. Les chemins des
voitures près de la ferme viennent de `ArriveeFermeCarte` et `DemiTourFermeCarte` (ConstructeurCartePrincipale), la zone
en camionnette de `RouteStanleyCarte` : les changer là change la carte, le tutoriel et la venue des Hill ensemble.

## L'ancien tutoriel (Walt) — pour mémoire

`Tutoriel` joue une liste d'`EtapeTutoriel` (classes simples, non MonoBehaviour, dans `EtapesTutoriel.cs`) : eau, nourrir,
foin, vêlage, vente du veau, parcelle, achat d'un veau, troupeau et chien, arrivée de Beck. Au départ il fige l'heure,
coupe la reproduction naturelle et les évasions, rend les bêtes immortelles (drapeaux statiques de `Bovin`), impose les
prix (`MarchandFoin.ImposerPrix`, `VenteParcelle.ImposerPrix`, `MenuMarche.ImposerPrixVeaux`, `Acheteur.ImposerPrix`).
[F9] (`touchePasserEtape`) passe une étape ; Walt avance l'argent qui manque (`Argent.Preter`).

## Les sauvegardes du tutoriel (débogage)

`SauvegardeTutoriel` (`Scripts/Tutoriel/`) se pose tout seul dans toute scène qui a des moments de tutoriel (abonné à
`SceneManager.sceneLoaded` : aucun réglage dans la scène). Une sauvegarde = **le moment en cours** (le premier qui n'est
pas `Terminee`, dans la chaîne des `Precedent`), l'argent, le jour et l'heure ; un JSON par sauvegarde dans
`Application.persistentDataPath/tutoriel/`. Touche : **[F10]** ouvre le menu (le jeu est en pause, le curseur libre) : « Sauvegarder » (on donne un nom, vide = le nom du
moment), « Charger une sauvegarde » (la liste, avec Charger et Supprimer), « Reprendre le jeu ».
- **Charger** : la scène est rechargée (`EditorSceneManager.LoadSceneInPlayMode` dans l'éditeur), puis tous les moments
  d'avant sont passés avec `PasserMaintenant()` (le même résultat que [F9] : objets donnés, Stanley et camionnette placés),
  l'écran reste noir pendant ce temps ; le moment sauvegardé recommence depuis son début, avec l'argent, le jour et
  l'heure de la sauvegarde. Le dernier moment (le générique) n'est jamais passé.
- **Pas gardés** : la position exacte de John, ce qu'il tient, l'avancée à l'intérieur d'un moment, le contenu des
  mangeoires, des paniers…
- Dans `MomentTutoriel` : `Precedent`, `EnCours`, `PasserMaintenant()` (surchargés par `EtapeAvecStanley` ;
  `CinematiqueArrivee` passe ses deux phases d'un coup). [F9] appelle la même méthode.

## Après le tutoriel : la carte principale

À la fin du titre, `EtapeVisiteHill` ouvre `CartePrincipale.unity` (`sceneSuivante`) et lève `ArriveeApresTutoriel.EnAttente`.
`ArriveeApresTutoriel` (`Scripts/Tutoriel/`, se pose seul au chargement de la scène) place alors John au repère
**`DepartApresTutoriel`** : devant « Ton terrain » (la propriété aux piquets jaunes), côté route, tourné vers elle. Sans ce
repère : avertissement dans la console, John reste à son départ habituel. Le repère est posé par la migration
`AjouterDepartApresTutoriel` (menu « Ranch > Mettre à jour la carte ouverte », carte principale ouverte ; relançable, un
repère déjà posé n'est jamais déplacé) ; on peut le déplacer dans la vue Scene. Hors de cette arrivée, la carte s'ouvre
comme d'habitude. Aucune étape de tutoriel n'existe encore dans la carte.

**« Ton terrain » (la propriété aux piquets jaunes)** : les piquets de `Piquets(...)` (ConstructeurCartePrincipale) étaient
posés à la hauteur du lieu (enterrés ou en l'air) ; ils sont maintenant posés sur le sol (`TrajetVoiture.HauteurSol`), pour
« Ton terrain » comme pour les terrains à vendre (piquets blancs). Menu « Ranch > Migrations > Ton terrain : refaire la
petite propriété (carte ouverte) » (`RefaireTonTerrain`, annulable) : remplace les piquets de la grande zone par une petite
propriété de 24 × 20 m (constantes `LargeurPetiteProprio`, `ProfondeurPetiteProprio`, `RetraitPetiteProprio` ; piquets tous
les 4 m, jamais sur une route) juste devant le repère `DepartApresTutoriel`. Les tailles des propriétés restent à décider.

## La suite du tutoriel : le terrain et les poules (carte principale)

Posée dans `CartePrincipale.unity` par le menu « Ranch > Migrations > Tutoriel : la suite dans la carte principale (carte
ouverte) » (`PoserSuiteTutoriel`, après « Mettre à jour la carte ouverte » et « Ton terrain : refaire la petite propriété ») :
un petit poulailler vide (`PoulaillerPetit`, entrée vers la route) et une source sur la petite propriété, la pancarte
« À VENDRE », un marchand (`PnjMarchandBoutique`, `MenuBoutiqueTutoriel`, ouvert toute la journée tant qu'on ne lui donne pas
d'horaires) et l'objet **`TutorielSuite`** avec les étapes. Le narrateur est John (texte, les répliques se modifient dans
l'inspecteur). La suite ne commence que si la carte s'est ouverte à la fin du tutoriel (`ArriveeApresTutoriel.SuiteActive` ;
`EtapeTerrain.seulementApresLeTutoriel`). [F9] passe l'étape en cours comme ailleurs.

| # | Classe | Ce qui se passe | Réussi quand |
|---|---|---|---|
| 1 | `EtapeTerrain` | John reçoit **110 €** au tout début (`argentRecu`), n'a plus rien dans son inventaire, et achète le terrain en visant la pancarte « À VENDRE » ([E], `PanneauTerrain`, 40 €) ; à l'achat la pancarte et les piquets disparaissent et la **clôture se forme** (`ClotureTerrain`) | `PanneauTerrain.Achete` |
| 2 | `EtapeAchat` (Poule) | il doit **partir** acheter une poule chez Reed (REED FEED & SUPPLY, `PnjMarchandAlimentation`) : elle arrive dans ses bras, il la pose dans le poulailler [G] | une poule vit dans le poulailler |
| 3 | `EtapeAchat` (Sac) | il doit partir acheter un sac de graines de 5 kg chez Reed | un `SacGraines` dans l'inventaire |
| 4 | `EtapeAchat` (Panier) | il achète le panier à la quincaillerie (BECKWOOD HARDWARE, `PnjMarchandMateriel`) | un `Panier` dans l'inventaire |
| 5 | `EtapeAchat` (Seau) | il achète le seau (50 €) à la quincaillerie | un `Seau` dans l'inventaire |
| 6 | `EtapeEauPoules` | remplir le seau à la source, verser dans l'abreuvoir (on le lui explique) | l'abreuvoir a de l'eau |
| 7 | `EtapeMangeoire` | verser le sac dans la mangeoire | graines dans la mangeoire |
| 8 | `EtapeOeufs` (`oeufsAuPanier` = 1) | un œuf est dans un nid : le ramasser avec le panier | un œuf au panier |
| 9 | `EtapeCouvaison` | laisser couver cet œuf dans un nid vide (panier en main, [E]) | un œuf couve (ou un poussin est né) |

Total des achats : poule 40 + sac 10 + panier 10 + seau 50 = 110 €. `MenuBoutiqueTutoriel` vend aussi (grisés tant que le terrain
n'est pas acheté) la poule (`Poule.PrixAchat`), le sac de 5 kg (réglages), le panier et le seau (réglages). `EtapeAvecStanley`
marche maintenant sans Stanley (`stanley` vide) : c'est ce qui permet de réutiliser les étapes de l'eau, de la mangeoire et des
œufs. `SauvegardeTutoriel` ne se pose que dans la scène qui a la cinématique d'arrivée.

**Disposition de la petite propriété** (`CalculerTonTerrain`, `RefaireTonTerrain`) : tout est calculé depuis le repère
`DepartApresTutoriel` et l'axe de la route la plus proche (donc aligné sur la route, même si elle tourne, et non sur les axes
de la carte). Le menu « Ton terrain : refaire la petite propriété » (relançable, annulable) redessine les piquets (une
ouverture devant le chemin), pose le **chemin de terre d'entrée** (`Chemin d'entrée du terrain` : des tronçons de 2 m sur le
sol, de la route à l'entrée du poulailler), et remet à leur place le poulailler (entrée vers le chemin, à 4 m du bord), la
source, la pancarte et le marchand de la suite s'ils existent. `PoserSuiteTutoriel` l'appelle à la fin.

**Ce que tu déplaces reste où tu l'as mis** : chaque objet posé par ces commandes (poulailler, source, pancarte, marchand) garde en
mémoire (EditorPrefs, par scène) l'endroit où il a été posé. « Ton terrain : refaire la petite propriété » ne remet à sa
place calculée que ceux qui y sont encore ; ceux que tu as déplacés (ou posés avant cette règle) ne sont pas touchés et le
journal les liste. Le chemin d'entrée suit le poulailler là où il est. Le marchand se tient **hors** de la propriété
(`PlaceMarchand` : à côté d'elle, du côté droit, jamais sur la route) ; une fois, sans historique, il est remis (il était posé
chez le joueur). Les piquets et le chemin sont toujours redessinés d'après le repère.

**Boutique cassée (panneau de commerce affiché au lancement)** : si les liens du `MenuBoutiqueTutoriel` vers la scène sont perdus
(panneau, liste, textes… vides sur l'instance du PNJ), `MenuPnj.Awake` plante et rien ne cache le panneau. Cause trouvée : les
rôles du PNJ (`RoleDuPnj`) modifient le prefab et remettent l'instance à jour, ce qui efface les liens déjà posés sur elle ;
`PoserSuiteTutoriel` ajoute donc **les deux rôles d'abord**, puis fait les liens. Le menu « Ranch > Migrations > Tutoriel :
réparer la boutique (carte ouverte) » (`ReparerBoutiqueTutoriel`) refait le panneau et tous les liens (boutique, vendeur,
pancarte, poule, poulailler, étapes) sans rien déplacer.

**Le terrain s'achète à la pancarte, pas à la boutique** : `PanneauTerrain` (`IInteractif` sur la pancarte « À VENDRE », `Prix`,
`Achete`, `AcheterGratuitement()` pour [F9]) ; la boutique (`MenuBoutiqueTutoriel`, champ `terrain`) ne vend plus le terrain et
reste grisée tant qu'il n'est pas acheté. `ClotureTerrain` (sur « Cloture du terrain », posé par « Ton terrain : refaire la petite
propriété ») : des sections (poteau + deux lisses, sur le sol, une ouverture devant le chemin) cachées au lancement ; à l'achat,
`Former()` cache les piquets et les fait monter du sol l'une après l'autre (`delaiEntreSections`, `dureeMontee`). Les répliques de
l'étape du terrain sont dites par Stanley (texte), les suivantes par John. Pour mettre à jour une carte déjà posée : « Tutoriel :
réparer la boutique (carte ouverte) » (ajoute `PanneauTerrain` à la pancarte, relie tout, passe les répliques à Stanley si tu ne les as
pas modifiées, et pose la clôture).

**Plus de dialogue dans la suite** (2026-10-20) : seul le **texte sous la boussole** (`Boussole.Viser(But, Mission)`) dit quoi faire. Les
répliques (`explication`, `rappels`, `fin`) de toutes les étapes de `TutorielSuite` sont vides. Les gestes (eau, nourriture, œuf, éclosion)
sont expliqués par le champ `mission` de l'étape ; les achats par `EtapeAchat.lieu` (« Aller acheter une poule : chez Reed… »).
**Deux magasins en ville** (`MettreAJourSuiteTutoriel`, menu « Tutoriel : magasins de la ville et textes de la suite ») : un
`MenuBoutiqueTutoriel` par PNJ avec `vend` (liste d'objets) et `titreMagasin` : Reed (poule, sac) devant « REED FEED & SUPPLY »,
quincaillerie (panier, seau) devant « BECKWOOD HARDWARE » (même placement que le marchand du tutoriel de la ferme). L'ancien marchand
près du terrain est retiré. La commande « réparer la boutique » fait la même chose.

**La propriété ne change plus à chaque migration** (2026-10-20) : seule la commande « Ton terrain : refaire la petite propriété » la redessine ;
les autres (suite du tutoriel, magasins, réparation) appellent `CompleterTonTerrain` : si les piquets, la clôture et le chemin existent,
elles ne font que relier la clôture à la pancarte. Et la propriété est posée **sur l'herbe** : sa façade est éloignée de la route
de l'axe de la route (la chaussée et le trottoir en font ~7), et `CalculerTonTerrain` l'éloigne tant qu'un point de son contour est à moins
de `DegagementRoute` (10 m) d'une route (pistes comprises) : elle suit une route qui tourne sans empiéter dessus.

**Géométrie réelle de la route** (2026-10-20) : `CalculerTonTerrain` ne se fie plus à l'axe de la route (la chaussée s'évase près des
carrefours : l'axe + 7 m tombait sur le trottoir). Il lit les triangles des maillages « Ruban… » / « Jonction… » du groupe « Routes »
(`LireChausseeAutour`, rayon `RayonLectureRoutes`), mesure la distance à la surface (`DistanceALaChaussee`) et éloigne la façade, mètre
par mètre, jusqu'à ce que tout le contour soit à `DegagementRoute` (5 m) de la route. Le chemin d'entrée part du vrai bord de la route
(`bordDeRoute`). Menu « Ton terrain : tout remettre à la place calculée » : comme « refaire », mais remet aussi ce que tu avais déplacé.

**Garder tes emplacements** : menu « Ton terrain : garder mes emplacements (carte ouverte) » (`GarderEmplacementsTonTerrain`) : mémorise (EditorPrefs,
par scène) le centre et le sens de la propriété (là où sont les piquets) et **fige** le poulailler, la source et la pancarte : plus aucune
commande ne les déplace ; « refaire la petite propriété » redessine les piquets, la clôture et le chemin à cet endroit
(`LireGeometrieGardee`). « Tout remettre à la place calculée » oublie ces emplacements et recalcule tout. Les magasins de la ville
(`MettreAJourSuiteTutoriel`) sont reposés là où étaient les anciens marchands : ils ne reviennent plus à leur place calculée.

## Carte principale lancée seule (2026-10-20)

- La suite du tutoriel n'attend plus la fin du tutoriel si la scène n'a pas la `CinematiqueArrivee` (donc la carte principale lancée seule) : `EtapeAvecStanley.Start` ne bloque sur `ArriveeApresTutoriel.SuiteActive` que dans la scène du tutoriel de la ferme.
- `ArriveeApresTutoriel` se pose aussi quand la scène a une `EtapeTerrain` et pas de `CinematiqueArrivee` : John est téléporté au repère « DepartApresTutoriel » (devant « Ton terrain »).
- Le seau de départ est retiré dans `EtapeTerrain.Debloquer` (`ViderLInventaire`), donc dès le lancement de la carte ; la mission « Acheter ton terrain » s'affiche sous la boussole, et l'achat se fait en visant la pancarte (`PanneauTerrain`, [E]).

## Clôture sur les piquets (2026-10-20)

Les poteaux de la clôture (`ClotureTerrain`) sont posés **exactement à la place de chaque piquet** de « Piquets Ton terrain » (leur position réelle, même déplacés à la main) ; deux piquets voisins (≤ 6 m) sont reliés par deux lisses, un grand trou (route, ouverture du chemin) ne l'est pas. Menu « Ranch > Migrations > Ton terrain : clôture sur les piquets (carte ouverte) » : ne refait que la clôture, rien d'autre ne bouge. « refaire la petite propriété » fait la même chose après avoir redessiné les piquets.

**Mise à jour (2026-10-20, plus tard)** : la clôture ne dépend plus d'une migration pour coller aux piquets. À l'achat, `ClotureTerrain.Former` **construit lui-même** un poteau par piquet de « Piquets Ton terrain » (position lue dans la scène à ce moment-là) et les lisses jusqu'au piquet suivant (≤ `ecartMaxLisses` = 6 m), puis remplace les sections posées d'avance dans l'éditeur (dont il reprend le matériau). Si tu déplaces un piquet, la clôture suit, sans rien relancer.

**Poteaux enfants des piquets (2026-10-20)** : chaque section de la clôture est maintenant **enfant de son piquet** (`ClotureTerrain.ConstruireSurLesPiquets`) : elle ne peut pas être ailleurs que lui. À l'achat on cache le bois et la tête des piquets (`CacherLesPiquets`), pas les piquets. Le message de la console donne la position du groupe, du 1er piquet et de la 1re section.

## Nettoyage après audit (2026-10-20)

- **Clôture** : `ClotureTerrain` a ses propres réglages (matériau, taille du poteau, section et hauteurs des lisses, écart max). La migration ne pose plus que le composant (lié aux piquets et au matériau « ClotureBlanche ») ; les poteaux se construisent à l'achat (voir plus haut). Menu « Ton terrain : clôture sur les piquets » : refait seulement ce composant.
- **Magasins** : `PoserSuiteTutoriel` ne crée plus de boutique (elle était détruite aussitôt) ; les deux magasins de la ville (Reed : poule + sac ; quincaillerie : panier + seau) viennent de `MettreAJourSuiteTutoriel`, qui relie aussi les étapes d'achat. Le code de placement de l'ancien « marchand » est supprimé.
- **Générateur** : « Construire la carte principale » appelle maintenant `PoserTonTerrainEtLaSuite` (repère de départ, petite propriété, suite du tutoriel) avant d'enregistrer ; « Mettre à jour la carte ouverte » fait la même chose sur la carte ouverte.
- **Étapes sans poulailler lié** : `But` renvoie la position de John au lieu de planter (EtapeMangeoire, EtapeEauPoules, EtapeOeufs, EtapeCouvaison) ; `EtapeMangeoire.Reussie` est faux sans poulailler ; `EtapeVisiteHill` tolère `arrets` nul.

**Suite du nettoyage (2026-10-20)** :
- `EtapeAvecStanley.Debloquer()` ne passe plus qu'une fois par étape (`DebloquerUneFois`) : [F9] ou le chargement d'une sauvegarde après le début de l'étape ne redonnent plus les 110 € ni ne revident l'inventaire.
- Les piquets des trois générateurs (carte principale, ferme du tutoriel, petite propriété) se posent avec `PoserPiquet` (ConstructeurScene) : le bois et la tête sont toujours centrés sur l'objet « Piquet ». Le chemin d'entrée utilise des positions locales. Si une scène a d'anciens piquets décalés, `ClotureTerrain` le signale en console et se pose sur le bois visible. Rien n'a été déplacé dans tes scènes.
- `TrajetVoiture.HauteurSol` n'alloue plus ; `TrajetVoiture.AuSol(point, défaut)` remplace le motif `position.y = HauteurSol(…)`.
- Boutique : si un objet ne peut pas être donné (modèle absent), l'achat est rendu (`Argent.Rembourser`, `Produit.donnerOuEchoue`) ; le seau a son image.

**Maison du terrain (2026-10-20)** : l'achat du terrain à la pancarte construit aussi sa petite maison (lit + PC) : voir `Docs/Ferme.md` (`MaisonDuTerrain`). Le PC de cette maison organise « Ton terrain » (24 × 20 m).

## La boucle de gameplay (2026-10-21)

La suite du tutoriel de la carte principale suit maintenant la boucle « gérer son ranch / acheter / entretenir / vendre » (sans dialogue : seulement la mission sous la boussole ; les dialogues de Stanley viendront plus tard) :
1. `EtapeTerrain` : John apparaît devant la propriété, achète le terrain à la pancarte (la clôture se forme, la maison arrive).
2. `EtapeRegarderPC` (nouvelle) : entrer dans la maison et ouvrir le PC puis le refermer (`PosteDeGestion.AEteOuvert`).
3. Les achats en ville (`EtapeAchat`) : seau, panier (quincaillerie), sac de 5 kg, poule (Reed).
4. La poule est posée dans le poulailler (fait partie de l'étape de la poule : mission « Poser la poule dans le poulailler [G] »).
5. `EtapeEauPoules` : prendre de l'eau à la source et la verser dans l'abreuvoir.
6. `EtapeMangeoire` : verser le sac de graines dans la mangeoire.
7. `EtapeOeufs` : prendre 3 œufs (6 sont déposés dans les nids au début de l'étape, `oeufsAuDepart` : pas d'attente ; les 3 autres attendent).
8. `EtapeCouvaison` : faire éclore un œuf (panier en main, nid vide, [E]).
9. `EtapeOeufsReste` (seconde `EtapeOeufs`, `oeufsAuPanier` 5) : prendre le reste des œufs (il en reste 2 après l'éclosion, 3 de plus : 5 dans le panier).
10. `EtapeVendreOeufs` (nouvelle) : vendre les œufs chez Reed (la boutique d'alimentation les rachète : `Objet.Oeuf`, prix `prixOeuf`) ; tant qu'elle n'est pas finie, la boutique ne propose que ça.
11. `EtapeFinSuite` (nouvelle) : message de fin pendant 6 s.
Migration : « Tutoriel : la boucle de jeu (carte ouverte) » (remet les étapes dans l'ordre, crée les deux nouvelles, branche le PC de la maison ; relançable).

**Horaires et sommeil dans la suite (2026-10-21)** : la suite commence à l'heure de départ du jeu (réglages, `heureDepart` : aucune heure imposée par le tutoriel). Le temps n'est pas bloqué : si le joueur arrive devant un magasin fermé (`HorairesOuverture`), la consigne de l'étape d'achat ou de vente (`EtapeAchat`, `EtapeVendreOeufs`) devient « Aller dormir [E] » et la boussole mène au lit (`HorairesTutoriel`) ; dormir fait passer la nuit, les magasins rouvrent et la consigne revient. Pas d'étape en plus dans la chaîne.
