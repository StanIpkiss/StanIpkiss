# Passation — sessions du 2026-11-25 au 2026-11-27 (employés, vol des Hill, sauvegarde de tout, PC des tâches, outils)

Dernier commit poussé : **27710d5** sur `master`, dépôt GitHub `StanIpkiss/StanIpkiss` (relié le 2026-11-27 ; Git utilise les
certificats de Windows pour ce projet : `http.sslBackend schannel`). **Pas encore commité** : le message de Stanley aux 2 enclos
(voir plus bas). Compile hors Unity (csc + rsp dans le dossier de travail de la session).

## Règles à garder en tête (CLAUDE.md)
- **Taille de la tâche** (Petite / Normale), **pas de banc** : compiler, puis Benjamin essaie en jeu ; **mesurer avant de régler** (journal
  `Logs/Tests/…`, console) ; **2 cycles sans résultat : s'arrêter** et rendre la main avec les chiffres.
- **Tout est sauvegardé** (règle 6, 2026-11-26) : une mécanique validée est dans la sauvegarde, dans le même travail.
- **Jamais d'essai sur la carte principale** (elle plantait) : une petite scène à part + un bouton TOUT LANCER.
- **Dialogues** : jamais retouchés sans sa demande ; un outil qui ajoute des cartes range le graphe après.
- **Fenêtre des outils** : nouvel outil = `[OutilRanch]` + ligne dans `Rangement` + **1re ligne de `Nouveautes`** (onglet « Récent »).
- Une grosse interface : **maquette cliquable d'abord** (artifact), validée, puis Unity.

## Ce qui a été fait et VALIDÉ en jeu
- **Vol des Hill** (`VolDeBetes.md`) : sur la carte, à une heure au hasard de 6 h à 23 h ; voleurs plus rapides ; leur véhicule disparaît
  le lendemain ; un employé prévient par message si John n'est pas près du pâturage (le plus loyal d'abord). Essai : « TOUT LANCER : le
  vol complet ». Validé dans la scène d'essai, **pas revu sur la carte**.
- **Recrutement sur la carte** (`Employes.md`) : tout habitant se recrute (pas les Hill) ; embauché, sa vie d'habitant s'arrête. Le choix du
  terrain ne montre que les propriétés de John, **tout de suite** sous « Sur quel terrain je travaille ? » (option « Choix tout de suite »,
  qui marche maintenant aussi avant une action qui propose ses choix : export Yarn version 5).
- **« Monte, je t'emmène »** : l'employé monte côté passager (`PassagerVehicule`, base commune), descend à l'arrêt près de son terrain,
  **passe le portail du terrain** (l'ouvre et le referme) et va à son poste (devant la maison de son PC : `MaisonDe`).
- **PC, tâches des salariés** (`Employes.md`) : une tâche = **une zone + 2 choses à remplir + les œufs en plus** ; chose après chose, des
  questions simples (« Où prendre les graines ? »), toujours dans l'ordre 1, 2, 3… ; la liste « Ce qu'il fait » reste visible ; la mangeoire,
  l'abreuvoir et les nids se cliquent dans la vue ; panneau qui défile jusqu'à l'étape ouverte ; titres en noir gras ; caméra centrée sur la
  zone ; clics corrigés (vrai point sous la souris, marge `margeClicPC` 0,8 m ; journal `Logs/Tests/clics_pc.txt`).
- **Sauvegarde de tout** (`Systeme.md`) : employés (tâches, terrain, objets portés), chevaux (dont la séance d'éducation en cours), vol en
  cours, mémoire des PNJ, box, barrières, bêtes sauvages apprivoisées, bovins sans pâturage.
- **Fenêtre des outils** : ménage ; onglet **Récent** en premier ; Tester / Voir / Préparer découpés par sujet (`Docs/Outils.md`).

## Codé, PAS encore vu en jeu
- **Le message de Stanley aux 2 enclos** (`Telephone.md`) : dès que John a 2 enclos en tout (pâturages et poulaillers, achetés ou sur ses
  terrains, à installer ou au stock), « Si tu vois que tu t'en sors pas trop tout seul, tu peux aller recruter une personne pour ton
  terrain. » Une fois, sauvé. L'ancien message du 2e poulailler n'est plus envoyé (il n'avait jamais eu de texte). Console à chaque
  changement : « message des 2 enclos : N enclos à John (…) ». Texte : « Écrire le message du 2e pâturage » (onglet Récent).
- **Vitrine des personnages** (`Pnj.md`) : les 19 fiches côte à côte ; scène construite par Benjamin, à regarder.

## À régler plus tard (noté par Benjamin)
- **Panier à œufs** (2026-11-28) : on **ne le voit pas** quand on le prend en main ; il **disparaît** quand on le lâche ; ajouter un
  **retour visuel du nombre d'œufs** dedans (une image, pas de texte d'aide).
- **Poser une affaire portée (carton, meuble du déménagement)** (2026-11-28) : à revoir. Elle tombait derrière le joueur ; corrigé le
  même jour (posée devant, là où il regarde, à une distance selon sa taille, sans toucher le joueur ; `ObjetTransportable.Lacher`), pas
  encore validé en jeu (`Docs/Demenagement.md`).
- **La benne du pick-up** (2026-11-28) : un gros objet dépasse encore des ridelles (place mesurée sur les boîtes de collision, 1,88 m,
  plus large que la benne visible) ; à reprendre avec les vrais assets.
- **PC du ranch, tâches des employés** (2026-11-28) : ne proposer que ce qui est **sur le ranch de l'employé**, pas sur un autre ranch
  (la **source de Stanley** apparaît : attention).
- Le PNJ est **mal placé dans la voiture** (`PassagerVehicule.Assise`) ; il **ne fait que regarder le joueur** au lieu de devant lui.
- Sauvegarde, gardé pour plus tard à sa demande (« on reste sur ça ») : délits connus, apparence des PNJ, santé, portes, homme de main
  K.O., voiture volée, visite du patron. Employé sauvé pendant un trajet en voiture : rechargé à pied à côté (à faire valider).
- « Va travailler sur un autre terrain » ne propose pas encore la voiture.
- Les PNJ recrutés gardent le nom de leur objet (« PromeneurResidences ») au lieu d'un prénom.
- Lignes de diagnostic provisoires à retirer (recrutement validé) : « [E] sur … », « [E] dialogue de … », « [E] employé … »
  (`Interaction`, `DialoguePnj.Interagir`, `Employe.Interagir`).
- Scène d'essai du recrutement : le lit ne trouve pas l'écran du bilan (on ne peut pas y dormir) ; Hank (habitant d'essai) absent tant
  que la scène n'est pas refaite.

## Pièges
- Compiler hors Unity : `dotnet exec <Unity>/Editor/Data/DotNetSdkRoslyn/csc.dll @test.rsp` (jeu) puis `@tested.rsp` (éditeur) ; un
  nouveau .cs s'ajoute aux rsp.
- Unity « faux null » : jamais `GetComponent<T>() ?? AddComponent<T>()`, toujours `if (!x) x = …`.
- Un graphe de dialogue n'est réécrit en Yarn que si une règle d'export le prend en compte : vérifier le `.yarn` produit (date, étiquettes).
- `transform.root` d'un objet de la carte = un grand objet de la carte, pas la maison : chercher le bon parent.
- Les traits de `TraceurUI` sont coupés à la partie visible (sinon plus de 65 000 sommets).
- Push : le compte GitHub est retenu par Windows (connexion faite par Benjamin dans le terminal de VS Code).
