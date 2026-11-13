# Passation — session du 2026-11-12 (clans, territoires, statut par clan, agence des Fox, game design du jeu)

Rien n'est commité. Fiches à jour : `Docs/Clans.md` (territoires, agence, carte), `StatutSocial.md`, **`ClansMecaniques.md` (le game
design : seul le bloc ★ en tête fait foi, le reste est un brouillon)**, `Outils.md`, `Commerces.md`, `Pnj.md`.

## Le jeu (validé par Benjamin — détail dans le bloc ★ de `ClansMecaniques.md`)
- **But** : partir de rien et **devenir le boss de toute la ville**. Le jeu ne s'arrête pas à la dette payée.
- **C'est le joueur qui va vers les clans** (il demande du travail, fait ses preuves). Notoriété **par clan**, **jamais automatique**
  (seuls les choix comptent ; les achats ne comptent plus). Aider un clan fait baisser chez son rival → deux clans amis, un contre soi.
- **Avantages** : Hill = protection (moins de descentes) + petites réductions en ville ; Reed = foin, grain, véhicules, armes moins
  chers ; Fox = terres moins chères.
- **Dette** envers les Hill, payée chaque semaine ou non (sinon : elle grossit, ils prennent des bêtes, jamais le terrain). Chiffres
  validés le 2026-11-13 : 4 800 $, 1 600 $ par semaine, 3 semaines (journée de 15 min). Les Fox peuvent la racheter contre des services (non faits : grosse perte chez les Fox, terres plus chères).
- **Empire** : acheter un commerce = argent + notoriété. **Boss d'un clan** = 100 de notoriété puis tuer son chef → on prend tout ce
  qui est au clan (Fox → toutes les terres à vendre) ; tué avant 100 → retour à 0, un autre chef.
- **Armes** : stylé et cohérent, témoins → le shérif arrive.
- **Encore à trancher** : les travaux de chaque clan et leurs points, les paliers des avantages, le côté négatif (descentes).
- **2026-11-13 : la dette est codée** (`Dette.md`) : banquier, échéance, pénalité, objectif. Prochaine étape demandée par Benjamin : le
  choix des Fox (rachat de la dette contre des services).

## Fait (codé, compile ; peu vu en jeu)
- **Chapeaux de cowboy** : coloris = feutre + ornements (`colorisCowboy`), pastille coupée en diagonale.
- **Territoires** (`TerritoireClan`, enum `Clan`, `Clans`) : zones tracées à la souris (vue Scene), plus petite zone = enclave qui
  l'emporte ; rideaux de debug **F6** (cachés, éditeur/dev seulement) ; la **boussole** écrit le clan 3 s au centre en entrant.
  Hill = centre-ville, route commerciale, rodéo, domaine, shérif ; Reed = tout le désert (suivi sur le sable) + REED FEED ; Fox =
  résidences, agence + parking, villa, FOX REALTY.
- **Statut par clan** (−100 à +100, une barre centrée « Détesté / Inconnu / Respecté » dans la couleur du clan) ; boutons d'essai sur
  `StatutSocial` en Play ; cartes de dialogue par clan.
- **Agence des Fox** : `TerrainAVendre` (toutes les pancartes « À vendre », grands ranchs compris ; pas Ton terrain ni le G caché),
  prix selon le statut (ennemi +100 %, mal vu +50 %, apprécié −25 %, allié −40 %, prix fictifs 1 €/m²), **carte dessinée en 2D**
  (`CarteDessinee` : relief, courbes, forêts, eau, routes, bâtiments ; icônes `IconesCarte` ; zoom/glisser ; photos des terrains),
  **secrétaire** (prefab `SecretaireFox`, `AccesAgenceFox`) ; carte de dialogue « Ouvrir la carte de l'agence des Fox ». La porte
  n'ouvre plus la carte.
