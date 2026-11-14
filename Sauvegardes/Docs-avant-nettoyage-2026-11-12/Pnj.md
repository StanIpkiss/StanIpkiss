# Système PNJ — Vision et architecture

> Document de référence pour le système PNJ de **DontTouchMyRanch**.
> À lire **avant chaque étape** de développement de ce système.
> Il décrit la cible finale. Chaque étape n'en construit qu'une partie, mais aucune étape ne doit bloquer les suivantes.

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

### 3.1 Qui est le PNJ — `NPCProfile` (ScriptableObject, données fixes)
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

### 3.3 Comment il décide — IA utilitaire (`NPCBrain`)
- Les **besoins** baissent avec le temps (faim, repos, social, argent, nicotine…).
- À intervalles réguliers (pas chaque frame), le PNJ **note toutes les actions possibles** et choisit la meilleure.
- Score = gain sur les besoins (pondéré par l'urgence) × multiplicateurs de traits × bonus d'horaire − coût (distance, argent, temps) + léger aléatoire.
- L'emploi du temps est un **biais**, pas une règle : "travailler" est bien noté en journée, mais un PNJ épuisé ou paresseux peut sécher.

### 3.4 D'où viennent les actions — 3 sources
1. **Les lieux** (`SmartLocation`) : saloon, magasin, marché… avec horaires d'ouverture.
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

### 3.6 Dialogues — hybride
- **Écrit à la main** : structure des missions (objectifs, conditions, récompenses) et moments clés.
- **Généré par IA (LLM)** : répliques du quotidien et texte autour des missions, à partir de la fiche du PNJ et de son état.
- **Règle d'or : le LLM parle, le jeu décide.** Le LLM reçoit la fiche, l'état et une **liste fermée d'intentions autorisées** (accepter, refuser, proposer la mission X…). Il renvoie du texte + une intention. Le jeu valide et applique. Le LLM ne modifie jamais directement l'état du jeu.

### 3.7 Missions
- Écrites à la main (`QuestDefinition`, ScriptableObject) : conditions, objectifs, récompenses, conséquences (argent, statut, réputation de faction).
- **Déclenchées par la simulation** : une mission apparaît quand ses conditions sont réunies (opinion, souvenir, besoin du PNJ). Le contenu est contrôlé, le moment paraît naturel.
- Les objectifs écoutent des **événements** (`OnAnimalSold`, `OnZoneEntered`…) au lieu de vérifier en continu.

---

## 4. Principes techniques
- **Piloté par les données** : nouveaux PNJ, actions, lieux, objets et missions s'ajoutent via des assets, sans toucher au code.
- **Débogable** : il doit toujours être possible de voir *pourquoi* un PNJ fait ce qu'il fait (panneau listant les actions candidates et leurs scores).
- **Performance** : décisions à intervalle (pas chaque frame). Plus tard, simulation allégée pour les PNJ hors du champ de vision (minuteurs au lieu de déplacements réels).
- **Événements C#** plutôt que vérifications à chaque frame.
- **Isolé pendant le prototype** : tout dans `Assets/_Sandbox/NPCLife/`, scène `NPCLife_Test`.

---

## 5. Feuille de route
Chaque étape est validée en jeu avant de passer à la suivante.

1. Horloge de jeu + un PNJ qui se déplace selon l'heure.
2. Besoins + cerveau utilitaire + panneau de debug.
3. Conditions : horaires d'ouverture, argent, coûts.
4. Inventaire : les objets proposent leurs actions (cas des cigarettes).
5. Traits : deux PNJ identiques sauf un trait doivent faire des choix différents.
6. Événements et souvenirs.
7. Rumeurs.
8. Actions partagées avec le joueur.
9. Premier dialogue hybride (fiche + état → LLM → texte + intention validée).
10. Première mission déclenchée par la simulation.
11. Passage à 30 PNJ + simulation hors champ.

---

## Décisions de Benjamin (2026-11-09)
- **Noms en français** dans le code (namespace `Ranch`) : `ProfilPnj`, `CerveauPnj`, `LieuActif`, `DefinitionMission`… Le prototype va dans `Assets/_Sandbox/VieDesPnj/`.
- **Tout texte visible est traduit** (le jeu sortira en plusieurs langues) : `Langue.T` à l'affichage et la traduction dans `Resources/Traductions/anglais.txt` (voir `Langue.md`), dès la première étape.
- **Horloge** : on réutilise `Temps` (heure du jeu, journées), pas de deuxième horloge.
- **Déplacements** : on réutilise `Chemin` (A*) et `HorairesOuverture`, sans les modifier.
- **Pas de LLM dans le jeu.** L'« IA » des PNJ = IA de jeu classique (besoins, actions notées, routines, chemins). Les dialogues de la section 3.6 seront **écrits** (par thème, selon l'état du PNJ). Un LLM pourra seulement être **essayé dans une scène de test à part**, pour voir le rendu, sans rien brancher dans le jeu ; décision après l'essai.

---

## État du prototype

Relu le 2026-11-12.

### Architecture des dialogues et de la mémoire (décidée avec Benjamin le 2026-11-09)
But : un PNJ se souvient du joueur (rencontres, missions faites ensemble…) et ses dialogues en tiennent compte.
1. **Mémoire** (`MemoirePnj`, codée) : par PNJ (identifiant stable de sa fiche, `ProfilPnj.identifiant`) des **souvenirs** (clé,
   jour/heure de la dernière fois, nombre de fois, importance 0-1 ; oubli après `joursDeMemoire` (30) × importance jours,
   importance 1 = jamais) et une **relation** au joueur (confiance, respect, peur, -100 à 100, jamais montrés). `Resume` pour la
   lecture ; `ToJson`/`DepuisJson` pour la sauvegarde (pas encore branchée sur `Sauvegarde` : à faire avec l'accord de Benjamin).
2. **Événements** (étape 6, à faire) : le jeu annonce ce qui se passe sans viser personne ; les PNJ concernés ou témoins retiennent ;
   les bavards le racontent (rumeurs, étape 7).
3. **Dialogues** écrits par Benjamin dans **Yarn Spinner** (choix de Benjamin : gratuit, graphe dans VS Code, fait pour Unity) :
   conditions (`souvient`, `confiance`…) et effets (`retenir`, `confiance`, lancer une mission, ouvrir la cabine…) branchés sur
   la mémoire par des fonctions et commandes Yarn. Traduction : les lignes françaises passent par `Langue.T` à l'affichage (comme
   le reste du jeu).
4. **Moteur** : à [E], le dialogue du PNJ (relié à sa fiche) part de son nœud d'entrée ; affichage dans le rectangle du jeu
   (`MenuDialogue`) ; un panneau de lecture montre ce que le PNJ sait du joueur.
