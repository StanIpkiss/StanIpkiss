# Les ventes par palier de renommée

Relu le 2026-12-10 (le nombre de bêtes ne dépend plus du palier mais du troupeau : `CommandesBetes.md`) ; 2026-12-08 (création ; le même jour : les missions par palier, un onglet par palier dans le téléphone). Codé, compile ; pas
encore vu en jeu. Chiffres de départ, à régler (tableau Google « equilibrage_ranch », onglet « Paliers de vente »).

## Les missions par palier (2026-12-08)

Benjamin : « dans l'icône des missions, fais pour chaque palier, en onglet ; quand tu cliques, tu vérifies toutes les missions de ce
palier, et un petit bouton à cocher qui active ou désactive les missions : désactivé, on ne peut plus en recevoir ». Ses choix : chaque
palier a **ses propres missions, à ses quantités et ses prix** ; « comme d'habitude » (1★, 2★, 3★), dans son onglet, **pas mélangées** ;
les paliers pas encore atteints : **onglet visible, fermé**.

- **Chaque palier ATTEINT et COCHÉ donne ses offres** : une 1★, une 2★ et une 3★ qui attendent, comme avant, mais pour chaque palier
  (un joueur à Quelqu'un avec tout coché : les offres d'Inconnu, d'Un nom et de Quelqu'un). Une mission garde son palier
  (`Commande.palier`) : sa quantité d'œufs (`oeufsParEtoiles`) et son prix (`prix`) sont ceux de SON palier, pas celui du joueur.
  L'attente entre deux offres est comptée par palier et par niveau (`prochaineParPalier`).