- **Outils** : Gomme à arbres (n'a pas pris ses arbres du désert), Retirer tous les arbres du désert, Gizmo au centre, Dessiner la
  carte de l'agence (+ photos), Photographier les terrains.

## À lancer par lui (carte ouverte, puis Ctrl+S)
- Migrations : Territoires des clans / Retracer Hill, Reed, Fox / Retracer le désert des Reed / Reed : garder seulement le désert /
  Déplacer le bureau du shérif / Repères des lieux / Agence des Fox : terrains à vendre / retirer l'accès par la porte.
- Ranch > PNJ > Créer le prefab SecretaireFox, puis l'habiller (« Pour : SecretaireFox ») et la poser.
- Ranch > Carte > Dessiner la carte de l'agence (après tout changement de la carte).
- Réglages supprimés : `statutParTerrain`, `statutParBien`, `prixMinimumBien`, `foxRefusentEnnemi` (remplacé par `hausseFoxEnnemi`).

## Pièges
- **Une autre session a rangé `Editor/Migrations`** (Carte/, Tutoriel/, Pnj/…) : les .csproj de Unity sont périmés tant qu'Unity ne
  les refait pas → compiler hors Unity avec des globs (`Assets\Ranch\Scripts\**\*.cs`, `Assets\Ranch\Editor\**\*.cs`) dans une copie
  temporaire des .csproj.
- `ConstructeurScene` est partielle : noms en double entre fichiers (ex. `DistanceSegment` existe dans ReliefSud).
- Unity coupe la couleur d'un terrain vu de très haut (`basemapDistance`) ; un maillage illisible ne se lit pas (jamais son emprise).
- En conception : **mécaniques concrètes, une question à la fois, ne noter que le validé** (mémoire `conception-noter-valide`).

## Prochaine étape (plan proposé, il n'a pas encore choisi)
1. **Sauvegarde de la carte principale** (argent, statut, terrains achetés : rien n'est sauvé aujourd'hui).
2. **Mesurer ce que gagne un joueur** par semaine de jeu (suivi de partie) → chiffres de la dette.
3. **La dette** (banquier, paiement chaque semaine, objectif, pénalités, bêtes prises).
4. **Les remises des clans** (REED FEED, casse, ville) — paliers à fixer avec lui.
5. **Les travaux** (séance de conception d'abord).
6. **Rachat de la dette par les Fox**.

## Encore ouvert d'avant (session du 2026-11-09 au 11)
- Le vrai corps du joueur ne porte pas encore la tenue de la garde-robe ; fiches de dialogue du sellier, de l'abattoir, du quincaillier.
- Pas de menu [F10] dans CartePrincipale.

## Session du 2026-11-13 (dette, Fox, dialogues, PNJ) — rien n'est commité
- **Dette** (`Dette.md`) : 4 800 $, 1 600 $/semaine, journée 15 min ; banquier par SON dialogue (sujets : accueil → menu → ▣ Dette) ;
  retard = report + 10 % ; rachat par les Fox = objectif « Payer la banque » coché. Saisies de bêtes : validées (2e retard), PAS codées.
- **Contrat des Fox** (`ContratFox.md`) : le PATRON rachète (bureau dans l'agence des Fox, la secrétaire l'y emmène) ; la SECRÉTAIRE donne
  les missions (un objectif par mission, « · 0 / 2 ») ; objectif « Parler à la secrétaire des Fox ». Les services eux-mêmes (œufs, bête,
  habitant) : PAS codés ; question ouverte : l'argent de l'habitant est-il rapporté à la secrétaire ?
- **Éditeur de dialogues** (`Pnj.md`) : Selon… (+ « Autre cas »), sous-dialogues, Retour, relais (double-clic sur un fil), Ranger,
  ▲▼ des choix, Ctrl+clic sur une prise, durée par réplique, choix grisés (Possible) / cachés (Visible). Ne jamais écrire un graphe
  ouvert dans l'éditeur (il réécrase).
- **PNJ** : base procédurale `CorpsPnj` (tout déplacement passe par elle), `GestePnj` (IK), `RegardConversation`, `OrientationPnj`
  (biais du modèle), `MarchePnj` ; `Porte` (Objets.md). À améliorer plus tard (Benjamin : « on améliorera plus tard »). Ligne de MESURE
  « [Orientation] » encore dans la Console (à retirer).
- **Environnement** : en fin de session, PowerShell et la compilation hors Unity ne se lançaient plus (version.dll introuvable) : la
  dernière version (CorpsPnj) n'a été vérifiée que par relecture ; regarder la Console d'Unity.
