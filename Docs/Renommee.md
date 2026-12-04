# La renommée du joueur

Relu le 2026-12-04 (le plafond : ce que le joueur possède ; l'appli Réputation du téléphone) ; 2026-12-03 (les commandes d'œufs la font bouger : `Commandes.md`) ; 2026-11-14 (création, étape 1 du plan). Codé, compile ; pas vu en jeu. La conception (validée) : `ClansMecaniques.md` bloc ★,
« Respect des clans et renommée ».

## L'idée (validée par Benjamin le 2026-11-14)

Deux mesures : le **respect** de chaque clan (`StatutSocial.md` : ce que CE clan pense de lui ; les avantages du clan) et la
**renommée** : à quel point TOUTE la ville le connaît, sa puissance (« c'est ce que tu possèdes »). Une seule valeur, **0** (personne) à
**100** (le boss de Beckwood). Elle vient des clans, de son empire, des exploits publics, des coups qui se savent ; jamais du travail de
tous les jours. Elle décide si on peut ACHETER un commerce (le respect du clan propriétaire n'en change que le prix) ; ses autres
**Exception validée le 2026-12-03** (Benjamin, la vente des œufs) : une **commande** livrée à l'heure donne de la renommée, ratée en retire
(`ReglagesRanch.renommeeCommandeReussie` 2 / `renommeeCommandeRatee` 3 ; `Commandes.md`) : c'est par elles que viennent les gros clients.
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

## Le plafond : ce que le joueur possède (2026-12-04, compile, pas vu en jeu)

Benjamin : « si je ne fais que des missions, je peux aller au max ; un joueur avec un terrain, aucune boutique, à 100 de renommée, il y
a un problème » ; validé : **« ta renommée ne peut pas dépasser ce que tu possèdes »**, puis la liste des chiffres.
- **`PlafondRenommee`** (`Scripts/Joueur`, statique ; rien à sauver, il se recalcule, au plus 2 fois par seconde) : départ
  `plafondDepart` 20 ; terrains (pâturages achetés, posés ou en attente) selon leur niveau `plafondParTerrain` 5/8/10/12 ; poulaillers
  achetés `plafondParPoulailler` 1/2/3 ; grange 2, carrière 4, écurie 6 (posées ou en attente) ; propriété achetée aux Fox
  (`TerrainAVendre.Achete`) `plafondPropriete` 10 ; commerce possédé (un local : aménagé) `plafondCommerce` 10 ; employés (ranch +
  équipes des commerces) 2 chacun, au plus 10 ; bêtes (bovins `AuJoueur` + chevaux achetés) 1 par 10, au plus 10. Borné à 100.
  Réglages : ReglagesRanch > Renommée. **Un commerce ou une propriété peut avoir sa propre valeur** (`plafondRenommee` sur
  `CommerceAVendre` / `TerrainAVendre` ; 0 = celle des réglages) : la banque +30, le motel +15… (prévus dans le tableau, ces gros
  commerces ne s'achètent pas encore). `Parts` : d'où il vient.
- **`Renommee.Changer`** : un gain ne monte jamais au-dessus du plafond ; déjà au plafond, la barre se montre et le **cadenas tremble**
  (`BarreRenommee.MontrerBloquee`, console « [Renommée] au plafond »). Une perte descend toujours. Au-dessus du plafond (vieille partie,
  bien perdu), elle ne redescend pas d'elle-même : plus de gain, c'est tout (à décider avec Benjamin : redescendre ou pas).
- **Ce que le joueur voit** : sur la barre (`BarreRenommee`) et dans l'appli Réputation du téléphone, le rail grisé au-delà du plafond
  et un cadenas à la limite (`BarreRenommee.Cadenas`) ; rien au plafond 100.
- **Essayer** : l'inspecteur de `Renommee` (en Play) montre le plafond et son détail, et « Ignorer le plafond (essai) » pour monter
  les paliers hauts sans tout acheter. Les chiffres : onglet « Plafond » du tableau.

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
