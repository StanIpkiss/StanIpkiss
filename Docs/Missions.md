# Les missions

Relu le 2026-11-14 (création : conception, rien de codé). Ne noter ici que ce que Benjamin valide.

> **2026-12-21 : dépassé en partie par `Vision.md`** : ce n'est pas un jeu fait de plein de missions ; John, Stanley et la dette
> sont un contexte. Les missions ci-dessous restent des mécaniques ponctuelles.

## Validé (2026-11-14)

- **Pas d'histoire** : le jeu est fait de **missions** (écrites) et de leurs **conséquences** ; le joueur grandit à son rythme
  (`ClansMecaniques.md` bloc ★).
- **Une mission = un BLOC à part** (Benjamin : « si tu veux faire une mission, tu as un bloc, et après tu as les graphes ; sinon, si tout
  est mélangé, c'est impossible ») : chaque mission a **ses propres graphes de dialogue, un par étape** (à proposer, en cours, à rendre,
  ratée…), rangés à part dans le dialogue du PNJ qui la donne.
- **Le bloc d'une mission en cours avec ce PNJ passe EN PREMIER, tout seul** ; sinon, son dialogue normal (accueil → menu de sujets).
- **Les choix du joueur dépendent des missions en cours avec ce PNJ** (le menu s'enrichit tout seul).
- Les missions déjà faites (le vol de voiture des Reed : `VolReed.md` ; les services des Fox : `ContratFox.md`) deviendront les premières
  missions écrites comme ça.

## Les trois sources de choix avec un PNJ (validé le 2026-11-14)

Ce que le joueur peut faire avec un PNJ vient toujours de trois blocs : **ce qu'il est** (son rôle : commerçant, banquier, contact d'un
clan… : son dialogue de base, écrit une fois), **ses missions** (les blocs ci-dessous, branchés tout seuls), **la situation** (il t'a vu
commettre un délit, il a peur de toi… : des blocs de situation, comme les témoins).

## Les blocs de mission dans l'éditeur (codé le 2026-11-14, compile ; pas vu)

- **L'accueil d'un personnage** dans « Ranch > Dialogues » (2026-11-14, Benjamin : « au début c'est juste des blocs ! on doit pas voir
  des cartes reliées […] selon sur quoi on clique, LÀ on voit les dialogues reliés » ; `Editor/Dialogues/PanneauMissions.cs`) : un clic
  sur un personnage montre d'abord des **blocs**, en deux catégories : **« Dialogue de base »** (sa réplique du menu et ses choix, en
  bref ; un clic → son graphe) et **« Missions »** (un bloc par mission et ses étapes ; « + Nouvelle mission »). Un clic sur une mission :
  son **nom**, **« Où en est-elle ? »** (une situation : les fonctions des cartes « Selon… », ex. le vol pour les Reed), puis **un bloc par
  étape** : **Rien**, **Passe en premier** ou **Choix au menu** (+ « Le joueur dit… »), un aperçu, **« Ouvrir ▸ »** : le graphe de cette
  étape (un sous-dialogue, créé avec une réplique et une sortie « Dialogue normal »). Dans un graphe, **« ← Accueil »** (en haut à gauche)
  ramène aux blocs. « Supprimer la mission » retire aussi les graphes de ses étapes. (L'ancien panneau à droite du graphe est retiré.)
- **La réplique « ☰ Menu de sujets »** (case sur une carte Réplique) : les étapes « Choix au menu » y ajoutent leur phrase, montrée
  seulement quand la mission en est à cette étape (`#visible:fonction=valeur`, lu par `PontYarn.Visible`).
- **L'export** (`ExportYarn`) : au début de la conversation, l'étape « Passe en premier » de la situation du moment se joue (comme un
  sous-dialogue) ; sinon le dialogue normal (nœud `<titre>__normal`). Dans un graphe d'étape, la sortie **« Dialogue normal »** ramène
  au dialogue habituel (au menu pour un choix du menu) ; toute autre sortie finit la conversation.
- Données : `GrapheDialogue.missions` (`Mission` : id, nom, selon, étapes ; `Etape` : valeur, moment, choix, groupe), `Carte.menu`.

## À décider

- Comment on écrit une mission dans le jeu (une fiche : qui la donne, ses conditions, ses objectifs, ses conséquences) : aujourd'hui,
  « où en est-elle » vient d'une mission codée (VolReed, ContratFox). La liste des missions : Benjamin fera une liste d'idées (plus tard,
  après la boucle de jeu simple).
- (Fait le 2026-11-14, puis menu retiré — il cachait le bouton « Ranch > Dialogues » : **Convertir les missions en blocs (Reed, Fox)**,
  ex-`ConvertirMissionsEnBlocs.cs` : le chef des
  Reed → mission « Voler une voiture » (rien demandé : choix au menu « Les Hill me tiennent avec ma dette. » ; à voler, à ramener,
  garée : en premier) ; la secrétaire → « Contrat des Fox » (pas de contrat : choix au menu, son ancien sous-dialogue du rendez-vous ;
  en cours, rempli, raté : en premier ; « Vous avez besoin d'autre chose ? » retiré de « rempli » et « raté », son dialogue normal le
  redemande) ; le patron → « Rachat de la dette » (tout en premier ; son dialogue normal : la fin). Copies d'avant :
  `Sauvegardes/Dialogues-avant-blocs-missions/`. Une fois : un dialogue qui a déjà des missions n'est pas retouché.)
- Le **banquier** n'est pas converti : la dette n'est pas une mission donnée par quelqu'un, c'est un sujet de son menu (« Ma dette. »),
  déjà rangé dans son sous-dialogue « Dette ». Le convertir ferait six blocs presque pareils.
