# Passation — session du 2026-12-16 (négocier avec la boucherie, la progression avec les bêtes)

**Rien n'est commité** depuis `8e609e7` (boucle de vente validée). Le dossier de travail contient aussi des changements d'avant cette
session : ne rien annuler, ne commiter que si Benjamin le demande.
Passation d'avant (25 au 27 novembre) : `Sauvegardes/HANDOFF-avant-2026-12-16.md`.

## Où on va
- **Le cap** : John devient le plus gros fournisseur de la région et mange les parts des Hill. `Docs/GameDesign.md` fait foi.
- **Chaque commerçant a un problème** que le joueur résout d'abord ; ensuite seulement on négocie avec lui. Premier prototype : Sam Miller.
- **Refusé, ne pas reproposer** : devenir maire, acheter des commerces, mener le troupeau à cheval, une négociation tout en dialogue.
- La liste de ses demandes : `Docs/EnCours.md`.

## Décidé avec Benjamin
- Sam : les Hill lui vendent des bêtes maigres. Il en veut **une de 500 kg** (chiffre à revoir) ; le poids compte **seulement pour la 1re bête**.
- Son problème réglé **ne rapporte pas d'argent** : il ouvre la négociation.
- Vente : Sam donne des **liasses à la main**, une par une, qui vont dans la poche de John, puis « +… $ » en vert.
- Mettre une bête dans l'enclos : la **colonne de [E]**, « Mettre X dans l'enclos ».
- Sam interpelle John s'il le voit, et reste là pendant toute la négociation.
- Toujours **le vrai jeu** dans les essais (vraies bêtes, vrais véhicules), jamais une version inventée.

## Fait
**Joué par Benjamin** : la négociation et une vente complète (4 bêtes, 3 880 $, journal du 16/12 à 15 h 35).

**Codé, compilé (0 erreur), PAS encore vu en jeu :**
1. **Le paiement retouché** (`RemiseArgent`) : bras pliés, dialogue effacé pendant le geste. Bouton « TOUT LANCER : Sam me paye ».
   Réglages dans « Négocier : en direct » ; s'il clique « Garder ces réglages », lire `Logs/Tests/remise_argent.txt` et les mettre dans le code.
2. **La colonne de l'enclos** (`EnclosVente`).
3. **La progression avec les bêtes** : bouton « TOUT LANCER : la progression avec les bêtes ». Même scène que la négociation, agrandie à
   160 × 110 m ; elle **se reconstruit au premier lancement** (version 7). Quatre pâturages (3, 8, 12, 18 bêtes), tous les abreuvoirs et râteliers,
   tous les transports ; à l'étape 4 un employé apporte l'eau et le foin. Détail : `Docs/NegociationBoucherie.md`.
4. **Le grand van à 4 places** (`GrandVan`) : ajouté par Claude, pas demandé par Benjamin ; provisoire, vendu nulle part. **À valider ou à retirer.**

## À faire ensuite
1. Benjamin lance la progression ; lire `Logs/Tests/progression_betes.txt` (eau, foin, soif, faim, employé) et la console.
   À regarder surtout : la scène se construit sans erreur, l'employé est bien réglé (sinon « EMPLOYÉ PAS RÉGLÉ » dans le journal), rien ne se
   chevauche devant les pâturages, les pancartes se lisent depuis la rue, les bêtes entrent et sortent du grand van.
2. **L'entretien des bêtes**, qu'il trouve « très primaire ». Trois idées proposées, **pas de réponse, rien à coder** : une bête malade à
   repérer et soigner, faire tourner les pâturages, les naissances. Lui reposer la question.
3. Plus tard : le problème des autres commerçants ; le paiement à la main chez les autres acheteurs ; agrandir le vrai enclos de vente
   (5 places, 12 dans l'essai) ; **sauvegarder** problème réglé, fidélité et vente en cours (rien n'est sauvé, il le sait).

## Encore ouvert dans l'ancienne passation (à vérifier, pas revu cette session)
- Panier à œufs : invisible en main, disparaît quand on le lâche, nombre d'œufs à montrer par une image.
- Poser un meuble porté ; gros objets qui dépassent de la benne.
- PC : ne proposer à un employé que ce qui est sur son ranch ; PNJ mal placé dans la voiture.

## Où est le code
- `Scripts/Economie/` : `Negociation`, `NegociationCommercant` (chiffres, sur le prefab de Sam), `ProblemeBetesMaigres`, `RemiseArgent`,
  `EssaiNegociation`, `EssaiProgressionBetes`.
- `Editor/Outils/` : `SceneEssaiNegociation.cs` (la scène, le dialogue, la fenêtre), `SceneProgressionBetes.cs` (les 4 étapes).
- `Scripts/Vehicules/Remorque.cs` : les places du van, une ou plusieurs par couloir.
- Copies d'avant : `Sauvegardes/Progression-betes-2026-12-16/`, `Sauvegardes/Negociation-avant-probleme-2026-12-16/`.

## Pièges
- La scène est **générée** : changer le générateur et monter `VersionNegociation`, jamais la scène à la main.
- Le dialogue de Sam n'est **jamais réécrit** une fois créé.
- Un jour de jeu = 15 minutes réelles.
- Sur Windows, une commande trop longue ne part pas : écrire les gros fichiers un par un.
