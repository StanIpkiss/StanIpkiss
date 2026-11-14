# Système PNJ — Vision et architecture

> Document de référence pour le système PNJ de **DontTouchMyRanch**.
> À lire **avant chaque étape** de développement de ce système.
> Il décrit la cible finale. Chaque étape n'en construit qu'une partie, mais aucune étape ne doit bloquer les suivantes.

Relu le 2026-11-12 (fiche allégée : historique retiré). Les sections 1 à 6 sont la vision (inchangée) ; « Décisions de Benjamin »
la corrige là où elle a changé ; « État du prototype » dit ce qui existe.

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
2. Besoins + cerveau utilitaire + panneau de debug.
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
- **`ApparencePnj`** (`[ExecuteAlways]`) : `graine` 0 = hasard à chaque Play ; colle chaque pièce sur les os par leur nom (86 os) ;
  `Habiller(graine)`. Recalcule les bindposes de chaque pièce sur le squelette au repos (échelles d'os différentes mètres/centimètres :
  sinon chaque morceau s'écrase sur son os). Le **repos** est calculé par le menu depuis les maillages du joueur (`osAuRepos`,
  `reposDesOs`), car la pose de départ de `Joueur.fbx` est la 1re image d'Idle. Hors Play : habille aussi (pièces `HideFlags.DontSave`,
  jamais enregistrées ; pas de morphologie hors Play, elle changerait l'échelle des os enregistrée). « Tenue Tiree » = ce qui a été tiré.
- **`MorphologiePnj`** (`LateUpdate`) : taille `tailleMin` 0,93 – `tailleMax` 1,07 (échelle ; 1 = 1,79 m) ; corpulence -1..1 (Mince/Fort) ;
  carrure -1..1 (Etroit/Large, moyenne de deux tirages) ; muscle (chance 0,25, 40-100 %) ; tête 0,97-1,03. Bras écartés après
  l'animation (`ecartBrasFort` 8°, `ecartBrasMuscle` 5°). `Imposer` pose une morphologie sans hasard. Non mesuré en jeu : « Take_floor »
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
(pas de trajet ; 1 h de jeu = 37 s), pas de pause de midi.
- Commerces ouverts (`Editor/Carte/CommercesOuverts.cs`, appelé par le générateur `ConstruireModeleCommerce`) : porte 1,40 × 2,50 m (le
  A* y passe : grille 0,5 m, corps 0,35 m), pièce au rez-de-chaussée (comptoir 1 m à 3,5 m du fond), repères `PieceRdc/PorteDehors`,
  `PorteDedans`, `PlaceCommercant`. Station de lavage non touchée.
- **`RoutineCommercant`** : 6 h 30 apparaît au comptoir ; 7 h ouvre la porte ; ouvert : toutes les 30-50 min de jeu, 10-20 min dans un
  coin de la boutique ; 19 h ferme ; 19 h 30 monte (invisible). Heure lue dans `Temps` ; un saut d'heure (> 30 min ou retour) le remet à
  sa place du moment. `Chemin` à 1,4 m/s. `Parler` : se tourne vers le joueur, prochaine occupation repoussée de `pauseConversation`
  (15 min). Champ « Activite » (lecture).
