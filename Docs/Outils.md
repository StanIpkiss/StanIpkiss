# Outils de travail : aller plus vite entre Benjamin, Unity, Blender et Claude

Relu le 2026-12-29 (« Étape par étape » par mécanique) ; 2026-12-22 (ancien banc et vieux essais supprimés) ; 2026-12-20 (TOUT LANCER : la croissance des bêtes, `SceneEssaiCroissance.cs`, voir `Animaux.md`) ; 2026-12-16 (onglet Commerces de [F8] retiré) ; 2026-12-09 ([F11] et [F8] dessinés seulement fenêtre ouverte (`DessinIMGUI`) ; mesures automatiques au prochain Play ; [F6] ; occlusion) ; 2026-12-08 (Comparer les réglages de rendu ; TOUT LANCER : la forêt des collines ; [F8] réorganisé : Vendre, Partie, Aller, Clans, Autres essais ; les permis ; la carte de debug, où [F8] ne bloque pas la sauvegarde) ; 2026-12-04 (Mesurer les performances) ; 2026-11-29 (fenêtre de debug en jeu [F8]) ; 2026-11-27 (onglet Récent, onglets par sujet) ; 2026-11-17 (copies de sécurité avant écrasement, corrections de l'audit ; sujet `pnj-habitants`). Les outils qui ne sont pas du jeu : régler, signaler,
(2026-12-29 : « Étape par étape » a des petits boutons par mécanique, `Mecanique.boutons` ; en ce moment : le ranch qui grandit, `RanchQuiGrandit.md`, et le ranch dans la forêt.)
vérifier, exporter plus vite. Scripts dans `Assets/Ranch/Editor/Outils/`, `Tools/` et `Scripts/Systeme/Signalement.cs`.

## Copie de sécurité avant écrasement (`Editor/SauvegardeAvant.cs`, 2026-11-17)

Règle « copie avant écrasement » : tout outil qui écrase une scène, un prefab ou une sauvegarde de Benjamin appelle d'abord
`SauvegardeAvant.Faire("<sujet>", chemins…)` : copie datée (avec les .meta) dans **`Sauvegardes/Avant-<sujet>_<date>/`**, jamais écrasée ;
les **5 dernières** copies de chaque sujet sont gardées. Rend le dossier (cité dans la console), ou null : l'outil s'arrête alors sans rien
toucher. Récupérer : recopier le fichier à sa place (le .meta d'origine reste). Sujets (2026-11-17) : `tutoriel`, `nature-carte`,
`nouvelle-partie`, `agence-fox`, `lod-pelage-cheval`, `pickup-reparer`, `pickup-collisions`, `scenes-generees`, `pnj-habitants`
(« Commerçant et promeneur : en faire des habitants », `Pnj.md`).
- **Refaire la carte du tutoriel** : copie de `Tutoriel.unity` avant de l'écraser ; une erreur pendant la construction remet la copie et
  rouvre l'ancien tutoriel (console : « REMIS depuis la copie »).
- **Poser la nouvelle nature** (`Carte/NatureCarte.cs`) : demande d'abord (aussi quand Claude la lance par `Logs/Vitrine/nature.txt`) ;
  refuse si la carte principale est ouverte avec des changements pas enregistrés ; copie de la carte ; carte ouverte : modifiée mais **pas
  enregistrée** (Ctrl+S pour garder) ; carte fermée : ouverte à côté, enregistrée, toujours refermée (même en cas d'erreur).
- **Nouvelle partie** : demande d'abord ; la sauvegarde automatique (et .bak, .tmp) est **déplacée** dans
  `Sauvegardes/Avant-nouvelle-partie_<date>/`, plus détruite (la recopier dans son dossier pour reprendre la partie).
- **Intérieur de l'agence des Fox** : un ancien prefab `InterieurAgenceFox` (sans « Vitre gauche ») n'est plus supprimé : refus avec un
  message, rien n'est fait. Copie datée d'`AgenceFox.prefab` avant de le creuser.
- **Pelage non brossé (LOD)** (`Migrations/LodPelageCheval.cs`) : copie de `ChevalModele.prefab` ; des seuils de LOD déjà réglés autrement
  ne sont plus écrasés d'office (dialogue « Garder mes seuils » ; en batch, gardés).
- **Pick-up 4x4** (`Outils/CreationPickUp4x4.cs`) : « Réparer » et « Collisions par morceaux » font une copie datée du prefab (avant : une
  seule copie, écrasée à chaque passage, ou aucune).
- **Vitrine des améliorations** (2026-11-25, Benjamin : « toutes les étapes d'amélioration possibles, pour voir visuellement » ; pas vue en jeu) : « TOUT
  LANCER : la vitrine des améliorations » (`VitrineAmeliorations.cs`, `Essais/Ameliorations.unity`) : chaque famille en rang, une pancarte par étape (prix,
  contenance, lus à la construction : « Refaire » les met à jour), John s'y promène. Une nouvelle étape : une ligne dans `FamillesVitrine`.
- **Forêt des collines** (2026-12-08) : « TOUT LANCER : la forêt des collines » et « Refaire la scène… » (`SceneEssaiForetCollines.cs`,
  `Essais/ForetCollines.unity`) : un carré copié des collines de la carte, pour comparer les remplaçants des sapins hors zone
  (`Docs/Exterieur.md` « Forêt des collines »).
- **Forêt des collines : poser / remettre** (2026-12-08, `Editor/Carte/ForetCollinesCarte.cs`) : sur la carte principale, retire les sapins des
  collines du terrain, en plante beaucoup plus, les dessine en série dans toutes les scènes du terrain ; copie avant, « remettre » défait tout.
- **Arbres de la zone : dessiner en série / remettre dans le terrain** (2026-12-08, `Editor/Carte/ArbresZoneEnSerie.cs`) : les arbres qui
  restent dans le terrain (zone de jeu) dessinés en série ; « remettre » les rend au terrain pour les retoucher (`Docs/Exterieur.md`).
- **Comparer les réglages de rendu**, 3e série (2026-12-08) : sans arbres du terrain, sans arbres en série, sans aucun arbre, sans herbe,
  sans ombres.
- **Vitrines** (extérieur, maisons) : refus si la vitrine est ouverte avec des changements pas enregistrés ; la scène construite à côté est
  toujours refermée, même en cas d'erreur.
- `ModifierScenesGenerees` (`OutilsScenes.cs`) copie toutes les scènes générées avant d'en enregistrer une. Plus appelée dans le projet,
  gardée pour les migrations rangées qui l'appellent. L'ancienne commande `AjouterPoulaillersEnVente` (sans appelant ni outil) est retirée
  (`AjoutPoulaillersEnVente.cs` garde `LierModelesPoulailler`, utilisé par le niveau 1).

## La fenêtre « Ranch > Outils et debug » (2026-11-16)

Benjamin : « tous les debug du jeu, réorganise-les dans une fenêtre : ça libère le menu Ranch, je peux debug plus facilement, je sais
trouver tous mes boutons ». Le menu Ranch ne contient plus que cette fenêtre (`FenetreOutilsRanch`).
- **Les ~120 outils** (avant : `[MenuItem("Ranch/…")]` dans 84 fichiers) sont marqués **`[OutilRanch("Ranch/…")]`** (`OutilRanch.cs`,
  hors espace de noms ; mêmes chemins, mêmes méthodes ; `validation` : grisé si impossible ; `Coche = nameof(…)` : une case à cocher
  qui montre son état : Play rapide, Interface dans la vue Scene, Laisser Claude lancer les essais, Essai PNJ en voiture à chaque Play).
  Trouvés tout seuls (`TypeCache`).
- **Les onglets** (2026-11-16, Benjamin : « la fenêtre de debug est incompréhensible, il y a trop de boutons » ; choix : onglets + peu de
  boutons) : **Tester** (les essais qui servent : le commerçant ferme et rentre dormir (2026-11-17), PNJ en voiture, 8 automobilistes,
  carrefour, témoins, choix des actions, achats libres, deux bêtes à vendre ; gros boutons ▶ ; dessous « En cours » : une ligne par PNJ conducteur, Voir, Suivre, « Revenir à la vue de
  John »), **Voir** (5 ; seulement des outils qui regardent : le « Gizmo au centre » qui modifie la scène en est sorti le 2026-11-17 ; l'éditeur de
  dialogues y est entré en tête le 2026-11-23, à la demande de Benjamin),
  **Préparer** (6), **Tout le reste** (les 120, rangés, avec la recherche). Ce que montre un onglet :
  `ContenuOnglets` (chemins ; une ligne « # Sujet » = un titre) ; chaque onglet a sa phrase (`PhraseOnglets`).
- **Le ménage du 2026-11-27** (Benjamin : « fais le ménage, je ne me retrouve plus ; fais une section Récent où tu ajoutes le bouton le
  plus récent ») : un onglet **Récent** en premier (`Nouveautes` : date, outil, ce qui est nouveau ; le plus récent en haut, en vert, plus
  gros ; puis « Tes derniers lancés »). **Règle pour Claude : chaque nouvel outil (ou un outil qui change) s'ajoute en PREMIÈRE ligne de
  `Nouveautes`** ; 8 lignes au plus. Tester, Voir et Préparer sont découpés par sujet (titres « # … ») ; rien n'est supprimé.
- **Tout le reste** : recherche (nom clair, explication, groupe, ancien chemin, commentaire du code), puis **10 catégories par usage** (2026-11-16, Benjamin : « c'est encore illisible, catégorise tout ») : 1. Tester en
  jeu, 2. Voir un problème (ouvertes d'office), 3. PNJ, 4. Circulation, 5. Carte principale, 6. Construire les autres scènes, 7. Créer
  des objets, 8. Importer des assets, 9. Vérifier et réglages de travail, 10. Migrations ; chacune avec sa phrase, des groupes dedans,
  et pour chaque outil **un nom clair et une phrase** écrits à la main dans `Rangement` (`FenetreOutilsRanch.cs`). L'info-bulle d'un
  bouton : son ancien chemin (« Ranch > … », celui des fiches) et le commentaire du code. Un outil absent de `Rangement` : catégorie
  « À ranger ». « (caché) » : doublons (les anciens menus de la fenêtre de debug PNJ). « Relire » recharge la liste.
- **Un nouvel outil** : `[OutilRanch(...)]` + un commentaire au-dessus ; jamais un `[MenuItem("Ranch/…")]`. Les menus « Assets/… »
  (clic droit sur un fichier) restent des menus.
- La fenêtre de debug des PNJ (« Debug PNJ et circulation », `Pnj.md`) s'ouvre depuis elle.

## Garder les réglages du jeu : RETIRÉ

Retiré à la demande de Benjamin (« je ne sais pas à quoi ça sert ») : la fenêtre qui proposait, en quittant le Play, d'écrire dans les prefabs
ce qu'il avait changé en jeu. Script gardé hors du projet : `Sauvegardes/Outils-retires/GarderReglages.cs`. **Ne pas le remettre sans lui
demander.** Conséquence : les réglages trouvés en Play (ex. poignées de l'atelier de prise en main) se notent et se reportent hors du jeu.

## La fenêtre de debug en jeu [F8] (`Scripts/Systeme/DebugJeu.cs`, éditeur et builds de développement ; 2026-11-29)

Benjamin : « une fenêtre de debug en jeu où je peux tout faire moi-même : me téléporter, tester les missions… ; ça ne doit pas compter
dans la sauvegarde, c'est juste pour débuguer ». Posée toute seule dans chaque scène. [F8] l'ouvre et la ferme (souris libre ; John ne
marche plus et n'interagit plus tant qu'elle est ouverte). Une fenêtre qu'on déplace.
**Réorganisée le 2026-12-08** (Benjamin : « beaucoup trop de boutons, c'est vraiment pas lisible, réorganise tout » ; « enlève rien ») :
11 onglets devenus 5, **Vendre · Partie · Aller · Clans · Autres essais** ; dans un onglet, des **sections repliables** (▾ / ▸ : ce qui
sert souvent ouvert, le détail fermé ; `Section`) ; lignes vertes / rouges (`DebugJeu.Ligne`). Le jeu final a une version vide de
`DebugJeu` (`#else`) : les scripts qui l'appellent compilent.
- **Vendre** : renommée (−10 / +10, plafond ignoré) et argent ; **Étapes de la progression** (`EssaiProgression.DessinerEtapes`) ;
  **Permis** (`BureauDuComte.DessinerPermis` : chaque permis des réglages, ce qu'il débloque — les clients qui le demandent —,
  « Acheter (prix) » payé comme au guichet mais sans la renommée exigée, « Retirer » ; renommée trop basse : « Renommée → N ») ;
  **Missions** (`CommandesOeufs/CommandesBetes.DessinerMissions` : faire venir une offre 1★/2★/3★ (œufs : au hasard, gardée par les
  Hill), chaque offre et commande avec Accepter / Heure passée / Me donner les bêtes ; remplir mes paniers ; bêtes fermées : « Comme si
  j'achetais un pâturage ») ; replié : **Qui t'achète, et pourquoi pas encore** (`EssaiProgression.DessinerOuvertures`, plafond) et
  **Détail des clients** (`DessinerClients` : lieux, distances, enclos, « Offre de lui »).
- **Autres essais** (second rang d'onglets) : Dette et contrats (l'ancien « Missions », ci-dessous), Arme. **Viande et Boucle
  retirés du menu** (même jour, Benjamin : « supprime l'onglet viande et boucle » ; `BoucleClans` reste dans le jeu).
- **L'apparence** (même jour, « c'est la même chose, améliore le design ») : `Systeme/StyleDebug.cs`, une copie du skin d'Unity aux
  couleurs et polices du jeu (`StyleRanch` ; Source Sans 3, titre en Merriweather) : fond brun sombre, en-tête « Debug » + badge rouge
  « SAUVEGARDE BLOQUÉE » + « × » (fermer ; on tire la fenêtre par l'en-tête), onglets plats (ouvert en or), chaque section = un
  bandeau (« − » / « + ») et une carte ; `DebugJeu.Note` (texte pâle), `SousTitre`, `Ligne` (vert / rouge). Les onglets dessinés par
  d'autres scripts prennent le même style.
- **Aller** : John (position) ; « Au point visé » (là où regarde la caméra) ; une recherche ; l'**agence des Fox (la secrétaire)**
  (`ContratFox.LieuDuBureau` ; pas la boutique FOX REALTY de Main Street) ; les lieux nommés (HILL NATIONAL BANK, REED FEED & SUPPLY, GENERAL STORE, STOCKMAN DINER, s'ils sont dans la scène), les maisons du quartier (sur leur trottoir),
  les **terrains à vendre** de l'agence des Fox (2026-12-02 : devant leur pancarte, avec leur taille ; achetés : devant la porte de leur maison),
  les personnages qui parlent (nom de leur fiche), les véhicules (côté conducteur). Refusé au volant ou à cheval.
- **Dette et contrats** (Autres essais) : la dette (payer l'échéance, tout rembourser : l'argent est donné avant) ; le contrat des Fox (état, services, rachat,
  services donnés) ; pour chaque mission : « Une de faite » (pour « faire payer » : un vrai habitant paie, l'argent est porté,
  `ContratFox.EssaiFairePayerUn`) et ses maisons (y aller) ; l'étape finale « Voir la secrétaire pour les missions » (son état :
  affichée, pas d'argent porté, ou combien de services restent) ; l'argent des habitants (le remettre au patron, aller à la secrétaire).
- **Véhicules** (section repliée de Partie ; 2026-12-02, Benjamin : « je dois pouvoir spawn n'importe quel véhicule ») : un bouton par prefab de
  `Prefabs/Vehicules` (véhicules et remorque ; éditeur seulement) : posé devant John, dans son sens, sur le VRAI sol (relief ou route,
  jamais un toit : `TerrainJeu.SolOuRoute`), à la première place libre (8, 12, 16, 5 m ; au milieu, puis 5 m à droite, à gauche).
- **Partie** : +100 / +1 000 / +10 000 / +100 000 $ ; l'heure (curseur, « Régler ») ; jour suivant (comme une nuit au lit) ; replié :
  Véhicules, et **les terrains de l'agence des Fox** (2026-12-02) : « Débloquer » (acheté sans payer, sa maison livrée comme à l'agence)
  et « Y aller ».
- **Pas dans la sauvegarde** : dès qu'une action change la partie (`DebugJeu.Utilise`), la sauvegarde ([F5] et le menu [F10]) est
  **refusée jusqu'à la fin du Play** (`Sauvegarde.Ecrire` : message « Sauvegarde bloquée : debug utilisé », l'ancienne reste) ; la
  fenêtre l'écrit en rouge. Chaque action est notée dans la console (« debug [F8] : … »).
  **Sauf sur la CARTE DE DEBUG** (2026-12-08, `DebugJeu.BloqueLaSauvegarde`) : là, [F5] sauve tout ce qui a été fait en debug ; la
  fenêtre écrit en vert « CARTE DE DEBUG : [F5] SAUVE TOUT ».

## La carte de debug (`Editor/Outils/CarteDebug.cs`, 2026-12-08)

Benjamin : « un copier-coller de la carte principale ; dans l'autre carte, des parties de debug où je peux sauvegarder ce que j'ai fait
en debug ; tester le nombre de terrains, acheter des terrains, y poser des choses, voir comment ça fonctionne concrètement ».
- `Scenes/Essais/CarteDebug.unity` : une copie de `CartePrincipale.unity` (jamais touchée). « TOUT LANCER : la carte de debug » la fait
  au 1er clic, l'ouvre et lance le Play ; « Refaire la carte de debug » la remplace par une nouvelle copie (après un changement de la
  carte principale ; l'ancienne copiée dans `Sauvegardes/Avant-carte-debug_<date>/`).
- En jeu, elle compte comme la carte principale : `ScenesRanch.EstCartePrincipale` (menu des parties, suivi du playtest) et
  `ReglagesRanch.SceneAvecDette` (dette, clans, commandes, permis, bureau du comté, pick-up de John) acceptent son nom.
- Ses sauvegardes sont à elle (un fichier par scène : `sauvegarde_CarteDebug.json`, ses parties dans `Parties/CarteDebug`) : la vraie
  partie n'est jamais touchée. Une partie neuve commence comme une vraie (l'argent de départ normal, choix de Benjamin).
- (À ne pas confondre avec `CartePrincipaleBoucle`, l'ancienne copie de la boucle des clans du 2026-12-03, avec la mairie et le shérif.)

## Compteur FPS [F7] (`Scripts/Systeme/CompteurFps.cs`, éditeur et builds de développement ; 2026-12-09)

- Benjamin : « mets-moi un compteur de FPS, pour que je puisse voir ». En haut à gauche : « 58 FPS · 17,2 ms · max 95 ms » (la pire
  image de la dernière seconde : une saccade s'y voit). Vert ≥ 50, orange ≥ 30, rouge en dessous. [F7] le cache / le remontre (gardé).
  Pendant « Mesurer les saccades », il ajoute où elle en est (« mesure dans 5 s », « mesure 12 / 60 s », puis « mesure finie » 5 s :
  `CompteurFps.Note`, posée par `MesureSaccades`) ; la mesure est en 1re ligne de l'onglet Récent.
- **[F6] : téléphone coupé** (2026-12-09, Benjamin : « tu peux désactiver le téléphone pour tester ? ») : `TelephoneJoueur.CouperPourEssai`
  arrête tout le téléphone (en main, écran, notifications ; les messages restent) **et tout ce qui l'alimente** (« tout rapport avec le
  téléphone ») : commandes d'œufs, de bêtes, de chevaux et bureau du comté à l'arrêt (leur état gardé tel quel) ; les messages des clans,
  de la dette et des boutiques arrivent sans bip. Le compteur affiche « téléphone et missions coupés ». [F6] remet tout. Pas gardé d'un Play à l'autre.
- La fenêtre « Outils et debug », onglet Tester, ne se redessine plus en Play qu'une fois par seconde et seulement avec un PNJ
  conducteur en route (avant : 10 fois par seconde, en entier : piste des saccades « éditeur », `Docs/Performances.md`).

## Signaler [F11] (`Scripts/Systeme/Signalement.cs`, éditeur et builds de développement)

- **F11** fige le jeu (`JoueurFigePourMenu`), prend une image (960 px, JPG) **avant** la fenêtre, relève l'état et demande une phrase
  (Entrée : enregistrer ; Échap : annuler). Posé seul à chaque partie (`RuntimeInitializeOnLoadMethod`).
- Écrit `Logs/Retours/<date_heure>/retour.txt` et `vue.jpg` (build de développement : `persistentDataPath/Retours`).
- `retour.txt` : phrase, scène, temps, images/s ; joueur (position, cap, vitesse, caméra, drapeaux bloqués) ; mains (objet, inventaire,
  brouette, bête menée, monture) ; visé (30 m) ; cheval monté ou le plus proche (15 m) ; réglages JSON des scripts `Ranch` de l'objet en main,
  du visé et du cheval ; 40 dernières lignes de la console.
- **Pour Claude** : quand Benjamin dit qu'il a signalé, lire le dernier dossier de `Logs/Retours/`. Ces dossiers sont à lui :
  `nettoyer-captures.ps1` n'y touche pas (il nettoie `Logs` sauf `Retours`, `Vitrine` et `Verification`, `Captures\` et le dossier temporaire
  de Claude sauf `images` ; 2026-11-17).
- **Mesurer les performances** (`Editor/Outils/MesurePerformances.cs`, 2026-12-04, onglet Voir) : en Play (ou il lance le Play et attend
  8 s), enregistre 8 s du Profiler (sans profondeur) et écrit `Logs/Tests/performances.txt` : temps d'image (moyenne, 95 %, pire), grandes
  parties (PlayerLoop / EditorLoop), chaque script avec ses appels et sa mémoire par image, temps propres, GC, les 3 pires images, le rendu
  (batches, SetPass, triangles, ombres) et ce qui est actif dans la scène par distance à la caméra. Pour Claude : lire ce journal avant
  toute optimisation.
- **Mesurer les saccades** (`Editor/Outils/MesureSaccades.cs`, 2026-12-08, onglet Voir) : en Play (ou il lance le Play et attend 8 s),
  lit le Profiler au fil de l'eau pendant 60 s ; chaque image de plus de 40 ms est détaillée (temps propres + chaîne des appelants,
  ex. « Physics.OverlapCapsule ← Chemin.Trouver ← CerveauPnj.Update ») ; les à-coups dus surtout à l'éditeur sont notés à part.
  Écrit `Logs/Tests/saccades.txt` (statistiques, coupables qui reviennent, 25 pires images).
  2026-12-09 (Benjamin : « je vais pas faire des tests à chaque fois ») : **l'éditeur est mesuré aussi** (`profileEditor`, son travail
  marqué [éditeur] au lieu d'un « EditorLoop » muet) ; **une image ordinaire sur 10 est détaillée** (« ce que coûte une image
  ordinaire » : jeu et éditeur, ms par image) ; **lancement seul** : si `Logs/Tests/mesurer_au_prochain_play.txt` existe (posé par
  Claude), la mesure part au Play suivant et le fichier est effacé. Benjamin n'a rien à cliquer.
- **Comparer les réglages de rendu** (`Editor/Outils/ComparaisonRendu.cs`, 2026-12-08, onglet Voir) : en Play (ou il lance le Play, 8 s de
  chauffe), joueur bloqué au même endroit, essaie un à un (1,2 s pour se poser, 3 s mesurées) : référence, ombres 250 m / 150 m (1re tranche
  gardée à 60 m), ombres douces moyennes, sans ombres, SSAO demi-résolution / coupé, sans SMAA, arbres du terrain à 400 m / coupés, sans herbe,
  vue à 1000 m, référence encore. Écrit `Logs/Tests/comparaison_rendu.txt` : médianes image, CPU jeu, CPU rendu, carte graphique
  (`FrameTimingManager`), batches, triangles, ce qui limite (CPU ou GPU), arbres du terrain par terrain et par distance. Le pipeline URP et le
  SSAO sont copiés (`EditorJsonUtility`) et remis après chaque réglage ; copie aussi dans `SessionState`, remise au rechargement si coupé en route.
  **2e série** (même jour, la liste de la 1re est en commentaire dans `Preparer`) : sans les arbres des collines (le terrain montre une
  copie `Instantiate` de ses données sans les arbres à plus de 20 m hors zone, l'asset n'est jamais touché), sans arbres, ombres 150 m en 4
  ou 2 tranches, 200 m en 3, collines sans arbres + ombres 150 m, sans ombres. Le journal compte les arbres dans la zone / dans les collines
  (`ConstructeurScene.DistanceHorsZoneJouable`, `Editor/Carte/ZoneJouable.cs`). L'essai d'avant est gardé : `comparaison_rendu_precedente.txt`.
- **Les hooks qui posent une chose tout seuls après la compilation** (choix « véhicule perdu » du vendeur Beckwood, matériel agricole sans
  véhicules, prefab du sellier, clips du joueur) ne s'appliquent qu'**une fois** depuis le 2026-11-17 : drapeau EditorPrefs `Ranch.<…>.Fait`.
  Pour en rejouer un, effacer sa clé.

## Vérifier le projet (`Editor/Outils/VerificateurProjet.cs`)

« Ranch > Outils > Vérifier le projet (prefabs, scènes, enums) » (prefabs de `Prefabs/`, ScriptableObjects, scènes de `Assets/Ranch` ouvertes
en lecture puis refermées sans rien enregistrer) ; « Vérifier la scène ouverte » (rapide). Ne modifie rien. Rapport : la fenêtre et
`Logs/Verification/rapport.txt`. Cherche :
- script manquant ; lien cassé ;
- **surcharge de prefab orpheline** (réglage d'instance qui vise un objet disparu du prefab, ignoré en silence par Unity : la famille du seau
  sur la tête) ;
- lien `[Obligatoire]` vide (`Scripts/Commun/Obligatoire.cs`) ; plus d'un `Joueur` dans une scène ;
- **enum renuméroté** : `Editor/Outils/EnumsReference.txt` garde le numéro de chaque valeur ; un numéro changé est une erreur jusqu'à
  « Accepter les enums actuels (après un changement voulu) » ;
- **équipements du cheval** (`Prefabs/Chevaux/Equipements`) : maillages animés (SkinnedMeshRenderer avec os ; l'erreur dit si le FBX est en
  Rig « None ») et lisibles (Read/Write) ; la peau « Corps » d'un cheval doit être lisible (mini-jeux du mousqueton).

Pas encore : savoir quelles migrations sont passées dans quelle scène. Trouvés et non corrigés (à voir avec Benjamin) : lien cassé
`Mangeoire.RemplissageMangeoire.sonArrachement` dans `BacASable` (vérifier s'il existe encore).

## Atelier de prise en main (`Editor/Outils/AtelierPriseEnMain.cs`)

Inspecteur de `PriseEnMain` (voir `Objets.md`) : poignées dans la vue Scene, **vert** poignet droit, **jaune** direction des doigts, **cyan**
poignet gauche (deux mains). Le mieux : en jeu, l'objet en main, vue Scene à côté, sélectionner l'objet tenu : la main suit la poignée en
direct (IK de `CorpsJoueur`), écart poignet–prise affiché en cm. Noter les valeurs et les reporter hors du jeu.

## Pièces du cheval : Blender → Unity

- **Blender** : `Tools/Blender/export_pieces_cheval.py`, sur une COPIE du .blend :
  `blender -b QuarterHorse1_pretexport.blend --python Tools/Blender/export_pieces_cheval.py [-- Piece_A Piece_B]`. Chaque variante est un objet
  `Piece_<Type>_<Nom>` pondéré sur `Cheval_RigPack` ; un FBX par pièce (maillage + squelette, pose de repos, sans animation) dans
  `Assets/Ranch/Modeles/Cheval/Pieces/<Type>_<Nom>.fbx`. Affiche triangles et défauts (pas d'Armature, pas de couche `Col`, groupe sans os).
- **Unity** : `Editor/Outils/ImportPiecesCheval.cs` (AssetPostprocessor de `Pieces/`, premier import seulement) : pas d'animation ni d'avatar,
  matériaux `ChevalPelage` ou `ChevalCrins` (« crin », « criniere », « queue » dans le nom) ; contrôle des os, couleurs de sommets et
  pondération. « Ranch > Outils > Contrôler les pièces du cheval » relance le contrôle.
- **Rien n'est branché dans le jeu** (assemblage, menu, prix : à décider avec Benjamin). L'export se fait seulement quand il le décide.

## Bruitages par ElevenLabs (`Tools/Son/elevenlabs.py`, 2026-12-20)

Benjamin demande un bruit, Claude le décrit en anglais (matière, geste, distance, « dry, no music, no reverb »), Benjamin écoute et choisit.

1. `python -I Tools/Son/elevenlabs.py solde` : abonnement et crédits restants.
2. `… creer Corde_Tension "<description>" --duree 1.5 --essais 3` (`--boucle` pour un son continu, `--fidelite` 0 à 1) : essais en wav mono dans
   `Logs/Sons/<nom>/`, avec `ecouter.html` et `essais.json` (descriptions, réglages). Environ 40 crédits par seconde de son.
3. Benjamin donne un numéro : `… garder Corde_Tension 2 Objets/Lasso` le copie sous `Assets/Ranch/Sons/` (n'écrase jamais).
4. Alors seulement, le brancher dans le jeu : **un son à la fois**. Un bruit fort se déclare aussi (`Peur.md`).

- Clé : variable d'environnement Windows `ELEVENLABS_API_KEY`, jamais dans le projet ni dans la conversation.
- L'offre gratuite ne donne pas la licence commerciale : un son gardé pour le jeu vendu se crée avec un abonnement payant.
- **Geste précis (corde, cuir, tissu) : chercher d'abord un VRAI enregistrement CC0** (Freesound, LaSonothèque). Corde du lasso, 2026-12-20 : une trentaine d'essais
  ElevenLabs refusés, un enregistrement Freesound accepté du premier coup. Le découper : `Tools/Son/decouper.py`.
- ElevenLabs : `--format wav_48000`, modèle `v3`. Ne pas ralentir, filtrer ni changer la hauteur ensuite (« trop étouffé », « tu as juste changé la tonalité »).
  La recette exacte de chaque essai est dans son `essais.json`.
- Un son qui revient souvent = plusieurs variations de la même description, mélangées, jamais deux fois la même de suite.
- Écouter : ouvrir `ecouter.html` dans Chrome à sa place (un lien dans VS Code montre le code). Volume : même crête pour tous les essais.

## Fiches à relire (`Tools/Docs/fiches-a-relire.ps1`)

Pour chaque fiche de `INDEX.md`, compare sa date « Relu le » à la dernière modification des scripts de ses dossiers et liste celles en retard.

## Ranger les migrations jouées (`Editor/Outils/RangementMigrations.cs`)

« Ranch > Outils > Ranger les migrations jouées » : liste chaque fichier de `Editor/Migrations` avec ses menus ; cocher celles jouées partout,
« Ranger » les sort du projet (fichier + .meta dans `Sauvegardes/Migrations-rangees/`, plus compilées, plus dans le menu, rien de détruit) ;
« Remettre » les ramène. Demandé par Benjamin : le menu Migrations était trop long.
- (2026-11-17) Les menus affichés sont lus dans les `[OutilRanch("Ranch/…")]` (avant : `MenuItem`, la liste restait vide). Une version du
  même nom déjà rangée n'est plus supprimée : la nouvelle est rangée sous `Nom~<date>.cs` ; « Remettre » et le filet de compilation la
  ramènent sous son vrai nom.
- Une migration dont un nom sert ailleurs est grisée, mais **ce repérage par le texte n'est pas sûr** (un premier rangement a cassé la
  compilation). `GardeCompilation` laisse Unity recompiler après un rangement : en cas d'erreur, les migrations rangées qui déclarent un nom cité
  par une erreur reviennent seules (toutes si aucun nom n'est reconnu).
- **Rangement du 2026-11-12, fait à la main** : 37 fichiers rangés (liste et ce qui reste : `Generateurs.md`, section « Migrations »). Le code
  dont les générateurs dépendent a d'abord été sorti de `Migrations/` vers `Editor/Carte/`, `Editor/Tutoriel/`, `Editor/Pnj/`, `Editor/Outils/`
  (c'est ce qui rendait le rangement dangereux) ; le menu « Mettre à jour les prefabs et les scènes » est supprimé, « Mettre à jour la carte
  ouverte » reste. `Sauvegardes/Migrations-rangees/` contient aussi les rangements plus anciens.

## Play rapide (`Editor/Outils/PlayRapide.cs`, accord de Benjamin)

« Ranch > Outils > Play rapide (sans rechargement des scripts) » (coché : actif) : Play **sans recharger les scripts** (Disable Domain Reload ;
la scène est toujours rechargée).
- `PlayRapide` relève la valeur de départ de chaque champ `static` des types `Ranch` après le chargement des scripts et la remet à chaque
  entrée en Play et retour à l'éditeur ; collections en lecture seule vidées. **Exception** : ce qui vise un asset du projet est gardé
  (`ReglagesRanch.Charges`, sinon « pas de ReglagesRanch chargé, l'argent de départ est à 0 »).
- Les abonnements faits au début du Play (`Signalement`, `PoseAutomatique`…) se désabonnent avant de se réabonner.
- **Nouveau script** : une valeur `static` qui doit survivre à un Play vient d'un asset, d'un fichier ou d'`EditorPrefs`. Comportement bizarre
  au 2e Play : couper le menu pour voir si c'est lui.

## Herbe peinte sauvegardée toute seule (`Editor/Outils/SauvegardeHerbePeinte.cs`)

Benjamin a perdu de l'herbe peinte une fois (cause non retrouvée). Hors Play, quand le terrain « Relief » change et que le pinceau est posé
depuis 4 s : `Relief.asset` est enregistré et toute l'herbe est copiée dans `Sauvegardes/Herbe-peinte/herbe_<date>.bin.gz` (8 dernières
gardées ; première copie à l'ouverture de la carte s'il n'y en a aucune). « Ranch > Carte > Sauvegarder l'herbe maintenant » ; « Ranch > Carte >
Remettre l'herbe peinte (choisir une copie)… » (copie `avant-remise_…` d'abord, Ctrl+Z). Une copie qui ne correspond plus au terrain est refusée.

## Gomme à arbres (`Editor/Outils/GommeArbres.cs`)

Les sapins sont des arbres du terrain (`Carte/SapinsEnArbresTerrain.cs`) : ni sélectionnables, et la gomme du terrain ne marchait pas chez
Benjamin. **Ranch > Carte > Gomme à arbres** : petite fenêtre (taille du cercle, compteur, « Terminer ») ; cercle rouge dans la vue Scene ;
clic ou glisser retire arbres du terrain (tous les terrains), leurs capsules (« Arbres du terrain (collisions) ») et sapins restés en objets.
Ctrl+Z par coup ; copie des terrains touchés dans `Sauvegardes/GommeArbres_<date>/` ; feuilles mortes recalculées en fermant
(`CarteFeuillesAutomne`). Alt + clic tourne la vue.
- **Ne prenait pas les arbres du désert** (cause inconnue) → **Ranch > Carte > Retirer tous les arbres du désert**
  (`Editor/Carte/ArbresHorsDuDesert.cs`) : dans le désert des Reed, retire arbres du terrain, détails en sapin, objets à matériau `Ranch/Sapin`
  ou nommés Sapin (jamais un décor entier), capsules ; copie dans `Sauvegardes/ArbresDesert_<date>/`, Ctrl+Z ; la console compte chaque sorte.

## Gizmo au centre (`Editor/Outils/CentrerGizmo.cs`)

**Ranch > Carte > Gizmo au centre (sélection, sinon la casse auto)** : le pivot de l'objet sélectionné va au centre de ce qu'il dessine, posé
sur le sol ; les enfants ne bougent pas à l'écran ; Ctrl+Z. Pour les groupes du générateur dont la racine est restée à l'origine.
**Il modifie la scène** : dans la fenêtre, « Pivot au centre de l'objet (modifie la scène) », catégorie Carte principale, groupe
« Retouches de la scène » (avant le 2026-11-17 : « Centrer la vue sur la sélection », onglet Voir, ce qui était faux).

## Débogage des compétences (`Editor/Outils/DebogageElevage.cs`)

« Ranch > Débogage > Élevage (tester une compétence) », **en Play** (demandé par Benjamin pour tester plus vite). Le cheval : celui
sélectionné, sinon le plus proche d'un rond. Cases « Sauvage (approche) », « Voir sa zone », « À débourrer (rodéo) » ; niveau de saut ;
« Arrêt glissé acquis » (100 % / 0) et curseur du niveau. Boutons « Tester l'arrêt glissé », « le saut », « le sprint », « la désensibilisation »,
« Tenir la corde », « Diriger le troupeau » (monté, placé au bon endroit, séance lancée). Rien n'est sauvegardé. (Les anciennes compétences
d'élevage Mener / Obéissance ont été retirées du jeu le 2026-11-04.)

## Pas encore fait

- **Objets décrits par des fiches de données** (un `ScriptableObject` par objet : type, nom, prix, tenu ou posé, prise, image) pour ne plus
  toucher 8 fichiers par objet : remaniement de l'inventaire et de la sauvegarde, plan à valider avec Benjamin avant de commencer.
