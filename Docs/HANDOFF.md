# Passation — session du 2026-11-16 (PNJ en ville, circulation, fenêtre des outils, nouvelle façon de travailler)

Tout est commité (dernier commit : sauvegarde de la carte principale, étape 1). Compile hors Unity (csc + rsp dans le dossier de
travail de la session).

## LE PLUS IMPORTANT : on change de façon de travailler (décidé avec Benjamin)
- **Objectif suivant : une TRANCHE JOUABLE de 30-45 min, jouée d'une traite, sans debug** : tutoriel chez Stanley → arrivée dans la
  carte principale → ton terrain → poules / œufs → vendre (marché, boucher) / acheter → **payer la première échéance de la dette des Hill**.
  Une question : « est-ce que cette boucle est amusante pendant 30 min ? ».
- **Gel des nouveautés** pendant la tranche : on ne fait que ce qui la bloque ; toute autre idée va dans une liste « plus tard ».
- **Finir avant d'ouvrir** : fini = vu en jeu + validé par Benjamin + commit. Deux chantiers ouverts au plus.
- **Retours groupés** (il joue, note, envoie la liste ; F11 ou capture) ; **commit à chaque étape validée**.
- Mémoire : `facon-de-travailler`, `methode-debug`, `outils-dans-une-fenetre`, `regles-circulation`.

## Sauvegarde de la carte principale (détail dans `Systeme.md`)
**Étape 1 FAITE et VALIDÉE par Benjamin (2026-11-16)** : au Play, la dernière sauvegarde reprend ; [F5] sauve ; [F10] parties nommées
(`MenuPartie`) ; outil « Nouvelle partie » (efface la sauvegarde de la carte) ; argent, heure, dette, statut, renommée, position de
John, inventaire. Le **pick-up 4x4 du joueur** (« Pick-up du joueur », posé par l'outil « Poser le pick-up du joueur ») est sauvé à
sa place ; sauvé au volant → John est remis au volant ; au volant les mains sont libres (objet rangé, repris en descendant).
`PlaytestTracker` est aussi branché sur la carte principale.

## LA SUITE (dans l'ordre, une à la fois, commit à chaque validation)
1. **Sauvegarde, étape 2** : CODÉE le 2026-11-16, compile, **à essayer par Benjamin** (détail dans `Systeme.md`) : étape de la suite
   en cours + pancartes achetées sauvées ; au chargement, écran noir, étapes d'avant passées d'office, puis argent/objets/position.
2. **Sauvegarde, étape 3** : CODÉE le 2026-11-16, compile, **à essayer** : poulaillers (achetés recréés), nids, couvaison, mangeoires,
   abreuvoirs, œufs par terre, poules (détail dans `Systeme.md`).
2 quater. **Tout le tutoriel dans sa scène** (2026-11-17, décidé) : arrivée chez Stanley → il donne Ton terrain → PC, achats, poules,
   œufs, vente → les Hill à la fin → la carte principale reprend la partie (sauvegarde transmise). Plus d'étape de tutoriel dans la carte
   principale. CODÉ (« Construire le tutoriel »), pas vu en jeu. Ensuite : collisions du pick-up par morceaux + poules dans sa benne ;
   puis la boucle de gameplay et la dette, à décider ensemble.
2 ter. **Arrivée chez Stanley** (2026-11-17) : CODÉE, à lancer « Carte › Ferme de Stanley : clôture, portail et arrivée de John » (carte
   principale, Ctrl+S) puis « Construire le tutoriel » ; John arrive devant Stanley, dialogue (prototype), terrain d'en face donné.
   Les Hill conduisent le pick-up avec le pilote des PNJ (`EtapeHillALaFerme`), à essayer.
2 bis. **Ton terrain offert par Stanley** (décidé le 2026-11-16) : CODÉ, compile, à essayer : plus d'achat ni de pancarte, à l'arrivée
   la clôture monte et la maison sort du sol ; les terrains suivants s'achètent chez les Fox (`TerrainAVendre`, pas encore sauvés).
2 sexies. **Le pick-up de John n'était plus dans la carte** (2026-11-18) : outil « Préparer › Ton terrain : garer le pick-up du joueur
   devant (carte ouverte) », puis Ctrl+S. Pas encore lancé.
2 quinquies. **Le téléphone** (2026-11-18, tranche étape 2) : CODÉ, compile, à essayer (`Telephone.md`) : [Tab], objectifs en cours,
   écran interactif (Tâches, Contacts), message de Stanley le lendemain matin (une fois, sauvé). Lancer d'abord « Téléphone : préparer
   (prefab + message de Stanley) ».
3. Puis la tranche : un départ de test « partir de l'arrivée sur ton terrain » (bouton dans « Tester en jeu »), le fil d'objectifs
   sans trou jusqu'au paiement de la première échéance des Hill, les prix réglés pour 30-45 min (tableau Google
   « equilibrage_ranch »), cacher ce qui n'est pas fini.

