# La renommée du joueur

Relu le 2026-12-16 (elle ne sert plus à acheter un commerce : abandonné) ; 2026-12-10 (plus de plafond : retiré à la demande de Benjamin ; puis les missions par paquet) ; 2026-12-07 (l'essai de la progression, étape par étape) ; 2026-12-04 (le plafond : ce que le joueur possède ; l'appli Réputation du téléphone) ; 2026-12-03 (les commandes d'œufs la font bouger : `Commandes.md`) ; 2026-11-14 (création, étape 1 du plan). Codé, compile ; pas vu en jeu. La conception (validée) : `ClansMecaniques.md` bloc ★,
« Respect des clans et renommée ».

## L'idée (validée par Benjamin le 2026-11-14)

Deux mesures : le **respect** de chaque clan (`StatutSocial.md` : ce que CE clan pense de lui ; les avantages du clan) et la
**renommée** : à quel point TOUTE la ville le connaît, sa puissance (« c'est ce que tu possèdes »). Une seule valeur, **0** (personne) à
**100** (le boss de Beckwood). Elle vient des clans, de son empire, des exploits publics, des coups qui se savent ; jamais du travail de
tous les jours. ~~Elle décide si on peut ACHETER un commerce~~ (abandonné le 2026-12-16) ; ses autres
**Exception validée le 2026-12-03** (Benjamin, la vente des œufs) : une **commande** livrée à l'heure donne de la renommée, ratée en retire
(`ReglagesRanch.renommeeCommandeReussie` 2 / `renommeeCommandeRatee` 3 ; `Commandes.md`) : c'est par elles que viennent les gros clients.
**Par paquet depuis le 2026-12-10, VALIDÉ EN JEU le même jour** (Benjamin : « c'est une mauvaise chose qu'il gagne de la renommée à chaque mission ; au palier 1,
3 missions → +2 ; le palier suivant, 6 » ; « que ça ne monte pas en quelques minutes de jeu ») : une mission réussie (œufs, bêtes,
chevaux ; une = une, quelle que soit l'étoile) compte dans le paquet (`Renommee.MissionReussie`) ; le paquet du palier du JOUEUR rempli
(`missionsParPaquet` 3 / 6 / 9 / 12 / 15) : +`renommeeParPaquet` (2), il repart à 0. Ratée : la perte reste (−2), le paquet ne bouge
pas (ses choix). Ordre de grandeur montré : ~30 missions pour sortir d'Inconnu, ~60 pour Un nom, Le boss vers 20 h de missions.
Le paquet en cours est sauvé (`Partie.missionsDuPaquet`) et se voit dans [F8] > Vendre. Les `renommeeCommande…Reussie` ne servent plus.
avantages et son revers : bloc ★.

## Les classes

- **`Renommee`** (`Scripts/Joueur`) : sur le joueur, posé tout seul (`Renommee.De(objet)`, un par joueur : coop). `Valeur`, `Palier`,
  `Changer(écart)` (bornée 0–100, montre la barre), `Poser(v)` (sauvegarde, sans barre) ; statiques `Changer(source, écart)`,
  `ValeurDe(objet)`, `PalierDe(v)`, `NomPalier(p)`. **Paliers** (proposés) : Inconnu, Un nom, Quelqu'un, Une figure, Le boss ; seuils
  `ReglagesRanch.seuilsRenommee` (20, 40, 60, 80).
- **`BarreRenommee`** (`Scripts/UI`) : quelques secondes quand elle change (Benjamin : « une interface à l'écran suffit ; plus tard, dans
  le téléphone »). Sous la barre du respect (y −235) : « Renommée » en or (Merriweather), le rail de 0 à 100 rempli en or jusqu'au
  curseur (losange), un trait à chaque palier, le nom des paliers sous le rail (celui où il est en or, gras ; il grossit un instant en
  changeant), l'écart au-dessus du curseur (vert / rouge, cumulé). Durée : `dureeBarreStatut` (3,5 s). Temps réel, cachée avec
  l'interface. Traductions dans `anglais.txt`.
- **Essayer** : en Play, sur le composant `Renommee` du joueur (`RenommeeEditeur`) : le palier, et −10 / −5 / −1 / +1 / +5 / +10 / +20.
- **Dialogue** (catégorie « Le joueur ») : Si… « La renommée du joueur est d'au moins… » (`renommee_min`) ; Faire… « Changer la renommée
  du joueur de… » (`changer_renommee`).
- **Sauvegarde** : `Partie.renommee`, `renommeeSauvee`.

## Plus de plafond (retiré le 2026-12-10)

Du 2026-12-04 au 2026-12-10, la renommée ne pouvait pas dépasser un plafond calculé sur ce que le joueur possédait (pâturages,
poulaillers, bâtiments, commerces, employés, bêtes) : acheter un pâturage faisait monter la limite. Benjamin, le 2026-12-10 : « je
savais pas », « cette limite, elle est pas ouf », « enlève-la, c'est pas correct ». **Retiré** : PlafondRenommee, les réglages
plafond…, le champ plafondRenommee des commerces et des propriétés, le rail grisé et le cadenas (barre et appli Réputation),
« Ignorer le plafond ». La renommée est seulement bornée de 0 à 100. D'où elle doit venir reste à repenser avec lui (aujourd'hui
surtout les missions : « c'est pas top »). Le code est dans l'historique git (commit 6094db3) si on en reparle.

## L'essai de la progression (2026-12-07, Benjamin : « fais une scène où je peux tester les choses et voir l'évolution »)

Les 5 étapes = les 5 paliers (Inconnu, Un nom, Quelqu'un, Une figure, Le boss : 0/20/40/60/80). Code : `Systeme/EssaiProgression.cs`
([F8] > Vendre, section « Étapes », marche aussi sur la carte), `Editor/Outils/EssaiProgressionOutil.cs` (« TOUT LANCER : la progression » :
la scène d'essai, Play, étape 1, [F8] ouvert sur l'onglet).
- **La scène d'essai** (même jour, Benjamin : « une scène avec tout ce qu'il faut pour vendre, tester chaque palier ») :
  `Scenes/Essais/Progression.unity`, faite par `Editor/Outils/SceneEssaiProgression.cs` (« Refaire la scène de la progression ») ; sol
  160 × 160 m, une rue est-ouest (son propre réseau routier : `SceneProgression`, comme l'essai du vol). Au nord, un bâtiment par client
  des œufs avec son enseigne (épicerie, boulangerie, café, Diner, supérette, pizzeria, saloon, Mint Bar, motel, fast-food ;
  la coopérative retirée le 2026-12-09 : refaire la scène pour l'enlever) ; au sud, 4 maisons (Mme Parker, les habitants), le bureau du comté (l'employée, les permis), le Grand Hotel, puis la
  boucherie, l'abattoir, le ranch du fleuve et celui des Reed, chacun son enclos ouvert sur la rue ; au sud-ouest, le ranch de John
  (pick-up, van, 10 paniers pleins). Les commandes d'œufs, de bêtes et le bureau du comté y sont posés.
  **Chaque lieu compte une distance au ranch** (`DistanceSimulee`, réglable sur l'objet ; le trajet dans le délai et le bonus du prix en
  dépendent, pas les étoiles) : boulangerie 180, supérette 220, Mme Parker 150, maisons 200 / 350 / 600 m, Diner 300, fast-food 320, pizzeria 380,
  épicerie 429, Mint Bar 450, Grand Hotel 520, saloon 560, café 650, motel 700 ; boucherie 450, abattoir 600, fleuve
  900, Reed 1 200, parc d'engraissement 700 (son gérant, Dale Whitaker, `PnjParcEngraissement`, attend à son enclos comme les
  éleveurs). La scène a une version (`SceneProgression.VersionActuelle`) : plus ancienne, le TOUT LANCER la refait. Aucune n'existe sur la carte : elle garde ses vraies distances.
- Dans l'onglet : « Donner les permis de l'étape » (décoché : les acheter au bureau du comté), « Remplir mes paniers d'œufs », « Me
  donner les bêtes des commandes » (celles des commandes de bêtes acceptées, à côté de John).
- Un bouton par étape met la partie EN COURS dans son état : renommée au milieu du palier (5, 25, 45, 65, 85),
  argent au moins 500 / 3 000 / 10 000 / 30 000 / 80 000 $, les permis que la renommée permet (achetés, les autres retirés), 8 h si on
  est hors des heures des commandes, les offres d'œufs et de bêtes refaites tout de suite (`RefaireLesOffres`).
- La liste : chaque client des œufs et des bêtes, OUVERT (vert) ou fermé (rouge) et pourquoi (renommée, permis, pas sur la carte,
  plus de missions 1★ dès 40, personne pour acheter) ; les permis.
- Sauvegarde bloquée (debug). Journal `Logs/Tests/progression.txt` (une ligne par étape : ouverts, fermés).
- Seuils des bêtes posés le même jour pour que la vente progresse aussi (PROPOSITION, à valider) : abattoir et Reed 0, ranch du fleuve
  20, boucherie Miller 40.

## Les chiffres : le tableau Google (2026-11-14, Benjamin : « se mettre d'accord sur le seuil de chaque chose, et combien on gagne par
mission, pour que tout ne soit pas débloqué en 2 h »)

Tableau `equilibrage_ranch`, onglets **Respect** (paliers et prix, avantages et ennuis par clan, ce qui fait bouger le respect, rythme
en travaillant pour un seul clan) et **Renommée** (paliers et heures visées, sources et fréquence par heure, renommée par heure,
commerces et leur renommée minimum). Jaune = Benjamin règle, gris = calculé. Tout est proposé sauf ce qui est marqué « Déjà codé ».
Quand il les valide, les chiffres passent dans `ReglagesRanch`.

## Ce qui la fait monter (branché)

- Un délit du joueur **dénoncé** par un témoin : + `renommeeDelitDenonce` (1), une fois par affaire (`Delits.Denoncer` ; `Loi.md`).
- Un PNJ mis **K.O.** par le joueur (une bagarre gagnée) : + `renommeeBagarreGagnee` (1) (`CombattantPnj` ; `Combat.md`).
- Les cartes de dialogue « Changer la renommée du joueur de… ».

## Le plan (2026-11-14)

1. La renommée, sa barre, ses essais — **fait**.
2. La brancher sur ce qui existe (dette remboursée / rachetée / effacée, services des Fox, voiture des Reed, terrain acheté) : chiffres
   provisoires dans les réglages, en attendant le tableau Google.
3. Les paliers dans les dialogues (Selon la renommée…, le nom du joueur à partir d'« Un nom »).
4. Acheter les commerces (seuil de renommée, prix selon le respect du clan propriétaire, revenu chaque jour).
Le téléphone la montre depuis le 2026-12-04 : l'appli « Réputation », avec le respect des clans (`Telephone.md`).
