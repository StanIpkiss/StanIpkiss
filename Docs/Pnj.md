# Système PNJ — Vision et architecture

> Document de référence pour le système PNJ de **DontTouchMyRanch**.
> À lire **avant chaque étape** de développement de ce système.
> Il décrit la cible finale. Chaque étape n'en construit qu'une partie, mais aucune étape ne doit bloquer les suivantes.

Relu le 2026-12-21 (tous les PNJ marchent plus vite, « il marche trop lentement » : `CorpsPnj.vitesseMarche` 1,35 → 1,9 m/s, élan, freinage et virages plus vifs ; une caisse se tient à deux mains, `DeuxMainsPnj` ; à essayer) ; 2026-12-09 (optimisation de MorphologiePnj, MarchePnj, CorpsPnj, ConducteurPnj) ; 2026-11-17 (le commerçant et le promeneur deviennent des habitants, plus personne ne disparaît ; corrections de l'audit : nuit
sautée, places prises, voiture bloquée, prises du corps ; relecture : horaire commencé après la fermeture, « dedans » trop large,
ouverture du matin après une nuit, corps rendu par un témoin/combattant désactivé). Les sections 1 à 6 sont la vision (inchangée) ; « Décisions de Benjamin »
la corrige là où elle a changé ; « État du prototype » dit ce qui existe.

**Le prototype `_Sandbox/VieDesPnj` est déjà utilisé par le jeu (tutoriel, combat, loi, vols : 21 fichiers) ; à déplacer dans
`Assets/Ranch/Scripts/Pnj` quand le système sera validé (décision du 2026-11-17).**

---

## 1. Le but

**La ville doit être vivante.**

Le joueur doit sentir que chaque habitant a sa propre vie, ses envies, ses habitudes et son caractère, et qu'il agit par lui-même, même quand le joueur ne regarde pas.

Ce qui compte le plus pour le joueur :
1. **Parler avec les PNJ** : ils parlent de ce qui les préoccupe *maintenant*, avec leur caractère, et selon ce qu'ils pensent du joueur.
2. **Faire des choses avec eux** : boire un verre, les embaucher, les aider, les payer, les intimider, leur confier une mission.
3. **Laisser des traces** : ce que fait le joueur est vu, retenu, raconté. La ville réagit.

Tout le reste (besoins, scores, rumeurs) n'est que le moteur qui rend ces trois choses crédibles. Le joueur ne voit jamais les chiffres, il voit leurs effets.

### Lien avec les piliers du jeu
- **Construire** : les PNJ sont clients, employés, fournisseurs du ranch.
- **Protéger** : ils peuvent devenir alliés ou ennemis, informer ou trahir.
- **Corrompre** : pots-de-vin, intimidation, faveurs ; leur réussite dépend de la personnalité et de la relation.

---

## 2. Échelle
- Environ **30 PNJ** dans la ville pour l'instant.
- Tous les PNJ utilisent **le même système**. Leur profondeur varie selon leur importance :
  - **Figurants** : routine + réaction à la réputation du joueur.
  - **Habitants** : besoins, traits, mémoire, rumeurs, dialogues.
  - **Personnages clés** (shérif, maire, chefs de faction, concurrent) : tout cela + missions écrites à la main.

---

## 3. Architecture cible

### 3.1 Qui est le PNJ — `NPCProfile` (ScriptableObject, données fixes) → `ProfilPnj`
- Identité : nom, rôle, faction, domicile, lieu de travail.
- **Traits** (axes 0-100) : Avidité, Sociabilité, Tempérament, Paresse, Loyauté, Peur, Bavard… (liste extensible).
- **Fiche "qui je suis"** (texte, utilisée par les dialogues) : objectif personnel, peurs, secrets, opinions sur les autres PNJ et les factions.
- Besoins et inventaire de départ.

### 3.2 Où il en est — état runtime (classe sérialisable, sauvegardée)
- Valeurs actuelles des besoins, argent, inventaire.
- Relation avec le joueur (confiance, respect, peur).
- Souvenirs et rumeurs connus.
- Action en cours.

**Règle :** on ne modifie jamais un ScriptableObject en jeu. Le profil est fixe, l'état évolue.