- Visé par une **capsule non trigger** sur son modèle (le rayon d'`Interaction` ignore les triggers) ; son chemin l'ignore.
- Pose : « Ranch > PNJ > Poser le commerçant du General Store (carte principale) » (`PoserCommercant`) : racine « PNJ de Beckwood »,
  `PnjModulaire` + `RoutineCommercant`, graine 1907, fiche « Commercant1 » (choisie par Benjamin), `DialoguePnj`, capsule ; relancée, elle
  complète. Benjamin enregistre la scène.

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
  montrées). `Resume`, `ToJson` / `DepuisJson`. **Pas encore branchée sur `Sauvegarde`** (à faire avec l'accord de Benjamin).
- Projet `Dialogues/Dialogues.yarnproject` (« Ranch > PNJ > Préparer les dialogues (Yarn) », tous les `.yarn` du dossier, langue fr).
- **`PontYarn`** : fonctions `connait`, `connait_nom`, `souvient`, `fois`, `jours_depuis`, `confiance`, `respect`, `peur`, `heure`… ;
  commandes `retenir`, `oublier`, `relation <confiance|respect|peur> <écart>`, `apprendre_nom`, `essayage`, `boutique`… ; la dette
  (catégorie « La dette », `Dette.md`). Attributs
  `[YarnFunction]` / `[YarnCommand]` + étiquettes de l'éditeur (`EtiquettesDialogue.cs`).
- **`DialoguePnj`** (IInteractif, sur le PNJ) : un lecteur Yarn pour la scène, `PontYarn.PnjEnCours` = identifiant de la fiche, lance le
  dialogue relié à la fiche (`Noeud` ; champ `noeud` seulement sans fiche) ; champ « Ce qu'il sait » (lecture en Play). Retient tout seul
  `rencontre_joueur` (0,6) au début ; `connait()` regarde s'il le savait AVANT la conversation (`ConnaissaitAuDebut`).
  `DialogueCommercant` (l'ancienne version sans Yarn) est remplacé ; son fichier existe encore dans `Scripts/`.
- **LE CORPS D'UN PNJ : la base de tous ses déplacements** (`CorpsPnj`, `Scripts/CorpsPnj.cs` ; 2026-11-13, Benjamin : « ça fait très
  robotique » ; « il faut une BASE SOLIDE, PROCÉDURALE, pour qu'ensuite toutes les animations soient bien, pas régler chaque animation ») :
  posé tout seul sur son porteur (`CorpsPnj.De`). Ceux qui font bouger un PNJ ne donnent que des **ordres** — `SuivreChemin(points, face)`,
  `AllerA(point, face)`, `FaireFace(direction)`, `Arreter()`, `Teleporter(position, face)` ; lire `Arrive`, `CheminFini`, `Marche`,
  `Vitesse`, `Avant` — et le corps fait toujours pareil :
  - il marche face à où il va (son **avant réel**, ci-dessous), en visant un point à `distanceVisee` (0,9 m) devant lui sur son chemin :
    les **virages s'arrondissent** (virage borné à `vitesseVirage` 160°/s, plus vif à basse vitesse) ;
  - sa vitesse **accélère** (`acceleration` 1,8 m/s²) et **freine** (`freinage` 2,2 m/s²) en douceur, ralentit dans un virage plus serré
    que `angleRalentir` (35°) et pour s'arrêter pile au bout ; tout près du but, il y va droit ; arrivé : posé pile, vitesse 0 ;
  - à l'arrêt, un angle de plus de `anglePasDeRotation` (55°) : des **pas de rotation** Turn_L / Turn_R (contrôleur du joueur, rotation de
    racine passée par `RacineCorps`, lus à `lectureVirage` 1,15, répétés tant qu'il reste beaucoup d'angle, garde-fou 4 s) ; un petit
    angle : **pivot doux** (`vitessePivot` 140°/s) ;
  - (2026-11-14) en marchant, ses pieds **suivent le sol** (`suivreSol` : pente, trottoir, porche ; marches < 0,45 m) ; `Suspendu` : un
    geste ou un témoin a la main (la routine attend). Témoins, téléphone (`GestePnj.Telephoner`) et promeneur (`FlanerPnj`) : `Loi.md` ;
  - en marchant, sa **tête regarde où il va** (le point visé, plus loin ; ±`angleTeteMarche` 35°, selon la vitesse) ;
  - une chose **fermée devant lui** (`OuvrablesPnj.Devant`, 1,4 m, ±53° : une porte) : le **geste** d'ouvrir (`GestePnj`) prend la main
    (`Suspendre` / `Reprendre` : son ordre est gardé, puis repris) ;
  - en **conversation, debout** : il s'arrête ; le joueur au-delà de `seuilFaceJoueur` (60°) : il se tourne vers lui (pas de rotation), la
    tête et le buste finissent (`RegardConversation`) ; Assis / Occupé : il ne s'arrête pas et ne se tourne pas ;
  - chaque PNJ a sa **variation** (±`variation` 8 % de vitesse et de vivacité, tirée une fois) ;
  - il ne touche à l'animation que d'un PNJ à qui on a donné un ordre (`actif`) : un PNJ animé autrement n'est pas dérangé.
  Utilisé par `RoutineCommercant` (Aller → `SuivreChemin` avec la face de la place ; Recaler / Descendre → `Teleporter` ; Monter →
  `Arreter`) et `BureauPatron` (la visite : aller, attendre le joueur, revenir). **À faire pour tout nouveau PNJ qui bouge : passer par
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
- **`PresentateurDialogueRanch`** → `MenuDialogue.Afficher` (rectangle du jeu en bas) :
  - **Commerçant** (`DialoguePnj.EstCommercant` : RoutineCommercant, Acheteur, MenuPnj ou HorairesOuverture ; décision : seulement pour
    eux) : aucun temps, chaque réplique reste avec une pastille or qui respire (`MenuDialogue.SigneSuite`) jusqu'au clic gauche ;
    avant des choix, le clic les montre.
  - **Autres PNJ** : réplique seule = « … » pour continuer ; la dernière avant des choix reste le temps de la lire (ReglagesRanch >
    Dialogues : min 0,8 s + 1 s par 25 lettres, max 4 s).
  - **Durée réglée dans la carte** (`#duree:<s>`) : passe avant tout, pour tous. « 2 s puis la suite » (`#auto`) est RETIRÉ (2026-11-13,
    Benjamin) : les cartes cochées deviennent une durée de 2 s (`ConvertirAnciennesCartes`) ; un vieux `.yarn` avec `#auto` vaut 2 s
    jusqu'à sa réécriture.
  - [E]/Échap ferment ; fin du dialogue → rectangle fermé (`FermerDans`, `FermerMaintenant`).
- **Ce que le PNJ sait du joueur** : `rencontre_joueur` (« **L'a déjà rencontré aujourd'hui** » : une RENCONTRE, pas une connaissance —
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
  dialogue »), recherche, « Créer le dialogue de X » ; sélectionner un PNJ dans la scène ouvre son dialogue.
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

## 6. Règles pour Claude Code sur ce système
- Respecter le document de règles du projet.
- **Ne réaliser que l'étape demandée.** Ne pas implémenter à l'avance les étapes suivantes.
- Mais **ne rien coder qui bloque les étapes suivantes** : si un choix risque de compliquer une étape future de cette feuille de route, le signaler.
- Ne pas modifier le code existant du jeu hors du dossier sandbox sans demander d'abord.
- À la fin de chaque étape : résumer ce qui a été fait, comment tester, et les critères de validation.
- En cas de doute sur une intention de design, demander plutôt que supposer.
