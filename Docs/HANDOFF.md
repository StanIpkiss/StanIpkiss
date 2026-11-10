# Passation — session du 2026-11-09 (PNJ : apparence, routine, créateur, dialogues)

Rien n'est commité. Tout le système PNJ est décrit dans `Docs/Pnj.md` (vision + « Décisions de Benjamin » + « État du prototype ») :
le relire avant toute étape. Prototype dans `Assets/_Sandbox/VieDesPnj/` (Scripts, Editor, Prefabs, Scenes, Pieces, Personnages, Dialogues).
(Passation précédente, carte : affleurements, feuilles d'automne, herbe 3D pas vus en jeu — voir `Docs/Exterieur.md`.)

## Fait
- **Apparence (validée en jeu)** : pièces du pack Modular Man sur le squelette de `Joueur.fbx` (`ApparencePnj`, `CataloguePiecesPnj`),
  bindposes recalculées sur la vraie pose de repos (rangée dans le catalogue), morphologies = shape keys faites dans Blender sur
  chaque pièce (`Personnages.blend`, collection PNJ_Pieces, scripts `morphologies_pnj.py`, `export_pnj.py`, rangée PNJ_Morphologies),
  couleurs dans les sommets (shader `Ranch/CouleurSommets`), 4 chapeaux de cowboy exportés (`export_chapeaux_pnj.py`, métaux en URP Lit),
  catalogue Blender `Personnages/AssetsPersonnages.blend` (`catalogue_pieces.py`).
- **Commerces de Beckwood** : porte + pièce au RdC (`Editor/Migrations/CommercesOuverts.cs`, aussi dans `ConstructeurBeckwood`), repères PNJ.
- **Commerçant** du GENERAL STORE dans CartePrincipale (`PoserCommercant`, relançable = complète) : `RoutineCommercant` (routine fixe,
  habite à l'étage), fiche « Commercant1 », capsule pour être visé, `DialoguePnj`.
- **Créateur de personnages** : fiches `ProfilPnj` ; scène `CreateurPersonnages.unity` + `MenuCreationPersonnage` (menu « Sims » :
  onglets, vignettes `VignettesPieces`, pastilles, curseurs, liste des fiches, Nouveau, Terminer). **Cabine d'essayage** (`CabineEssayage`).
- **Dialogues** : Yarn Spinner 3.2.8 (paquet Git `#current`) = moteur caché ; `MemoirePnj` (souvenirs + relation) ; `PontYarn`
  (fonctions/commandes) ; `PresentateurDialogueRanch` → `MenuDialogue` ; **éditeur visuel** « Ranch > Dialogues » (`FenetreDialogues`,
  GraphView) : cartes avec photo (`PortraitsPnj`), choix reliés, `GrapheDialogue` = source, `ExportYarn` réécrit le `.yarn` ;
  colonne Personnages ; **onglet Carte** = plan 2D dessiné (`CarteDesPnj.DessinerPlan`) + zones + PNJ cliquables.
- Code du jeu touché : `MenuDialogue` (FermerDans, FermerMaintenant, Afficher), `ConstructeurCartePrincipale.ZonesDeLaCarte`
  (lecture seule), `ConstructeurBeckwood`, `anglais.txt` (libellés PNJ). Fiches : `Docs/Pnj.md`, `UI.md`, `Generateurs.md`.

## Décisions de Benjamin
- Noms en français ; tout texte visible traduit ; pas de LLM dans le jeu (IA de jeu classique ; LLM seulement en scène d'essai).
- Une seule teinte de peau par corps, ses 7 teintes (#F8D2BB…#78412C). Morphologies faites dans Blender, pas par code.
- PNJ de la ville d'abord ; routine fixe avant la personnalité ; commerçant à l'étage, pas de pause midi ; dans SA carte principale.
- Outils **visuels**, pas de texte : il a refusé d'écrire du Yarn (VS Code inutile) → éditeur de cartes dans Unity.
- Un personnage = sa fiche = son dialogue (`ProfilPnj.dialogue`) ; navigation par la carte 2D (style plan de ville bleu nuit).

## Pas fini / à vérifier
- **Pas vus** : le plan simplifié (routes + noms des espaces seulement, sa demande : « lisible, je m'en fiche des arbres ») et
  les photos des cartes de dialogue.
- Éditeur partie 2 : cartes **Condition** (connait, souvient, confiance…) et **Effet** (retenir, relation) ; le « Bonjour / Ah,
  rebonjour » du commerçant a disparu en passant aux cartes (ancien `.yarn` dans `Sauvegardes/Commercant-ecrit-a-la-main.yarn`).
- Mémoire des PNJ **pas sauvegardée** (ToJson/DepuisJson prêts ; brancher sur `Sauvegarde` = code du jeu → demander).
- Traductions des répliques écrites dans l'éditeur (ex. « Oui, je veux tester les vetements » sans accent) : pas dans anglais.txt.
- Corps du joueur pas modulable (la cabine montre un mannequin) ; prix des vêtements plus tard.
- `DialogueCommercant.cs` (ancien) peut être supprimé ; `EssaiApparencePnj` impose les teintes au rang de devant (outil d'essai).

## Pièges
- `Joueur.fbx` part de la 1re image d'Idle, pas du repos : toujours les bindposes du catalogue (relancer « Préparer l'essai… »).
- Pièces : Read/Write obligatoire (sinon couleurs perdues) ; Animator en AlwaysAnimate (squelette nu = « invisible »).
- Couleurs de référence d'un pack : les MESURER dans la palette (#EE9B69 peau), jamais à la main.
- `MenuDialogue` : une réponse avec suite ne ferme pas seule → `FermerDans` ; [E]/Échap ferment et arrêtent Yarn.
- Yarn : la réplique avant des choix porte « lastline » ; `#auto` = 2 s ; nom « PNJ: » = le PNJ à qui l'on parle.
- NewScene décharge les assets juste créés : les recharger par leur chemin après (bug du créateur corrigé).
- `ArriveeApresTutoriel` téléporte John devant « Ton terrain » dans CartePrincipale : décocher `DepartApresTutoriel` pour tester ailleurs.
- 1 h de jeu = 37 s : les trajets à pied longs sont impossibles (d'où « habite à l'étage »).
- Vérification hors Unity : csc de Unity + `Library/ScriptAssemblies` (+ DLL Yarn) ; Unity recompile au focus.

## Prochaine étape
1. Benjamin redessine le plan (onglet Carte) et dit s'il est lisible (routes + noms) ; corriger le tri des routes (`CarteDesPnj.SorteDe`) si besoin.
2. Éditeur de dialogues partie 2 : cartes Condition (sorties oui/non) et Effet, exportées en `<<if>>`/`<<retenir>>` ; refaire le
   « Bonjour / Ah, rebonjour » du commerçant avec elles.
3. Puis, avec son accord : sauvegarde de la mémoire ; étape 2 de la feuille de route (besoins + cerveau utilitaire).