### 3.3 Comment il décide — IA utilitaire (`NPCBrain` → `CerveauPnj`)
- Les **besoins** baissent avec le temps (faim, repos, social, argent, nicotine…).
- À intervalles réguliers (pas chaque frame), le PNJ **note toutes les actions possibles** et choisit la meilleure.
- Score = gain sur les besoins (pondéré par l'urgence) × multiplicateurs de traits × bonus d'horaire − coût (distance, argent, temps) + léger aléatoire.
- L'emploi du temps est un **biais**, pas une règle : "travailler" est bien noté en journée, mais un PNJ épuisé ou paresseux peut sécher.

### 3.4 D'où viennent les actions — 3 sources
1. **Les lieux** (`SmartLocation` → `LieuActif`) : saloon, magasin, marché… avec horaires d'ouverture.
2. **Les objets que le PNJ possède** : son paquet de cigarettes propose "fumer".
3. **Le PNJ lui-même** : flâner, se reposer, discuter avec quelqu'un à proximité.

Chaque action a des **conditions** (objet requis ou absent, argent, horaire, lieu ouvert) et un **coût**.
Exemple de référence : un PNJ qui a des cigarettes fume les siennes. Il ne va en acheter que quand son paquet est vide, que le magasin est ouvert et qu'il a l'argent.

Le **joueur** peut participer aux actions (boire avec un PNJ, l'aider, le payer) : c'est le même système.

### 3.5 Mémoire et rumeurs
- Toute action marquante émet un **événement** : qui, quoi, contre qui, gravité.
- Les PNJ à portée en gardent un **souvenir**, qui s'efface avec le temps.
- Lors d'actions sociales, les PNJ **se transmettent** des souvenirs (selon le trait Bavard).
- L'opinion d'un PNJ = ses souvenirs pondérés par **ses** valeurs (un loyal déteste la trahison, un avide se fiche des pots-de-vin).
- Les rumeurs concernent aussi les PNJ entre eux, pas seulement le joueur.

### 3.6 Dialogues — hybride (remplacé : pas de LLM dans le jeu, voir Décisions)
- **Écrit à la main** : structure des missions (objectifs, conditions, récompenses) et moments clés.
- ~~Généré par IA (LLM)~~ : répliques du quotidien **écrites** par thème, selon la fiche et l'état du PNJ.
- Règle gardée : **le jeu décide**. Un dialogue ne choisit que parmi des intentions/effets autorisés par le jeu (fonctions et commandes déclarées), jamais d'écriture libre dans l'état.

### 3.7 Missions
- Écrites à la main (`QuestDefinition` → `DefinitionMission`, ScriptableObject) : conditions, objectifs, récompenses, conséquences (argent, statut, réputation de faction).
- **Déclenchées par la simulation** : une mission apparaît quand ses conditions sont réunies (opinion, souvenir, besoin du PNJ). Le contenu est contrôlé, le moment paraît naturel.
- Les objectifs écoutent des **événements** (`OnAnimalSold`, `OnZoneEntered`…) au lieu de vérifier en continu.

---

## 4. Principes techniques
- **Piloté par les données** : nouveaux PNJ, actions, lieux, objets et missions s'ajoutent via des assets, sans toucher au code.
- **Débogable** : il doit toujours être possible de voir *pourquoi* un PNJ fait ce qu'il fait (panneau listant les actions candidates et leurs scores).
- **Performance** : décisions à intervalle (pas chaque frame). Plus tard, simulation allégée pour les PNJ hors du champ de vision (minuteurs au lieu de déplacements réels).
- **Événements C#** plutôt que vérifications à chaque frame.
- **Isolé pendant le prototype** : tout dans **`Assets/_Sandbox/VieDesPnj/`** (le nom `NPCLife` du premier plan n'a pas été gardé).

---

## 5. Feuille de route
Chaque étape est validée en jeu avant de passer à la suivante.

0. (Ajoutée par Benjamin) Des PNJ différents entre eux : apparence. **Validée en jeu.**
1. Horloge de jeu + un PNJ qui se déplace selon l'heure. **Codée (commerçant du General Store), pas vue en jeu.**
2. Besoins + cerveau utilitaire + panneau de debug. **Codée le 2026-11-16 (4 habitants dans la carte principale), pas vue en jeu.**
3. Conditions : horaires d'ouverture, argent, coûts.
4. Inventaire : les objets proposent leurs actions (cas des cigarettes).
5. Traits : deux PNJ identiques sauf un trait doivent faire des choix différents. **Commencé le 2026-11-14** : `CaracterePnj` sur la
   fiche (civisme, peur, tempérament), utilisé par les témoins (`Loi.md`).
6. Événements et souvenirs. (La mémoire `MemoirePnj` existe déjà, pour les dialogues ; les événements restent à faire.)
7. Rumeurs.
8. Actions partagées avec le joueur.
9. Premier dialogue (écrit, pas LLM) : fiche + état → réplique + intention validée. **Moteur et éditeur faits** (voir plus bas).
10. Première mission déclenchée par la simulation.
11. Passage à 30 PNJ + simulation hors champ.

---

## Décisions de Benjamin
- **Noms en français** dans le code (namespace `Ranch`) : `ProfilPnj`, `CerveauPnj`, `LieuActif`, `DefinitionMission`… Prototype dans `Assets/_Sandbox/VieDesPnj/`.
- **Tout texte visible est traduit** : `Langue.T` à l'affichage, traduction dans `Resources/Traductions/anglais.txt` (voir `Langue.md`), dès la première étape.
- **Horloge** : on réutilise `Temps`, pas de deuxième horloge.
- **Déplacements** : on réutilise `Chemin` (A*) et `HorairesOuverture`, sans les modifier.
- **Pas de LLM dans le jeu.** IA de jeu classique (besoins, actions notées, routines, chemins). Dialogues **écrits**. Un LLM pourra seulement être essayé dans une scène de test à part, rien de branché ; décision après l'essai.
- **Dialogues** : Benjamin les fait dans un **éditeur graphique** (cartes reliées, photo du personnage), pas en texte. Yarn Spinner est le moteur caché.
- **Ajouter une condition, une action ou un mot de dialogue = une fonction de plus**, jamais un bouton de plus dans l'éditeur (« générique, pas 10 000 boutons »).
- **Ce que le PNJ sait du joueur doit être logique** : dire bonjour ne lui apprend pas son prénom.
- **Le nom de qui parle vient toujours de sa fiche**, jamais réglé à la main.
- **Une seule teinte de peau par corps** ; les 7 teintes de Benjamin (voir Apparence).
- **Les formes du corps se font dans Blender** (pas d'élargissement d'os par code).
- **Pas d'ombre** projetée par cheveux, barbes et chapeaux (blocs d'ombre sur la joue).
- **Sons dans toute interface** (survol, clic, ouverture, fermeture), voir mémoire « Sons dans chaque interface ».
- Missions (plan validé) : fiches à part (titre, objectif via `Objectifs`, récompense, état : pas proposée / proposée / en cours /
  atteinte / rendue), branchées par les cartes Si… / Faire… ; fin de mission = souvenir retenu tout seul ; « Créer le dialogue de X »
  fera un squelette (mission atteinte ? → en cours ? → nouvelle ? → salutation selon ce qu'il sait) ; carte Au hasard, ton selon la
  relation. **Une seule mission d'essai d'abord, quand Benjamin le voudra.**
- Retiré à sa demande : la fenêtre « Habiller le PNJ sélectionné », le menu « Ouvrir le créateur avec ce personnage ».

---

## État du prototype

Code : `Assets/_Sandbox/VieDesPnj/` (`Scripts/`, `Scripts/Dialogues/`, `Editor/`, `Editor/Dialogues/`, `Dialogues/`, `Pieces/`,
`Vignettes/`, `Scenes/`), sauf ce qui sert au jeu entier : `GardeRobe`, `IdentiteJoueur` (`Scripts/Joueur`), `ArmoireVetements`
(`Scripts/Ferme`), `KitCabine` (`Scripts/UI`), `ImportKitCabine` (`Editor/Outils`). Poses de PNJ dans la carte : `Editor/Pnj/`
(boucher, abattoir, sellerie : menus « Ranch > PNJ > Poser … »).

### Étape 0 — Apparence (pièces, morphologies, couleurs) : validée en jeu
Tirage au hasard pour le prototype ; plus tard un style par région (= un catalogue par région). Hommes seulement (le pack n'a que des hommes).

**Blender** (`D:\Blender\Projects\MyRanch\Personnages\`)
- `Personnages.blend`, collection « PNJ_Pieces » : refaite par `Scripts/morphologies_pnj.py` (`exec` dans le fichier ouvert, puis Ctrl+S) :
  54 pièces « PNJ_<pièce> » sur le squelette « PNJ_root » (le joueur « root » n'est pas touché) avec les formes **Mince, Fort, Large,
  Etroit, Muscle** (formes du visage gardées sur les têtes). Tronc déformé selon la hauteur autour de l'axe de la colonne (même
  déformation peau et veste, sinon la peau traverse) ; membres autour de l'axe de chaque os ; mains et pieds inchangés. Retoucher une
  forme : facteurs dans `FORMES`, relancer ce script et l'export, puis le menu Unity.
- Export : `Scripts/export_pnj.py` (un FBX par pièce, squelette à l'origine, nom sans « PNJ_ », vers `_Sandbox/VieDesPnj/Pieces`,
  `use_mesh_modifiers=True`).
- Chapeaux de cowboy : les 4 validés de `HatsCowBoy.blend` (Cowboy, Cuir, Jugulaire, Tresse) par `Scripts/export_chapeaux_pnj.py`
  (fichier lu, jamais enregistré) → `Pieces/ChapeauCowboy_<Nom>.fbx` avec toutes leurs pièces ; couleurs cuites dans les sommets en
  **linéaire** (en sRGB elles sortaient trop claires).
- Catalogue visuel `AssetsPersonnages.blend` (`catalogue_pieces.py`) et vitrine des morphologies (collection « PNJ_Morphologies »,
  `MORPHOS_VITRINE`) : rien d'exporté.

**Unity**
- Menu « Ranch > PNJ > Préparer l'essai des apparences » (`PreparationVieDesPnj`) : copie les pièces, règle leur import (Generic, sans
  animation, formes avec normales de base, **Read/Write obligatoire** : sans lui les couleurs écrites en jeu sont perdues), crée
  catalogue et prefab (jamais écrasés), mesure la palette, refait `Scenes/VieDesPnj_Essai.unity`. Rien du jeu modifié.
- **`PnjModulaire`** (prefab) : squelette de `Joueur.fbx` sans habits, Animator `JoueurCorps.controller` (`Avant` = 1,53 → marche) en
  **`AlwaysAnimate`** (en Cull, le squelette nu restait figé en pose A ; à revoir pour 30 PNJ, étape 11), `ApparencePnj`, `MorphologiePnj`.
- **`CataloguePiecesPnj`** : têtes 3, hauts 8, pantalons 5, chaussures 4, chapeaux 8, cheveux 5, barbes 15, lunettes 3 (les `_0` exclus).
  Chances : chapeau 0,35, chauve 0,1, barbe 0,5, lunettes 0,15, `partCowboy` 0,5 des chapeaux. Un chapeau du pack contient déjà des
  cheveux ; tous les cheveux du pack traversent les chapeaux de cowboy : **pas de cheveux sous un chapeau**.
- **Tenues de clan** (2026-12-03, Benjamin : « je t'ai exporté toutes les tenues des clans ») : `Modeles/Clans/Clans.fbx` = 12 personnages
  complets (tête aux pieds, matériaux de couleur, tatouages des Reed) `SM_Clans_<Hill|Fox|Reed>_01…04` sur `RIG_Clans_…`. « Ranch > PNJ >
  Habiller les clans » (`Editor/Pnj/TenuesClans.cs`) : un prefab par tenue (`Prefabs/NPC/TenuesClans/TenueClan_<clan>_0N`, jamais écrasé)
  et chaque fiche d'un clan (champ `clan`, sinon son nom « … Hill / Reed / Fox » ou Carl Vance, Wes Turner, Roy Mercer : le champ est
  alors rempli) reçoit `ProfilPnj.tenueDeClan` (les 4 réparties par ordre de nom ; une tenue déjà choisie n'est jamais changée). **Lancé tout seul à la compilation** dès qu'un personnage d'un clan n'a pas de tenue (2026-12-03, Benjamin : « pourquoi les Hill ne sont pas habillés ? » : l'outil n'avait jamais été cliqué).
  **Liaisons aux os** (2026-12-03, « complètement buggés » : dans `Clans.fbx` les 12 personnages sont en file, décalés de 0 à ~10 m sur le côté, certains plus petits ; recalculées sur le modèle, les tenues se tordaient) : une tenue de clan garde SES liaisons d'origine quand ses os sont orientés comme ceux du modèle (écart < 10°, même squelette de 86 os, mêmes positions de repos mesurées) ; sinon recalculées (console). Les nouveaux prefabs de tenue ont leur squelette ramené au centre.
  `ApparencePnj.HabillerSelonFiche` : tenue de clan remplie → il porte CELLE-LÀ seule, telle quelle (`Porter(…, telleQuelle)` : pas
  de recoloriage), à la place des pièces. Le champ est dans l'inspecteur de la fiche (« Tenue de clan »). Pas vu en jeu.
- **`ApparencePnj`** (`[ExecuteAlways]`) : `graine` 0 = hasard à chaque Play ; colle chaque pièce sur les os par leur nom (86 os) ;
  `Habiller(graine)`. Recalcule les bindposes de chaque pièce sur le squelette au repos (échelles d'os différentes mètres/centimètres :
  sinon chaque morceau s'écrase sur son os). Le **repos** est calculé par le menu depuis les maillages du joueur (`osAuRepos`,
  `reposDesOs`), car la pose de départ de `Joueur.fbx` est la 1re image d'Idle. Hors Play : habille aussi (pièces `HideFlags.DontSave`,
  jamais enregistrées ; pas de morphologie hors Play, elle changerait l'échelle des os enregistrée). « Tenue Tiree » = ce qui a été tiré.
- **`MorphologiePnj`** (`LateUpdate`) : taille `tailleMin` 0,93 – `tailleMax` 1,07 (échelle ; 1 = 1,79 m) ; corpulence -1..1 (Mince/Fort) ;
  carrure -1..1 (Etroit/Large, moyenne de deux tirages) ; muscle (chance 0,25, 40-100 %) ; tête 0,97-1,03. Bras écartés après
  l'animation (`ecartBrasFort` 8°, `ecartBrasMuscle` 5°). `Imposer` pose une morphologie sans hasard. (2026-12-09, optimisation : formes
  poussées seulement quand elles changent et toutes les ~1 s ; aussi `MarchePnj` (paramètre « Avant » mémorisé), `CorpsPnj` (`GestePnj`
  mémorisé), `ConducteurPnj` (texte `Detail` fait à la lecture) : `Docs/Performances.md`.) Non mesuré en jeu : « Take_floor »
  passe 8 cm devant un ventre Fort, c'est l'écart des bras qui doit le régler.
- **Couleurs** (`ApparencePnj.Colorier`) : écrites dans les SOMMETS d'une copie de chaque pièce (matériau `PnjCouleurs`, shader
  `Ranch/CouleurSommets`). Chaque sommet lit sa couleur d'origine dans `PalettePnj.png` (copie lisible de la palette du joueur) : peau du
  pack → peau tirée (toute la tête sauf cheveux et gris des yeux : lèvres comprises) ; cheveux du pack → cheveux tirés (barbe, sourcils
  compris) ; couleur principale d'un vêtement → couleur de sa catégorie, détails gardés ; lunettes inchangées. `peauDuPack` /
  `cheveuxDuPack` **mesurés** par le menu (notés à la main, ils tombaient faux).
  - Listes du catalogue (remplies par le menu seulement si vides) : `peaux` = **#F8D2BB, #EFBA9A, #D69E7B, #C08B6B, #88593D, #6F4932,
    #78412C**, `couleursCheveux` 9, `couleursHauts` 12, `couleursPantalons` 8, `couleursChaussures` 5, `couleursChapeaux` 8 ; dès la 5e
    peau (`peauFonceeDes` 4), cheveux dans `couleursCheveuxPeauFoncee`.
  - Chapeaux de cowboy : `colorisCowboy` (feutre + ornement) ; le feutre = la plus grande partie non métallique
    (`GarderSesCouleurs`) ; les ornements (ruban, tresse, cuir, cordon, concho) prennent la couleur d'ornement en gardant leur rapport de
    clarté ; métaux → vrais matériaux URP (`metauxChapeaux`, `PnjMetal_*.mat`). La sauvegarde garde la couleur du feutre (deux coloris
    n'ont jamais le même feutre). Les pendentifs ne se balancent pas encore ; la boucle Tripo du chapeau en cuir pèse 9 500 triangles.
  - `ombreCheveuxBarbesChapeaux` (catalogue) : décochée.
- **Essai** : `EssaiApparencePnj` (sur la caméra de la scène d'essai) : 12 PNJ, Z Q S D, E/A, Maj, clic droit, **R = nouvelles tenues** ;
  peaux imposées dans l'ordre pour comparer.
- Pas encore : cheveux selon l'âge, couleurs par région.
- Pièges : vérifier un FBX exporté en filtrant le cube par défaut de Blender ; les formes sont faites en pose A (en marchant, un ventre
  Fort suit les os de la colonne).

### Étape 1 — Commerçant du General Store et sa routine fixe : codée, pas vue en jeu
Choix de Benjamin : dans CartePrincipale, **un seul** commerçant (GENERAL STORE, Main Street), routine **fixe**, il **habite à l'étage**
(pas de trajet ; 1 h de jeu = 37 s), pas de pause de midi. ⚠ **Remplacé le 2026-11-17** (il « montait » invisible et réapparaissait au
comptoir) : il est devenu un habitant, voir « Le commerçant et le promeneur deviennent des habitants » plus bas. Ce qui suit décrit
l'ancienne routine ; ce qu'elle fait DANS la boutique est gardé.
- Commerces ouverts (`Editor/Carte/CommercesOuverts.cs`, appelé par le générateur `ConstruireModeleCommerce`) : porte 1,40 × 2,50 m (le
  A* y passe : grille 0,5 m, corps 0,35 m), pièce au rez-de-chaussée (comptoir 1 m à 3,5 m du fond), repères `PieceRdc/PorteDehors`,
  `PorteDedans`, `PlaceCommercant`. Station de lavage non touchée.
- **`RoutineCommercant`** : 6 h 30 apparaît au comptoir ; 7 h ouvre la porte ; ouvert : toutes les 30-50 min de jeu, 10-20 min dans un
  coin de la boutique ; 19 h ferme ; 19 h 30 monte (invisible). Heure lue dans `Temps` ; après une **nuit sautée** (`Temps.NuitSautee`, seulement
  `Temps.Dormir`) il est remis à sa place du moment ; un autre saut d'heure (`Temps.Restaurer` : partie chargée, dette, essai ;
  2026-11-17, audit) ne recale que sa journée (ouvert, fermé, prochaine occupation), sans le téléporter. `Chemin` à 1,4 m/s. `Parler` : se tourne vers le joueur, prochaine occupation repoussée de `pauseConversation`
  (15 min). Champ « Activite » (lecture).
- Visé par une **capsule non trigger** sur son modèle (le rayon d'`Interaction` ignore les triggers) ; son chemin l'ignore.
- Pose : « Ranch > PNJ > Poser le commerçant du General Store (carte principale) » (`PoserCommercant`) : racine « PNJ de Beckwood »,
  `PnjModulaire` + `RoutineCommercant`, graine 1907, fiche « Commercant1 » (choisie par Benjamin), `DialoguePnj`, capsule ; relancée, elle
  complète. Benjamin enregistre la scène.

### Étape 2 — Besoins et cerveau utilitaire : codée le 2026-11-16, pas vue en jeu
Choix de Benjamin : **3-4 habitants** dans CartePrincipale ; lieux : leur maison, le Stockman Diner, les bancs du parc, et flâner ;
**debout partout** pour l'instant (pas d'animation assise : s'asseoir viendra en animation procédurale, une étape à part).
Code : `Scripts/Cerveau/` (`LieuActif.cs`, `CerveauPnj.cs`), `Editor/PoserHabitants.cs`, `Editor/FenetreCerveauPnj.cs`.
- **`Besoin`** (enum : Faim, Repos, Compagnie ; 0 = urgent, 100 = comblé). Un besoin de plus = une valeur de plus.
- **`OffreAction`** (réglée dans l'inspecteur du lieu) : nom, ce qu'elle rend par heure du jeu à chaque besoin, durée (min du jeu),
  **créneaux** (heures, peuvent passer minuit) avec `bonusCreneau` (score × 1 + bonus) et `horsCreneau` (score × ça hors créneau :
  l'horaire est un BIAIS), `obligatoire` (un horaire à tenir, 2026-11-17 : voir plus bas). (`dedans`, qui le cachait : retiré le 2026-11-17.)
- **`LieuActif`** : nom, actions, places (une par PNJ, réservée dès qu'il choisit d'y aller), `prive` (seul celui dont c'est la
  `Maison`). Registre `LieuActif.Tous` : un nouveau lieu = ce composant posé, sans code.
- **`CerveauPnj`** : besoins de départ (± `ecartDepart` 15), baisse par heure du jeu (faim 6, repos 4, compagnie 3). Libre : toutes
  les `intervalle` (1,5 s) il note chaque action de chaque lieu permis :
  `valeur = Σ min(gain × durée, 100 − besoin)/100 × (1 + poidsUrgence(3) × manque²)` ;
  `score = valeur × horaire − coutMarcheParHeure(0,15) × heures du jeu de marche (distance × 1,3 / 1,4 m/s) + hasard(0 à 0,1)`.
  Flâner : une action à lui (`envieFlaner` 0,15 + compagnie 8/h − la marche d'une promenade moyenne (0,6 × `rayonFlaner`) ; trottoir
  d'une maison à `rayonFlaner` 45 m de chez lui, arrêt `arretFlaner` 25-45 min). (2026-11-16, Benjamin : « ils ne font que marcher » :
  l'ancien coût, 0,01 par MINUTE, retirait 1,7 point pour aller au diner ; seule la promenade, gratuite, gagnait, et elle était surtout
  de la marche. Champs renommés pour repartir des nouvelles valeurs.) **Journal** (`journal`, éditeur) : chaque choix (besoins, 4
  meilleurs scores), départ (longueur du chemin), arrivée (temps de marche), fin, dans `Logs/Tests/cerveau_pnj.txt`. Il ne fait que donner des ordres à `CorpsPnj`. Arrivé : l'action dure (ses besoins remontent) ; il n'est jamais
  caché (l'ancien `dedans` / `Montrer(false)` est supprimé le 2026-11-17). Pas de chemin : lieu oublié `oubliSansChemin` (60 min du jeu). Coincé en route (2,5 ×
  la marche estimée, 20 s au moins) : il abandonne. Témoin, combat, geste, conversation : il attend (parler au joueur : compagnie
  +30/h). **Nuit sautée** (`Temps.NuitSautee`, levé seulement par `Temps.Dormir` : le joueur a dormi) : il a dormi chez lui (repos ≥ 90,
  faim et compagnie baissent de la moitié des heures passées), il se réveille dedans ; lieux oubliés remis.
  **Corrections de l'audit (2026-11-17)** :
  - un autre saut d'horloge (`Temps.Restaurer` : partie chargée, dette, essai des témoins) n'est plus pris pour une nuit (avant : tous
    téléportés au lit, voitures dans l'allée) : il reste où il est, son action garde le temps qui lui restait, les lieux oubliés reviennent ;
  - un trajet abandonné (coincé, voiture qui n'a pas pu le mener) remet `dansLieu` à rien, et « dedans » se déduit aussi de sa position
    (`LieuActif.Dedans`) ; si le chemin « depuis dedans » échoue, il essaie depuis dehors (avant : un trajet abandonné dehors laissait
    `dansLieu` = sa maison : « PAS DE CHEMIN » partout jusqu'à la nuit).
  - (relecture) « dedans » = à moins de `rayonPointDedans` (2 m) du point « dedans » du passage (Entree3_Dedans, PorteDedans), OU au-dessus
    du sol de la pièce (« Plancher » / « Sol » à côté de ce point, dans son repère) ; une place (lit, comptoir) ne compte que si elle
    est elle-même dedans. Avant : 10 m autour du point ou d'une place → les habitants posés sur le trottoir (7,5 m) démarraient
    « dedans ». Champ renommé (`rayonDedans` → `rayonPointDedans`) pour repartir de 2 m (à 4 m, le pied du porche à 3,6 m comptait).
  ⚠ L'horloge s'arrête à minuit jusqu'à ce que le joueur dorme : rien ne bouge chez les PNJ pendant ce temps.
  Journal : un seul abonnement de fermeture par session (avant : un de plus à chaque Play rapide).
- **Pose** : « Ranch > PNJ > Poser les habitants et leurs lieux de vie (carte principale) » (`PoserHabitants`) : groupe « Vie des PNJ »
  (Lieux, Habitants), rien d'autre touché ; copie `Sauvegardes/CartePrincipale-avant-habitants.unity` ; déjà là : rien (le supprimer
  pour refaire). Diner : 3 places dans la salle, face au comptoir (« Manger au diner » : faim 80/h, compagnie 20/h, 30-50 min, repas
  7-9 h / 12-14 h / 19-21 h). Bancs : debout devant (« Se reposer sur un banc » : repos 10/h, compagnie 6/h, 20-40 min). Maisons des 4
  lots les plus proches du diner et du parc, devant la porte : « Dormir » (repos 14/h, 6-9 h, créneau 21 h 30-6 h, bonus 2, hors
  créneau × 0,15), « Manger chez lui » (faim 70/h, 20-40 min, repas), « Se reposer chez lui » (repos 10/h, 30-60 min). Habitants :
  `PnjModulaire` (graines 2101-2104), `CerveauPnj` relié à sa maison, capsule pour être visé ; posés sur le trottoir. **Chacun a SA fiche tirée au
  hasard** (2026-11-16, Benjamin : « ils n'ont pas de corps » : sans fiche, un PnjModulaire ne s'habille qu'en Play) : « Habitant N »
  dans `ProfilPnj.Dossier`, à retoucher dans le créateur ; pour des habitants déjà posés : « Ranch > PNJ > Donner un personnage au
  hasard aux habitants sans fiche » (une fiche donnée n'est jamais remplacée). Pas encore de dialogue.
- **PERSONNE NE DISPARAÎT** (2026-11-16, Benjamin : « je ne t'ai jamais dit qu'ils doivent disparaître, ils doivent vraiment faire des
  actions » ; on optimisera plus tard selon où est le joueur). Choix : **ouvrir leurs maisons** (`Editor/MaisonsHabitants.cs`, « Ranch >
  PNJ > Ouvrir les maisons des habitants », aussi appelé par la pose ; copie `Sauvegardes/CartePrincipale-avant-maisons-ouvertes.unity`) :
  la maison de chaque habitant (seulement elle) est détachée de son prefab ; le bloc plein « Murs » devient des murs de 20 cm avec
  l'ouverture de la porte (1,20 × 2,50 m) et deux fenêtres ouvertes (cadres blancs, sans vitre), plancher (dessus à 20 cm), plafond ;
  une vraie `Porte` (le PNJ l'ouvre de la main, le joueur avec [E]) ; meubles provisoires en blocs (« Interieur ») : **lit** (PlaceLit),
  **table** (PlaceTable), **fauteuil** (PlaceFauteuil). « Chez lui » : Dormir au lit, Manger chez lui à table, Se reposer au fauteuil
  (`OffreAction.place` : la place d'une action dans son lieu). Les portes sont ignorées par le chemin (A*) du cerveau : fermées, elles le
  barreraient ; le corps les ouvre en passant. Après la nuit sautée : debout à côté de son lit.
  **Passage d'entrée** (`LieuActif.entree`, 2026-11-16 : « Manger chez lui : pas de chemin » — le chemin A* va sur une grille à la
  hauteur du départ et prenait le porche de 30 cm pour un mur) : Entree1_PiedDuPorche, Entree2_Seuil, Entree3_Dedans dans « Interieur ».
  Le trajet du cerveau (`CerveauPnj.Construire`) est fait de morceaux : sortir du lieu où il est (`dansLieu`, son passage à l'envers),
  A* jusqu'au passage du lieu visé, le passage, A* jusqu'à la place ; le corps monte les marches seul.
  **Diner** (2026-11-16 : trois habitants « mangeaient » debout au milieu de la rue) : la pose ne prend qu'un « STOCKMAN DINER » ACTIF
  dont la salle est visible, écrit chaque candidat dans la console, et écarte une place hors du sol de la salle ; « Ranch > PNJ >
  Refaire le lieu du diner » refait seulement ce lieu. Debout partout (se coucher, s'asseoir : animation procédurale plus tard).
  (2026-11-17) L'ouverture d'une maison passe par Undo (Ctrl+Z la défait).
- **Panneau « Cerveau des PNJ » RETIRÉ** (2026-11-16, Benjamin : « je ne m'en sers pas ») ; le journal (`Logs/Tests/cerveau_pnj.txt`)
  reste, les candidats aussi (`CerveauPnj.Candidats`).
- **Les trottoirs d'abord** (2026-11-16, Benjamin : « ils peuvent marcher sur l'herbe, mais en priorité les trottoirs ») : `Chemin.Trouver`
  prend un coût par endroit (facultatif ; sans coût, comme avant : employés) : A* sur le coût, ligne droite et lissage refusés s'ils
  passent par un endroit plus cher que le chemin qu'ils remplacent. Coût donné par le réseau routier (`ReseauRoutier.CoutPieton`, index
  par cases de 20 m) : trottoir (de la demi-chaussée à + `largeurTrottoir` 1,6 m) 1, chaussée `coutChaussee` 5 (on la traverse),
  ailleurs `coutAilleurs` 2,5. Réglages sur l'asset `Resources/ReseauRoutier`, gardés quand on régénère le réseau. ⚠ A* plus coûteux avec les coûts : un trajet long peut tomber en « pas de chemin » (limite d'exploration).
- **À venir (Benjamin, 2026-11-16)** : pour l'instant ils n'ont presque rien à faire ; on ajoutera le saloon, etc. (boire, manger…).
- Pas encore : horaires d'ouverture (étape 3), traits (étape 5), la compagnie selon les gens présents, s'asseoir, simulation hors champ
  (étape 11). (« Travailler » est devenu une action le 2026-11-17, ci-dessous.)

### Le commerçant et le promeneur deviennent des habitants (2026-11-17) : codé, pas vu en jeu
Benjamin : « le commerçant et le promeneur ne doivent plus disparaître » (avant : le commerçant `SetActive(false)` à 19 h 30 et
téléporté au comptoir à 6 h 30 ; le promeneur caché de 20 h 30 à 7 h). Ils vivent comme les habitants (`CerveauPnj`).
- **Un horaire à tenir** (`OffreAction.obligatoire`) : dans ses créneaux, l'action passe avant tout (score + 100, `PrioriteObligation`) ;
  il part à temps (dû quand le créneau commence avant la fin de sa marche estimée + `avanceObligation` 10 min) ; elle dure jusqu'à la
  fin du créneau (`FinCreneau`, `duree` ne sert pas) ; hors créneau : refus « pas l'heure ». Pendant une autre action (ou en route), un
  coup d'œil par `intervalle` (`HeureDeSonTravail`) : l'heure venue, il l'arrête et y va. Heure réglée (`Temps.Restaurer`) pendant
  l'horaire : il finit avec le créneau (hors créneau : tout de suite).
  **Arriver après la fermeture** (relecture, 2026-11-17 ; avant : arrivé hors créneau, `FinCreneau` prenait le créneau du LENDEMAIN,
  fin à 43,5 h, l'horloge s'arrête à 24 : il « travaillait » toute la nuit) : il ne part que s'il arriverait avant la fin du créneau
  visé (`ArriveAvantLaFin`, trajet estimé à pied ou en voiture ; sinon refus « arriverait après la fin ») ; au départ il retient cette
  fin (`finVisee`, au plus 24) ; arrivé à cette heure ou après : il ne commence pas (journal « TROP TARD »). Heure réglée en route : même
  règle avec le trajet restant ; plus tenable → à pied il laisse tomber, au volant il finit le trajet sans commencer. Fin d'un créneau
  qui passe minuit : 24. `obligatoire` sans aucun créneau : ignoré (action ordinaire, `OffreAction.Horaire`).
- **Son travail** : `CerveauPnj.travail` (un `LieuActif` privé : `Permis` = sa maison OU son travail). `AuTravail` : arrivé, il fait
  son horaire. Le lieu sait s'il y est (`LieuActif.Dedans` : près du point « dedans » de son passage OU dans sa pièce ; le comptoir,
  à 11 m de la porte, est dans la pièce) ; posé dans un lieu au Play, il y est déjà (pas de sortie-entrée par la porte).
- **`RoutineCommercant`** ne fait plus que **ce qu'il fait dans la boutique** pendant `AuTravail` : sa journée commence quand il arrive
  au comptoir (au début du Play ou après une heure réglée : l'ouverture et la fermeture déjà passées sont faites ; le matin : tout est à
  faire, même en retard ; relecture 2026-11-17 : la nuit dormie, `Temps.NuitSautee`, finit sa journée et rend le matin « à faire » —
  avant, ce saut était pris pour une heure réglée et il n'ouvrait jamais après une nuit), ouvre à `heureOuverture`, s'occupe dans les coins, ferme à `heureFermeture` ; à la fin du créneau, il ne
  donne plus d'ordre : le cerveau le mène (manger, rentrer, dormir). Plus de `Monter` / `Descendre` / `Recaler` / modèle désactivé. Sans
  cerveau : il reste dans sa boutique (au comptoir hors de ses heures), jamais caché. Toujours lue par `DialoguePnj` (commerçant, sa
  boutique pour la cabine, `Parler`) : gardée.
- **`FlanerPnj`** : plus de soir caché (`Cacher`, `Rentrer`, `chanceDehorsLeSoir` retirés) ; figurant qui se promène à toute heure ;
  un PNJ qui a un cerveau le coupe tout seul. `heureRentree` / `heureSortie` gardés pour l'outil ci-dessous.
- **L'outil** « Commerçant et promeneur : en faire des habitants » (`Editor/CommercantPromeneurHabitants.cs`, fenêtre des outils : PNJ
  et onglet Préparer ; fenêtre Debug PNJ, partie 4), hors Play, scène ouverte (carte principale ; le tutoriel en est une copie) : copie
  `SauvegardeAvant` (« pnj-habitants ») sinon refus ; question si la scène a des changements pas enregistrés ; Undo (Ctrl+Z défait tout) ;
  scène marquée modifiée, pas enregistrée. Ne fait qu'AJOUTER (apparence, fiche, dialogue, témoin, horaires gardés) ; relançable (un PNJ
  complet n'est pas touché, un lieu de travail existant est repris).
  - Commerçant : `CerveauPnj` ; lieu « Travail : GENERAL STORE » (dans « Vie des PNJ/Lieux », sinon un groupe à part « Vie des PNJ
    (commerçant et promeneur) » pour ne pas bloquer « Poser les habitants ») : place = PlaceCommercant, passage PorteDehors → PorteDedans,
    « Travailler » (compagnie 4/h, créneau = `heureDescente` → `heureCoucher` de SA routine, obligatoire). Maison : **les boutiques n'ont
    pas d'étage aménagé** (étages pleins) → la maison LIBRE du quartier résidentiel la plus proche de sa porte, ouverte et meublée
    (`OuvrirMaison`) ; la console dit la distance et le temps de marche en heures du jeu (avertissement au-delà d'1 h).
  - Promeneur : `CerveauPnj` (`rayonFlaner` = son `rayonPromenade`), maison libre la plus proche de lui, « Dormir » de sa maison =
    ses `heureRentree` → `heureSortie` ; `FlanerPnj` désactivé (pas retiré : ses réglages restent).
- **Essai** : « TOUT LANCER : le commerçant ferme et rentre dormir » (Tester ; fenêtre Debug PNJ, partie 2) : hors Play, lance le Play
  (`EssaiCommercantHabitant.DemanderAuProchainPlay` : la demande ne vaut que 2 min et s'efface au premier Play, quel qu'il soit ; avant,
  un Play qui ne démarrait pas la laissait posée) ; attend 1,5 s (la sauvegarde règle l'heure après le chargement) ; heure = `heureFermeture` −
  10 min (`Temps.Restaurer`) ; besoins posés faim 85, repos 10, compagnie 85 (il ira se coucher) ; John devant le comptoir ; caméra qui
  le suit. Étape en clair (console à chaque changement, fenêtre : étape, action @ lieu, distances au comptoir et au lit, vitesse, rendus
  visibles) ; journal chaque seconde dans `Logs/Tests/commercant_habitant.txt` ; « A DISPARU » en erreur si plus aucun rendu ne se
  voit ; « RÉUSSI » quand il dort chez lui.
- ⚠ **L'échelle du temps** : 1 h du jeu = 30 s (12 min par jour) ; à 1,4 m/s, 150 m de marche ≈ 4 h du jeu. Une maison loin de la
  boutique = il ouvre en retard le matin (réveil à 6 h après la nuit sautée, puis il marche) et rentre tard. Une voiture (« Donner une
  voiture à chaque habitant ») raccourcit le trajet.
- Les autres commerçants (sellerie, matériel agricole, Beckwood Trucks, marché aux bêtes, boucher, abattoir) n'utilisent ni
  `RoutineCommercant` ni `FlanerPnj` (`VendeurMenu` / `Acheteur` + `HorairesOuverture`) : pas touchés.

### Circulation : les PNJ en voiture (lancé le 2026-11-16)
Benjamin : « la plupart des PNJ auront des véhicules (le pick-up en exemple) ; ils cherchent une place de parking, se garent, puis vont
à leur activité ; la voiture sert si la destination n'est pas proche ». Choix : **vraie conduite** (le PNJ pilote le même
`VehiculeAMoteur` que le joueur : chocs, vol possible). Plan en 4 étapes, une à la fois, validée en jeu : 1. réseau routier et places
de parking lisibles en jeu ; 2. un PNJ conduit sur le réseau ; 3. monter / descendre (pose assise procédurale, resservira aux bancs,
table, fauteuil) ; 4. le cerveau choisit à pied ou en voiture.
- **Étape 1 (codée, pas vue)** : `Scripts/Circulation/ReseauRoutier.cs` (ScriptableObject dans `Resources`, `ReseauRoutier.Charge`) :
  nœuds, tronçons (axe au sol tous les 4 m, demi-chaussée), on roule à DROITE (`VoieDroite` : axe décalé de `Decalage` = le milieu de la partie
  roulable de son côté : demi-chaussée / 2 sur une route simple (2 m), (demi-chaussée − `largeurStationnement` 2,4) / 2 sur une rue à
  stationnement (demi-chaussée ≥ 5 m) ; 2026-11-16, Benjamin : « il roule au milieu au lieu de prendre la voie de droite » — avant,
  1,75 m partout), `PlusProche`. Places (`Place` : genre Rue / Parking / Allee, position, cap, point d'accès sur la
  voie, tronçon, sens, lot) : ⚠ **plus de places Rue depuis le 2026-11-16** (Benjamin : « tu ne peux pas te garer devant une
  boutique ; il faut trouver une place comme ici », un vrai parking peint) ; **Parking** : toute ligne « Ligne » ou « LigneParking »
  fine (≤ 0,3 m) et longue de 3,5 à 10 m posée sur une dalle « Parking » (Food Mart, motel, fast-food, agence Fox, école, église,
  arène), entre deux lignes parallèles écartées de 2,4 à 4,3 m ; l'itinéraire passe par le point d'accès (l'allée du parking) avant
  d'entrer dans la place. (Ancien : **Rue** le long des trottoirs des rues de plus de 10 m de chaussée (Beckwood), tous les 6,5 m, pas à
  moins de 14 m d'un carrefour, là où rien ne gêne ; **Parking** entre deux « LigneParking » (école, église, arène), nez au fond ;
  **Allée** de chaque maison (lot (5, 0, 6,8)), nez vers le garage. Généré par « Ranch > PNJ > Circulation : générer le réseau
  routier » (`Editor/GenerateurReseauRoutier.cs`, depuis `ReseauKit`, le tracé qui pose les rubans ; refait à chaque fois, rien dans
  la scène) ; vu par « Ranch > PNJ > Circulation : voir le réseau routier » (`FenetreReseauRoutier` : axes gris, voies bleues fléchées,
  carrefours jaunes, places vertes / cyan / orange, accès en pointillé). **Validée par Benjamin le 2026-11-16 (« niquel »).**
- **Étape 2 (codée, pas vue) : un PNJ conduit.** `VehiculeAMoteur` lit un **pilote** (`IPiloteVehicule.Commandes` : gaz −1..1, frein
  0..1, tourner −1..1) quand le joueur n'est pas au volant : même poussée, freinage, braquage (`Empattement`, `BraquagePossible`).
  Itinéraire : `ReseauRoutier.Itineraire(départ, avant, place, points, carrefours)` : sa voie dans son sens, Dijkstra sur les nœuds
  (pas de demi-tour sauf impasse), voies coupées à 3 m des carrefours (il arrondit), la voie jusqu'à l'accès, puis la place par
  l'arrière (4,5 m avant). **`PiloteVehicule`** (`Scripts/Circulation`) : volant en poursuite pure (point visé à 4,5 m + 0,6 m par m/s,
  max 14) ; vitesse voulue = min(ville 35 km/h ; virage à venir (angle sur 10 m + 2 s → jusqu'à 12 km/h à 70°) ; s'arrêter à la place
  (freinage confortable 3 m/s², 6 km/h dans les 6 derniers m) ; **marquer l'arrêt** 1 s à 7 m de chaque carrefour de 3 routes ou plus ;
  ce qu'il y a devant (BoxCast à sa largeur, 6 m + 1,5 s : il garde 2,5 m, attend)) ; gaz / frein dosés. Garé : frein à fond.
  **Les voies PEINTES** (2026-11-16, Benjamin : « il prend la mauvaise voie ; les flèches gauche et droite disent quelle voie prendre ;
  la voie de droite permet de tourner à droite ou d'aller en face ») : `ReseauRoutier` refait le calcul du ruban (`Copies`, mêmes
  nombres que `ConstructeurRoutesKitRuban` : CentreZone 0,3, bords 0,8, voie du modèle 1,7) : une rue de demi-chaussée >= 4,5 m a DEUX
  voies par sens (`DeuxVoies`) ; `Decalage` = milieu de la voie de droite (tout droit, à droite ; la seule sur une route de 8 m :
  1,9 m), `DecalageGauche` = milieu de la voie du milieu (flèche gauche). Avant un virage à gauche (> 35°), l'itinéraire passe sur la
  voie de gauche entre `changementVoie` (45 → 20 m) avant le carrefour ; le virage part de là. Il n'y a pas de file de stationnement.
  **Les BANDES D'ARRÊT** (2026-11-16, Benjamin : « il doit s'arrêter au stop, la bande blanche au sol ») : peintes au bord de chaque
  tuile de T ou de carrefour ; le générateur appelle `ClasserNoeudKit` (comme la pose des routes) et range, par bout de tronçon,
  `stopA` / `stopB` et `retraitA` / `retraitB` (distance du milieu du nœud au bord de la tuile). Les voies de l'itinéraire s'arrêtent
  là (le virage traverse la tuile) ; `PiloteVehicule` (`marquerArret` coché) arrête l'avant de la voiture `avantLaBande` (0,3 m) avant
  chaque bande, `tempsArret` 1,5 s, puis repart. À régénérer : « Générer le réseau routier ».
  **Corrections du 2026-11-16** (Benjamin : « rien ne va quand il conduit : il s'arrête au mauvais moment, dans un virage, prend la
  mauvaise voie ») : (1) obstacles cherchés LE LONG DE L'ITINÉRAIRE (boîtes de sa largeur tous les 1,5 m, tournées comme le chemin)
  au lieu d'une boîte tout droit devant le capot (elle touchait le coin de la rue en virage) ; (2) plus d'arrêt automatique aux
  carrefours (`marquerArret` décoché) ; (3) aux carrefours, chaque voie s'arrête au bord du carrefour (`Retrait` : moitié de la plus
  large route + 1 m ; un coude : 1 m) et un VIRAGE de Bézier (tiré vers le croisement des deux voies) relie la fin de sa voie au
  début de la suivante ; visée plus proche (3,5 m + 0,35 m par m/s, max 8). **Mesure** toutes les 2 s (`Logs/Tests/conduite_pnj.txt` ;
  la console « Circulation (conduite) : … » seulement si `journalConsole` est coché sur le `PiloteVehicule`, 2026-11-17) : vitesse / voulue, état, virage, obstacle et son nom, écart à l'itinéraire, côté
  de la route (DROIT = bon), voie attendue.
  Pas de feux, pas de priorité entre voitures (seulement s'arrêter derrière). L'essai « de place en place » est RETIRÉ (Benjamin : « il
  tourne en rond dans la ville »).
- **Étape 3 (codée, pas vue) : un PNJ prend sa voiture** (2026-11-16, Benjamin : « aucun PNJ dans le pick-up ; un test avec un PNJ qui
  monte, se gare sur un parking, va dans une boutique ; un bouton de debug »).
  - **`PoseAssisePnj`** (`Scripts/PoseAssisePnj.cs`, animation procédurale, après l'animation, ordre 1000) : bassin (Hips) posé sur
    `assise` et tourné vers son avant (avant réel du corps : `OrientationPnj`), buste calé (`dossier` 8°), cuisses vers l'avant
    (`penteCuisses`, `ecartGenoux`), jambes vers le bas (`avanceJambes`), pieds vers l'avant, mains sur `mainGauche` / `mainDroite`
    (`GestePnj.PoserBras`, rendu public). Resservira au banc, à la chaise, au fauteuil.
  - **`ConducteurPnj`** (`Scripts/Circulation`) : VersPortiere (à pied, trottoirs d'abord, face à la portière, `aCotePortiere` 1,7 m à
    gauche) → Ouvre (la `PieceOuvrante` d'entrée) → Monte (parenté au véhicule, `CorpsPnj` coupé, colliders coupés, assis : repères
    accrochés au véhicule depuis le volant `SteeringWheel` : `bassinDepuisVolant` (0, −0,38, −0,55), mains à ± `ecartMains` 0,18 m ;
    portière refermée) → Roule (`PiloteVehicule.Aller(place)`) → Descend (garé : ouvre, descend à côté de la portière, referme) →
    VersBoutique (sa porte « PorteDehors », « PorteDedans », puis 2,1 m devant « PlaceCommercant », face au comptoir) → DansBoutique.
    Échec écrit (console + fenêtre). Jamais caché.
  - **Essai** (`EssaiConduite`, statique, éditeur) : un PickUp4x4 garé sur la place (rue / parking) la plus proche du joueur ; un
    PnjModulaire sur le trottoir à côté ; la boutique : une pièce aménagée dont la place libre la plus proche est à plus de 80 m (le
    GENERAL STORE de préférence). Lancé par le **bouton** de la fenêtre « Ranch > Circulation : fenêtre de l'essai et du réseau
    routier » (aussi « Ranch > PNJ > Circulation : voir le réseau routier »), par « Ranch > Circulation : PNJ en voiture (en Play) », ou à
    chaque Play (case « essai PNJ en voiture à chaque Play », lancé par le jeu au démarrage de CartePrincipale). La fenêtre montre
    l'étape de chaque conducteur. **TOUT LANCER** (bouton ; menu « Ranch > Circulation : TOUT LANCER (PNJ en voiture) ») : hors Play,
    lance le Play et l'essai démarre avec la partie (`EssaiConduite.CleUneFois`) ; relancer retire l'ancien essai ; John est amené sur le
    trottoir derrière le PNJ. **Voir** : John amené à côté du PNJ (derrière la voiture s'il conduit). **Caméra qui suit le PNJ**
    (`CameraSuiviPnj`, caméra à part au-dessus de celle du joueur : derrière la voiture (0, 4,5, −10) ou derrière lui à pied ; mise
    d'office au lancement, une case de la fenêtre la retire). Garde-fou à pied : 20 s sans atteindre la portière → chiffres dans la
    console, puis posé à la portière. Console : « Circulation (PNJ en voiture) : … ».
  - ⚠ Unity a déjà ignoré un fichier créé PENDANT une compilation (le menu de l'essai, 2026-11-16 : sa liste de fichiers ne l'a jamais
    repris) : un nouveau fichier que rien ne référence peut manquer sans erreur ; vérifier dans `Library/ScriptAssemblies`.

### Étape 4 : le cerveau prend sa voiture (2026-11-16, codée, pas vue)
Benjamin a validé le tracé (« niquel, on va rester sur ça ») puis choisi : « le cerveau prend sa voiture ».
- **Sa voiture** : « PNJ › Donner une voiture à chaque habitant » pose un PickUp4x4 dans l'allée de chacun (place Allée du réseau, nez
  vers le garage ; « Vie des PNJ/Voitures » ; `CerveauPnj.voiture`). Places prises en jeu : `ReseauRoutier.occupees`
  (`PlaceLibreLaPlusProche`, `AlleeLaPlusProche`) ; **vidées au début de chaque Play** (2026-11-17, audit : un champ d'asset, que Play
  rapide ne remet pas : les places restaient prises d'un Play à l'autre).
- **Le choix** (`CerveauPnj.Decider`) : au-delà de `distanceVoitureMin` (120 m), temps en voiture = marcher jusqu'à elle + rouler
  (×1,4 / `vitesseVoitureEstimee` 7 m/s) + finir à pied depuis la place (chez lui : son allée ; sinon la place libre à moins de
  `parkingMax` 150 m, ou là où est déjà sa voiture) + `tempsVoitureFixe` 20 s ; il la prend si c'est moins de `gainVoiture` (0,75) du
  temps à pied. Le journal dit « EN VOITURE ».
- **Le trajet** : `VersVoiture` (il sort de chez lui par son passage d'entrée, marche à sa portière ; garde-fou : posé à la portière) →
  `EnVoiture` (`ConducteurPnj.Conduire(voiture, place, suite)` : ouvre, monte, sort de sa place, roule, se gare, descend, referme) →
  `Aller` à pied jusqu'à sa place. La voiture reste là (`placeVoiture`) ; il revient la chercher. Nuit sautée : il sort de la voiture,
  elle est remise dans son allée.
  **Voiture bloquée ou sans itinéraire** (2026-11-17, audit : avant, assis au volant pour toujours) : arrêté plus de `abandonBloque`
  (20 s, `ConducteurPnj`) derrière un obstacle ou à un carrefour (`PiloteVehicule.AttenteDevant`), ou sans itinéraire au départ : frein à
  main, il descend, la voiture reste là (`ConducteurPnj.Gare` faux) et il finit à pied ; sa voiture est oubliée `oubliSansChemin`
  (60 min du jeu) pour ses choix. `Conduire` refusé : place visée rendue, sa place à lui reprise. La place visée est aussi rendue si le
  cerveau est coupé avant de monter. Garde-fou : un trajet en voiture arrêté sans lui rendre la main (annulé, échec) → il finit à pied.
- **Sortir en marche arrière** (`PiloteVehicule`) : si le début du trajet est derrière lui (garé nez au garage ou au fond d'une place),
  il recule en braquant (nez vers le sens de la route qui mène le plus court à sa destination) jusqu'à 25° de ce sens, `reculMax` 11 m ou
  un obstacle derrière, à `vitesseReculKmh` 6 km/h, puis repart en marche avant.
- **Essai** : « Tester › TOUT LANCER : un habitant prend sa voiture » (le premier habitant qui a une voiture va au Stockman Diner en
  voiture ; caméra qui le suit). Relancer un essai ne touche plus aux habitants (`EssaiConduite.Nettoyer`). **Les essais ne déplacent
  plus John** (2026-11-16, « le joueur spawn au même endroit même s'il est posé avant le Play, à cause du debug ») : seul « Voir » le fait.
- Pas encore : le vol des Reed sur ces voitures (VoitureVolee enveloppe un modèle de décor, pas un VehiculeAMoteur).

### Le tracé du réseau = la chaussée posée (2026-11-16)
Benjamin : « il a du mal à suivre la route, notamment les virages ; pourquoi le tracé est mal fait ? » (captures : voies en lignes droites
à travers l'herbe, voies qui partent vers le ciel). Avant : les points de passage bruts de `RoutesCarte` reliés en lignes droites, la
hauteur du premier impact de `RaycastAll` (dans le désordre). Maintenant le générateur refait la chaîne de la pose des routes :
`ClasserNoeudKit`, **`FusionnerVoiesKit`** (les routes qui se suivent à un coude ne font qu'une), hauteur des nœuds, puis
**`ProfilDeVoieKit`** (le tracé arrondi, raccordé tout droit au bras de chaque tuile) : l'axe d'un tronçon = milieu du nœud a → profil
→ milieu du nœud b, un point tous les 2 m ; hauteur : un rayon de très haut (tous les terrains : le terrain ACTIF seul donnait des voies dans le ciel), la route la plus proche du terrain touché, à moins de 8 m (sinon terrain + 6 cm).
La console dit combien de routes sont sur la courbe posée.

### Circulation : priorité à droite, automobilistes, essais (2026-11-16)
- **Conduite énervée** (`PiloteVehicule.Enerve`, 2026-12-03, la chasse des Hill : « ils s'arrêtent au stop, je les sème en 2 secondes ») :
  ni arrêt aux bandes ni priorité à droite, virages × `facteurVirageEnerve` (2,5) plus vite, freinage × `facteurFreinEnerve` (2,5) plus
  tard ; les obstacles devant restent évités. Coupée en dehors d'une poursuite.
- **Éviter** (`PiloteVehicule.Evite`, `PiloteTrajet.Evite`, `EvitementVehicule`, 2026-12-03, les voitures des Hill) : un obstacle à moins de
  12 m : il braque 1,2 s vers une direction libre (20°, 35°, 50°) au lieu d'attendre ; aucune : il s'arrête. Énervé : jamais de marche arrière.
Benjamin : « une vraie circulation avec priorité à droite ; ajoute d'autres automobilistes, fais des tests ; un PNJ en face, il s'arrête ».
- **Virages à droite élargis** (sa capture : les roues arrière montaient sur le trottoir du coin ; mesure : trajet bien suivi, c'est le
  virage qui serrait le coin) : le point de contrôle de la courbe est tiré vers le milieu du carrefour (`elargirVirageDroite` 0,5 sur
  l'asset du réseau, gardé à la régénération).
- **Pas de demi-tour sur place** : le premier / dernier morceau d'un trajet ne va plus à l'envers (mesure « virage 177° ») ; un parking
  est abordé par la voie de son côté.
- **Priorité à droite** (`PiloteVehicule`) : toutes les voitures conduites se voient (`PiloteVehicule.Tous`). Chaque arrêt du trajet
  connaît son carrefour (`Itineraire(..., noeudsArrets)`) et le sens d'arrivée. À la bande : marquer l'arrêt (`tempsArret`), puis passer
  seulement si personne n'est DANS le carrefour (`NoeudEngage` : entre sa bande et la sortie, `RayonCarrefour` + 3 m) et si aucune
  voiture n'arrive ou n'attend À DROITE (sens d'arrivée tourné de −45° à −135°, à moins de `distancePriorite` 20 m de sa bande) ;
  blocage (tout le monde attend) : le premier arrivé passe après `blocage` 4 s. L'état dit pourquoi il attend (« priorité à droite :
  laisse passer … », « attend : … est dans le carrefour »).
- **Devant lui** (piéton, John, autre voiture) : il s'arrête (boîtes le long de son trajet), comme avant.
- **Automobilistes** : `ConducteurPnj.enBoucle` : assis au volant dès le départ, il roule de destination en destination (un point d'une
  voie à 80-350 m, `distanceDestination`) sans fin ; une première destination peut être donnée. Sans itinéraire, il réessaie toutes les
  `reessaiItineraire` (5 s) au lieu d'échouer pour toujours (2026-11-17).
- **Essais** (« Tester en jeu », et boutons de la fenêtre de debug PNJ) : **TOUT LANCER : 8 automobilistes** (40 à 250 m de John, à
  15 m les uns des autres ; la caméra suit le premier) ; **TOUT LANCER : le carrefour** (le plus proche de John qui a ses bandes et des
  branches de plus de 45 m : une voiture par branche à 25 m de sa bande, tout droit, caméra fixe au-dessus : `CameraSuiviPnj.Regarder`).
  Hors Play : le Play démarre et le jeu lance l'essai (`EssaiConduite.CleMode`). Relancer retire les essais en cours (`Nettoyer`).
  Mesures : `Logs/Tests/conduite_pnj.txt` (une ligne par voiture toutes les 2 s, avec son état).
- Pas encore : feux, priorité des voitures qui tournent à gauche face à celles qui vont tout droit, sortir d'une place en marche arrière.

### Fenêtre de debug « Ranch > Debug PNJ et circulation » (2026-11-16)
Benjamin : « une fenêtre de debug où tu regroupes tout ce qui me permet de debug, une fenêtre explicite ». Classe
`FenetreReseauRoutier` (`Editor/FenetreReseauRoutier.cs`, nom gardé : Unity avait ignoré un nouveau fichier) ; aussi ouverte par les
anciens menus « Circulation ». Quatre parties repliables, chacune avec une phrase qui dit à quoi elle sert :
1. **Essai : un PNJ prend sa voiture** : TOUT LANCER (hors Play : démarre le Play), case « à chaque Play », vue Scene qui suit, caméra
   du jeu qui suit ; pour chaque conducteur : étape en clair, détail, au volant (km/h, état, écart à sa voie, obstacle), Voir (John
   amené à côté), Suivre (caméra).
2. **Habitants** : activité, action @ lieu jusqu'à quelle heure, besoins en barres ; Voir, Suivre (`CameraSuiviPnj.Suivre(Transform)`).
3. **Ce qui se dessine dans la vue Scene** (chaque case dit ce que veut dire chaque couleur) : voies (bleu droite, pointillé clair
   gauche, gris axe, jaune carrefour), bandes d'arrêt (rouge), places (cyan parking, orange allée), accès, activités et itinéraires en
   Play ; résumé du réseau.
4. **Préparer la carte** (hors Play) : Générer le réseau routier, collisions des routes, poser les habitants, ouvrir les maisons,
   refaire le diner, personnages ; ouvrir les journaux `conduite_pnj.txt` et `cerveau_pnj.txt`.

### Créateur de personnages (personnages importants faits par Benjamin) : codé, pas vu en jeu
- **Fiche `ProfilPnj`** (ScriptableObject) dans **`Assets/Ranch/CreatorPersonnages/<nom>.asset`** (`ProfilPnj.Dossier`), fichier
  renommé comme le personnage à chaque enregistrement (`RenommagePersonnages`). Pour l'instant : nom, `identifiant` stable, apparence
  (une pièce par emplacement, peau, couleurs, taille, corpulence, carrure, muscle, tête), `dialogue`, `porteur`. `TirerAuHasard`.
  Jamais écrite par le jeu.
- Inspecteur `ProfilPnjEditeur` : listes, pastilles, curseurs, « Tirer au hasard », alerte chapeau + cheveux, « Ouvrir dans le créateur » (hors Play).
- **Créateur** : ouvrir `CreateurPersonnages.unity` et Play (aussi « Ranch > PNJ > Nouveau personnage », clic droit sur une fiche).
  `CameraCreateur` : clic droit tourner, molette, M marcher. En Play, la fiche retouchée rhabille aussitôt (`Version`) et reste (asset).
- **`MenuCreationPersonnage`** (façon Sims) : personnage à gauche, feuille crème à droite (StyleRanch, Merriweather / Source Sans 3) ;
  onglets Tête/Cheveux/Barbe/Lunettes/Chapeau/Haut/Pantalon/Chaussures/Corps, vignettes, pastilles, curseurs, « Hasard », « Terminer »
  (enregistre). Éditeur : liste des fiches et « Nouveau » ; au Play : fiche sélectionnée, sinon dernière modifiée, sinon nouvelle.
  Aucune phrase d'aide ; libellés dans anglais.txt (« Menu de création d'un personnage »).
- **« Pour : »** : liste des prefabs de `Prefabs/NPC` → `ProfilPnj.porteur`. « Terminer » → `HabillagePrefab.Appliquer` : un PnjModulaire
  « Apparence » imbriqué dans le prefab avec la fiche, rendus de l'ancienne capsule cachés (collider et rôle gardés), une fiche par
  prefab, copie du prefab la 1re fois (`Sauvegardes/<prefab>-avant-apparence.prefab`).
- Vignettes : « Ranch > PNJ > Faire les vignettes des pièces » (`VignettesPieces`, PNG 256² dans `Vignettes/`, `VignetteDe`).
- Utiliser une fiche : champ « Profil » d'`ApparencePnj` (sinon hasard).

### Dialogues : moteur (Yarn Spinner 3.2.8, installé par Git `#current`) : codé, pas vu en jeu
- **Mémoire `MemoirePnj`** : par PNJ (`ProfilPnj.identifiant`) des souvenirs (clé, dernière fois, nombre de fois, importance 0-1 ; oubli
  après `joursDeMemoire` (30) × importance jours, importance 1 = jamais) et une relation (confiance, respect, peur, -100..100, jamais
  montrées). `Resume`, `ToJson` / `DepuisJson`. Sauvée avec la partie depuis le 2026-11-26 (`Sauvegarde.Partie.memoirePnj`).
- Projet `Dialogues/Dialogues.yarnproject` (« Ranch > PNJ > Préparer les dialogues (Yarn) », tous les `.yarn` du dossier, langue fr).
- **`PontYarn`** : fonctions `connait`, `connait_nom`, `souvient`, `fois`, `jours_depuis`, `confiance`, `respect`, `peur`, `heure`… ;
  commandes `retenir`, `oublier`, `relation <confiance|respect|peur> <écart>`, `apprendre_nom`, `essayage`, `boutique`… ; la dette
  (catégorie « La dette », `Dette.md`). Attributs
  `[YarnFunction]` / `[YarnCommand]` + étiquettes de l'éditeur (`EtiquettesDialogue.cs`).
- **`DialoguePnj`** (IInteractif, sur le PNJ) : un lecteur Yarn pour la scène, `PontYarn.PnjEnCours` = identifiant de la fiche, lance le
  dialogue relié à la fiche (`Noeud` ; champ `noeud` seulement sans fiche ; `NoeudImpose`, posé en jeu par un système, passe avant
  tout sans toucher la fiche : le chef de la patrouille des Hill, 2026-12-03) ; champ « Ce qu'il sait » (lecture en Play). Retient tout seul
  `rencontre_joueur` (0,6) au début ; `connait()` regarde s'il le savait AVANT la conversation (`ConnaissaitAuDebut`).
  `DialogueCommercant` (l'ancienne version sans Yarn) est remplacé ; son fichier existe encore dans `Scripts/`.
- **Avancer pendant une conversation** (2026-12-16) : un PNJ qui parle reste sur place, sauf `CorpsPnj.AvanceEnParlant` (`RemiseArgent` : il s'approche pour payer).
- **On ne monte pas sur les objets** (2026-11-25) : en suivant le sol, `CorpsPnj` ignore bacs, râteliers, brouettes, rangements, seaux, bêtes… (`EstUnObjet`) ;
  `Precis` : il suit son chemin de près sans couper les virages (les employés ; les autres PNJ gardent leurs virages arrondis).
- **LE CORPS D'UN PNJ : la base de tous ses déplacements** (`CorpsPnj`, `Scripts/CorpsPnj.cs` ; 2026-11-13, Benjamin : « ça fait très
  robotique » ; « il faut une BASE SOLIDE, PROCÉDURALE, pour qu'ensuite toutes les animations soient bien, pas régler chaque animation ») :
  posé tout seul sur son porteur (`CorpsPnj.De`). Ceux qui font bouger un PNJ ne donnent que des **ordres** — `SuivreChemin(points, face)`,
  `AllerA(point, face)`, `FaireFace(direction)`, `Arreter()`, `Teleporter(position, face)` ; lire `Arrive`, `CheminFini`, `Marche`,
  `Vitesse`, `Avant` — et le corps fait toujours pareil :
  - il marche face à où il va (son **avant réel**, ci-dessous), en visant un point à `distanceVisee` (0,9 m) devant lui sur son chemin :
    les **virages s'arrondissent** (virage borné à `vitesseVirage` 160°/s, plus vif à basse vitesse) ;
  - **en courant** (2026-11-30, Benjamin : « on dirait qu'ils font du sur place ») : `vitesseCourse` 5,2 m/s (avant 3,6),
    `accelerationCourse` 7 et `freinageCourse` 8 m/s² (avant 1,8 et 2,2 : 2 s en marche accélérée avant de vraiment courir) ;
  - sa vitesse **accélère** (`acceleration` 1,8 m/s²) et **freine** (`freinage` 2,2 m/s²) en douceur, ralentit dans un virage plus serré
    que `angleRalentir` (35°) et pour s'arrêter pile au bout ; tout près du but, il y va droit ; arrivé : posé pile, vitesse 0 ;
  - à l'arrêt, un angle de plus de `anglePasDeRotation` (55°) : des **pas de rotation** Turn_L / Turn_R (contrôleur du joueur, rotation de
    racine passée par `RacineCorps`, lus à `lectureVirage` 1,15, répétés tant qu'il reste beaucoup d'angle, garde-fou 4 s) ; un petit
    angle : **pivot doux** (`vitessePivot` 140°/s) ;
  - (2026-11-14) en marchant, ses pieds **suivent le sol** (`suivreSol` : pente, trottoir, porche ; marches < 0,45 m) ; `Suspendu` : un
    geste ou un témoin a la main (la routine attend). Témoins, téléphone (`GestePnj.Telephoner`) et promeneur (`FlanerPnj`) : `Loi.md` ;
  - en marchant, sa **tête regarde où il va** (le point visé, plus loin ; ±`angleTeteMarche` 35°, selon la vitesse) ;
  - une chose **fermée devant lui** (`OuvrablesPnj.Devant`, 1,4 m, ±53° : une porte) : le **geste** d'ouvrir (`GestePnj`) prend la main
    (`Suspendre` / `Reprendre` : son ordre est gardé, puis repris) ; **les prises sont comptées** (2026-11-17, audit : geste, témoin,
    combat ; chaque `Suspendre()` a son `Reprendre()`, seule la dernière relance l'ordre gardé ; avant, le geste fini relançait l'ancien
    chemin sous le témoin) ; `Teleporter` oublie l'ordre gardé ; un geste coupé en pleine ouverture rend sa prise ;
    (2026-11-17, relecture) un témoin ou un combattant désactivé/détruit en tenant le corps le rend aussi et n'est plus occupé
    (`OnDisable`) ; une porte détruite pendant le geste : le geste finit proprement (une seule reprise) ;
  - en **conversation, debout** : il s'arrête ; le joueur au-delà de `seuilFaceJoueur` (60°) : il se tourne vers lui (pas de rotation), la
    tête et le buste finissent (`RegardConversation`) ; Assis / Occupé : il ne s'arrête pas et ne se tourne pas ;
  - chaque PNJ a sa **variation** (±`variation` 8 % de vitesse et de vivacité, tirée une fois) ;
  - il ne touche à l'animation que d'un PNJ à qui on a donné un ordre (`actif`) : un PNJ animé autrement n'est pas dérangé.
  Utilisé par `RoutineCommercant` (Aller → `SuivreChemin` avec la face de la place ; depuis le 2026-11-17 plus aucun `Teleporter`), `CerveauPnj` et `BureauPatron` (la visite : aller, attendre le joueur, revenir). **À faire pour tout nouveau PNJ qui bouge : passer par
  le corps**, jamais de déplacement écrit à la main.
- **La marche** (`MarchePnj.Regler(animator, vitesse)`, dans `OrientationPnj.cs`) : le SEUL endroit qui règle l'animation de marche
  (`Avant` = 1,53, la vitesse du clip ; vitesse de lecture = vitesse réelle / 1,53, bornée 0,5-1,6 ; 0 : arrêt) : le pas joué colle à la
  vitesse réelle (Benjamin : « il ne marche pas, il glisse »).
- **L'avant RÉEL d'un PNJ** (`OrientationPnj` ; Benjamin : « il marche sur le côté, en avançant ») : le corps animé du PnjModulaire ne
  regarde pas l'avant de l'objet qui le porte (rotation de l'« Apparence » à 0 dans les prefabs : le biais vient du modèle et de ses
  animations). L'avant = à plat, la perpendiculaire à la ligne des hanches (`Avant`) ; `BiaisGarde` mesure une fois l'écart porteur/corps
  (`BiaisPnj` ; une ligne « [Orientation] … » dans la Console : MESURE, à retirer) ; `PourRegarder` : la rotation du porteur pour que le
  CORPS regarde une direction (sert à `Teleporter`).
- **Ouvrir en passant** (Benjamin : « quand le PNJ est face à quelque chose qui peut s'ouvrir, une porte ou autre chose, qu'il l'ouvre ») :
  `IOuvrablePnj` (`Scripts/Objets/Porte.cs` : `Position`, `Ouvert` — ouvert ou en train de s'ouvrir —, `OuvrirPar`, `PointDeMain`) ;
  première chose ouvrable : la **`Porte`** (`Objets.md`).
  **Le geste, en ANIMATION PROCÉDURALE** (`GestePnj`, sur l'objet de son Animator ; Benjamin : « une action qu'on puisse voir », « il
  n'est même pas orienté vers la porte », « oui, il faut garder ce type d'animation ») ; le CORPS l'amène, le geste ne fait que la main :
  1. **se placer** : `CorpsPnj.AllerA` en face de la poignée, de son côté, à `distancePlace` (0,55 m), face à elle (marche, freinage,
     pas de rotation : la base) ; garde-fou 4 s ;
  2. **lever la main** (celle du côté de la poignée) vers `PointDeMain` (`Porte.poigneeLocale`), `tempsLever` 0,45 s, courbe douce ;
     main posée : l'objet s'ouvre ;
  3. la main **accompagne** l'objet qui pivote (`tempsAccompagner` 0,45 s), le buste penché de `penche` (8°) ;
  4. **relâcher** (`tempsRelacher` 0,35 s) ; le corps reprend son chemin.
  Le bras : deux segments après l'animation (épaule, coude, poignet ; coude vers `directionCoude`), comme `CorpsJoueur.PoserBras` (copié :
  à mettre en commun un jour). **Pendant une action, il ne regarde pas le joueur** (Benjamin : « c'est bizarre qu'il ouvre la porte et me
  regarde en même temps ») : pas d'attention s'il marche (`CorpsPnj.Marche`) ou fait un geste (`GestePnj.Occupe`).
- **Le PNJ regarde le joueur, de façon naturelle** (Benjamin : « yeux dans les yeux » ; « un PNJ assis ne tourne pas tout son corps : ça
  dépend du contexte, procédural » ; « quand on est proche, il ne nous calcule pas ») : `RegardConversation`, posé tout seul sur CHAQUE
  PNJ habillé (`ApparencePnj`) au chargement d'une scène (pas sous le joueur ni dans la cabine) ; il pose aussi le corps (`CorpsPnj`).
  **tête + cou** suivent les yeux du joueur (après l'animation, `partCou` 0,4, ±60° de côté, ±30° haut/bas, fondu `tempsRegard` 0,35 s) ;
  **buste** : une part de l'angle (`partBuste` 0,3, ±30°) ; les **pieds** : c'est le CORPS qui se tourne (ci-dessus). **Posture** : Debout
  / Assis / Occupé (le barman qui essuie un verre). Tout se vise avec l'avant réel. **Hors conversation** : le joueur à moins de
  `distanceAttention` (3 m), dans son champ (±`champAttention` 100°), lui à l'arrêt et sans geste → tête et buste vers lui ; lâché au-delà
  de `distanceFinAttention` (3,5 m).
  **Distance** (ReglagesRanch > Dialogues) : on ne lui parle qu'à `distanceConversation` (2,5 m) ou moins (`DialoguePnj.Proche`, aussi par
  `VendeurMenu` et `Acheteur`) ; plus loin que `distanceFinConversation` (6 m) pendant la conversation : elle s'arrête. Un PNJ qui parle
  le premier (le patron des Fox, `VendeurMenu.Aborder`) n'a pas besoin que le joueur soit tout près.
- **LE JEU LIBRE PENDANT UN DIALOGUE SANS CHOIX** (2026-11-30, Benjamin : « quand le joueur ne peut pas choisir, qu'il puisse se
  déplacer, que ça ne bloque pas le gameplay ; quand il y a des questions qu'il peut choisir, là on bloque ; s'il s'éloigne de
  l'interlocuteur, le dialogue disparaît ; quand il se rapproche, il réapparaît » ; choisi : les répliques passent TOUTES SEULES ; trop
  loin, la conversation se termine) — **remplace les règles de passage ci-dessous (clic gauche des commerçants, « … » à cliquer)** :
  - une **réplique seule** (aussi celle juste avant des choix, et des choix qui ne sont que « … ») : à l'écran SANS bloquer (le joueur
    marche, regarde, frappe, tire, sort son téléphone ; [E] sert au jeu), le temps de la lire (au moins `lectureRepliqueSeule` 1,8 s,
    puis selon sa longueur, jusqu'à `lectureMaxDialogue` ; ou la durée de sa carte), puis la suite toute seule ;
  - le joueur à plus de `distanceZoneDialogue` (6 m) de celui qui parle : le rectangle se **cache** et le temps s'arrête ; il revient
    quand il revient ; à plus de `distanceAbandonDialogue` (20 m) : la conversation **se termine** (on pourra lui reparler) ;
  - **un combat coupe la conversation** (même jour, Benjamin : « quand je tire sur l'interlocuteur, le dialogue reste ; dès qu'il y a
    un combat, il faut que le dialogue disparaisse ») : un coup reçu par n'importe qui (`Vie.Encaisser`) ou un tir (`Pistolet`) à moins
    de `distanceCombatDialogue` (25 m) du joueur → `DialoguePnj.Combat` ferme le rectangle et arrête la conversation ; aucune ne
    commence pendant `secondesSansDialogueApresCombat` (6 s ; `CombatRecent`, dans `PeutParler` et `Interagir`) ;
  - des **choix** : **2e version du même jour** (Benjamin : « qu'on arrête de bloquer la caméra ; et les touches 1, 2, 3, 4 pour choisir
    les réponses ») : PLUS JAMAIS BLOQUÉ, même avec des choix ; les réponses se choisissent avec **[1]…[9]** (chiffres du haut ou du
    pavé ; grisée : son de refus) ; l'inventaire ne lit pas les chiffres pendant ce temps (`MenuDialogue.ChoixAuClavier`) ; la distance
    joue aussi pendant les choix (caché loin, fini très loin ; `RegardConversation` le fait pour tous, employés compris) ;
  - **la phrase ET les réponses ensemble** (même jour, Benjamin : « quand le joueur doit répondre, il faut que la phrase soit en même
    temps que les réponses, direct ; pas la phrase, attendre, puis les questions ») : la réplique juste avant des choix (« lastline »)
    n'est plus montrée seule : elle arrive avec les réponses, tout de suite (sa durée de carte, s'il y en a une, ne compte plus) ; des
    choix qui ne sont que « … » : la réplique seule, puis la suite ; tous les choix cachés : la réplique, puis la fin ;
  - **[E] passe la réplique** (même jour, Benjamin : « pour passer les dialogues, appuyer sur E, et le marquer : E suivant ») : « [E]
    Suivant » en haut à droite du rectangle tant qu'une réplique seule attend (`MenuDialogue.MontrerSuite`, `SuiteDemandee`,
    `SuiteAffichee` ; pas l'image où elle apparaît) ; sinon elle passe toute seule ; pendant ce temps [E] n'utilise rien dans le monde
    (`Interaction`) ;
  - **la zone** (même jour, « 2 mètres, ça suffit ») : le dialogue se cache dès que le joueur est à plus de **sa distance au début de la
    conversation + `metresZoneDialogue` (2 m)** (`DialoguePnj.LimiteZone`) ; un total fixe de 2 m le cacherait dès le début (on parle
    jusqu'à 2,5 m, le chef du racket aborde à 5 m) ; `distanceZoneDialogue` (6 m) est retiré ;
  - **une seule parole à l'écran** : une phrase courte (`SousTitre`, le bras de fer du racket) ne s'affiche jamais pendant une
    conversation, et une conversation qui s'ouvre l'efface ; viser pendant une conversation n'ouvre pas la colonne de l'arme ;
  - `MenuDialogue.Bloque` (des choix à l'écran), `Pause(loin)` ; `DialoguePnj.DialogueBloquant` (les poings, l'arme et le téléphone ne
    sont arrêtés que par un dialogue qui bloque) ; libre, le rectangle est au-dessus de la barre d'inventaire ; `VendeurMenu` : [E] sur
    un PNJ déjà en conversation ne fait rien (avant : sa boutique s'ouvrait).
- **`PresentateurDialogueRanch`** → `MenuDialogue.Afficher` (rectangle du jeu en bas) — (règles d'avant le 2026-11-30, gardées pour
  l'histoire ; voir juste au-dessus) :
  - **Commerçant** (`DialoguePnj.EstCommercant` : RoutineCommercant, Acheteur, MenuPnj ou HorairesOuverture ; décision : seulement pour
    eux) : aucun temps, chaque réplique reste avec une pastille or qui respire (`MenuDialogue.SigneSuite`) jusqu'au clic gauche ;
    avant des choix, le clic les montre.
  - **Autres PNJ** : réplique seule = « … » pour continuer ; la dernière avant des choix reste le temps de la lire (ReglagesRanch >
    Dialogues : min 0,8 s + 1 s par 25 lettres, max 4 s).
  - **Durée réglée dans la carte** (`#duree:<s>`) : passe avant tout, pour tous. « 2 s puis la suite » (`#auto`) est RETIRÉ (2026-11-13,
    Benjamin) : les cartes cochées deviennent une durée de 2 s (`ConvertirAnciennesCartes`) ; un vieux `.yarn` avec `#auto` vaut 2 s
    jusqu'à sa réécriture.
  - **Choix tout de suite** (2026-11-25, case sur la carte Réplique, `Carte.choixDirects`, `#direct`) : la phrase et ses choix
    ensemble, sans attente ni clic, pour tous ; passe avant la durée. Sans texte (`#sans_texte`) : les choix seuls. Décochée au départ.
  - [E]/Échap ferment ; fin du dialogue → rectangle fermé (`FermerDans`, `FermerMaintenant`).- **Ce que le PNJ sait du joueur** : `rencontre_joueur` (« **L'a déjà rencontré aujourd'hui** » : une RENCONTRE, pas une connaissance —
  vrai s'il lui a déjà parlé CE jour de jeu, le lendemain non ; Benjamin, 2026-11-13 ; `MemoirePnj.JoursDepuis(...) == 0`) ; `nom_joueur` (« Connaît le nom du joueur »), seulement
  par l'action « Il apprend le nom du joueur » (jamais oublié ; plus tard aussi par rumeurs). **@NomJoueur** (`IdentiteJoueur`, coop) : dit
  par le PNJ = son nom s'il le connaît, sinon l'appellation (« monsieur ») ; dans un choix du joueur = son vrai nom (`nom_joueur_vrai`).

### Dialogues : éditeur graphique « Ranch > Dialogues » (`FenetreDialogues`) : codé, pas vu en jeu
- **Source = `GrapheDialogue`** (asset dans `Dialogues/Graphes/`) : cartes (Début, Réplique, **Si…**, **Faire…**, Fin) avec position, qui
  parle (fiche), texte, `duree`, suite ou choix. Chaque modif → asset enregistré et `.yarn` réécrit 0,8 s après par **`ExportYarn`**
  (`Dialogues/<titre>.yarn`, en-tête « ne pas modifier » ; Début = nœud `<titre>`, carte = `<titre>_<id>`, liens = `<<jump>>` ;
  réplique « Nom: texte #qui:<identifiant> »). Ne pas modifier les `.yarn` à la main.
- **Fenêtre** (GraphView, `VueDialogue`) : clic droit = ajouter une carte ; glisser, molette, Suppr ; carte Réplique = photo + nom du PNJ,
  texte, choix (✕, texte, prise ●), « + choix du joueur » ; tirer une prise = relier ; Ctrl+Z ; **Ctrl+C/X/V/D** (aussi d'un dialogue à
  l'autre, liens internes gardés, le Début ne se copie pas).
- **Règle d'architecture des dialogues** (2026-11-13, Benjamin : « il n'y aura pas que la dette, il faut une cohérence ; je ne peux pas
  parler au banquier, il y a un problème ») : un PNJ est TOUJOURS joignable. Son dialogue = accueil (selon ce qu'il sait du joueur) →
  menu des SUJETS ; chaque sujet (la dette, plus tard les prêts…) dans sa branche ou son sous-dialogue, jamais un sujet comme seule
  porte d'entrée. Une carte **Selon…** a toujours une sortie **« Autre cas »** (`Carte.sinon`) : toute situation non reliée, ou ajoutée
  plus tard, y passe ; ⚠ dans son titre si une situation ET « Autre cas » ne mènent nulle part.
- **Selon…** (2026-11-13, Benjamin : les Si… en cascade, « une galère ») : clic droit > « Ajouter : Selon… » > la situation ; UNE carte,
  UNE sortie par cas, rien à régler. Une situation = une fonction `[YarnFunction, SelonDialogue("Selon la dette…", "valeur=Libellé", …)]`
  qui rend la valeur du moment (`CatalogueDialogue.Selons`) ; sorties dans `Carte.choix` (texte = valeur), `Carte.selon` = la fonction ;
  export `<<if f() == "a">> … <<elseif …>> … <<else>> <<stop>>`. Existante : **Selon la dette…** (`etat_dette` : remboursée, en retard,
  échéance due, échéance payée).
- **Ranger les cartes** (bouton de la barre, 2026-11-13, Benjamin : « des placements beaucoup plus propres ») : colonnes de gauche à droite
  par distance depuis le Début, chaque carte à hauteur moyenne de celles qui y mènent, sans chevauchement (tailles réelles des cartes) ;
  les cartes non atteintes : rangées en groupes dessous. Un Retour ne compte pas comme fil. Ctrl+Z défait (`VueDialogue.Ranger`).
- **Ctrl + clic gauche sur une prise** (2026-11-13, Benjamin) : tous ses fils sont enlevés (`VueDialogue.CtrlClicPrise`, par
  `DeleteElements` : liens coupés dans l'asset, Ctrl+Z les rend). Les prises des choix sont alignées au bout de leur ligne.
- **Piège (Claude)** : écrire un graphe (`Graphes/*.asset`) pendant qu'il est OUVERT dans « Ranch > Dialogues » : la fenêtre réenregistre
  sa version en mémoire par-dessus (arrivé au PatronFox le 2026-11-13). Faire d'abord passer Benjamin sur un autre personnage.
- **Export automatique** (2026-11-14, `Editor/Dialogues/ExportAutomatique.cs`) : un graphe changé sur le disque (écrit par Claude, une
  sauvegarde remise…) réécrit son .yarn tout seul ; avant, le jeu lisait l'ancien .yarn tant que la fenêtre ne rouvrait pas le graphe
  (le chef des Reed disait « Encore toi » au lieu de parler de la voiture).
- **Ordre des choix** (2026-11-13, Benjamin) : ▲ / ▼ sur chaque choix d'une Réplique (`CarteVue.Deplacer`) ; le fil suit le choix ;
  en jeu, les réponses s'affichent dans cet ordre. Ctrl+Z défait.
- **Sous-dialogues** (2026-11-13, Benjamin : « une réplique qui ouvre une autre fenêtre visuelle, plus simple, plus lisible » ; à l'essai,
  copie d'avant dans `Sauvegardes/Dialogues-avant-sous-dialogues/` pour revenir en arrière) : clic droit > « Ajouter : Sous-dialogue… »
  > Nouveau (ou un existant : **réutilisé**, même contenu). Carte violette « ▣ nom » (nom modifiable = partout), « Ouvrir ▸ » ou
  **double-clic** pour entrer ; la vue ne montre qu'UN niveau, chemin en haut à gauche (« Banquier › Guichet ») et « ← Remonter ».
  Dedans : une **Entrée** (ne se supprime pas) et des cartes **Sortie** nommées (clic droit > « Ajouter : Sortie ») : chaque nom = un
  fil de la carte dehors (`GrapheDialogue.SortiesDe`, de haut en bas). Imbricables. Données : `GrapheDialogue.groupes` (id, nom),
  `Carte.groupe` (où est la carte), `Carte.appel` (le sous-dialogue ouvert), sorties dans `Carte.choix`. Export : la carte fait
  `<<entrer_sous_dialogue>>`, `<<lier_sortie "nom" "nœud">>` par fil, saut à l'Entrée ; une Sortie `<<jump {sortie_vers("nom",
  "<titre>__fin")}>>` (pile `appels` dans PontYarn) ; nœud `<titre>__fin` = `<<stop>>`. Ranger, copier-coller, Retour : par niveau.
- **Relais** (2026-11-13, Benjamin : « bouger les fils à la Unreal ») : **double-clic sur un fil** = un petit point (carte `Relais`, sans
  titre, une entrée, une sortie) qu'on glisse pour faire passer le fil ; Suppr = le fil reste, tout droit (`relaisRetires`). Sans effet
  en jeu : l'export ne l'écrit pas et va droit à la carte d'après (`GrapheDialogue.Destination`, aussi pour les choix grisés).
- **⏱ durée (s)** sur la carte Réplique (2026-11-13, Benjamin) : vide = none, le temps de base ; sinon la réplique reste SEULE ce nombre
  de secondes, puis les choix ou la suite, pour tout PNJ (commerçant compris). `Carte.duree`
  (0 = aucune), export `#duree:<s>`, lue par `PresentateurDialogueRanch` (`EtiquetteDuree`).
- **↩ Retour** (2026-11-13, Benjamin : « un bouton retour qui revient à la carte précédente ») : une carte à une entrée ; un choix (ou une
  suite) relié à elle ramène à la **dernière réplique à choix** d'avant celle d'où l'on vient. Export : chaque réplique à choix écrit
  `<<retenir_carte "nœud">>`, le Début `<<oublier_cartes>>`, Retour `<<jump {carte_precedente("<titre>")}>>` (aucune d'avant : le début).
  Pile dans `PontYarn` (`cartesVues`), remise à zéro à chaque conversation. **La réplique cible se choisit dans la carte** (liste de
  toutes les répliques, par leur texte ; 2026-11-13, Benjamin) : gardée dans `Carte.suivante` (pas de prise, pas de lien dessiné), export
  `<<jump …>>` direct ; « La réplique à choix d'avant » (rien de choisi) = la pile. Effacée si la réplique est supprimée.
- **Si…** (bleu) : conditions en « et », sorties Oui (vert) / Non (rouge). **Faire…** (violet) : actions en « puis » ; une action
  `Termine` (cabine) ferme sans suite (`<<stop>>`). Conditions et actions lues toutes seules par `CatalogueDialogue` sur les fonctions
  `[ConditionDialogue("libellé")]` / `[ActionDialogue("libellé", Termine = …)]`, rangées par `Categorie` (Le joueur, Sa mémoire, Ses
  sentiments, Le moment, Commerce). Paramètres de la fonction = réglages de la ligne (texte nommé `souvenir` → liste ▾ des souvenirs
  employés). « Ouvrir sa boutique » (`boutique`) : marchand → boutique, acheteur → menu de vente. Anciennes cartes (Cabine, vente)
  converties à l'ouverture (`ConvertirAnciennesCartes`).
- **Mots @** : taper @ dans une réplique ou un choix → liste des fonctions `[YarnFunction, MotDialogue("Mot", "description")]` sans
  paramètre (`@NomJoueur`, `@NomPnj`, `@ArgentJoueur`) ; export `{fonction()}` ; mot inconnu = texte + avertissement.
- **Qui parle** : nom lu sur la fiche (`#qui:`) à chaque réplique ; le nom écrit dans le `.yarn` ne sert que si la fiche manque et est
  réécrit au renommage. Le dialogue d'un personnage n'a pas de champ Nom ; « Qui parle » réglable seulement dans un dialogue à plusieurs
  (« Nouveau dialogue »).
- **Photos** (`PortraitsPnj`) : PnjModulaire habillé dans une scène d'aperçu, gros plan, cache par version de fiche. L'ancienne photo
  n'est jamais détruite (une fiche relue change de Version : la liste l'affichait encore, elle disparaissait au clic, corrigé le
  2026-11-13) ; la liste des personnages reprend la photo à jour à chaque sélection (`MarquerListe`).
- **Navigation** : un personnage = sa fiche = son dialogue (`ProfilPnj.dialogue`). Colonne de gauche : personnages (photo, nom, « sans
  dialogue »), recherche, « Créer le dialogue de X » ; sélectionner un PNJ dans la scène ouvre son dialogue. Dans son onglet, la catégorie
  **« Systèmes »** (2026-11-23, Benjamin : les dialogues « qui ne sont pas forcément pour un PNJ, par exemple pour recruter ») : tous les
  dialogues qui ne sont celui d'aucun personnage (sans « Qui parle » et reliés à aucune fiche : `CandidatEmploye`, les messages de Stanley
  au téléphone…), par nom, filtrés par la recherche ; un clic l'ouvre.
   **La colonne de gauche** (2026-11-25, Benjamin : « illisible » ; `PanneauSystemes.cs`) : deux onglets, **Personnages** et **Systèmes** ; un système = une carte
   (nom en clair, à quoi il sert, nombre de répliques), par rubrique de couleur ; son nom, sa phrase et sa rubrique se règlent à son accueil (« Dans la
   liste ») ; le titre que le jeu lance ne change pas. Un nouveau système : une ligne dans `FichesSystemes`.
- **Rangement des cartes** (`RangementCartes`, Editor/Dialogues) : l'algorithme du bouton « Ranger les cartes » (colonnes depuis le Début,
  sans chevauchement), partagé depuis le 2026-11-23 : la fenêtre l'appelle avec la taille réelle des cartes ; **un outil qui ajoute des cartes
  à un dialogue l'appelle ensuite** avec `TailleEstimee` (par excès) — les cartes de la négociation s'étaient posées les unes sur les autres.
- **Onglet Carte** (simplifié à sa demande : « juste les noms des espaces et les routes, lisible ») : plan dessiné `CarteDesPnj.DessinerPlan`
  (fond + routes élargies ; PNG 2048² `Dialogues/PlanDeLaCarte.png` de toute la carte, bouton « Redessiner le plan »), espaces = zones du
  générateur (`ConstructeurScene.ZonesDeLaCarte`) en teinte légère avec le nom en gros, PNJ de la scène (photo + prénom, gardés dans
  `Dialogues/CarteDesPnj.asset`). Molette = zoom, clic droit/milieu = déplacer, clic sur un PNJ = son dialogue. (La photo vue du ciel
  était illisible : refusée.)
- **Commerçant** (`Graphes/Commercant.asset`) : connaît le nom → « Salut @NomJoueur ! » ; sinon déjà rencontré → « Ah, rebonjour
  monsieur ! » / « Bonjour monsieur ! », choix « Je m'appelle @NomJoueur. » (→ il apprend le nom → « Enchanté, @NomJoueur ! ») et
  « Bonjour. » ; puis « Vous voulez tester nos habits ? » (cabine / « Au revoir ! »). Copies d'avant dans `Sauvegardes/`
  (`Commercant-ecrit-a-la-main.yarn`, `Commercant-avant-Si.asset`, `Commercant-avant-nom.asset`).
- Pas encore : choix réservé (cadenas), carte Au hasard, **traductions des répliques écrites dans l'éditeur** (à ajouter à anglais.txt).

### Cabine d'essayage, garde-robe et armoire : codées, pas vues en jeu
- **Essayage seulement en service** (2026-11-17, décision de Benjamin) : le commerçant étant un habitant visible partout, on peut lui
  parler n'importe où, mais l'action `essayage` a la condition `commercant_en_service` (`PontYarn.CommercantEnService` :
  `RoutineCommercant.EnService` et une boutique) : hors service, le choix est grisé ; l'action elle-même refuse aussi (vieux .yarn).
  `ExportYarn.Version` 4 réécrit tous les dialogues une fois pour y mettre la condition.
- **`CabineEssayage`** (ouverte par l'action `essayage` du dialogue) : dialogue fermé, personnage du joueur (`prefabPersonnage` du
  catalogue) dans la pièce face à la porte, caméra 3e personne (`CameraCreateur.Viser`, décalage 1,5), caméra du joueur éteinte, HUD caché
  (`InterfaceJeu.Masquer`), joueur bloqué. `MenuCreationPersonnage` en mode `essayage` (onglets Lunettes, Chapeau, Haut, Pantalon,
  Chaussures). L'objet tenu est caché pendant l'habillage (`CacherCeQuIlTient`) et reste dans la main.
- **Achat** : on essaie sur une copie de la tenue ; prix par sorte (`CabineEssayage.Prix`, fourchettes dans ReglagesRanch > Vêtements,
  réparties du premier au dernier modèle) ; chaque couleur se paie. « Acheter · 80 € » en bas sur toute la largeur (gris si rien à payer
  ou pas assez) ; argent dans une pastille dorée à droite du titre (rouge + tremblement si refus, décompte après achat). En sortant
  (flèche de retour en haut à gauche, Échap), le non payé est retiré (`GarderLaTenue`).
- **`GardeRobe`** (statique, `Scripts/Joueur`) : vêtements possédés, chacun **dans une couleur** (« Emplacement/nom/couleur », « origine »)
  — un même haut dans plusieurs couleurs, jamais deux fois la même ; tenue portée (5 emplacements ; tête, cheveux, peau = `catalogue.ficheJoueur`).
  Au début : ce que porte la fiche de base. `Donner(cat, piece)`, `Porter(fiche)`, `Teinte`. Écrite tout de suite dans
  `persistentDataPath/garde_robe.json` **seulement dans le build** ; dans l'éditeur rien sur le disque sauf
  `ReglagesRanch.sauverGardeRobeDansEditeur` (rien si `sauvegardeActive` décoché). Menu « Ranch > Effacer la garde-robe du joueur… ».
- **`ArmoireVetements`** (`Scripts/Ferme`, [E]) → `CabineEssayage.OuvrirArmoire` : même vue (personnage dos à l'armoire), mode
  `garderobe` (titre « Garde-robe », seulement ses vêtements et ses couleurs, pas de prix, « Terminer »). Prefab
  `Prefabs/Ferme/ArmoireVetements` (meuble provisoire 1,2 × 2 × 0,6 m, jamais écrasé), **à poser dans la maison**.
- Disposition (maquette de Benjamin) : feuille de 920 px (le créateur garde 720), vignettes 156 px (5 par ligne), en-tête = flèche ronde
  + titre entre deux filets, onglets à icônes (`IconesBoucher`), vignette du vêtement porté bordée d'or, coche verte s'il le possède.
  Sons sur chaque bouton (`MenuCreationPersonnage.Sonoriser`), ouverture `pancartes.prise`, fermeture `pancartes.raccrochage`.
- **Kit UI** : 61 PNG dans `Assets/Ranch/Resources/Interface/Cabine/` (sources : `C:\Documents\Unity\Projects\DontTouchMyRanch\Assets3D\UI\Cabine_UI`),
  Sprites 9-slice importés par `ImportKitCabine` (« Ranch > Interface > Réimporter le kit de la cabine »). `KitCabine` : `S(nom)`,
  `Poser(image, nom, finesse)`, `Etats(...)`, `PoserALaHauteur`, `BordGauche`. Drapeau `kit` dans `MenuCreationPersonnage` ; sans images,
  formes dessinées par code. Retouches de Benjamin : bouton Acheter vert ≈ (145,149,98) ; étiquettes de prix 144 × 44 px réduites
  proprement (Lanczos, alpha prémultiplié : Unity les brouillait), crème (247,229,200) au repos — il n'aimait pas le centre plus clair de
  l'originale —, brune sur le vêtement porté. Anciennes versions dans `Sauvegardes/Kit-cabine-avant-*`.
- Essayer sans argent : « Ranch > Essais > Achats libres ». Le créateur de personnages garde sa disposition et ne prend pas le kit.
- **Pas encore** : le vrai corps du joueur ne porte pas sa tenue (corps du joueur modulable à faire).

---

### Vitrine des personnages (2026-11-27)

« Fais-moi une scène avec tous les personnages, pour qu'on voie » : outil « Vitrine des personnages » (Construire les autres scènes,
`ConstructeurVitrinePersonnages`) → `Scenes/Vitrines/VitrinePersonnages.unity`. Chaque fiche `ProfilPnj` du projet portée par un
`PnjModulaire`, 5 par rangée, de face, son nom (et son clan) au-dessus de la tête ; caméra libre `CameraVitrine`. Hors Play : les
habits ; Play : la morphologie. Refaite entièrement à chaque fois.

## 6. Règles pour Claude Code sur ce système
- Respecter le document de règles du projet.
- **Ne réaliser que l'étape demandée.** Ne pas implémenter à l'avance les étapes suivantes.
- Mais **ne rien coder qui bloque les étapes suivantes** : si un choix risque de compliquer une étape future de cette feuille de route, le signaler.
- Ne pas modifier le code existant du jeu hors du dossier sandbox sans demander d'abord.
- À la fin de chaque étape : résumer ce qui a été fait, comment tester, et les critères de validation.
- En cas de doute sur une intention de design, demander plutôt que supposer.