- **Plus de 1★ dès 40 de renommée (règle du 2026-12-04), devenue par palier** : les paliers à partir de celui de `renommeeSans1Etoile`
  (Quelqu'un) n'ont pas d'offre 1★ ; Inconnu et Un nom en gardent, s'ils sont cochés (`PaliersMissions.Sans1Etoile`).
- **Couper un palier** (`PaliersMissions.Cocher`) : ses offres qui attendaient s'en vont, aucune nouvelle n'arrive ; ses commandes
  déjà acceptées se livrent. Un palier atteint est coché tant que le joueur ne l'a pas coupé.
- Un client n'a toujours qu'une offre ou commande à la fois (tous paliers confondus) : avec peu d'acheteurs de bêtes (4), tous les
  paliers n'ont pas toujours leurs offres de bêtes.
- **L'appli « Commandes »** (`EcranTelephone`) : en haut, une **piste** comme le rail de la renommée (même jour, Benjamin : « agrandis
  les onglets, je ne vois pas du tout l'écriture ; plus design, plus beau » : cinq noms ne tenaient pas en largeur) : un rond numéroté
  par palier sur un rail en or jusqu'au palier du joueur ; le rond choisi plus grand, couleur de l'appli ; un point d'or : une offre y
  attend ; pas encore atteint : sombre avec un cadenas. Dessous, le **nom du palier choisi en grand** (Merriweather) et, à droite, la
  renommée qu'il demande (« Renommée 40+ », en or s'il n'est pas atteint). Puis « Recevoir ces missions » et son interrupteur (vert :
  reçues ; gris : coupées ; un clic sur la ligne bascule). Puis les cartes de CE palier (acceptées d'abord, puis de 1★ à 3★). Un palier
  pas atteint : un grand cadenas et « Renommée 60 ». À la première ouverture, l'onglet du palier du joueur ; ensuite le dernier ouvert.
- **Sauvé** : `Partie.paliersMissionsCoupes` (les paliers coupés ; vide : tous cochés, ancienne partie comprise). Une commande d'une
  ancienne partie n'a pas de palier : elle va dans l'onglet du palier du joueur. L'onglet ouvert n'est pas sauvé.
- [F8] > Vendre : chaque offre dit son palier ; « Faire venir une offre » la fait au palier du joueur ; Étapes > « Qui t'achète » dit,
  pour chaque palier atteint, ses niveaux ou « COUPÉ ». Journal : `commandes_oeufs.txt` / `commandes_betes.txt` (« OFFRE Un nom 2★ … »,
  « palier … : missions COUPÉES »).
- Code : `Scripts/Economie/PaliersMissions.cs` ; `CommandesOeufs` / `CommandesBetes` (Update, Proposer, RetirerOffresDuPalier).

## Ce que Benjamin a décidé (2026-12-08)

Après son essai de la boucle (missions trop grosses pour ce qu'il produisait) :
- « **À chaque palier, on augmente le prix de vente**, donc on se fait un peu plus d'argent » : le prix de **tout ce qu'on vend**
  (œufs, bêtes, chevaux…), pas seulement les œufs.
- « **On augmente aussi les quantités demandées**, mais il faut une **bonne progression pour chaque palier** » : « tu es passé de 18
  œufs à 42, c'est énorme ».
- **Pas de plafond** : « s'il a plein de pâturages, il faut qu'il sente qu'il peut en livrer plein » ; les quantités continuent de
  monter jusqu'au dernier palier.
- **Le joueur compose son terrain comme il veut** (6 poulaillers, ou 2 et des bêtes) : rien ne suppose une composition type. Refusé :
  « chaque palier = un ranch de référence » (« ça force le joueur à jouer comme le jeu a envie »).
- « Mets tout ça dans un **tableau**, il ne faut pas que ça dérègle le jeu ».

**L'ancienne méthode, retirée** : chaque client avait ses propres quantités (`ClientOeufs.quantiteParEtoiles` : 6/12/18 pour Mme
Parker… 36/48/60 pour la coopérative) ; les gros clients arrivaient avec la renommée et les missions sautaient d'un coup. Le prix ne
dépendait pas du palier.

## Comment ça marche

- **Le palier du joueur** : `Renommee.PalierDe(renommée)` (Inconnu < 20, Un nom < 40, Quelqu'un < 60, Une figure < 80, Le boss).
  Les ventes directes (boucher, abattoir, Reed, chevaux) prennent son palier ; une MISSION prend le sien (voir plus haut).
- **Les réglages** : `ReglagesRanch > Ventes par palier de renommée > Paliers De Vente`, un rang par palier (`PalierVente`) :
  `prix` (multiplicateur de tous les prix de vente), `oeufsParEtoiles` (les œufs d'une mission 1★ / 2★ / 3★), `betes` (PLUS UTILISÉ depuis le
  2026-12-10 : le nombre de bêtes vient du troupeau du joueur, `CommandesBetes.md`). Fonctions : `PalierDeVente(renommée)`, `PalierDeVenteDuJoueur`, `PrixAuPalier(prix)`,
  `OeufsDeMission(étoiles, palier)`, `BetesDeMission(nombre, palier)`, `PrixAuPalier(prix, palier)` (une mission : son palier).
- **Ce qui est multiplié par le prix du palier** (au moment de l'offre ou de la vente) :
  - les commandes d'œufs : le prix de base du client × palier × étoiles × distance × Hill (`CommandesOeufs.Proposer`) ;
  - Reed Feed : `prixOeuf` × palier (`MarchandFoin`) ;
  - les commandes de bêtes : le prix d'une bête de la demande × palier × distance (`CommandesBetes.Proposer`) ;
  - la vente directe des bêtes : `Acheteur.Facteur` (marché de la viande × `FacteurPalier`) dans tous les prix au kilo (boucher et ses
    colonnes, abattoir), et le veau à l'abattoir ;
  - les chevaux : `AcheteurChevaux.Prix`.
  Pas multiplié : les prix imposés par le tutoriel (le veau de Walt), la recette des commerces possédés (ce n'est pas une vente du
  joueur).
- **La taille des missions** : œufs = `oeufsParEtoiles` du palier, chez n'importe quel client ; bêtes = selon le TROUPEAU du joueur
  et les étoiles (2026-12-10, `CommandesBetes.md`), plus selon le palier.

## Les chiffres de départ

| Palier | Prix × | Œufs 1★ / 2★ / 3★ | Bêtes par mission × |
|---|---|---|---|
| Inconnu | 1,00 | 6 / 9 / 12 | 1 |
| Un nom | 1,20 | 9 / 15 / 21 | 1 |
| Quelqu'un | 1,40 | 15 / 24 / 33 | 1,5 |
| Une figure | 1,65 | 24 / 36 / 48 | 2 |
| Le boss | 1,95 | 36 / 54 / 72 | 2,5 |

Ce qui retient l'économie : le **plafond de renommée** (`Renommee.md` : la renommée ne dépasse pas ce qu'on possède) ; on ne touche les
gros prix qu'avec un vrai ranch, quelle que soit sa composition.

## Pas encore (rien de décidé)

- Les délais ne changent pas (`heuresPreparationParEtoiles`, `margeTrajetParEtoiles`) : à revoir avec les chiffres du jeu.
- Plusieurs offres à la fois pour le gros producteur : en partie réglé par les missions par palier (plusieurs paliers cochés =
  plusieurs offres de chaque niveau).
