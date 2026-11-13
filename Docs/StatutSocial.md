# Statut social du joueur

Relu le 2026-11-12 (un statut PAR CLAN, une seule barre ; demande de Benjamin). Codé, pas vu en jeu.

## L'idée

**Un statut par clan** (Hill, Reed, Fox), de **-100 (détesté)** à **+100 (respecté)** ; **0 = inconnu**. Une seule valeur fait les deux
(choix de Benjamin, 2026-11-12 : pas de notoriété et de réputation séparées) : la **distance au milieu** dit à quel point le joueur est
connu, le **côté** dit ce que le clan pense de lui. Aider un clan coûte auprès des autres : **le joueur choisit** (Benjamin : « tu perds
quelque chose mais tu gagnes aussi quelque chose »). **Jamais tout seul avec le temps.** **Un par joueur** (coop).

Le **territoire** (`Clans.md`) dit quel clan compte : une source sans clan précis touche le clan du territoire où elle se passe ; en
terre neutre, rien ne bouge.

## Les classes

- **`StatutSocial`** (`Scripts/Joueur`) : composant sur le joueur, posé tout seul s'il manque (`StatutSocial.De(objet)`). Champs
  `hill`, `reed`, `fox` (-100 à 100, réglables dans l'inspecteur). `Valeur(clan)`, `Changer(clan, écart)` (borné, montre la barre),
  `Poser(clan, v)` (sans barre, pour la sauvegarde). Raccourcis : `StatutSocial.Changer(source, écart)` (clan du territoire de la
  source), `Changer(source, clan, écart)`, `ValeurDe(objet)` (clan du territoire), `ValeurDe(objet, clan)`, `ClanIci(objet)`,
  (plus d'`AchatDeBien` ni d'`AchatDeTerrain` : retirés le 2026-11-12). Posé sur le joueur dès le début de la scène. Option `barreStatutEnEntrant` (décochée) : la barre
  montre aussi le statut en entrant dans un territoire. **Le joueur voit le clan du territoire sur la BOUSSOLE** (Benjamin,
  2026-11-12) : en ENTRANT dans un territoire, `Boussole` écrit le nom du clan, dans sa couleur (Merriweather, 24, lettres espacées),
  CENTRÉ sous la bande : il descend en grossissant et en apparaissant (0,4 s), reste `dureeNomClan` (3 s, sur la boussole), puis
  s'efface en remontant (0,6 s). Rien en terre neutre.
- **Essayer** : en Play, sur le composant `StatutSocial` du joueur (`StatutSocialEditeur`) : le territoire où il est, une ligne par
  clan avec -10 / -5 / +5 / +10, et « Gain Reed +8, perte Hill -4 » (deux clans d'un coup).
- **`Clans`** (`Scripts/Clans/Clan.cs`) : couleur (celle des territoires) et nom affiché (`Langue.T`) de chaque clan.
- **`BarreStatutSocial`** (`Scripts/UI`) : UNE barre, en haut sous la boussole, seulement quand elle a quelque chose à dire. Le nom du
  clan dans sa couleur (Merriweather) au-dessus ; « Détesté » à gauche, « Inconnu » au milieu (trait crème), « Respecté » à droite ;
  le rail se remplit du MILIEU jusqu'au curseur (losange crème), dans la couleur du clan ; l'écart au-dessus du curseur (vert « +5 »,
  rouge « -3 », cumulé pour un même clan) ; le curseur glisse (0,9 s), puis fondu. **Plusieurs clans touchés d'un coup** : chacun à son
  tour, dans l'ordre des changements (une faveur : le gain, puis la perte). En entrant dans un territoire : sans écart, et rien si la
  barre est déjà là. Temps réel (marche dans un menu en pause). Cachée avec l'interface ([F1]). Canvas créé tout seul (ordre 44).

## Ce qui le change (branché)

**Règle (2026-11-12, Benjamin : « il ne faut pas que ce soit automatique »)** : rien ne change le statut tout seul. Les achats (magasin,
terrain, agence des Fox) ne comptent plus (retirés avec leurs réglages `statutParBien`, `statutParTerrain`, `prixMinimumBien`). Seuls les
CHOIX du joueur le changent ; le barème proposé est dans `ClansMecaniques.md` § 0 bis, les actions sont à concevoir avec Benjamin.

| Quoi | Où | Clan |
|---|---|---|
| Dialogue | cartes Faire… « Changer le statut du joueur ici (clan du territoire) / chez les Hill / Reed / Fox de… » ; cartes Si… « Le statut du joueur ici / chez les Hill / Reed / Fox est d'au moins… » (-100 à 100) | « ici » = territoire du PNJ |

Yarn : `statut_min`, `statut_hill_min`, `statut_reed_min`, `statut_fox_min` ; `<<changer_statut x>>`, `<<changer_statut_hill x>>`,
`<<changer_statut_reed x>>`, `<<changer_statut_fox x>>`.

Durée de la barre : `dureeBarreStatut` (3,5 s).

## Sauvegarde

`Sauvegarde.Partie.statutHill / statutReed / statutFox`, `statutParClan` (faux dans une ancienne sauvegarde : valeurs de départ
gardées). L'ancien `statutSocial` (0 à 100, notoriété seule) n'est plus relu. Seulement dans les scènes qui ont une `Sauvegarde` (pas
CartePrincipale ni le tutoriel pour l'instant, voir `Systeme.md`) : ailleurs, il repart de 0 à chaque Play.

**Les ventes ne changent PAS le statut** (ni les bêtes, ni les produits au magasin : retirées le 2026-11-10, Benjamin : « je n'ai
pas dit que vendre des bêtes fait monter le statut social »).

## Le plan (décidé avec Benjamin le 2026-11-12)

1. **La barre, une valeur par clan** — fait (cette fiche).
2. Un **clan sur la fiche de chaque PNJ** (Hill, Reed, Fox ou aucun : un PNJ sans clan suit le territoire où il vit) + les **trois chefs
   de clan** (noms fictifs, laissés à Claude).
3. Les **faveurs** : un chef propose un service qui se joue avec ce qui existe (livrer, apporter, laisser un panneau…), le joueur
   accepte ou refuse ; objectif à l'écran ; gain auprès du clan, perte auprès des rivaux. Une faveur = un asset réglable.
4. Les **conséquences**, une par clan : prix chez les Hill, entraide des Reed, offres et pression des Fox.
Plus tard : un **téléphone** avec les contacts (idée de Benjamin) ; il lira les mêmes valeurs.

## Pas encore

- Les baisses : mauvais comportement, attaqué et volé… à brancher quand ces systèmes existeront.
- Le terrain acheté par `MenuTerrains` compte comme un bien (s'il coûte ≥ 1 000 €), pas comme un terrain.
