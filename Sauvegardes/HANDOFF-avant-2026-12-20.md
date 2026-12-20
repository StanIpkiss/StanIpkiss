# Passation — session du 2026-12-18 (marquage au fer, bêtes volées, mener les bêtes, le lasso)

**Rien n'est commité** depuis `8e609e7`. Ne rien annuler, ne commiter que si Benjamin le demande.
Passation d'avant (16 décembre) : `Sauvegardes/HANDOFF-avant-2026-12-18.md` ; encore avant : `Sauvegardes/HANDOFF-avant-2026-12-16.md`.
Tout s'essaie dans la scène d'essai « négociation-boucherie » (fenêtre « Négocier avec la boucherie, en direct » : ce n'est qu'un nom,
la scène sert aussi au ranch de tous les jours : pâturage, bêtes, pick-up, van). Version de la scène : `VersionNegociation` 31.

## LE SUJET OUVERT (à reprendre en premier)
**Rendre agréable le moment entre « mes bêtes sont au pâturage » et « celles que je vends sont dans la remorque »** (choisir la bête à
vendre, la sortir, l'amener, la charger). Ses mots : « au moment où on a les bêtes qui sont dans le pâturage et au moment où on les charge
dans la remorque, j'aimerais que ça soit beaucoup plus agréable », « pour l'instant je trouve pas que c'est bien encore » ; il cherche un
système « fluide, efficace, cohérent ».
- **Plus aucune interaction avec une vache ou un taureau sans le lasso** (2026-12-20, sa décision ; remplace [E] « Faire suivre »).
- Il a pensé au lasso, mais demande surtout : **« est-ce que c'est intéressant en jeu ? est-ce que c'est sympa ? »**
- **Refusé** : attraper plusieurs bêtes au lasso en même temps ; pousser les bêtes (déjà essayé, « elles s'en allaient ») ; ma proposition
  « [E] pour le quotidien, lasso pour les bêtes difficiles » (« ça ne me parle pas trop ») ; la bascule de tri au pâturage (« trop de place »).
- Déjà validé, à ne pas casser : le **bouton à l'intérieur du van** pour faire monter (pas de carré jaune) ; le lasso donne poids + qualité.
- Dernière question posée, **sans réponse** : laquelle des 6 étapes est la moins bien (choisir au lasso / garder ou relâcher / recommencer
  par bête / sortir du pâturage / aller au van / charger) ; ou faire un chargement et signaler [F11] au moment pénible.
- Ne pas inventer un système de plus : partir de ce qu'il ressent en jeu.

## Décidé avec Benjamin cette session
- **Marquage au fer** (`Docs/Marquage.md`) : on marque les bêtes achetées ; jamais raté, une fois par bête, satisfaisant, pas un mini-jeu ;
  le fer est un vrai objet sur un **brasero**, pris/reposé avec [E] ; **offert au départ** ; le joueur ne peut pas reculer au-delà d'un seuil.
- **Ce que le fer apporte** (« oui j'aime bien ») : une bête marquée volée par les Hill est revendue dans l'enclos d'un acheteur pendant
  2 jours (`ReglagesRanch.joursBeteVoleeEnVente`), on la reprend avec [E] ; **seuls les clients fidèles préviennent** (téléphone) ;
  une bête non marquée volée est perdue.
- Peser avec un objet : refusé, le lasso suffit.

## Codé, compilé (0 erreur), PAS vu en jeu par moi
1. Marquage au fer : `FerAMarquer`, `MarqueFer`, `Brasero`, sauvegardé (marque des bêtes, fer). Corrections après ses 2 essais : portée,
   marque visible, bête immobile, laisse de recul. Journal `Logs/Tests/marquage.txt`.
2. Bêtes volées : `Clans/BetesVolees.cs`, `Bovin.Voler/Reprendre`, sauvegardé. Boutons « Les Hill volent 2 bêtes (1 marquée, 1 non) »
   (le debug envoie toujours chez Sam, fidèle ; en vrai l'acheteur est au hasard), « Me mettre devant l'enclos de Sam », « Fin des jours ».
3. **Suivi sur la trace** (« elle me suit hyper mal », « quand je recule elle va tout droit ») : `Bovin.SuivreLaTrace` + `Mains.Trace`,
   en file, recul si on revient sur elle. Bouton « SUIVRE : 3 bêtes me suivent, devant les granges », journal `Logs/Tests/suivre.txt`.
4. **Lasso** : une bête du ranch attrapée à pied suit avec une **corde visible** (`Animaux/CordeMenee.cs`), la boucle revient après
   `delaiCorde` 1,5 s ; **une seule à la fois** (le lasso ne se relance pas tant qu'une bête suit, même par « Faire suivre » : à revoir
   avec lui) ; clic droit lâche ; [E] sur une bête qui suit la lâche sans colonne. [E] « Faire suivre » remis. Bouton « LASSO : le lasso
   en main, 3 bêtes libres devant moi ».

## Encore ouvert d'avant (pas revu cette session)
- Passation du 16/12 : la progression avec les bêtes à faire jouer ; l'entretien des bêtes ; le grand van à 4 places (à valider ou retirer).
- `Docs/EnCours.md` est long (plusieurs tâches) : à faire trier par Benjamin.

## Pièges
- La scène est **générée** : changer `SceneEssaiNegociation.cs` et monter `VersionNegociation`, jamais la scène à la main.
- Compiler : `verif.py` du dossier temporaire de Claude puis `dotnet build verif_edit.csproj` (supprimer les .csproj ensuite).
- Répondre **en français**, court, une question à la fois.
