# Passation — session du 2026-11-16 (PNJ en ville, circulation, fenêtre des outils, nouvelle façon de travailler)

Tout est commité (`6a71d5f`, rien depuis le 14 novembre avant). Compile hors Unity (csc + rsp dans le dossier de travail de la session).

## LE PLUS IMPORTANT : on change de façon de travailler (décidé avec Benjamin)
- **Objectif suivant : une TRANCHE JOUABLE de 30-45 min, jouée d'une traite, sans debug** : tutoriel chez Stanley → arrivée dans la
  carte principale → ton terrain → poules / œufs → vendre (marché, boucher) / acheter → **payer la première échéance de la dette des Hill**.
  Une question : « est-ce que cette boucle est amusante pendant 30 min ? ».
- **Gel des nouveautés** pendant la tranche : on ne fait que ce qui la bloque ; toute autre idée va dans une liste « plus tard ».
- **Finir avant d'ouvrir** : fini = vu en jeu + validé par Benjamin + commit. Deux chantiers ouverts au plus.
- **Retours groupés** (il joue, note, envoie la liste ; F11 ou capture) ; **commit à chaque étape validée**.
- Mémoire : `facon-de-travailler`, `methode-debug`, `outils-dans-une-fenetre`, `regles-circulation`.

## Prochaine étape (choisie par Benjamin) : la SAUVEGARDE de la carte principale
Aujourd'hui rien n'y est sauvegardé (argent, véhicules, terrains, avancée). Sans elle, chaque test de la tranche repart de zéro.
Ensuite, pour la tranche : un départ de test (« partir de l'arrivée sur ton terrain »), le fil d'objectifs sans trou jusqu'au paiement
de la dette, les prix réglés pour 30-45 min (tableau Google), cacher ce qui n'est pas fini, brancher `PlaytestTracker` sur la carte
principale (il ne s'active que dans BacASable).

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
