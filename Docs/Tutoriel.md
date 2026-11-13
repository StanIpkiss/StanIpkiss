# Tutoriel : John chez son père Stanley, puis la suite dans la carte principale

Relu le 2026-11-12 (fiche allégée : historique retiré).

- Scripts du jeu : `Assets/Ranch/Scripts/Tutoriel/`. Histoire : mémoire « Histoire et tutoriel ».
- Scène du tutoriel de la ferme : `Assets/Ranch/Tutoriel.unity` (copie de la carte principale + racine « Tutoriel »).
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

Chaque moment commence quand le précédent est fini (`precedent.Terminee`). [F9] passe le moment en cours (résultat réglé d'office).
La boussole montre où aller et la mission.

| # | Classe (sous « Tutoriel ») | Ce qui se passe | Réussi quand |
|---|---|---|---|
| 1 | `CinematiqueArrivee` | Trajet en voiture (on regarde), John descend ; Stanley, sur sa chaise à bascule, l'appelle au portail, bise, conversation ; Stanley va devant le poulailler | John rejoint Stanley devant le poulailler |
| 2 | `EtapeCoffre` | Prendre panier, seau, sac de graines dans le coffre du poulailler ([E] sur le coffre et l'inventaire se débloquent) | objets dans l'inventaire |
| 3 | `EtapeMangeoire` | Remplir la mangeoire (mangeoires vidées au départ) | ≥ `grainesVoulues` (0,5 kg) |
| 4 | `EtapeEauPoules` | Seau à la source, puis dans l'abreuvoir (abreuvoirs vidés au départ) | ≥ 30 % (au plus 70 % d'un seau) |
| 5 | `EtapeOeufs` | Ramasser les œufs | `oeufsAuPanier` (6) |
| 6 | `EtapeMarche` (`EtapeEnCamionnette`) | Camionnette avec Stanley (passager), chez Reed (zone limitée à la route), vendre les œufs | panier vide |
| 7 | `EtapeRetour` (`EtapeEnCamionnette`) | Rentrer, descendre, rejoindre Stanley sous le porche | John près de Stanley |
| 8 | `EtapeHillALaFerme` | Conversation ; la voiture des Hill arrive ; enveloppe ; John se rebelle, gardes ; Hill emmène John | John déposé chez les Hill |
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

### EtapeAvecStanley (base des étapes 2 à 9 et de la suite)
- Champs : `precedent`, `distanceBut`, `mission` (vide = celle de l'étape), répliques `explication`, `rappels`, `fin` (défauts dans
  `Reset()`), `touchePasser` (F9), `seulementApresLeTutoriel`.
- À écrire : `Preparer()`, `Debloquer()`, `Reussie()`, `But`, `Mission`, `Passer()` ; optionnels `BoussoleVisible`, `PeutPasser`,
  `Deroulement()` (défaut : explication → attente avec rappels → fin). `DansLInventaire<T>()`.
- Marche **sans Stanley** (`stanley` vide) : c'est ce qui permet de réutiliser eau, mangeoire et œufs dans la suite.
- `Debloquer()` ne passe qu'une fois par étape (`DebloquerUneFois`) : [F9] ou un chargement ne redonnent pas les 110 € ni ne revident l'inventaire.
- Sans poulailler lié, `But` renvoie la position de John (pas de plantage) ; `EtapeMangeoire.Reussie` est faux.

### EtapeEnCamionnette (base de EtapeMarche, EtapeRetour)
Stanley monte côté passager (caché) ; la camionnette est `Immobilise` tant qu'il n'est pas monté (au plus tard après `attenteMax`
ou s'il est coincé). Arrivés (`Arrives`), il descend avec John. `GarerEtDescendre(place)` pour [F9].

### ActionsJoueur (statique)
`Interagir` ([E]), `Inventaire` (1–6), `Poser` ([G]). `ToutBloquer()`, `Permettre(objet)` (débloque [E] pour un objet précis),
`ToutPermettre()`. Remis à « tout permis » à chaque Play. Lu par `Interaction` (`PeutUtiliser`) et `InventaireJoueur`.

### ZoneTutoriel
Tronçons (A → B, demi-largeur) où John peut aller. Sorti (à pied ou en camionnette), il est ramené et Stanley fait une `remarque`.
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

- À la fin du titre, `EtapeVisiteHill` ouvre `CartePrincipale.unity` et lève `ArriveeApresTutoriel.SuiteActive`.
- `ArriveeApresTutoriel` (se pose seul) place John au repère **`DepartApresTutoriel`** : devant « Ton terrain », côté route, tourné
  vers lui. Sans repère : avertissement, départ habituel. Repère posé par `AjouterDepartApresTutoriel` (jamais déplacé s'il existe ;
  déplaçable dans la vue Scene).
- **Carte lancée seule** : si la scène a une `EtapeTerrain` mais pas de `CinematiqueArrivee`, `ArriveeApresTutoriel` se pose aussi
  (John au repère) et la suite n'attend pas `SuiteActive` (`EtapeAvecStanley.Start` n'attend que dans la scène de la ferme).

## La suite : le terrain et la boucle de jeu (carte principale)

Objet **`TutorielSuite`**. **Aucun dialogue** (décision du 2026-10-20) : seul le texte sous la boussole (`Boussole.Viser(But, Mission)`)
dit quoi faire ; les répliques des étapes sont vides, les gestes sont expliqués par `mission`, les achats par `EtapeAchat.lieu`.
Les dialogues de Stanley viendront plus tard. [F9] passe l'étape.

Ordre (boucle « gérer / acheter / entretenir / vendre », fixé par `OrdonnerSuiteTutoriel` dans `AjoutMagasinsSuite.cs`) :

| # | Objet / classe | Ce qui se passe | Réussi quand |
|---|---|---|---|
| 1 | `EtapeTerrain` | John reçoit **110 €** (`argentRecu`), inventaire vidé (`ViderLInventaire`, dans `Debloquer`), achète le terrain à la pancarte « À VENDRE » ([E], `PanneauTerrain`, 40 €) : la clôture monte, la maison arrive | `PanneauTerrain.Achete` |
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

- Budget : terrain 40 + poule 40 + sac 10 + panier 10 + seau 50 = 150 € ; à revérifier avec `argentRecu` (110 € annoncés, l'ancien
  total sans terrain était 110).
- **Horaires** (`HorairesTutoriel`) : la suite commence à `heureDepart` des réglages, le temps n'est pas bloqué. Magasin fermé
  (`HorairesOuverture`) : la mission d'achat ou de vente devient « Aller dormir [E] », la boussole mène au lit ; dormir rouvre les magasins.

### Les deux magasins de la ville
`MettreAJourSuiteTutoriel` (`AjoutMagasinsSuite.cs`) : un `MenuBoutiqueTutoriel` (`Scripts/UI`) par PNJ, avec `vend` et `titreMagasin` :
- Reed, devant « REED FEED & SUPPLY » (`MarchandAlimentation`, `MenuBoutiqueAlimentation`) : poule, sac de 5 kg, rachat des œufs.
- Quincaillerie, devant « BECKWOOD HARDWARE » (`MarchandMateriel`, `MenuBoutiqueMateriel`) : panier, seau.
- Articles grisés tant que le terrain n'est pas acheté (champ `terrain`). La boutique ne vend pas le terrain.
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
  - « Ton terrain : tout remettre à la place calculée (écrase mes déplacements) » (`ToutRemettreTonTerrain`) : oublie les emplacements
    gardés et recalcule tout (annulable).
  - Il n'y a plus de menu « refaire la petite propriété » ni « clôture sur les piquets » : `RefaireTonTerrain` est appelée par la mise à
    jour quand la propriété manque. (Le message console de `CompleterTonTerrain` cite encore l'ancien menu.)

### Clôture et pancarte
- `PanneauTerrain` (`Scripts/Commerces`, `IInteractif` sur la pancarte) : `Prix`, `Achete`, `AcheterGratuitement()` pour [F9].
- `ClotureTerrain` (sur « Cloture du terrain », lié aux piquets « Piquets Ton terrain » et au matériau « ClotureBlanche ») : ses
  propres réglages (matériau, poteau, lisses, `ecartMaxLisses` 6 m, `delaiEntreSections`, `dureeMontee`). À l'achat, `Former()`
  construit **un poteau enfant de chaque piquet** à sa position réelle du moment (`ConstruireSurLesPiquets`), relie deux piquets
  voisins ≤ 6 m par deux lisses (pas de lisse sur un grand trou : route, chemin), cache bois et tête des piquets
  (`CacherLesPiquets`) et fait monter les sections une à une. Un piquet déplacé à la main : la clôture suit sans rien relancer.
  Anciens piquets décalés : signalé en console, pose sur le bois visible.
- La maison du terrain (lit + PC) se construit aussi à l'achat : voir `Docs/Ferme.md` (`MaisonDuTerrain`, `PoserMaisonDuTerrain`).

## Comment la suite est posée

- `ConstructeurScene.PoserTonTerrainEtLaSuite()` (`Editor/Migrations/ToutMettreAJour.cs`) : `AjouterDepartApresTutoriel` →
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
`Acheteur.ImposerPrix`). [F9] (`touchePasserEtape`) ; Walt avance l'argent qui manque (`Argent.Preter`). Réglages encore dans
ReglagesRanch (section Tutoriel).