Workflow : écrire dans Yarn → Unity importe → relier au personnage → tester en jeu.

**Branché le 2026-11-09 (Yarn Spinner 3.2.8, installé par Git `#current`)** — codé, pas vu en jeu :
- Projet `_Sandbox/VieDesPnj/Dialogues/Dialogues.yarnproject` (créé par l'API de Yarn : « Ranch > PNJ > Préparer les dialogues
  (Yarn) », tous les `.yarn` du dossier, langue de base fr). Premier dialogue : `Commercant.yarn` (nœud `Commercant`) :
  `connait()` → « Ah, rebonjour monsieur ! » sinon « Bonjour monsieur ! » (+ `<<retenir "rencontre_joueur" 0.6>>`) ;
  « Oui, je veux tester » → `<<essayage>>` `<<stop>>` ; « Retour » → « Au revoir ! #auto ».
- `PontYarn` : fonctions `connait`, `souvient`, `fois`, `jours_depuis`, `confiance`, `respect`, `peur`, `heure` ; commandes
  `retenir`, `oublier`, `relation <confiance|respect|peur> <écart>`, `essayage` (attributs, trouvés par Yarn à la compilation).
- `PresentateurDialogueRanch` (DialoguePresenterBase) → `MenuDialogue.Afficher` (ajouté : réplique + choix pilotés ailleurs) :
  réplique seule = « … » pour continuer ; un COMMERÇANT (2026-11-11, Benjamin : « seulement pour les commerçants » ; `DialoguePnj.EstCommercant` : RoutineCommercant, Acheteur,
  MenuPnj ou HorairesOuverture → `presentateur.Commercant`) : AUCUN temps, toute réplique reste seule à l'écran avec une pastille or clair
  qui respire en bas à droite (`MenuDialogue.SigneSuite`) jusqu'au clic gauche ; avant des choix, le clic les fait apparaître ; pas de « … »,
  `#auto` ignoré. Les AUTRES PNJ : comme avant : réplique seule = « … » pour continuer ; « lastline » (juste avant des choix) montrée seule
  le temps de la lire (ReglagesRanch > Dialogues, min 0,8 s + 1 s par 25 lettres, max 4 s), puis les choix ; `#auto` = reste
  `dureeAuto` (2 s) ; [E]/Échap ferment → le dialogue s'arrête ; fin du dialogue → le rectangle se ferme.