## Méthode de debug (règle notée dans CLAUDE.md)
Pour toute mécanique à essayer : un bouton **TOUT LANCER** (lance le Play, met tout en place, la caméra suit ; ne déplace JAMAIS John,
seul « Voir » le fait), l'état en direct en clair, un **journal de mesure** `Logs/Tests/<sujet>.txt` que je lis, une légende pour
chaque couleur de la vue Scene.

## Tous les outils : « Ranch > Outils et debug » (CLAUDE.md, `Docs/Outils.md`)
Le menu Ranch ne contient plus que cette fenêtre. Onglets **Tester / Voir / Préparer** (peu de gros boutons) + **Tout le reste** (les
~120 outils rangés par usage, nom clair + phrase). Un nouvel outil : `[OutilRanch("Ranch/…")]` + sa ligne dans `Rangement`
(`FenetreOutilsRanch.cs`), jamais `[MenuItem("Ranch/…")]`. Unity a déjà ignoré un fichier créé pendant une compilation : un nouveau
fichier que rien ne référence peut manquer sans erreur.

## Ce qui a été fait cette session (détail dans `Pnj.md`, `Vehicules.md`, `Generateurs.md`)
- **Habitants** (4, carte principale) : cerveau (besoins, actions notées), maisons OUVERTES (porte, lit, table, fauteuil, passage
  d'entrée), personne ne disparaît, trottoirs d'abord (`Chemin` avec coût). Diner, bancs, flâner.
- **Circulation** (tracé VALIDÉ : « niquel, on va rester sur ça ») : réseau routier sur la courbe de la chaussée posée, voies peintes
  (2 par sens à Beckwood, flèches), bandes d'arrêt, priorité à droite, vrais parkings (pas dans la rue), sortie en marche arrière ;
  PNJ conducteurs assis (pose procédurale) ; automobilistes ; chaque habitant a SA voiture dans son allée et la prend si c'est loin.
- **Véhicules** : roues posées sur la route (`RouesAuSol`, le modèle s'incline), place du joueur qui suit la carrosserie
  (`decalageYeux` à régler), portière ouverte pour monter / descendre, routes avec collisions, voitures de décor supprimées.

## Pas encore vu en jeu (à vérifier quand on y repasse)
Le cerveau qui prend sa voiture (étape 4), la marche arrière de l'allée, la caméra au volant après correction, le réseau régénéré (plus
dans le ciel). À lancer hors Play : « Préparer › Générer le réseau routier », « Donner une voiture à chaque habitant », Ctrl+S.

## Plus tard (gelé pendant la tranche)
Saloon et autres lieux, s'asseoir (bancs, table), plus d'habitants ; étapes du cerveau (horaires, objets, traits, souvenirs, rumeurs,
missions déclenchées, 30 PNJ hors champ) ; vol des Reed sur les vraies voitures (il n'a plus de voiture à voler) ; feux, priorité
tourner à gauche ; garage et autres commerçants ; police ; liste de missions.

## Pièges
- Compiler hors Unity : `dotnet exec <sdk>/Roslyn/bincore/csc.dll` avec les rsp (refs + liste des .cs) du dossier de travail.
- Ne jamais écrire un graphe de dialogue sur le disque pendant qu'il est ouvert dans l'éditeur.
- `ReseauRoutier.asset` : régénéré par l'outil, ses réglages (coûts à pied, élargissement des virages…) sont gardés.
