# Interface : HUD, menus, fiches, boussole

Dossier : `Assets/Ranch/Scripts/UI/`. Textes en TextMeshPro. Règle de Benjamin : rien d'affiché qui ne soit
indispensable (mémoire « UI minimale »).
Relu le 2026-10-16.

## Deux sortes de menus

| | `MenuPnj` | `MenuFlottant` |
|---|---|---|
| Panneau | existe dans la scène (construit par le générateur, `ConstructeurMagasin`…) | créé par code à la 1re ouverture (`Obtenir(ref instance)`), sur le Canvas de l'InterfaceJeu |
| Dérivés | MenuMagasin (MenuMateriel, MenuMarche, MenuTerrains, MarchandFoin), MenuVente, MenuBilanJournee | MenuStockage, MenuDialogue |
| Ouverture | `Ouvrir(mains, horaires)` | `OuvrirPour(mains)` (flou derrière sauf `Flouter` faux) |
| Fermeture | [E] ou Échap (sauf `FermeAuClavier` faux), commerce qui ferme, `Rafraichir()` faux | [E] ou Échap, `Rafraichir()` faux ; curseur reverrouillé 3 images après |

Les deux : `[DefaultExecutionOrder(10)]` (après Interaction : la touche qui ouvre ne referme pas dans la même image),
`mains.MiniJeuEnCours`, `mains.MenuOuvert`, `Joueur.RegardBloque`, curseur libre ; `Rafraichir()` chaque image.
`FabriqueUI.AssurerClics(canvas)` ajoute un GraphicRaycaster et un EventSystem (module du nouvel Input System) s'ils
manquent.

## InterfaceJeu — le HUD (aucune logique de jeu)

- `AfficherInvite(texte, peutAgir)` (au centre, grisé si on ne peut pas), `AfficherConsigne(texte)` (en bas : les
  commandes d'un geste), `AfficherMessage(texte)` (en haut, 2 s en temps réel), `AfficherInspection(animal)` (la fiche
  de la bête regardée : Bovin ou Poule, jauges colorées : rouge ≤ 20, orange ≤ seuil, vert au-dessus).
- L'argent en continu.
- Masquer toute l'interface : `ReglagesRanch.masquerInterface` (aussi en Play), inversé par [F1]
  (`toucheMasquerInterface`) ; et `InterfaceJeu.Masquer(true/false)` (un compteur) quand le jeu la cache un moment (la fiche d'un cheval en main).

## Les autres écrans

- **FabriqueUI** (statique) : briques créées par code : `Rect`, `Placer`, `Etirer`, `Texte`, `Contourer`, `Panneau`,
  `Bouton`, `Alignement`, `AssurerClics`.
- **CouleursTexte** : les couleurs des textes enrichis (Ok vert, Manque rouge clair, Danger, Attention orange, Libelle
  beige, Or).
- **MenuDialogue** (MenuFlottant, scène nette) : `MenuDialogue.Ouvrir(mains, qui, texte, (réponse, suite)…)` : un
  rectangle en bas, le nom, la réplique, les réponses numérotées (clic ou touche 1–9). Une réponse avec `suite`
  remplace la réplique par ce que rend la suite et disparaît ; sans suite, elle ferme. Utilisé par l'employé.
- **Pancartes** : toute pancarte tenue en main se lit de la même façon (caméra en plongée, interface cachée par `InterfaceJeu.Masquer`, planche qui flotte) : voir `Pancartes.md`.
- **PlancheCheval** (sur la pancarte tenue en main, `FichePancarte` en mode « cheval » ; ouverte par `FicheCheval`, une `Pancarte`) : la fiche d'un cheval de box écrite sur la planche, avec des jauges et des lignes de compétences cliquables à la souris (lancer une séance d'éducation). Voir `Education.md`.
- **MenuStockage** + **CaseGlissable** : voir `Stockage.md`.
- **MenuVente**, **MenuMagasin** et dérivés : voir `Commerces.md`.
- **MenuBilanJournee** (MenuPnj, ouvert par le lit) : écran noir, « N jours au ranch », gain ou perte du jour ;
  le jeu est en pause (`Pause.Demander`) jusqu'à « Continuer » ; [E] et Échap ne ferment pas.
- **FichePancarte** : la planche tenue en main (enfant de la caméra, canvas dans le monde). Pâturage : nom, niveau,
  occupants/max, puis les bêtes (type, poids, âge, qualité, naissance prévue), `betesVisibles` à la fois, la molette
  fait défiler. Poulailler : poules/max, œufs dans les nids, niveau de chaque mangeoire et abreuvoir, puis les poules.
- **Boussole** (en haut) : bande des points cardinaux qui défile avec le cap de la caméra (nord = +Z), petits traits,
  icône orange de l'objectif (au bord si derrière soi), distance sous 50 m, et une ligne de mission dessous.
  `Boussole.Viser(point, mission)` / `Boussole.Effacer()` (statiques ; remis à zéro à chaque Play). Utilisée par le
  tutoriel de Stanley.
- **FlouDeFond** : un Volume global de profondeur de champ (flou gaussien) créé à la première demande, en fondu ;
  allume le post-traitement de la caméra le temps du flou puis le remet.
- **AffichageHeure** : PROVISOIRE, l'heure en bas à gauche (objet « Heure » de l'interface ; à supprimer avec le script).
- **InterfaceCinematique** (tutoriel de Stanley) : bandes noires, réplique en bas écrite lettre par lettre
  (`Dire(qui, texte, attendre)`, `ToutEcrit`, `EcrireTout`, `Taire`), écran noir (`Noir`, `Fondu`), titre du jeu
  (`Titre`).
- **InterfaceTutoriel** (ancien tutoriel de Walt) : objectif en haut à gauche, réplique en bas, écran de fin.

## Éditeur

L'interface plein écran apparaît comme un immense panneau dans la vue Scene : `Editor/InterfaceCacheeDansScene.cs` la
masque dans la vue Scene seulement (menu « Ranch > Interface dans la vue Scene » pour la remontrer). Les images des
produits du magasin sont des photos des objets prises à la construction (`Genere/Icones`).

## La roue d'actions

`RoueActions` (`Scripts/UI/`) : roue ouverte par un appui long sur [E] sur ce qui implémente `IActionsRoue` (le cheval) ; voir `Elevage.md`, « La roue d'actions ». Un anneau circulaire en parts égales ; pas de curseur : la souris pousse un point, [E] relâché fait l'action choisie.
