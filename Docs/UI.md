# Interface : HUD, menus, fiches, boussole

Dossier : `Assets/Ranch/Scripts/UI/`. Textes en TextMeshPro. Règle de Benjamin : rien d'affiché qui ne soit
indispensable (mémoire « UI minimale »).
Relu le 2026-11-02 (panneaux de menu orphelins cachés au chargement) ; avant : 2026-10-28.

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

**Panneau orphelin** (2026-11-02) : le panneau d'un `MenuPnj` est caché par son menu (sur le PNJ) à l'Awake ; PNJ supprimé (avec son bâtiment), le
panneau restait affiché, vide, dès le lancement (« MenuFoin », puis MenuMarche, MenuMateriel, MenuTerrains dans le bac à sable). Maintenant, à chaque
scène chargée (`SceneManager.sceneLoaded`, après les Awake), un panneau « Menu… » à la racine d'un Canvas, affiché, qu'aucun MenuPnj ne gère, est caché
(message dans la console : on peut le supprimer de la scène). Banc `InterfaceOrpheline`. **À faire** : la ligne d'aide en bas des menus (« Clic : voir un
produit · Molette : défiler · [E] ou Échap : fermer ») est contraire à la règle « aucun texte d'aide ».

## InterfaceJeu — le HUD (aucune logique de jeu)

- **Aucun texte d'aide à l'écran** (règle de Benjamin du 2026-10-28, voir CLAUDE.md) : plus d'invite au centre, plus de commandes en bas (cheval, mini-jeux, PC),
  plus de ligne de l'objet tenu au-dessus de la barre. `Viser(utilisable)` : quand on vise ce qui est utilisable, le point du viseur (« Viseur ») est caché et seul un petit
  cercle reste (« CercleViseur », créé par code) ; `AfficherInvite(texte, peutAgir)` ne fait plus que ça (le texte est ignoré). `AfficherConsigne(texte)` (en bas) ne sert plus qu'au texte
  d'une séance d'éducation. `AfficherMessage(texte)` (en haut, 2 s en temps réel) : les messages courts (refus, « Inventaire plein », « Panier plein »).
  Les scènes construites avant gardent des objets « Invite » et « EnMain » vides, inutilisés. **Plus de fiche de la bête visée** (retirée le 2026-10-28, à la demande
  de Benjamin, avec sa création dans le générateur) : l'état d'une bête se lit dans sa roue d'actions (part « État »). Les scènes construites avant gardent
  un objet « Inspection » caché, inutilisé.
- L'argent en continu.
- `AfficherMonture(cheval)` : les jauges rondes du cheval monté en bas à droite de l'écran (`JaugesMonture`, créé par code à la première monte ; voir `Chevaux.md`,
  « Jauges en selle »).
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
Une **action d'état** (`ActionRoue.titre` + `jauges`, des `JaugeRoue` : nom, image, valeur lue en direct, seuil) ne fait rien au relâché : survolée, elle ouvre à droite de la roue
un **panneau d'anneaux** (cadre arrondi au bord doré, le titre, un anneau par jauge rempli selon la valeur, rouge ≤ 20 / orange ≤ seuil / vert, son image et son % au centre ;
pas de nom dessous : l'image suffit, Benjamin). Les images (barres, goutte, assiette et couverts, croix, étincelles, cadre arrondi) sont dessinées par code (`IconesRoue`).

## Objectifs (2026-10-30)

Règle de Benjamin (exception voulue à « aucun texte d'aide ») : quand le joueur a un objectif, il s'écrit en **phrase courte**, **en gras**, à **gauche, un peu au-dessus du milieu de l'écran** (140 px de référence au-dessus), avec une **case** ; fait : la case se **coche** (deux traits verts), le texte passe en **vert**, puis la ligne s'efface en fondu (1,4 s + 0,5 s). Un objectif dit quoi faire, jamais quelle touche. `Scripts/UI/Objectifs.cs` (créé tout seul, un canvas par-dessus le jeu) : `Objectifs.Ajouter(clé, texte)`, `Cocher(clé)`, `Retirer(clé)` (effacé sans être coché), `Echouer(clé, raison)` (2026-10-30 : une croix rouge, la raison en rouge, 2,5 s, puis effacée) ; `Affiche`, `Coche`, `Texte` pour le banc. Branché sur les séances de compétition (`EducationCheval`, 2026-11-02 : « Réussir l'arrêt glissé dans la zone dorée • • • ») et sur les séances d'élevage (`SeanceElevage` : « Mener le cheval au rond à la longe », l'objectif de chaque manche avec son numéro (« Seller le cheval (1/3) », « Marcher avec le cheval sans le lâcher (1/3) »), « Reprendre le cheval à la longe pour recommencer ») et le mini-jeu de la selle (« Poser la couverture sur le dos », « Poser la selle sur la couverture », « Boucler la sangle », « Ne pas bouger : il s'agite »). Vu au banc (`AccepterLaSelle`) : comme la maquette de Benjamin. **Retouché le 2026-10-30** (« des objectifs, pas des actions ») : les lignes par pièce et par étape sont retirées ; la séance n'a plus que son but (« Le seller, puis le maîtriser • • • »), le retour au milieu du rond et la ligne rouge d'un raté.
