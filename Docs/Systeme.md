# Système : l'horloge, le jour et la nuit, la pause, la sauvegarde

Dossier : `Assets/Ranch/Scripts/Systeme/` (`Temps`, `CycleJourNuit`, `Pause`, `Sauvegarde`).
Générateur : `ConstructeurJourNuit` (soleil, lune, ciel procédural, lit, bilan, heure).
Relu le 2026-11-16 (sauvegarde de la carte principale, étape 2 : suite du tutoriel et « Ton terrain »).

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
- Écriture sûre : fichier `.tmp`, puis `File.Replace` en gardant la version précédente en `.bak` ; un fichier
  illisible est copié en `.illisible` et la partie repart de la scène (le `.bak` est essayé). Une erreur pendant la
  restauration est signalée (« Sauvegarde chargée en partie »).
- `ReglagesRanch.sauvegardeActive` décoché : rien n'est lu ni écrit. Menu « Ranch > Effacer les sauvegardes ».
- **Scènes avec un composant Sauvegarde** : RanchTest et Niveau1 (relue au lancement), BacASable (`chargerAuLancement`
  décoché : chaque Play repart à neuf, seule la partie choisie dans le menu [F10] est relue) et **CartePrincipale** (2026-11-16,
  pour la tranche jouable ; choix de Benjamin : le Play REPREND la dernière sauvegarde, [F5], [F10] parties nommées) : posée par
  « Carte › Brancher la sauvegarde (carte principale) » (`ConstructeurScene.BrancherSauvegardeCarte`, relançable : refait les liens) ;
  « Nouvelle partie » efface la sauvegarde automatique. Pas relue non plus (sans être effacée) : à l'arrivée depuis le tutoriel
  (`ArriveeApresTutoriel.SuiteActive`) et après le bouton « TOUT LANCER : la suite » (EditorPrefs `Ranch.SansSauvegardeAuProchainPlay`,
  lu une fois). `MenuPartie` et `PlaytestTracker` se posent aussi dans la carte principale.
  Elle n'a ni camionnette ni grange : la sauvegarde s'en passe (champs nuls). Le troupeau sauvé / remplacé = les bovins qui ont un
  pâturage (les bêtes du marché restent). **Sans** : Tutoriel (qui a ses propres sauvegardes, voir Tutoriel.md) : copie de la carte
  principale, il en hérite le composant, qui se coupe tout seul dans une scène qui a la `CinematiqueArrivee`.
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

- **La garde-robe du joueur** a sa propre sauvegarde, valable dans toutes les scènes : `persistentDataPath/garde_robe.json`
  (`GardeRobe`, Scripts/Joueur ; vêtements possédés et tenue portée), écrite à chaque achat ou changement de tenue, dans le jeu seulement : dans l'éditeur, rien sur le disque sauf « Sauver la garde-robe dans l'éditeur » coché (ReglagesRanch > Vêtements) (voir Pnj.md).

### Ce qui est sauvegardé (classe `Partie`, version 2)
- L'argent et le bilan du jour ; le jour et l'heure.
- La position du joueur ; le pick-up (position, place de garage, benne) ; le stock de la grange ; le quad (position,
  remorque) et la voiture citerne (position, eau) s'ils sont achetés.
- La disposition faite au PC : chaque `Deplacable` (position, rotation, par son nom), les terrains achetés posés
  (`TerrainSauve` : nom, niveau, position), et par propriété les terrains en attente et les éléments rangés.
- Les objets du joueur (`ObjetSauve`) : chaque case de l'inventaire et la case en main, plus ce qui est posé dans le
  monde (seaux, bonbonnes, brouettes, paniers, sacs, cigarettes, lassos) avec leur contenu (eau, lot de foin, œufs,
  graines, reste de cigarette).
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

### Ce qui n'est PAS sauvegardé
Le contenu des coffres et armoires (dont ceux des poulaillers) ; les
employés (embauche, paie, rôles, matériel) ; les chevaux ; la remorque à bétail ; l'état du tutoriel de la ferme de Stanley (il a
ses propres sauvegardes ; la suite dans la carte principale, elle, est sauvée).

