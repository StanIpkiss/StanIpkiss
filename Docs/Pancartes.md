# Les pancartes : lire une planche tenue en main (la même logique pour toutes)

Dossier : `Assets/Ranch/Scripts/` : `Paturage/Pancarte.cs` (la base), `UI/FichePancarte.cs` (la planche en main), `UI/PlancheCheval.cs` (la fiche d'un cheval, cliquable),
`Chevaux/FicheCheval.cs` (la pancarte d'un box), `Joueur/Interaction.cs` (la touche qui raccroche). Relu le 2026-12-23 (la vue du pré) ; 2026-11-17 (pancarte désactivée en pleine lecture : `OnDisable` la raccroche et rend la caméra tout de suite) ; avant : 2026-11-05 (panneaux de fiche horizontaux, vol de la fiche, préparation au chargement).

Règle de Benjamin : **toutes les pancartes se lisent de la même façon**. Une nouvelle pancarte hérite de `Pancarte` et reçoit gratuitement tout ce qui suit ; elle ne réécrit rien de la lecture. **Exception** : le pâturage, sans planche (2026-12-23).

## Les pancartes qui existent

| Pancarte | Où | Ce qu'elle écrit | Souris |
|---|---|---|---|
| `Pancarte` (pâturage) | clôture d'un pâturage | rien : la caméra montre le pré, une étiquette par bête (`VuePaturage`, plus bas) | **oui** |
| `Pancarte` (poulailler) | grillage d'un poulailler | ses poules, les œufs dans les nids, mangeoires et abreuvoirs | non |
| `FicheCheval` | façade de chaque box de l'écurie | la fiche du cheval du box : soins, fatigue, compétences d'éducation (voir `Education.md`) | **oui** : on clique une compétence pour lancer une séance |
| `PancarteRond` (2026-10-30) | clôture du rond de débourrage, côté intérieur, sur la lisse du haut, à 1 m du poteau des gonds (place choisie par Benjamin ; relancer la migration la remet là) | la même fiche, pour le cheval dans le rond ; plusieurs chevaux : d'abord leurs noms (`PlancheCheval.MontrerRond`), on clique celui à entraîner ; elle se raccroche si le cheval sort du rond | **oui** |

Pancarte de la carrière (2026-10-30) : même script (`PancarteRond` cherche son `IEnclos` : `RondDebourrage` ou `Carriere`), prefab `Chevaux/PancarteCarriere`, sur la lice à droite de l'entrée, côté intérieur ; migration « Chevaux : séance de saut (carrière et sa pancarte) ». Le titre du choix des chevaux est « Chevaux ».

Pancarte du rond : prefab `Chevaux/PancarteRond`, posé dans le prefab du rond par la migration « Chevaux : pancarte du rond de débourrage » (et par le générateur pour un rond neuf). `Interaction` laisse la fiche gérer [E]/Échap pour toute pancarte qui se clique (`Pancarte.SeClique`).

## La lecture : ce qui se passe quand on prend une pancarte ([E])

1. **La pancarte est prise en main** : `mains.Pancarte = this`, le panneau accroché se cache, la planche (`FichePancarte`, enfant de la caméra) s'affiche. Le joueur ne peut plus marcher (`Interaction`).
2. **La caméra du joueur passe en plongée** (`Pancarte`, `LateUpdate`) : elle monte de 0,3 m (`HausseCamera`) et s'abaisse de 24° (`AbaissementRegard`) vers la planche, en 0,45 s (`DureeCamera`, lissé). La pose
   d'avant est gardée et rétablie exactement à la fin. Le regard est bloqué (`RegardBloque`) pendant toute la lecture **et tant que la caméra n'est pas revenue** : le joueur ne la voit pas sursauter.
3. **Toute l'interface du joueur est cachée** (`FichePancarte.Lever`) : argent, heure, inventaire, boussole, viseur, messages. C'est `InterfaceJeu.Masquer(true/false)`, un compteur statique qui ne
   touche pas aux réglages « Masquer l'interface » ; relâché aussi si la planche est détruite en cours de lecture (`OnDestroy`). Conséquence : l'invite « Remettre la pancarte » n'est plus visible
   (elle gênait) ; [E] et Échap raccrochent quand même.
4. **La planche se lève depuis les mains et flotte** (`FichePancarte.TenirEnMain`) : elle glisse en douceur vers sa pose de lecture (un peu plus haut, à 0,5 m, 1,15 fois plus grande, penchée de 10°) et
   garde un léger balancement (le souffle de celui qui la porte). À la fin, elle reprend exactement sa pose de départ (`Baisser`).
5. **La souris** : libre seulement pour une pancarte qui se clique (`SourisLibre` vrai : la fiche d'un cheval). Le curseur est libéré, puis reverrouillé quelques images après (une coroutine, pour l'éditeur où
   Échap le libère). Les autres pancartes gardent le curseur verrouillé (la molette suffit pour faire défiler).
6. **Raccrocher** : [E] ou Échap (`Interaction`, branche « mains.Pancarte » ; la fiche d'un cheval les gère elle-même dans `PlancheCheval` pour ne pas raccrocher dans la même image que celle qui l'ouvre), ou la pancarte
   se raccroche toute seule (le cheval de la fiche part du box, on le monte). `Pancarte.Remettre()` : la caméra revient, le panneau se réaffiche, la planche se cache.
   Pancarte désactivée ou détruite en pleine lecture (2026-11-17) : `OnDisable` la raccroche (`Remettre`), remet la caméra à sa pose d'avant **sans transition** et libère le regard (sinon caméra bloquée en plongée) ; le curseur d'une fiche cliquable est reverrouillé tout de suite.

## La fiche du cheval vient au joueur (2026-11-05)

- **Le vol** (`VolPancarte`, sur le canvas de la fiche) : à la prise, la fiche part du panneau accroché (même taille, même face), se retourne et arrive devant la caméra en 0,5 s (`DureeAller`, `HauteurArc`) ; au raccrochage, elle y retourne en 0,4 s (`DureeRetour`) et le panneau réapparaît à l'arrivée (`Cacher(fini)`). Seulement la fiche d'un cheval : les pancartes de pâturage et de poulailler gardent leur planche.
- **Panneaux horizontaux** : box, rond et carrière, 0,55 × 0,35 m (`TaillePlanchetteFiche`) ; prefabs mis à jour par la migration « Chevaux : pancartes à l'horizontale ».
- **Rien de long à la prise** : `FichePancarte.Awake` appelle `PlancheCheval.Preparer` (lettres des polices, images, textes) pendant le chargement de la scène, car la planche est éteinte dès le départ. La photo du cheval est demandée au GPU en lecture asynchrone (`AsyncGPUReadback`, relu le 2026-11-08 : elle arrive quelques images après la prise ; voir `UI.md`), détourée dans une `Task` (`PortraitCheval.Reduire`) ; le même cheval montre sa dernière photo tout de suite. La console chiffre : « préparée en », et, au-delà de 8 ms, « ouverte en », « photo lue en ».

## Écrire une nouvelle pancarte

- Hériter de `Pancarte`, surcharger `Decrire` et `Interagir` : dans `Interagir`, poser `porteur`, `mains.Pancarte = this`, appeler **`CommencerLecture(mains)`**, puis demander à `FichePancarte` d'afficher ce qu'il faut ;
  dans `Remettre`, appeler **`FinLecture()`** et `fiche.Cacher()`.
- `SourisLibre` vrai seulement si la planche se clique.
- La planche ne change pas : un seul objet « PancarteEnMain » dans la scène, partagé par toutes les pancartes (`ConstruirePancarteEnMain` du générateur, 300 × 420 unités sur 0,30 × 0,42 m).
- Pour une planche cliquable : un composant sur cette planche (comme `PlancheCheval`) qui dessine ses lignes en UI dans le canvas de la planche et teste la souris sur leur place à l'écran
  (`RectTransformUtility.RectangleContainsScreenPoint`), sans EventSystem.

## Réglages (constantes)

`Pancarte.HausseCamera` 0,3 m, `AbaissementRegard` 24°, `DureeCamera` 0,45 s ; `FichePancarte.TenirEnMain` (position 0,5 m devant et 0,06 m plus bas, inclinaison 10°, échelle 1,15, amplitude du balancement) ;
`betesVisibles` (4) sur le composant.

## La pancarte du pâturage : la caméra montre le pré (`Paturage/VuePaturage.cs`, 2026-12-23 ; codé, à essayer)

- **Décidé**, son idée : « tu vas sur la pancarte et après la caméra, elle s'oriente vers le pré et tu vois toutes les bêtes avec leur santé, leur poids » ; « on peut partir là-dessus… vraiment lisible… quelque chose de joli… pas des trucs qui se chevauchent ».
- **REFUSÉ** : la planche écrite (« pas du tout lisible… on voit pas lesquels c'est… beaucoup trop de texte, ça fait mal au crâne »), retirée de `FichePancarte` ; la grille d'images proposée par Claude.
- **La caméra** : celle du joueur, détachée (comme au PC, son corps reste en place), monte devant la barrière et recule juste assez pour que les quatre coins du pré tiennent dans l'image (`Reculer`, calcul exact).
  Une maison ou un arbre cache le pré : plus haut, puis d'un autre côté (`Cadrer`). `DureeVol` 0,85 s. [E] ou Échap : retour ; la pancarte reste « prise » tant que la caméra n'est pas revenue.
- **Une étiquette par bête**, même taille à l'écran à toute distance : le poids, la barre de santé (verte dès 60, orange dès 35, rouge en dessous). Icône seulement si utile : croix rouge (santé sous 35), silhouette de bovin (pleine), flèche verte vers le haut (pas encore adulte).
- **Jamais l'une sur l'autre** (`Ecarter`) : elles s'écartent, un trait fin les relie à leur bête ; deux étiquettes dont l'échange raccourcit les traits s'échangent. Simulé hors de Unity, 18 bêtes dont 8 serrées : 0 image avec deux étiquettes qui se touchent.
- **La souris sur une bête** (elle ou son étiquette) : un anneau jaune au sol et sa fiche (nom, genre, âge, poids, santé, qualité, naissance ou âge adulte) ; les autres étiquettes pâlissent, celles qui sont sous la fiche se cachent.
- **En haut** : « 12 / 18 bêtes », et « En dehors du pré : 1 » si l'une est menée, dans un van ou échappée.
- Rien à sauver. Essai : « TOUT LANCER : la pancarte du pâturage » (18 bêtes) ; journal `Logs/Tests/cloture.txt`, lignes « PANCARTE ».
