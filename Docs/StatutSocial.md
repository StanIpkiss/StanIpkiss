# Statut social du joueur

Relu le 2026-11-10 (création, demande de Benjamin). Codé, pas vu en jeu.

## L'idée

Une réputation de **0 (inconnu)** à **100 (extrêmement connu)**. Elle monte quand le joueur achète des biens, fait des missions
(pas en vendant) ; elle baisse quand il se comporte mal, se fait attaquer et voler ses bêtes… **Jamais toute seule avec
le temps** (choix de Benjamin). **Un statut par joueur** (coop : les PNJ jugent celui qui leur parle).

## Les classes

- **`StatutSocial`** (`Scripts/Joueur`) : composant sur le joueur, posé tout seul s'il manque (`StatutSocial.De(objet)` : le
  joueur de cet objet, sinon celui de la scène). `Valeur`, `Changer(écart)` (borné 0–100, montre la barre), `Poser(v)` (sans
  barre, pour la sauvegarde). Raccourcis pour les autres systèmes : `StatutSocial.Changer(source, écart)`,
  `AchatDeBien(source, prixUnitaire, quantité)`, `AchatDeTerrain(source)`.
- **`BarreStatutSocial`** (`Scripts/UI`) : la barre, **seulement quand le statut change** (choix de Benjamin) : en haut sous la
  boussole, « Inconnu » à gauche, « Extrêmement connu » à droite, rail rempli d'or jusqu'au curseur (losange crème), le curseur
  glisse de l'ancienne valeur à la nouvelle (0,9 s), l'écart au-dessus (vert « +0,5 », rouge « -3 », cumulé si plusieurs
  changements s'enchaînent), puis fondu. Temps réel (marche dans un menu en pause). Cachée avec l'interface ([F1],
  `InterfaceJeu.Masquer`). Créée toute seule (canvas par-dessus le jeu, ordre 44).

## Ce qui le change (branché)

| Quoi | Où | Réglage (`ReglagesRanch` > Statut social) |
|---|---|---|
| Achat d'un bien au magasin | `MenuMagasin` (achat, aussi avec destination) | `statutParBien` (2 par exemplaire) si prix ≥ `prixMinimumBien` (1 000 €) |
| Achat d'un terrain | `PanneauTerrain`, `VenteParcelle` | `statutParTerrain` (5) |
| Dialogue | carte Faire… « Changer le statut social du joueur de… » ; carte Si… « Le statut social du joueur est d'au moins… » | — |

Durée de la barre : `dureeBarreStatut` (3,5 s).

## Sauvegarde

`Sauvegarde.Partie.statutSocial` (-1 dans une ancienne sauvegarde : valeur de départ gardée). Seulement dans les scènes qui ont
une `Sauvegarde` (pas CartePrincipale ni le tutoriel pour l'instant, voir `Systeme.md`) : ailleurs, il repart de 0 à chaque Play.

**Les ventes ne changent PAS le statut** (ni les bêtes, ni les produits au magasin : retirées le 2026-11-10, Benjamin : « je n'ai
pas dit que vendre des bêtes fait monter le statut social »).

## Pas encore

- Les baisses : mauvais comportement, attaqué et volé, n'aide personne quand on le lui demande — à brancher quand ces systèmes
  existeront (`StatutSocial.Changer(source, -x)`).
- Les missions (gain à la fin d'une mission, voir le plan dans `Pnj.md`).
- Le terrain acheté par `MenuTerrains` compte comme un bien (s'il coûte ≥ 1 000 €), pas comme un terrain.
- Ce que le statut change dans le jeu (prix, missions proposées, accueil des PNJ) : à décider avec Benjamin.