### Le chargement
0. (Carte principale) les étapes de la suite du tutoriel d'avant celle sauvée sont passées d'office, sous un écran noir.
1. Argent, jour, heure ; terrains achetés à leur pancarte. 2. La disposition d'abord (elle emmène ce qu'elle contient), terrains posés (`Instantiate` du
modèle de leur niveau, `MarquerAchete`), propriétés. 3. Joueur, pick-up, stock, benne. 4. Les objets : ceux de la
scène sont d'abord rangés puis réutilisés un à un pour chaque objet sauvé de leur sorte ; s'il en manque, on en copie.
5. Quad, citerne. 6. Pâturages (abreuvoirs posés recréés par `PoseObjets.AjouterAbreuvoir`). 6 bis. Poulaillers, œufs par terre,
poules. 7. Tas.
8. Le troupeau de départ est détruit et remplacé (`Instantiate(modele)` + `PreparerRestauration`), puis
`Paturage.ReprendreNumeros`.

### Compatibilité
Les anciennes sauvegardes se relisent : `version` 1 (un seul seau, une seule brouette, terrains dans le pick-up),
booléens `paniersSauves`, `sacsSauves`, `cigarettesSauvees`, `lassosSauves` (faux dans une sauvegarde plus ancienne :
les objets de la scène restent où ils sont), `abreuvoirPlace`, `jour` à 0. Pour ajouter une donnée : un nouveau champ
avec une valeur par défaut qui veut dire « absent ».

### Les parties sauvegardées à la main (menu de partie, Bac à sable)
`MenuPartie` (`Scripts/UI/`, se pose seul dans BacASable) : **[F10]** ouvre un menu IMGUI (le jeu est en pause) à trois onglets :
« Cette partie » (infos du suivi de partie : argent de départ, dépensé, gagné par source, temps de jeu, achats avec leur
minute), « Sauvegarder » (on donne un nom : `Sauvegarde.SauverSous`), « Charger » (la liste, avec les mêmes infos pour la partie
choisie ; `Sauvegarde.Lister`, `Supprimer`). Une partie = un JSON dans `persistentDataPath/Parties/<scène>/` : la `Partie`
habituelle + `nom`, `dateSauvegarde` et les statistiques (`SessionPlaytest`, voir Playtest.md). **Charger** : `Sauvegarde.
DemanderChargement(fichier)`, le suivi reprend avec les statistiques de la partie (`PlaytestTracker.Restaurer`), la scène est
rechargée (`LoadSceneInPlayMode` dans l'éditeur) et `Sauvegarde.Start` relit ce fichier au lieu de la dernière sauvegarde.
Mêmes limites que la sauvegarde du jeu (poules, poulaillers, coffres, employés, chevaux, selles et tuyau d'arrosage non sauvés : une selle ou le pistolet en main
à la sauvegarde n'est pas enregistré, et au chargement ils retournent à leur place).

## Menus de test et argent

- `Commun/OutilsMenusDebug.cs` : `ScenesRanch.BacASable`, `PoseAutomatique.Abonner<T>` (pose un composant tout seul dans les scènes voulues : MenuPartie, PlaytestTracker, SauvegardeTutoriel, ArriveeApresTutoriel), `JoueurFigePourMenu` (souris libre, regard bloqué, pause : ouvrir/fermer un menu IMGUI) et `Formats.Duree`.
- `Argent` : l'argent prêté (`Preter`) est suivi à part (`pretRestant`) : le dépenser ne pèse pas sur le bilan de la journée. `Preparer` ne se marque « prête » que si les réglages sont chargés.
- `PlaytestTracker.SessionCourante` n'est recalculée que 2 fois par seconde au plus ; `SauvegardeTutoriel` cherche ses moments une fois à l'ouverture du menu.

## Écraser une sauvegarde

- **Menu de partie [F10] (Bac à sable)**, onglet « Sauvegarder » : « Enregistrer comme nouvelle sauvegarde », puis la liste des sauvegardes existantes : choisir l'une remplit le champ avec son nom ; le bouton « Écraser … avec cette partie » demande un second clic (« Cliquer encore pour écraser »). `Sauvegarde.SauverSous(nom, fichierAEcraser)` écrit dans le fichier existant (l'ancien reste en `.bak`).
- **Sauvegardes du tutoriel [F10]**, écran « Sauvegarder » : même principe, liste « Ou remplacer une sauvegarde » (second clic pour confirmer). Pas de `.bak` ici.
