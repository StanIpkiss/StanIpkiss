# Système : l'horloge, le jour et la nuit, la pause, la sauvegarde

Dossier : `Assets/Ranch/Scripts/Systeme/` (`Temps`, `CycleJourNuit`, `Pause`, `Sauvegarde`).
Générateur : `ConstructeurJourNuit` (soleil, lune, ciel procédural, lit, bilan, heure).
Relu le 2026-12-16 (commerces du joueur retirés : `Partie.commerces` n'existe plus, ignoré dans les anciennes parties) ; 2026-12-02 (audit : chevaux de la scène vendus) ; 2026-11-18 (messages du téléphone sauvés, nom des jours) ; avant : 2026-11-17 (corrections de l'audit : terrains Fox, véhicules achetés, coffres posés, équipement du cheval, garde-robe, prêt, passage tutoriel → carte ;
puis relecture : copie de la partie de la carte avant celle du tutoriel, reprise coupée, John déjà placé, clé d'EditorPrefs morte retirée).

## LatenceAudio (tampon audio)

- `Scripts/Systeme/LatenceAudio.cs` : au lancement (`RuntimeInitializeOnLoadMethod`, avant la scène), le tampon audio passe à `ReglagesRanch.tamponAudio`
  (section « Son » ; 0 : celui du projet) avec `AudioSettings.Reset` ; en cas d'échec, le tampon d'avant est remis ; la console dit le tampon obtenu. Vaut pour tous les sons.
- Pourquoi : avec le réglage du projet (« Best performance », 1024 × 4 à 48 kHz), un son partait jusqu'à 85 ms après la demande (sabots en retard sur le contact).
- **Tampon choisi : 512** (Benjamin). 256 grésillait en Play dans l'éditeur (paquet de ~5 ms pas prêt à temps quand une image est lourde) ; 512 : ~31 ms de retard
  total (calculé), jugé acceptable. Repères : < 20 ms inaudible, 20-40 ms rarement remarqué, > 40-50 ms le son traîne. Si ça grésille encore : 1024, ou mieux,
  programmer les sabots en avance (`PlayScheduled` part aujourd'hui à `dspTime + 0,01`).
- **À faire avant d'exporter le jeu** : dans un jeu exporté, `LatenceAudio` tourne avant le chargement de `ReglagesRanch` et prend 256 (grésillement). Rendre la
  valeur lisible à ce moment (petit fichier ou `Resources` copié à l'export).
- Piège : changer le réglage du projet par code (essayé) ne s'applique pas au son déjà lancé.

## Temps — l'horloge unique (`[DefaultExecutionOrder(-100)]`)

- `DeltaMinutes` = `Time.deltaTime / 60` : **toutes les durées des réglages sont en minutes réelles**. Tout ce qui
  évolue lit `DeltaMinutes` (s'il a un lien vers l'horloge, comme `Paturage`) ou `Temps.MinutesEcoulees` (statique ;
  sans horloge dans la scène, le temps réel). Exécutée avant les autres scripts.
- L'heure du jour : `Heure` (0 à 24) avance de 24 h en `minutesParJour` (15 min réelles par défaut) ; départ
  `heureDepart`. `Jour` (commence à 1), `JoursEcoules`.
- **Minuit** : l'heure se bloque à 24 (`Minuit`) tant que le joueur n'a pas dormi. Le reste du ranch continue de vivre.
- `HeureFigee` : l'heure n'avance plus (cinématiques, tutoriel) ; le ranch, lui, continue.
- `Temps.Maintenant` (statique) : l'heure absolue (jour × 24 + heure), pour les échéances ; `Temps.MinutesJusqua(heure)` : les minutes réelles à
  jouer d'ici là, sans les nuits dormies.
- `Dormir()` : `Jour++`, `Heure = heureReveil`. Seule l'horloge saute : les bêtes, l'herbe et l'eau n'avancent pas
  pendant la nuit sautée.
- `HeureAffichee`, `FormatHeure(h)` (« 06:30 »), `Duree(jours)` (« 1 an, 2 semaines et 3 jours »), `Restaurer`.
- Deux horloges dans une scène : avertissement, seule la dernière compte.

## CycleJourNuit (sur la lumière directionnelle « Soleil »)

- Le soleil suit l'heure : lever à l'est (`heureLeverSoleil`), passage au sud (`inclinaison`), coucher à l'ouest
  (`heureCoucherSoleil`). Couleur orangée près de l'horizon (`couleurHorizon`), intensité nulle la nuit.
- La nuit : une `lune` (lumière bleutée sans ombres), la lumière ambiante (Trilight, Flat ou Skybox) et l'exposition
  du ciel s'assombrissent (copie du matériau de ciel : l'asset n'est pas modifié).

## Pause (classe statique)

`Pause.Demander(objet)` / `Pause.Liberer(objet)` : `Time.timeScale = 0` tant qu'au moins un demandeur la tient (deux
écrans ne se marchent pas dessus). Remise à zéro à chaque Play. Utilisée par l'écran du bilan de la journée.
Les menus et animations qui doivent marcher en pause utilisent `Time.unscaledDeltaTime` (coffres, flou, messages).

## Sauvegarde

- Liens perdus (2026-11-17) : sans `joueur` relié, il est retrouvé au lancement (avertissement) ; sans `vehiculeJoueur`, l'objet
  « Pick-up du joueur ». (La carte principale avait perdu les deux : [F5] et le chargement plantaient.)
- Un fichier JSON par scène : `Application.persistentDataPath/sauvegarde_<scène>.json`. Écrit sur [F5]
  (`toucheSauvegarde`), relu une image après le lancement (quand tout le monde a fait son Start).
- Le statut social du joueur (`Partie.statutSocial`, -1 = ancienne sauvegarde ; voir `StatutSocial.md`).
- **Le véhicule de John** (2026-11-18, Benjamin : « à la fin du tutoriel, le joueur doit avoir un véhicule à lui ; quand il sauve, il ne
  disparaît pas ») : dans une carte de la dette sans « Pick-up du joueur », `CreerVehiculeJoueur` le crée au lancement (prefab
  `ReglagesRanch.prefabVehiculeJoueur` = PickUp4x4, rempli tout seul) à 6 m à droite du repère `DepartApresTutoriel`, puis la sauvegarde
  le replace (`vehiculeJoueurSauve`). Un pick-up posé dans la scène (outil « Ton terrain : garer le pick-up du joueur devant ») passe avant.
- **Le contenu des rangements** (coffres, coffres des poulaillers, armoires ; 2026-11-18) : `Partie.stockages`, voir `Stockage.md`.
- **Propriétés de même nom** (2026-11-18) : au chargement, les lignes sauvées d'un même nom sont réunies et vont dans la vraie zone
  (`ZoneRanch.Principale` : celle d'un PC actif), les doublons sont vidés (avant : chaque ligne écrasait toutes les zones de ce nom, la
  dernière, vide, effaçait le poulailler acheté). La carte principale a 14 « Zone de ton terrain » et 14 maisons de Ton terrain (13 cachées).
- **[F10] › Charger montre la sauvegarde [F5]** en premier (« Sauvegarde rapide [F5] », `ResumePartie.automatique` : chargeable, ni
  écrasée ni supprimée par le menu), puis les parties nommées. Chaque ligne montre aussi le **temps de jeu** (2026-11-18) : [F5] et la
  partie transmise par le tutoriel gardent maintenant les statistiques du suivi (`AvecPlaytest`), et le chargement automatique au Play
  les reprend (`PlaytestTracker.Restaurer`), comme « Charger ».
- Les **véhicules de la scène que John a conduits** (2026-11-18, Benjamin : « je n'arrive pas à sauver le pick-up que j'ai pris à
  Stanley » ; ni le sien, ni achetés, ni quad ni citerne) : `Vehicule.ConduitParLeJoueur` (posé en montant), `Partie.vehiculesConduits`
  (chemin dans la hiérarchie, place, au volant) ; remis où il les a laissés, John remis au volant s'il a sauvé en conduisant.
- Les messages du téléphone, reçus et lus (`Partie.messagesRecus`, `messagesLus`, 2026-11-18 ; voir `Telephone.md`) ; les tâches
  éteintes par le joueur (`Partie.tachesCachees`, voir `UI.md`). `Temps.NomDuJour(jour)` : jour 1 = lundi.
- Écriture sûre : fichier `.tmp`, puis `File.Replace` en gardant la version précédente en `.bak` ; un fichier
  illisible est copié en `.illisible` et la partie repart de la scène (le `.bak` est essayé). Une erreur pendant la
  restauration est signalée (« Sauvegarde chargée en partie »).
- `ReglagesRanch.sauvegardeActive` décoché : rien n'est lu ni écrit. Menu « Ranch > Effacer les sauvegardes ».
- (2026-12-16) Le fumier (tas, herbe par endroits, bac, fourche) est sauvé : voir `Fumier.md`. La scène d'essai NegociationBoucherie a une Sauvegarde, jamais relue au lancement.
- **Scènes avec un composant Sauvegarde** : RanchTest et Niveau1 (relue au lancement), BacASable (`chargerAuLancement`
  décoché : chaque Play repart à neuf, seule la partie choisie dans le menu [F10] est relue) et **CartePrincipale** (2026-11-16,
  pour la tranche jouable ; choix de Benjamin : le Play REPREND la dernière sauvegarde, [F5], [F10] parties nommées) : posée par
  « Carte › Brancher la sauvegarde (carte principale) » (`ConstructeurScene.BrancherSauvegardeCarte`, relançable : refait les liens) ;
  « Nouvelle partie » efface la sauvegarde automatique. Pas relue non plus (sans être effacée) : à l'arrivée depuis le tutoriel quand
  sa partie n'a pas pu être transmise (`ArriveeApresTutoriel.SuiteActive`, `Sauvegarde.PartieNeuve`). (La clé d'EditorPrefs
  `Ranch.SansSauvegardeAuProchainPlay` n'était plus jamais posée : retirée le 2026-11-17.)
  Partie qui démarre sans rien charger : la garde-robe repart de celle de départ (`GardeRobe.RepartirDeZero`).
  Robustesse (2026-11-17) : une erreur en passant les étapes du tutoriel est signalée et n'arrête que cette avance
  (`AvancerSuiteSansErreur`), et `Reprise` / l'écran noir sont toujours remis (try/finally, et `OnDisable` si l'objet est désactivé
  en pleine reprise : la coroutine s'arrête alors sans son finally ; `PlaytestTracker` n'attend la reprise que 30 s réelles au plus) ; une erreur en rassemblant la partie à
  [F5] (ou dans « Sauvegarder » de [F10]) est signalée (« Échec de la sauvegarde ») et rien n'est écrit ; « Partie sauvegardée » ne
  s'affiche que si le fichier est écrit ; `Propriete` non reliée est cherchée dans la scène pour recréer les terrains posés. `MenuPartie` et `PlaytestTracker` se posent aussi dans la carte principale.
  Elle n'a ni camionnette ni grange : la sauvegarde s'en passe (champs nuls). Le troupeau sauvé / remplacé = les bovins qui ont un
  pâturage (les bêtes du marché restent). **Sans** : Tutoriel (qui a ses propres sauvegardes, voir Tutoriel.md) : copie de la carte
  principale, il en hérite le composant, qui se coupe tout seul dans une scène qui a la `CinematiqueArrivee`.
  **Du tutoriel à la carte** (`Sauvegarde.TransmettreA(scène)`, appelée par `EtapeVisiteHill` à la fin du générique) : la Sauvegarde
  (coupée) de la scène du tutoriel construit la partie et l'écrit **comme sauvegarde automatique de la carte** (`sauvegarde_<carte>.json` :
  elle remplace la partie de la carte qui s'y trouvait), puis `DemanderChargement` : la carte la relit à son ouverture.
  **L'ancienne partie de la carte est d'abord COPIÉE** (2026-11-17, relecture : le `.bak` seul la perdait si on rejouait le tutoriel puis
  [F5]) : à côté de la sauvegarde, dans `Application.persistentDataPath` (sur Windows :
  `%USERPROFILE%\AppData\LocalLow\<société>\<produit>\`), sous le nom `sauvegarde_<carte>.avant-tutoriel_<aaaa-MM-jj_HH-mm-ss>.json`
  (jamais d'écrasement ; les **10 dernières** sont gardées, la console donne le chemin de chaque copie). **Pour la reprendre** : Play
  fermé, renommer la copie en `sauvegarde_<carte>.json` (mettre de côté celle qui y est). Copie impossible : rien n'est transmis
  (erreur dans la console, l'ancienne partie reste intacte). « Effacer les sauvegardes » ne touche jamais ces copies
  (`.avant-tutoriel_` exclu) ; à supprimer à la main si besoin.
  Faux (pas de Sauvegarde, sauvegarde coupée, réglages introuvables, erreur en construisant, en copiant ou en écrivant) : `EtapeVisiteHill`
  le signale par une erreur dans la console et la carte s'ouvre sur une partie neuve. À l'arrivée, **c'est `ArriveeApresTutoriel` qui place
  John** devant son terrain : tant qu'il n'a pas fini (`PlacementEnAttente`) et que la carte a son repère (`VaPlacerJohn`), ou s'il l'a
  déjà placé dans cette scène (`JohnPlace`, remis à faux à chaque scène chargée), la restauration ne touche ni à la place de John ni au
  volant ; lui attend la fin de la reprise (`Sauvegarde.Reprise`, 20 s au plus) avant de le poser.
  Les réglages non reliés sont pris dans `ReglagesRanch.Charges` (aucun : erreur, rien n'est lu ni écrit).
  **Le pick-up du joueur** (2026-11-16, Benjamin : « si au départ le joueur a un véhicule, mets le pick-up ») : « Carte › Poser le
  pick-up du joueur ici » pose le PickUp4x4 (« Pick-up du joueur ») à l'objet sélectionné ou au centre de la vue ; Benjamin le place ;
  la sauvegarde le garde (`vehiculeJoueur` : position, rotation ; `vehiculeJoueurSauve` faux dans une ancienne sauvegarde). Sauvé en
  conduisant son pick-up : John est remis au volant (`joueurAuVolant`, `Vehicule.MettreAuVolant`, sans la portière) ; dans un autre
  véhicule : à côté de la portière. Au volant, l'objet tenu est rangé (`InventaireJoueur.RangerPourMonter`) et repris en
  descendant ; la sauvegarde garde sa case (`CaseASauver`).
  **La suite du tutoriel et « Ton terrain »** (étape 2, 2026-11-16) : la sauvegarde garde le nom de l'étape de la suite en cours
  (`etapeSuite`, « fin » si tout est fait ; chaîne donnée par `EtapeAvecStanley.SuiteDuTutoriel()`) et les pancartes de terrain
  achetées (`terrainsAchetes`). Au chargement, AVANT le reste : écran noir (`Sauvegarde.Reprise`), les étapes d'avant sont passées
  d'office comme [F9] (terrain acheté, PC vu, objets offerts, poule posée, abreuvoir et mangeoire remplis…), l'étape sauvée recommence
  depuis son début ; puis argent, heure, objets, position remplacent ce que les étapes ont donné (les 110 € ne sont plus redonnés).
  Pendant la reprise : pas d'annonce (`InventaireJoueur.Annoncer` se tait), clôture et maison posées sans animation
  (`ClotureTerrain.Former(true)`, `MaisonDuTerrain.Livrer(true)`). Une pancarte sauvée achetée mais pas encore achetée par les étapes
  l'est ensuite (`AcheterGratuitement`), avant la disposition (la maison peut avoir été déplacée au PC).
  **Les poules et poulaillers** (étape 3, 2026-11-16, toutes scènes à sauvegarde) : voir « Ce qui est sauvegardé ». Ils sont remis
  APRÈS les étapes passées du tutoriel : la sauvegarde remplace ce qu'elles ont mis (poule offerte, eau, graines, œufs).

- **La garde-robe du joueur** (`GardeRobe`, Scripts/Joueur ; vêtements possédés et tenue portée) **va avec la partie** depuis le
  2026-11-17 : gardée en mémoire pendant le Play, sauvée dans la `Partie` ([F5], [F10], passage tutoriel → carte), remise au chargement ;
  une nouvelle partie repart de la garde-robe de départ (ce que porte la fiche de base). L'ancien fichier global
  `persistentDataPath/garde_robe.json` n'est plus écrit : il n'est relu que pour une ancienne sauvegarde sans garde-robe. Le réglage
  « Sauver la garde-robe dans l'éditeur » (ReglagesRanch > Vêtements) ne sert plus : gardé (valeur sérialisée) mais caché de
  l'inspecteur. Menu « Effacer la garde-robe du joueur » retiré. La tenue faite pour le Play (copie de la fiche) est détruite quand
  une partie est chargée ou recommencée.

### Ce qui est sauvegardé (classe `Partie`, version 3 : quatre niveaux de pâturage, les anciennes sont converties par `ConvertirNiveauxDePaturage`)
- L'argent, le bilan du jour et ce qui reste du prêt (`pretRestant`, `Argent.Preter` : Walt) ; le jour et l'heure.
- La garde-robe (`gardeRobe`, `GardeRobe.Donnees`).
- La position du joueur ; le pick-up (position, place de garage, benne) ; le stock de la grange ; le quad (position,
  remorque) et la voiture citerne (position, eau) de la scène s'ils sont achetés.
- Les **véhicules achetés en boutique** (`VehiculeSauve`, 2026-11-17) : nom du modèle exposé (le véhicule en vitrine, copié à l'achat),
  nom dans la liste du joueur, place ; eau de la cuve, foin de la remorque du quad. Recréés par `Boutique.RecreerVehicule` (même copie
  que l'achat, sans payer) après avoir retiré ceux déjà là ; le quad, la citerne et le pick-up gardés à part ne sont pas comptés deux fois.
  Une remorque accrochée est recréée à sa place, décrochée.
- Les **terrains achetés à l'agence des Fox** (`terrainsFox`, nom de l'objet `TerrainAVendre`) : remis achetés sans payer
  (`TerrainAVendre.Acheter` ne débite rien) ; `ProprietesJoueur` les retrouve comme lieux de livraison.
- Les **coffres achetés et posés** (`CoffreSauve` : taille, place, poulailler, propriété s'il est rangé au stock) : recréés
  (`CoffrePose.Recreer`, comme `PoseObjets` les pose), recalés contre le grillage de leur poulailler (`AccrocherAuPoulailler`) ou
  rangés au stock. Leur contenu, non.
- La disposition faite au PC : chaque `Deplacable` (position, rotation, par son nom), les terrains achetés posés
  (`TerrainSauve` : nom, niveau, position), et par propriété les terrains en attente et les éléments rangés.
- Les objets du joueur (`ObjetSauve`) : chaque case de l'inventaire et la case en main, plus ce qui est posé dans le
  monde (seaux, bonbonnes, brouettes, paniers, sacs, cigarettes, lassos) avec leur contenu (eau, lot de foin, œufs,
  graines, reste de cigarette).
- **Selles, brosses, licols, longes** (2026-11-17, `equipementsSauves`) : ceux de la scène (notés en tête de `Start`) ne sont JAMAIS
  sauvés : ils restent ou retournent à leur place de départ (pas de double). Ceux ACHETÉS (absents au lancement) sont sauvés comme les
  autres objets (case ou place au sol) et recréés par `InventaireJoueur.Nouveau`. Sur un cheval (selle portée, longe attachée) : non
  sauvés. Une selle achetée accrochée à un support revient posée à la même place, sans le support. Ancienne sauvegarde : une brosse, un
  licol ou une longe sauvé est ignoré (c'était celui de la scène ; avant, il revenait en « objet à poser » fantôme).
- L'herbe de la carte broutée (`herbeBroutee` : terrain, case, âge de la repousse).
- Chaque pâturage (même rangé) : herbe, eau et place de l'abreuvoir d'origine, abreuvoirs posés en plus (position
  locale, eau, genre, stock de citerne), râtelier (grand ou non, contenu).
- Les tas des fournisseurs ; le troupeau de bœufs (`BeteSauvee` : numéro, sexe, pâturage, position, jauges, poids,
  âge, gestation, repos, cumuls de qualité). Les bêtes sauvages ne le sont pas.
- Les poulaillers (`PoulaillerSauve`, `poulesSauvees` faux = ancienne sauvegarde : ceux de la scène restent) : achetés à l'agence
  (rang 1-3, recréés à leur place depuis `Propriete.ModelePoulailler`, Propriete cherchée dans la scène si le champ est vide) ou de la
  scène (par leur nom) ; par nid le nombre d'œufs et l'œuf qui couve (minutes avant éclosion) ; mangeoires (graines) et abreuvoirs
  (eau), ceux d'origine par leur rang dans la liste, ceux posés par le joueur recréés (modèle des réglages retrouvé par son nom, place
  dans le repère du poulailler) ; les poulaillers achetés en attente dans chaque propriété.
- Les poules (`PouleSauvee`, `Poule.Sauver` / `PreparerRestauration`) : poulailler, place, faim, soif, santé, poids, âge (poussin),
  ponte, échappée. Dans les bras ou dans un véhicule : sauvée dans son poulailler ; tout juste achetée (sans poulailler) : devant John.
  Les poules de la scène sont détruites et recréées du modèle d'un poulailler (`Poulailler.ModelePoule`). Les œufs par terre aussi.
- Une nourriture introuvable dans le champ « Nourritures » est cherchée parmi celles chargées (les graines des sacs).

### Ce qui n'est PAS sauvegardé (à jour le 2026-11-26)
**Règle du 2026-11-26 (Benjamin, CLAUDE.md)** : une mécanique validée est forcément sauvegardée, dans le même travail. Cette liste doit rester vide
de tout ce qui compte.
- Voulu : le tuyau d'arrosage (il retourne à son poste) ; la selle, la brosse, le licol et la longe DE LA SCÈNE à leur place (ceux portés par un
  cheval y restent : `equipementsCaches`) ; une remorque à bétail de la scène (une achetée est sauvée, décrochée) ; une longe attachée revient
  détachée ; un mini-jeu en cours ; l'approche d'un cheval sauvage (calme, tension) ; la position des habitants (ils
  reprennent leur journée).
- Pas encore (2026-11-26, à décider) : les affaires déjà dénoncées (`Delits.connus` : une même affaire peut recoûter du statut),
  l'apparence tirée au hasard des PNJ (un employé change de tête), la vie du joueur et des PNJ (pleine au chargement), portes et fenêtres
  (état de départ), un homme des Hill K.O. (debout), une voiture volée forcée (refermée), une visite chez un patron en cours.
- L'état du tutoriel de la ferme de Stanley (il a ses propres sauvegardes, `SauvegardeTutoriel`, sans la garde-robe ; la suite dans la
  carte principale, elle, est sauvée).

### Sauvés depuis le 2026-11-25 / 26
- **Employés** (`EmployeSauve`, voir `Employes.md`) ; ce qu'ils portent, dans le rangement où ils l'ont pris.
- **Chevaux** (`ChevalSauve`, `Chevaux/ChevalSauvegarde.cs`) : place, faim, soif, santé, endurance, sauvage ou non, morphologie, race, sexe,
  âge, compétences et fatigue (`EducationCheval.Sauver`), saleté et humidité par zone (`Salissure.Sauver`), pelage (`Pelage.Restaurer`), licol,
  selle (celle de la scène reprise sur son support, ou une achetée refaite). Chacun retrouvé par chemin et nom, sinon nom au plus près.
  Joueur sauvé en selle : posé à côté de son cheval. Les chevaux DE LA SCÈNE vendus (`Partie.chevauxVendus`, « chemin|nom », audit
  2026-12-02) sont retirés au chargement ; un cheval acheté vendu n'est simplement plus dans la sauvegarde.
  **La séance d'éducation en cours** (Benjamin : « très important ») reprend au chargement (`EducationCheval.ReprendreSeance`) : il faut
  retourner sur son lieu ; ce qui était fait est gardé (manches et leurs résultats ; objets atteints et erreurs ; prises et erreurs ; ballons
  rentrés, remis dans l'enclos, et le temps restant). Pas gardé : un cabrage ou un lancer en plein milieu (refait), les cabrages tirés au sort.
  Le lasso prêté par « Tenir la corde » n'est pas sauvé dans l'inventaire (la séance reprise en redonne un).
- **Vol de bêtes en cours** (`volsHill[2]`) : il reprend par la route 4 s après le chargement ; une bête dans leur remorque est sauvée dans
  son pâturage, sauf s'ils étaient déjà partis avec (elle est perdue).
- **Mémoire des PNJ** (`memoirePnj`, `MemoirePnj.ToJson`).
- **Box de l'écurie** (`BoxSauve`) : foin et amélioration du râtelier, eau du bac. **Barrières** (`BarriereSauvee`) : ouvertes ou fermées,
  retrouvées à leur place (0,75 m).
- **Bêtes du joueur sans pâturage** (`Bovin.AuJoueur` : achetée, apprivoisée, ou passée par un de ses pâturages) : sauvées et reprises là où
  elles étaient (avant, perdues). Les bêtes du marché ne le sont jamais.
- **Bête sauvage de la scène apprivoisée** (`BeteSauvee.cheminSauvage`) : au chargement, c'est une copie d'ELLE qui revient (son modèle, le
  taureau noir…), plus sauvage, et la sauvage de la scène s'en va (avant : une vache ordinaire + la sauvage en double).
- Employés et chevaux sont repris une image après le reste (`RestaurerApres`).
### Le chargement
0. (Carte principale) les étapes de la suite du tutoriel d'avant celle sauvée sont passées d'office, sous un écran noir.
1. Argent, jour, heure ; terrains achetés à leur pancarte. 2. La disposition d'abord (elle emmène ce qu'elle contient), terrains posés (`Instantiate` du
modèle de leur niveau, `MarquerAchete`), propriétés. 3. Joueur, pick-up, stock, benne. 4. Les objets : ceux de la
scène sont d'abord rangés puis réutilisés un à un pour chaque objet sauvé de leur sorte ; s'il en manque, on en copie.
5. Quad, citerne, véhicules achetés. 6. Pâturages (abreuvoirs posés recréés par `PoseObjets.AjouterAbreuvoir`). 6 bis. Poulaillers,
œufs par terre, poules, puis coffres posés. 7. Tas.
(1 : argent et prêt, garde-robe, terrains des pancartes puis terrains des Fox.)
8. Le troupeau de départ est détruit et remplacé (`Instantiate(modele)` + `PreparerRestauration`), puis
`Paturage.ReprendreNumeros`.

### Compatibilité
Les anciennes sauvegardes se relisent : `version` 1 (un seul seau, une seule brouette, terrains dans le pick-up),
booléens `paniersSauves`, `sacsSauves`, `cigarettesSauvees`, `lassosSauves` (faux dans une sauvegarde plus ancienne :
les objets de la scène restent où ils sont), `abreuvoirPlace`, `jour` à 0. Depuis le 2026-11-17 : `pretRestant` 0, `terrainsFox`
vide, `vehiculesAchetesSauves`, `coffresSauves`, `equipementsSauves` et `gardeRobeSauvee` faux (rien de recréé ; garde-robe : l'ancien
fichier global). Pour ajouter une donnée : un nouveau champ avec une valeur par défaut qui veut dire « absent ».

### Les parties sauvegardées à la main (menu de partie, Bac à sable)
`MenuPartie` (`Scripts/UI/`, se pose seul dans BacASable) : **[F10]** ouvre un menu IMGUI (le jeu est en pause) à trois onglets :
« Cette partie » (infos du suivi de partie : argent de départ, dépensé, gagné par source, temps de jeu, achats avec leur
minute), « Sauvegarder » (on donne un nom : `Sauvegarde.SauverSous`), « Charger » (la liste, avec les mêmes infos pour la partie
choisie ; `Sauvegarde.Lister`, `Supprimer`). Une partie = un JSON dans `persistentDataPath/Parties/<scène>/` : la `Partie`
habituelle + `nom`, `dateSauvegarde` et les statistiques (`SessionPlaytest`, voir Playtest.md). **Charger** : `Sauvegarde.
DemanderChargement(fichier)`, le suivi reprend avec les statistiques de la partie (`PlaytestTracker.Restaurer`), la scène est
rechargée (`LoadSceneInPlayMode` dans l'éditeur) et `Sauvegarde.Start` relit ce fichier au lieu de la dernière sauvegarde.
Mêmes limites que la sauvegarde du jeu (voir « Ce qui n'est PAS sauvegardé » : la selle de la scène ou le pistolet en main à la
sauvegarde n'est pas enregistré, et au chargement ils retournent à leur place).

## Menus de test et argent

- `Commun/OutilsMenusDebug.cs` : `ScenesRanch.BacASable`, `PoseAutomatique.Abonner<T>` (pose un composant tout seul dans les scènes voulues : MenuPartie, PlaytestTracker, SauvegardeTutoriel, ArriveeApresTutoriel), `JoueurFigePourMenu` (souris libre, regard bloqué, pause : ouvrir/fermer un menu IMGUI) et `Formats.Duree`.
- `Argent` : l'argent prêté (`Preter`) est suivi à part (`pretRestant`) : le dépenser ne pèse pas sur le bilan de la journée ; il est sauvé avec la partie (`Argent.Restaurer(solde, bilan, resteDuPret)`, 0 par défaut). `Preparer` ne se marque « prête » que si les réglages sont chargés.
- `PlaytestTracker.SessionCourante` n'est recalculée que 2 fois par seconde au plus ; `SauvegardeTutoriel` cherche ses moments une fois à l'ouverture du menu.

## Écraser une sauvegarde

- **Menu de partie [F10] (Bac à sable)**, onglet « Sauvegarder » : « Enregistrer comme nouvelle sauvegarde », puis la liste des sauvegardes existantes : choisir l'une remplit le champ avec son nom ; le bouton « Écraser … avec cette partie » demande un second clic (« Cliquer encore pour écraser »). `Sauvegarde.SauverSous(nom, fichierAEcraser)` écrit dans le fichier existant (l'ancien reste en `.bak`).
- **Sauvegardes du tutoriel [F10]**, écran « Sauvegarder » : même principe, liste « Ou remplacer une sauvegarde » (second clic pour confirmer). Pas de `.bak` ici.