- `DialoguePnj` (IInteractif, remplace `DialogueCommercant`) : un lecteur Yarn pour la scène (créé à la 1re conversation),
  `PontYarn.PnjEnCours` = identifiant de sa fiche ; champ « Ce qu'il sait » (lecture en Play). La commande de pose le met sur
  le commerçant (et retire l'ancien dialogue).

### Éditeur visuel des dialogues (« Ranch > Dialogues », partie 1 codée le 2026-11-09, pas vue)
Demande de Benjamin : « quelque chose de graphique, où je vois le personnage qui parle et je relie » (pas du texte Yarn). Yarn
reste le moteur caché (il joue), l'éditeur est la façade.
- **Données** : `GrapheDialogue` (asset, `_Sandbox/VieDesPnj/Dialogues/Graphes/`) = la SOURCE : titre (nœud que le PNJ lance),
  personnage par défaut, cartes (Début, Réplique, Fin, Cabine d'essayage) avec position, qui parle (fiche), texte, `auto` (2 s),
  suite ou choix (texte + carte reliée).
- **Fenêtre** (`FenetreDialogues`, GraphView) : barre (dialogue, nom, « qui parle », Nouveau dialogue) ; clic droit = ajouter une
  carte ; glisser, molette, Suppr ; une carte Réplique = photo + nom du PNJ, sa fiche, « ⏱ 2 s puis la suite », le texte, ses
  choix (✕, texte, prise ●) et « + choix du joueur » (sans choix : prise « suite ») ; tirer une prise vers une carte = relier.
  Annuler (Ctrl+Z) marche. Chaque modif → asset enregistré et `.yarn` réécrit 0,8 s après (`ExportYarn`).
- **Export** (`ExportYarn`) : `Dialogues/<titre>.yarn` (en-tête « ne pas modifier ») ; Début = nœud `<titre>`, carte = nœud
  `<titre>_<id>`, liens = `<<jump>>` ; réplique « Nom: texte #qui:<identifiant de la fiche> » (« PNJ: » = le PNJ à qui l'on parle) ;
  caractères Yarn échappés.
- **Nom de qui parle = celui de sa fiche, jamais réglé à la main** (2026-11-09, demande de Benjamin) : le jeu le lit sur la fiche
  (`#qui:`) à chaque réplique, donc un personnage renommé l'est aussi dans ses dialogues ; le nom écrit dans le `.yarn` ne sert que
  si la fiche est introuvable, et il est réécrit quand une fiche renommée est enregistrée (`RenommagePersonnages`). Champ `nom` de
  `DialoguePnj` retiré ; dans la fenêtre, le dialogue d'un personnage n'a plus de champ « Nom » et son « Qui parle » est grisé
  (seul un dialogue à plusieurs se règle).
- **Photos** (`PortraitsPnj`) : le PnjModulaire habillé selon la fiche dans une scène d'aperçu (rien dans la scène ouverte), gros plan
  de face, mis en cache par version de fiche. Pour ça, `ApparencePnj` habille aussi hors Play (copies sous le modèle, `Detruire`).
- **Navigation (30 PNJ)** : un personnage = sa fiche = son dialogue (`ProfilPnj.dialogue`). Colonne de gauche : tous les
  personnages (photo, nom, « sans dialogue »), recherche ; clic = son dialogue, ou « Créer le dialogue de X » (relié tout de
  suite, nom de nœud unique) ; sélectionner un PNJ dans la scène (ou une fiche) ouvre son dialogue. `DialoguePnj` lance le
  dialogue relié à la fiche (`Noeud`), le champ `noeud` ne sert plus que sans fiche. « Nouveau dialogue » = un dialogue à
  personne (scène à plusieurs).
- **Onglet Carte** — SIMPLIFIÉ à sa demande (« juste les noms des espaces et les routes détaillées, que ce soit lisible ») : le
  plan ne garde que le fond et les **routes** (élargies d'un pixel) ; les **espaces** = teinte légère, contour net, **nom en gros
  centré sur une étiquette sombre** ; plus d'arbres, de bâtiments ni d'eau (le tri ci-dessous ne sert plus qu'aux routes).
  Historique : onglets « Carte » / « Dialogue » en haut de la fenêtre. La carte = **plan
  dessiné** façon plan de ville (la photo vue du ciel était illisible : nuages, arbres roux) : `CarteDesPnj.DessinerPlan`, une vue
  du ciel par sorte d'objet (eau, arbres, routes, bâtiments ; les autres masqués par `Renderer.forceRenderingOff`, terrain sans sol
  ni herbe, `HerbeDessinee` coupée le temps du rendu, tout rendu tel quel après), silhouettes recolorées : fond #1E2B38, forêt
  #224537, eau #17274E (rive #2C487C), routes #5DA8CC, bâtiments #334F69 cerclés #6FB3D2 ; tri par nom/matière (eau, sapin, route,
  rue, chemin, jonction, asphalte…) et, pour les bâtiments, par taille (≥ 2,5 m de haut, ≥ 2 m de côté, < 150 m) ; **toute la
  carte** (le carré qui couvre tous les terrains, pas seulement les 800 m jouables), PNG 2048²
  `Dialogues/PlanDeLaCarte.png`, dessiné tout seul à la 1re ouverture avec CartePrincipale ouverte, bouton « Redessiner le plan »),
  les zones du générateur (`ConstructeurScene.ZonesDeLaCarte`, lecture seule : rectangle + nom),
  les PNJ de la scène (photo + prénom, relus quand CartePrincipale est ouverte, gardés dans `Dialogues/CarteDesPnj.asset`
  sinon). Molette = zoom autour du pointeur, clic droit/milieu glissé = se déplacer, clic sur un PNJ = son dialogue (onglet
  Dialogue) ; un PNJ sans fiche (tiré au hasard) le dit dans la console.
- **Commerçant** : refait en cartes à la 1re ouverture (`Graphes/Commercant.asset`) ; l'ancien `Commercant.yarn` écrit à la main
  est copié dans `Sauvegardes/Commercant-ecrit-a-la-main.yarn`. Le « Bonjour / Rebonjour » (mémoire) reviendra avec les cartes
  Condition (partie 2).
- **Partie 2 (2026-11-09, demande de Benjamin : « générique, pas 10 000 boutons ») — codée, pas vue** : toujours 4 cartes au clic
  droit (Réplique, **Si…**, **Faire…**, Fin). Ce qu'une carte vérifie ou fait se choisit DANS la carte, dans une liste lue toute seule
  (`CatalogueDialogue`) : les fonctions marquées `[ConditionDialogue("libellé")]` / `[ActionDialogue("libellé", Termine = …)]`
  (`EtiquettesDialogue.cs`, à côté de `[YarnFunction]` / `[YarnCommand]` dans `PontYarn`). Rangées en sous-menus par `Categorie = …`
  (2026-11-11 : Le joueur, Sa mémoire, Ses sentiments, Le moment, Commerce ; le champ ne montre que le libellé). « Ouvrir sa boutique »
  (`boutique`) ouvre ce que le PNJ propose : marchand → sa boutique, acheteur → son menu de vente ; les anciennes cartes « vente » y sont
  converties à l'ouverture du dialogue (`ConvertirAnciennesCartes`). **Ajouter une condition ou une action =
  une fonction de plus**, rien dans l'éditeur. Réglages d'une ligne = les paramètres de la fonction (nombre ; texte ; texte nommé
  `souvenir` → bouton ▾ des souvenirs déjà employés).
  - **Si…** (bleu) : une ou plusieurs conditions (« et »), sorties **Oui** (vert, `suivante`) / **Non** (rouge, `sinon`) ; export
    `<<if a() and b("x")>> <<jump>> <<else>> <<jump>> <<endif>>`, sortie libre = fin. Conditions : connaît le joueur, se souvient
    de…, s'en souvient au moins … fois, confiance/respect/peur d'au moins…, heure entre … et … (passe minuit), argent du joueur ≥.
  - **Faire…** (violet) : une ou plusieurs actions (« puis »), puis « suite » ; une action `Termine` (cabine) ferme : pas de suite,
    `<<stop>>`. Actions : retenir, oublier, changer confiance/respect/peur, donner/prendre de l'argent, ouvrir la cabine d'essayage.
  - L'ancienne carte « Cabine d'essayage » devient un Faire… à l'ouverture (`GrapheDialogue.ConvertirAnciennesCartes`).
  - Commerçant (une fois, `EditorPrefs` « Ranch.Dialogues.BonjourRebonjourFait ») : Début → Si… Connaît le joueur → Oui « Ah,
    rebonjour monsieur ! » (copie des choix de sa 1re réplique) / Non → Faire… Retenir `rencontre_joueur` 0,6 → sa 1re réplique.
    Copie d'avant : `Sauvegardes/Commercant-avant-Si.asset`.
- **Mots @** (2026-11-09, idée de Benjamin, après « bouton trop compliqué ») : taper **@** dans le texte d'une réplique ou d'un
  choix ouvre la liste des mots du jeu (`GenericDropdownMenu` sous le champ) ; en choisir un l'écrit (`@NomJoueur`). Liste
  générique : les fonctions `[YarnFunction, MotDialogue("Mot", "description")]` (sans paramètre) de `PontYarn` — **un mot de plus =
  une fonction de plus**. Mots : `@NomJoueur`, `@NomPnj`, `@ArgentJoueur`. Export : `@Mot` → `{fonction()}` ; mot inconnu = laissé
  en texte + avertissement ; anciennes écritures `JOUEUR` / `{joueur}` encore comprises.
- **Copier-coller des cartes** : Ctrl+C / Ctrl+X / Ctrl+V / Ctrl+D (`serializeGraphElements` / `unserializeAndPaste` de
  `VueDialogue`), aussi d'un dialogue à l'autre ; nouveaux identifiants, liens entre cartes copiées gardés, liens vers les autres
  coupés, décalage de 40 px par collage ; le Début ne se copie pas.
- **Ce que le PNJ sait du joueur — appris pour une raison** (2026-11-09, demande de Benjamin : « que ce soit logique, ce n'est
  pas parce qu'il dit bonjour que le PNJ connaît son prénom ») :
  - `rencontre_joueur` (« L'a déjà rencontré », `connait()`) : retenu TOUT SEUL par `DialoguePnj` au début de chaque conversation
    (0,6) ; la condition regarde s'il le savait AVANT cette conversation (`PontYarn.ConnaissaitAuDebut`).
  - `nom_joueur` (« Connaît le nom du joueur », `connait_nom()`) : seulement par l'action **« Il apprend le nom du joueur »**
    (`apprendre_nom`, jamais oublié) — quand le joueur se présente ; plus tard aussi par les rumeurs.
  - **@NomJoueur** (`IdentiteJoueur`, celui du joueur qui parle : coop) : dit par le PNJ = son nom s'il le connaît, sinon son
    appellation (« monsieur », réglage d'`IdentiteJoueur`) ; dans un **choix du joueur** = toujours son vrai nom
    (`nom_joueur_vrai`, l'export le choisit). Traduction : modèle à trous par phrase + `monsieur => sir`.
  - Commerçant refait une fois (`EditorPrefs` « Ranch.Dialogues.CommercantSePresenteFait », copie d'avant
    `Sauvegardes/Commercant-avant-nom.asset`, remplace le Bonjour/Rebonjour ci-dessus) : Si… connaît le nom → « Salut @NomJoueur ! » ;
    sinon Si… déjà rencontré → « Ah, rebonjour monsieur ! » / « Bonjour monsieur ! », avec les choix « Je m'appelle @NomJoueur. »
    (→ Faire… il apprend le nom → « Enchanté, @NomJoueur ! ») et « Bonjour. » ; puis « Vous voulez tester nos habits ? » (ses
    anciens choix : cabine / « Au revoir ! » → Fin).
- **Plan validé pour la suite** (2026-11-09) : missions = fiches à part (titre, objectif via `Objectifs`, récompense, état :
  pas proposée / proposée / en cours / atteinte / rendue), branchées par les listes Si… / Faire… ; fin de mission = souvenir retenu
  tout seul ; « Créer le dialogue de X » fera un squelette (mission atteinte ? → en cours ? → nouvelle ? → salutation selon ce qu'il
  sait) ; carte Au hasard, ton selon la relation. Une seule mission d'essai d'abord, quand Benjamin le voudra.
- Pas encore : choix réservé (cadenas), carte Au hasard ; traductions des répliques écrites dans l'éditeur (à ajouter dans anglais.txt).

### Dialogue avec le commerçant (2026-11-09) — codé, pas vu en jeu
- `DialogueCommercant` (IInteractif, sur le PNJ) : [E] → `MenuDialogue` du jeu (rectangle en bas : nom, réplique, réponses
  numérotées) : « Bonjour monsieur ! » / 1. « Oui, je veux tester » → **cabine d'essayage** / 2. « Retour » → « Au revoir ! »
  qui reste 2 s (`dureeAuRevoir`) puis la conversation se ferme seule (`MenuDialogue.FermerDans`, ajouté le 2026-11-09 : avant,
  le rectangle restait et Benjamin croyait le joueur bloqué). Répliques en champs (traduites). Nom = celui de sa fiche.
- **Cabine d'essayage** (`CabineEssayage`, choix de Benjamin : d'abord une cabine, pas encore son vrai corps) : le dialogue se ferme
  (`MenuDialogue.FermerMaintenant`), le personnage du joueur (`prefabPersonnage` du catalogue) apparaît dans la pièce face à la
  porte, caméra 3e personne (`CameraCreateur.Viser`), caméra du joueur éteinte, HUD caché (`InterfaceJeu.Masquer`), joueur bloqué
  comme par un menu ; `MenuCreationPersonnage` en mode `essayage` (onglets Chapeau, Haut, Pantalon, Chaussures, Lunettes ; titre
  « Cabine d'essayage » ; pas de nom, de liste ni de hasard). « Terminer » ou Échap referme tout. La tenue essayée est gardée pour
  la partie (`CabineEssayage.Tenue`, départ : `ficheJoueur` du catalogue ou au hasard). À faire : la porter pour de vrai (corps
  du joueur modulable).
- **Acheter dans la cabine (2026-11-11)** : le joueur essaie sur une COPIE de sa tenue ; chaque vêtement a son prix (`CabineEssayage.Prix` : la fourchette de sa sorte dans ReglagesRanch > Vêtements, lunettes 15-20, chapeaux 40-50, pantalons 60-70, hauts 70-80, chaussures 50-60 en attendant, répartie du premier au dernier modèle du catalogue), affiché en bas de sa vignette (coche verte s'il le possède) ; la caisse (« À payer », « Ton argent »), « Retour » à gauche (part, le non payé retiré) et « Acheter » à droite (plus de « Terminer ») (vert, gris si rien à payer ou pas assez d'argent ; son de la vente, coches). En partant (« Terminer », Échap), ce qui n'est pas payé est retiré (`GarderLaTenue` : il retrouve sa tenue pour ces emplacements ; les couleurs sont gratuites). Possédés et tenue : la GARDE-ROBE (ci-dessous).
- **Disposition de la cabine et de l'armoire (2026-11-11, maquette de Benjamin)** : feuille bordée de 920 px (jusqu'au milieu de l'écran ; le créateur garde 720), vignettes de 156 px (5 par ligne), personnage cadré au centre de la moitié gauche (`CameraCreateur.Viser` décalage 1,5) ; en-tête = flèche de retour ronde
  (brune, en haut à gauche : on sort, le non payé est retiré) + titre centré entre deux filets ; onglets avec icônes (Lunettes, Chapeau,
  Haut, Pantalon, Chaussures ; `IconesBoucher.Lunettes/Chapeau/Haut/Pantalon/Botte`), choisi = brun ; vignettes = cartes claires bordées
  (bordure dorée sur le vêtement porté), étiquette de prix avec son icône en bas, coche verte ronde dans le coin s'il l'a déjà ; couleurs
  sur une ligne, sans cadre ; l'argent du joueur dans une pastille dorée à droite du titre (pièce + montant ; fond rosé et chiffre rouge s'il ne suffit pas, petit tremblement après un refus faute d'argent, le montant descend en comptant après un achat ; plus d'encadré « Ton argent ») ; « Acheter  ·  80 € » (le total dans
  le bouton, plus d'encadré « À payer ») sur toute la largeur en bas (plus de bouton Retour) ; l'armoire : « Terminer » en bas. Le créateur de personnages garde sa disposition. Sons (Benjamin : « toujours les sons ») : chaque bouton (vignettes, pastilles, onglets, flèche, Acheter) a son survol et son clic (`MenuCreationPersonnage.Sonoriser`) ; ouverture `pancartes.prise`, fermeture `pancartes.raccrochage` ; les rangées fixes ont `flexibleHeight` 0 (le bouton Acheter ne prend plus la place vide).
- **Couleurs des chapeaux de cowboy (2026-11-12, Benjamin)** : `CataloguePiecesPnj.couleursCowboy` (sable, marron clair, marron foncé, noir = coloris Blender, + gris fumée, crème, bordeaux) ; la couleur choisie teint le FEUTRE (`ApparencePnj.GarderSesCouleurs` : la plus grande partie du maillage qui n'est pas du métal ; ruban, cuir, métal gardent les leurs) ; pastilles dans la cabine/armoire ; possédés couleur par couleur comme les autres vêtements (`GardeRobe.Teinte`). **Coloris = feutre + ornements** (2026-11-12, Benjamin) : `colorisCowboy` (feutre, ornement) remplace `couleursCowboy` ; les ornements (parties hors feutre et hors métal : ruban, tresse, cuir, cordon, concho) prennent la couleur d'ornement en gardant leur rapport de clarté avec la plus grande d'entre elles ; pastille coupée en diagonale (feutre en haut à droite, ornement en bas à gauche) ; la sauvegarde reste la couleur du feutre (deux coloris n'ont jamais le même feutre).
- **Objet en main caché dans la vue d'habillage (2026-11-12, Benjamin)** : `CabineEssayage.CacherCeQuIlTient` éteint les rendus de l'objet tenu (inventaire `EnMain`, seau/bonbonne `Recipient`) à l'ouverture de la cabine ou de l'armoire, rallumés à la fermeture ; l'objet reste dans la main.
- **Kit UI de la cabine (2026-11-12, dessiné pour Benjamin)** : 61 PNG dans `Assets/Ranch/Resources/Interface/Cabine/` (sources : PNG,
  SVG et planche d'aperçu dans `C:\Documents\Unity\Projects\DontTouchMyRanch\Assets3D\UI\Cabine_UI`), importés en Sprites 9-slice avec les
  bordures du manifeste par `Editor/Outils/ImportKitCabine.cs` (« Ranch > Interface > Réimporter le kit de la cabine »). `KitCabine`
  (Scripts/UI) : `S(nom)`, `Poser(image, nom, finesse)` (pièces à 2× : finesse 2), `Etats(bouton, survol, appuyé, désactivé)` (SpriteSwap),
  noms des pièces en constantes. Branchés sur la cabine et l'armoire (`MenuCreationPersonnage`, drapeau `kit`) : fond 34, flèche = petit
  bouton brun 13, pastille d'argent dorée 28, onglets 01/02/03/04, Acheter 05/06/07 (éclaircis le 2026-11-12 à la demande de Benjamin : vert (122,125,80) → (168,172,118), puis assombri à mi-chemin (≈ 145,149,98) le même jour ; originaux dans `Sauvegardes/Kit-cabine-avant-vert-clair/`) (08 grisé quand impossible), Terminer 09/10/11,
  cartes de vêtements 22/23/24/25 + cadre par-dessus 16 (normal) / 19 (porté, or) / 20 (possédé, vert), étiquettes de prix de Benjamin (PriceBorder → 51_prix_brun_etiquette, PriceBorder2 → 52_prix_creme_etiquette, recadrées puis réduites proprement à 80 px de haut (Lanczos, alpha prémultiplié : à 1 700 px, Unity les réduisait sans lissage, grisâtres et brouillées) ; icône d'étiquette dans le bord gauche 9-slice, qui ne s'étire pas) : 144 × 44 px (prix en 21), crème au repos (refaite le 2026-11-12 depuis la brune, toute remplie : fond crème (247,229,200), liseré beige, icône brune ; Benjamin n'aimait pas le centre plus clair de PriceBorder2 ; anciennes versions dans `Sauvegardes/Kit-cabine-avant-creme*/`), brune (prix clair) sur le vêtement porté (`KitCabine.PoserALaHauteur`, `BordGauche`),
  pastilles de couleur 33/31/32. Sans le kit (images absentes) : les formes dessinées par code d'avant. Le créateur de personnages ne change pas.
- **Garde-robe et armoire (2026-11-11, Benjamin : « l'ancienne tenue ne disparaît pas, il faut que ça sauvegarde ; tout ce qu'il a acheté, récupéré, gagné visible dans une armoire où il s'habille »)** : `GardeRobe` (Scripts/Joueur) : vêtements possédés, chacun DANS UNE COULEUR (« Emplacement/nom/couleur », « origine » pour la couleur d'origine, les lunettes et les chapeaux de cowboy ; Benjamin : « un haut vert, et le même haut d'une autre couleur, mais pas deux fois la même couleur » ; la cabine fait payer chaque couleur, coche verte sur les pastilles déjà à lui et sur la vignette s'il l'a dans au moins une couleur ; l'armoire ne montre que ses couleurs, et en choisissant un vêtement lui met l'une d'elles) et tenue portée (5 emplacements + couleurs ; tête, cheveux, peau = fiche de base `catalogue.ficheJoueur`), écrits TOUT DE SUITE dans `persistentDataPath/garde_robe.json` — dans le jeu (build) seulement : dans l'éditeur, rien sur le disque (essais de Benjamin), sauf `ReglagesRanch.sauverGardeRobeDansEditeur` coché (.bak, .illisible ; rien si `sauvegardeActive` décoché ; la carte principale n'a pas de sauvegarde de partie). Au tout début : il possède ce que porte sa fiche de base. `GardeRobe.Donner(cat, piece)` pour un vêtement gagné/récupéré ; `Porter(fiche)` ; menu « Ranch > Effacer la garde-robe du joueur ». Cabine : achat → `Donner` ; en partant → `Porter` (le non payé retiré). **Armoire** : `ArmoireVetements` (Scripts/Ferme, IInteractif, [E]) → `CabineEssayage.OuvrirArmoire` : la même cabine (personnage devant l'armoire, dos à elle), menu en mode `garderobe` (titre « Garde-robe », seulement ses vêtements, sans prix ni caisse ni Acheter) ; sa tenue en partant. Prefab `Prefabs/Ferme/ArmoireVetements` créé tout seul (meuble provisoire 1,2 × 2 × 0,6 m, devant +Z ; jamais écrasé), à poser dans la maison. Pas encore : le vrai corps du joueur porte sa tenue. Essayer sans argent : « Ranch > Essais > Achats libres ».
- `RoutineCommercant.Parler` : il se tourne vers le joueur (à l'arrêt), sa prochaine occupation attend `pauseConversation` (15 min).
- Visé grâce à une **capsule** (non trigger : le rayon d'`Interaction` ignore les triggers) sur son **modèle** (disparaît avec lui
  la nuit) ; son chemin l'ignore (`ignores` = lui).
- La commande de pose, relancée sur le commerçant déjà posé, le **complète** : fiche « Commercant1 » (choisie par Benjamin),
  dialogue, capsule.

### Créateur de personnages (2026-11-09, demande de Benjamin : créer lui-même les personnages importants) — codé, pas vu en jeu
- **Fiche** `ProfilPnj` (ScriptableObject, **`Assets/Ranch/CreatorPersonnages/<nom>.asset`** depuis le 2026-11-10 (avant : `Ranch/NPC`), constante `ProfilPnj.Dossier` ;
  le fichier prend le nom du personnage à chaque enregistrement, `RenommagePersonnages`) : le `ProfilPnj` de la section 3.1, pour
  l'instant nom + apparence : une pièce par emplacement (tête, haut, pantalon, chaussures, chapeau — pack ou cowboy —, cheveux,
  barbe, lunettes ; vide = aucune), peau (n° d'une teinte du catalogue, ou libre), couleur des cheveux, couleur de chaque vêtement
  (alpha 0 = couleur d'origine), taille, corpulence, carrure, muscle, taille de la tête. `TirerAuHasard` : une base comme un PNJ
  ordinaire. Données fixes (le jeu ne l'écrit jamais).
- **Inspecteur** (`ProfilPnjEditeur`) : listes de pièces, pastilles (peaux, cheveux, couleurs de chaque vêtement), curseurs,
  « Tirer au hasard » ; avertit si chapeau + cheveux (ils traversent).
- **Ouvrir le créateur** : ouvrir la scène `CreateurPersonnages.unity` et Play (le menu « Ouvrir le créateur avec ce personnage »
  est retiré, à la demande de Benjamin) ; aussi « Ranch > PNJ > Nouveau personnage », le bouton « Ouvrir dans le créateur » de
  l'inspecteur d'une fiche et le clic droit sur une fiche (ils refont la scène) (socle, lumière, le personnage, `CameraCreateur` : clic droit
  pour tourner, molette, M pour marcher). En Play, la fiche retouchée → `ApparencePnj` se rhabille aussitôt (`Version` de la fiche) ;
  ce qui est réglé en Play reste (asset).
- **Menu de création « comme dans les Sims »** (`MenuCreationPersonnage`, dans la scène du créateur ; plus tard réutilisé pour
  acheter des vêtements) : personnage à gauche (`CameraCreateur.decalageEcran`, la molette ne zoome pas sur le menu), feuille crème
  à droite (StyleRanch, Merriweather/Source Sans 3) : nom, onglets Tête/Cheveux/Barbe/Lunettes/Chapeau/Haut/Pantalon/Chaussures/
  Corps, grille des vignettes (« Aucun » sauf la tête), pastilles (peaux sur Tête, cheveux sur Cheveux/Barbe, liste du vêtement +
  « origine » dessinée sur les vêtements ; pas pour un chapeau de cowboy), curseurs sur Corps, « Hasard », « Terminer »
  (éditeur seulement : liste de toutes les fiches du dossier Personnages et « Nouveau » ; au Play, la fiche sélectionnée dans le
  projet, sinon la dernière modifiée, sinon une nouvelle : il suffit d'ouvrir la scène `CreateurPersonnages` et Play)
  (enregistre la fiche, le bouton passe au vert). Aucune phrase d'aide ; libellés traduits (anglais.txt, section « Menu de
  création d'un personnage »).
- **Vignettes** (`VignettesPieces`, « Ranch > PNJ > Faire les vignettes des pièces ») : chaque pièce photographiée seule de trois
  quarts face sur fond crème (PreviewRenderUtility, scène ouverte pas touchée), PNG 256² dans `_Sandbox/VieDesPnj/Vignettes`, sprites
  rangés dans le catalogue (`vignettes`, `VignetteDe`).
- **« Pour : » dans le créateur** (2026-11-10, Benjamin : « pourquoi ça ne se fait pas automatiquement quand je fais Terminer ? ») :
  liste des prefabs de `Prefabs/NPC` (+ « Personne ») sous le nom ; le choix va dans `ProfilPnj.porteur`. « Terminer » →
  `HabillagePrefab.Appliquer` : dans le prefab, un PnjModulaire « Apparence » imbriqué avec la fiche, les rendus de l'ancienne
  capsule cachés (collider et rôle gardés) ; s'il y est déjà, seule la fiche change ; une fiche par prefab (l'autre fiche perd son
  porteur) ; copie du prefab la première fois (`Sauvegardes/<prefab>-avant-apparence.prefab`). Ensuite le PNJ lit sa fiche en direct.
  (La fenêtre « Habiller le PNJ sélectionné », faite juste avant, est retirée à sa demande.)
- **Aperçu hors Play** (2026-11-10, « ya rien dans pnjboucher ») : `ApparencePnj` est `[ExecuteAlways]` : un PNJ avec une fiche est
  habillé dans la scène et dans l'éditeur de prefab (pièces et maillages `HideFlags.DontSave`, jamais enregistrés ; pas de
  morphologie hors Play : elle change l'échelle des os, qui serait enregistrée) ; retouche de la fiche = aperçu refait (`Version`).
  Avant, il ne s'habillait qu'en Play (Awake) : la capsule cachée, on ne voyait plus rien. Créer la fiche : créateur en Play → « Nouveau » (le bouton « Ouvrir dans le créateur » de
  l'inspecteur n'existe que hors Play).
- **Utiliser une fiche** : champ « Profil » d'`ApparencePnj` sur n'importe quel PNJ (sinon tirage au hasard). `MorphologiePnj.Imposer`
  pose sa morphologie sans hasard.

### Étape 1 : un commerçant de Beckwood et sa routine fixe — codée le 2026-11-09, pas vue en jeu
Choix de Benjamin : dans **sa carte principale** (CartePrincipale), **un seul** commerçant (GENERAL STORE, Main Street), routine
**fixe** (la personnalité viendra avec les besoins et les traits), il **habite à l'étage** de sa boutique (pas de trajet : la
maison du quartier serait à 2-6 h de jeu à pied, 1 h de jeu = 37 s), **pas de pause de midi** mais il s'occupe dans sa boutique.
- **Commerces ouverts** (`Editor/Migrations/CommercesOuverts.cs`, menu « Ranch > Migrations > Commerces : porte et pièce au
  rez-de-chaussée », aussi dans le générateur `ConstruireModeleCommerce`) : vraie porte 1,40 × 2,50 m (le chemin A* y passe : grille
  0,5 m, corps 0,35 m), pièce vide au rez-de-chaussée (sol, murs, comptoir 1 m de haut à 3,5 m du fond), étages pleins, socle coupé
  à la porte ; repères `PieceRdc/PorteDehors`, `PorteDedans` (tourné vers la porte), `PlaceCommercant` (derrière le comptoir, tourné
  vers la porte). Copie de chaque prefab avant : `Sauvegardes/Commerces-avant-porte/`. La station de lavage n'est pas touchée.
- **`RoutineCommercant`** (`_Sandbox/VieDesPnj/Scripts`) : 6 h 30 il apparaît derrière son comptoir ; 7 h il va à la porte (ouvre),
  revient ; ouvert : au comptoir, toutes les 30-50 min de jeu il va 10-20 min dans un coin de la boutique (côtés, vitrines,
  arrière-boutique, les coins où un corps tient), puis revient ; 19 h il va à la porte (ferme), revient ; 19 h 30 il monte (invisible).
  Heure lue dans `Temps` ; heure qui saute (sommeil, plus de 30 min d'un coup ou retour en arrière) : il se remet à sa place du
  moment. Déplacement par `Chemin` à 1,4 m/s, Animator `Avant` (marche). Champ « Activite » : ce qu'il fait (lecture).
- **Pose** : « Ranch > PNJ > Poser le commerçant du General Store (carte principale) » (`_Sandbox/VieDesPnj/Editor/PoserCommercant.cs`) :
  CartePrincipale ouverte seulement, copie de la scène avant (`Sauvegardes/CartePrincipale-avant-commercant.unity`), racine
  « PNJ de Beckwood », prefab `PnjModulaire` + `RoutineCommercant`, graine fixe 1907 (toujours le même homme) ; Benjamin enregistre.

### Étape 0 : des PNJ différents entre eux (apparence) — pièces, morphologies et couleurs validées en jeu par Benjamin (2026-11-09)
Demande de Benjamin (2026-11-09) : avant les systèmes, juste des PNJ qui ne se ressemblent pas. Tirage **au hasard** pour le
prototype ; plus tard, un style par région de la carte (= un catalogue par région). Hommes seulement (le pack n'a que des hommes).
- **Pièces et formes du corps (Blender)** : dans **`Personnages.blend`** (demande de Benjamin), collection **« PNJ_Pieces »** :
  `Personnages/Scripts/morphologies_pnj.py` (lancé par `exec` dans le fichier ouvert, puis Ctrl+S) refait cette collection seule (les
  54 pièces « PNJ_<pièce> » sur le squelette « PNJ_root », 2 m à côté du joueur ; une tenue d'exemple visible, le reste masqué ; le
  joueur « root » et ses animations ne sont pas touchés, point de sauvegarde `Personnages_point02_avant_pnj.blend`) et ajoute à chaque pièce les formes
  **Mince, Fort, Large, Etroit, Muscle** (formes du visage gardées sur les têtes seulement). Tronc : déformation selon la HAUTEUR du
  sommet autour de l'axe de la colonne (la même pour la peau et la veste : avec les poids d'os, la peau traversait la veste au ventre) ;
  membres et cou : autour de l'axe de chaque os. Mains et pieds inchangés. Déplacement max : Fort 6-8 cm (ventre), Large ~3 cm.
  Export : `Scripts/export_pnj.py` (un FBX par pièce avec le squelette remis à l'origine, nom sans « PNJ_ », dans
  `_Sandbox/VieDesPnj/Pieces`, `use_mesh_modifiers=True` ; `export_unity.py` du joueur n'exporte que les enfants de « root »).
  Pour retoucher une forme : changer ses facteurs dans `FORMES`, relancer les deux scripts, puis le menu.
  **Catalogue** : `Personnages/AssetsPersonnages.blend` (script `catalogue_pieces.py`, refait à chaque lancement) : les 54 pièces
  copiées de « PNJ_Pieces » + les 4 chapeaux de cowboy avec leurs pièces et leurs vrais matériaux (lus dans HatsCowBoy.blend), en mur face à l'avant (vue de face) : une étagère par catégorie (chaussures en bas, têtes en haut),
  nom sous chaque pièce, écart selon la largeur ; sans squelette (poids gardés).
  **Vitrine** (collection « PNJ_Morphologies », refaite par le même script, rien d'exporté) : une rangée de personnages en même
  tenue à partir de x = 4 m, un par morphologie, nom au-dessus : Normal, Mince, Fort, Etroit, Large, Muscle, Petit (0,93 → 1,66 m),
  Grand (1,07 → 1,91 m), Fort + Large, Mince + Muscle (liste `MORPHOS_VITRINE`).
- **Menu** « Ranch > PNJ > Préparer l'essai des apparences » (`_Sandbox/VieDesPnj/Editor/PreparationVieDesPnj.cs`) : copie les pièces
  manquantes du pack, règle leur import (Generic, sans animation, formes importées avec les normales de base, matériau
  `JoueurCouleurs` ; marque `VieDesPnj-import-2`), crée le catalogue et le prefab (une fois, jamais écrasés), refait la scène
  `_Sandbox/VieDesPnj/Scenes/VieDesPnj_Essai.unity`. Rien du jeu n'est modifié (le FBX et le contrôleur du joueur sont seulement lus).
- **Repères de liaison recalculés** : `Joueur.fbx` (mètres) et les pièces du pack (centimètres) n'ont pas la même échelle d'os ;
  `ApparencePnj` recalcule les bindposes de chaque pièce sur le squelette du PNJ au repos (sur une copie du maillage). Sans ça,
  chaque morceau s'écrasait sur son os (premier essai de Benjamin, 2026-11-09).
- **`PnjModulaire`** (prefab) : le squelette de `Joueur.fbx` sans ses habits, Animator `JoueurCorps.controller` (Idle par défaut,
  `Avant` = 1,53 → marche), `ApparencePnj`, `MorphologiePnj`.
- **`CataloguePiecesPnj`** (asset) : têtes 3, hauts 8, pantalons 5, chaussures 4, chapeaux 8, cheveux 5, barbes 15, lunettes 3 ; les
  `_0` du pack (peau nue) sont exclus. Chances : chapeau 0,35, chauve 0,1 (sans chapeau), barbe 0,5, lunettes 0,15. **Un chapeau du
  pack contient déjà des cheveux** : avec chapeau, pas de pièce cheveux. **Chapeaux de cowboy** (2026-11-09, décision de Benjamin) :
  les 4 validés de `HatsCowBoy.blend` (Cowboy, Cuir, Jugulaire, Tresse) exportés par `Personnages/Scripts/export_chapeaux_pnj.py`
  (fichier lu, jamais enregistré) en `Pieces/ChapeauCowboy_<Nom>.fbx`, avec toutes leurs pièces (plaque, boucle, concho, cordon,
  pendentifs) ; couleurs des matériaux cuites dans les sommets (LINÉAIRES : en sRGB elles sortaient trop claires), gardées telles
  quelles en jeu (`GarderSesCouleurs`, pas de recoloriage) ; les **métaux** (une partie du maillage par matériau Blender) sont
  reconnus à leur couleur et prennent un vrai matériau métal URP Lit (`metauxChapeaux` du catalogue, `PnjMetal_*.mat` créés par le
  menu : argent vif #95908A métal 0,65 / rugosité 0,32, argent #BDB8AE 0,45 / 0,42, argent sombre #3F3B37 0,35 / 0,5, or #D2A23C
  0,85 / 0,22 ; lissé Unity = 1 − rugosité) ; liste `chapeauxCowboy`, `partCowboy` 0,5 des PNJ
  à chapeau. Tous les cheveux du pack traversent ces chapeaux (0,3 à 3,4 cm mesurés) : pas de cheveux dessous. Les pendentifs ne se
  balancent pas encore ; la boucle Tripo du chapeau en cuir pèse 9 500 triangles.
- **`ApparencePnj`** : `graine` 0 = au hasard à chaque Play ; tire la tenue, colle chaque pièce sur les os du modèle par leur nom
  (86 os identiques dans toutes les pièces), tire la morphologie avec le même hasard. `Habiller(graine)` refait tout.
- **`MorphologiePnj`** (`LateUpdate`) : **taille** entre `tailleMin` 0,93 et `tailleMax` 1,07 (échelle du modèle ; 1 = 1,79 m ;
  pas une forme, car elle change la longueur des os) ; **corpulence** -1 à 1 → formes Mince / Fort ; **carrure** -1 à 1 → Etroit /
  Large (moyenne de deux tirages : les extrêmes sont rares) ; **muscle** (chance 0,25, 40-100 %, élargit un peu la carrure) ; tête
  0,97-1,03. La même valeur est poussée sur toutes les pièces portées. **Bras écartés** après l'animation selon la corpulence et le
  muscle (`ecartBrasFort` 8°, `ecartBrasMuscle` 5°, autour de l'axe avant, dans le sens qui éloigne la main de la colonne).
  **Test des animations** (2026-11-09, 10 clips sur la rangée, mesure des avant-bras/mains dans le tronc) : seul « Fort » frottait
  (1,6-3 cm en marchant/tournant) → côtés et dos du ventre Fort réduits de moitié dans Blender : 0 à 1,1 cm ; « Take_floor »
  (ramasser) passe encore 8 cm devant le ventre en Blender : c'est l'écart des bras dans Unity qui doit le régler (pas mesuré en jeu). Valeurs tirées modifiables en Play. (L'élargissement des os
  par code du premier essai est retiré, choix de Benjamin : les formes se font dans Blender.)
- **Essai** (`EssaiApparencePnj`, sur la caméra) : 12 PNJ en 2 rangs, celui du fond marche sur place ; Z Q S D, E/A haut/bas,
  Maj, clic droit pour regarder, **R = nouvelles tenues**.
- **Couleurs** (codées 2026-11-09, pas vues en jeu ; choix de Benjamin : large palette de peaux, couleurs selon la pièce) : à
  l'habillage, `ApparencePnj.Colorier` écrit les couleurs dans les SOMMETS de la copie de chaque pièce (matériau `PnjCouleurs`, shader
  `Ranch/CouleurSommets` du cheval, pas modifié). Chaque sommet lit sa couleur d'origine dans `PalettePnj.png` (copie LISIBLE de la
  palette du joueur, faite par le menu) : peau du pack → peau tirée, **une seule teinte par corps** (Benjamin) : sur une tête, tout
  sauf les cheveux et les gris (blanc et pupilles des yeux) prend la peau, lèvres et joues comprises ; cheveux du pack → cheveux
  tirés (cheveux, barbe, sourcils, cheveux sous les chapeaux). Peau et cheveux du pack **mesurés** par le menu dans la palette (la
  couleur la plus fréquente de Head_1 et de Hair_1, `peauDuPack`, `cheveuxDuPack`) : notées à la main, elles ne tombaient pas juste
  (visage foncé, bras pris pour le vêtement) ; peaux = les **7 teintes de Benjamin** (#F8D2BB, #EFBA9A, #D69E7B, #C08B6B, #88593D, #6F4932, #78412C) ;
  la couleur PRINCIPALE d'un vêtement (la plus fréquente hors peau et cheveux) → couleur tirée dans la liste de sa catégorie, les
  détails (bandes, semelles, cols) gardent la leur ; lunettes inchangées. Listes dans le catalogue (`peaux` 7, `couleursCheveux` 9,
  `couleursHauts` 12, `couleursPantalons` 8, `couleursChaussures` 5, `couleursChapeaux` 8), remplies par le menu seulement si vides.
  **Cheveux selon la peau** : à partir de la 5e teinte (`peauFonceeDes` 4), cheveux tirés dans `couleursCheveuxPeauFoncee` (noir
  compté double, bruns foncés, gris, blanc).
  Ce qui a été tiré est écrit dans « Tenue Tiree » d'`ApparencePnj` ; un coloriage abandonné le dit dans la console (une fois).
  Couleurs de la tête du pack (mesurées) : peau #EE9B69, lèvres #F57F5B et bouche #8B322C (→ peau), sourcils #59322B (= cheveux),
  blanc des yeux #F9E5DA et pupilles #37342D (gardés). **Pas d'ombre** projetée par cheveux, barbes et chapeaux (choix de Benjamin :
  leur ombre en blocs tombait sur la joue ; case `ombreCheveuxBarbesChapeaux` du catalogue). Essai : `EssaiApparencePnj` impose les
  teintes de peau dans l'ordre (rang de devant de gauche à droite, puis le fond) pour les comparer. Pas encore : cheveux selon la peau ou l'âge, couleurs par région.
- **Pose de repos** : la pose de départ de `Joueur.fbx` est la 1re image d'Idle (export_unity.py met Idle avant d'exporter), pas
  le repos. Les pièces collées sur elle marchaient accroupies avec des mains déformées. Le menu calcule le vrai repos depuis les
  maillages du joueur (os = maillage × liaison⁻¹) et le range dans le catalogue (`osAuRepos`, `reposDesOs`) ; `ApparencePnj` s'en sert.
- **Animator** en `AlwaysAnimate` : en `CullUpdateTransforms`, le squelette nu (aucun maillage au démarrage) se croyait invisible et
  restait figé en pose A. À revoir pour 30 PNJ (étape 11).
- **Read/Write** obligatoire sur les pièces (marque d'import v4) : sans lui, Unity libère les données des maillages ; les couleurs
  écrites en jeu étaient perdues (maillage à 0 couleur) ou jamais écrites (UV illisibles, coloriage abandonné en silence) : les PNJ
  gardaient les couleurs du pack (relevé du 2026-11-09).
- **Pièges** : vérifier un FBX exporté en filtrant le cube de la scène par défaut de Blender (une vérification a cru les formes
  perdues). Les formes sont faites au repos (pose en A) : en marchant, un ventre « Fort » suit les os de la colonne.

---

## 6. Règles pour Claude Code sur ce système
- Respecter le document de règles du projet.
- **Ne réaliser que l'étape demandée.** Ne pas implémenter à l'avance les étapes suivantes.
- Mais **ne rien coder qui bloque les étapes suivantes** : si un choix risque de compliquer une étape future de cette feuille de route, le signaler.
- Ne pas modifier le code existant du jeu hors du dossier sandbox sans demander d'abord.
- À la fin de chaque étape : résumer ce qui a été fait, comment tester, et les critères de validation.
- En cas de doute sur une intention de design, demander plutôt que supposer.
