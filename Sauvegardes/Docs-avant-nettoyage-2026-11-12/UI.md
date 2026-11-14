# Interface : HUD, menus, fiches, boussole

Dossier : `Assets/Ranch/Scripts/UI/`. Textes en TextMeshPro. Règle de Benjamin : rien d'affiché qui ne soit
indispensable (mémoire « UI minimale »).
Relu le 2026-11-08 (photo de la fiche par race du cheval, menu « Photographier les races de chevaux ») ; perf le même jour (sans changement visible : `PortraitCheval` lit sa prise en asynchrone, `RepereCalme` ne touche plus sa couleur invisible, `StyleRanch.Grossir` n'écrit plus au repos) ; avant : 2026-11-05 (fiche du cheval : planchette, carte du cheval, boutons en relief ; polices Merriweather et Source Sans 3) ; avant : 2026-11-04 (tout texte affiché passe par `Langue.T`, voir `Langue.md`) ; avant : 2026-11-02.

## Le style commun (2026-11-05)

- **La fiche du cheval est une feuille de papier sur une planchette** (Benjamin, 2026-11-05 : horizontale, pas de plein écran, la caméra plongée reste ; ni effet verre) : un canvas `Fiche du cheval` dans le monde, enfant de la caméra (`PlancheCheval.PlacerFiche`, `DistanceFiche`, `InclinaisonFiche`, `PartEcran`). Images dans `Resources/Fiche` : `Planchette` (bois, pile de feuilles, filet imprimé), `Pince`. La planche 3D s'efface pendant la lecture ; seul le choix du cheval y reste écrit. Elle vient du panneau accroché et y retourne : voir `Pancartes.md`.
- La confirmation de changement de spécialisation est une seconde feuille posée sur la première.
- **Barres** : les images de Benjamin (`Resources/Fiche/Barre_*`) : rainure longue ou courte selon le format, pour que les graduations ne s'étirent pas ; remplissage vert ou orange (teinté rouge au plus bas), étiré sans déformer ses bouts. `Barre_Creme` n'est pas encore utilisée.
- **Sons de l'interface** (`SonsInterface`, 2026-11-05) : `ReglagesRanch` > section **Son** > **Sons Interface**, par catégories : `commun` (survol, clic, onglet, refus), `pancartes` (prise, raccrochage) ; chaque son a son clip, son volume, sa `variation` de hauteur ; sans clip, le silence. Le début d'un clip est sauté tout seul jusqu'au vrai coup, à 10 % du pic (`SonInterface.Debut`, à la première écoute, Load Type Decompress On Load ; la console dit où chacun démarre). Les clips sont préchargés au chargement de la scène (`Precharger`). `onglet` vide : le son du clic. Un menu joue `SonsInterface.Sons.commun.clic.Jouer()`. Une catégorie de plus (magasins, vêtements) s'ajoute dans `SonsDeLInterface` quand on la branche. Branchés : fiche du cheval et toutes les pancartes, pas encore les autres menus. Fichiers audio : `Assets/Ranch/Sons/UI/` (`UIInterface`, `Essais`). Import vérifié le 2026-11-08 : Decompress On Load, Vorbis, clips de moins de 300 Ko, rien à optimiser (le mono changerait l'image stéréo : pas fait).
- **Taille des images** : Unity réduit une image dont les côtés ne sont pas des puissances de 2, sans garder ses proportions (trophée écrasé, chapeau étiré, 2026-11-05). Une image affichée avec ses proportions (`Dessin` : `Icone_*`, `Hex_*`) est donc un carré de 2^n pixels, transparent autour du dessin.
- **Photo par race (2026-11-08)** : menu **Ranch > Outils > Photographier les races de chevaux** (`Editor/Outils/PhotosRacesChevaux.cs`) : pour chaque `RaceCheval`, le premier prefab de `Prefabs/` dont la racine porte un `Cheval` de cette race est posé dans une scène de prévisualisation (la scène ouverte n'est pas touchée) et photographié avec les réglages de `PortraitCheval` (cible, caméra, pose `idle_main`, détourage : méthodes `static` partagées), lumière : couleur et force du soleil de la scène ouverte, direction fixe (`DirectionLumiere`). Écrit `Resources/Fiche/Portraits/<Race>.png` (512 × 575, importé sans mise en puissance de 2 ni compression ni mipmaps). Race sans prefab : ignorée (console). En jeu, `PortraitCheval.Montrer` prend d'abord la photo de la race du cheval (chargée une fois par race), avec le fondu, sans caméra ni lecture GPU ; la saleté et le brossage ne s'y voient pas (accepté). Sinon, comme avant :
- **Photo fixe** : déposer `Resources/Fiche/Portrait_Cheval.png` : le jeu l'utilise à la place de toute prise en jeu.

- **`StyleRanch`** : les couleurs (crème, brun, or), les polices du projet (`Titre` : Merriweather ; `Courante`, `Moyenne`, `Grasse` : Source Sans 3 ; converties pour TextMesh Pro à la première demande, toutes langues), les images (`Image(nom)`, `Dessin`), les panneaux arrondis (`Arrondi`). Tout se charge depuis `Resources/Polices` et `Resources/Fiche` : rien à régler dans une scène.
- **Fiche du cheval** (`PlancheCheval`), d'après son image de référence : à gauche la carte du cheval (`Panneau_Cheval` : un de ses paysages très flou, brun doux, contour blanc fin et discret `Contour_Lumineux` par-dessus ; le cheval détouré en gros plan, fondu par `Panneau_Cheval_Fondu` ; le nom, son identité (symbole `Icone_Male` ou `Icone_Femelle`, `Cheval.Age`) et les 5 jauges crème, `Barre_Creme` sur un rail clair) ; à droite le titre et `Bandeau_Titre`, sa petite phrase, les 3 grandes cartes de spécialisation (`Carte_*` tons sable, grande icône blanche, nom dessous, fin contour clair et léger ; l'ouverte : plus sombre, pastille cochée) et les compétences en boutons à fin liseré, comme sa référence (`Bouton_Creme`, hexagone, nom et phrase à gauche, pourcentage et barre courte à droite, sans ombre : seule la confirmation en a une, `PoserOmbre`). Plus de degré (« maladroit », retiré par Benjamin) : le pourcentage, ou la coche ; l'étiquette miel ne sert qu'à une séance en cours. Un refus s'écrit en bandeau (`Bouton_Brun`) par-dessus le bas. Pendant une séance, son texte remplace la description.
- **`PortraitCheval`** : une **photo fixe** du vrai cheval, tête et encolure en gros plan, de trois quarts, prise à l'ouverture (Benjamin : pas une vidéo) et **détourée** : la prise se fait sur un fond magenta, deux fois plus grande (`Largeur`, `Hauteur`) ; `Detourer` efface la couleur du coin et réduit de moitié, le cheval se tient donc dans le décor de la carte. Le temps de `ImagesDePrise` images, ses rendus passent sur la couche 31, seule vue par sa caméra (celle du joueur la garde) ; puis tout revient. Toujours la même pose : à la prise, les os reçoivent le clip `idle_main` (`ClipDePose`) par-dessus l'Animator, qui reprend seul. Si le cadrage déplaît : `PlaceCamera`, `ChampDeVision`.
- **Lecture de la prise (2026-11-08)** : `AsyncGPUReadback` au lieu de `ReadPixels` (le jeu n'attend plus le GPU) : la photo arrive quelques images après la dernière prise, avec le fondu habituel ; les rendus sont restaurés tout de suite. La **première photo de la session** est lue à l'ancienne (référence) et sert à mesurer l'ordre des lignes de la lecture asynchrone (`Comparer`, `SensLecture`) ; si la mesure est incertaine, ou si l'API ne sait pas lire en asynchrone, ou en cas d'erreur : `ReadPixels`. Ouvrir une autre fiche avant l'arrivée ignore la lecture en route (`generation`).
- **Le relief** : formes dessinées par code à la taille de chaque élément : `StyleRanch.Relief` (dégradé, bordure, reflet ; `densite` plus basse pour une grande surface), `Rainure`, `Remplissage`, `Surface`. Pas de flèche sur les compétences (retirées, Benjamin) : pourcentage, ou coche une fois maîtrisée.
- Une compétence maîtrisée (100 %) ne se clique plus : coche verte à la place du pourcentage, carte teintée, pas de survol (`PlancheCheval.Cliquable`). Les boutons du débogage la relancent quand même.
- **Survol** (`StyleRanch.Survol`, `OrClair`, `Approcher`, `Grossir`) : un miel chaud au lieu du blanc, une transition douce, un léger grossissement autour du centre (`PlancheCheval.GrossiLigne`, `GrossiCarte`, `GrossiBouton`).
- La fiche du cheval se lit de plus près et plus droite que les autres pancartes (`FichePancarte.positionFicheCheval`, `inclinaisonFicheCheval`).
- Images de Benjamin (`Resources/Fiche`) : les 3 cartes découpées dans un seul de ses paysages, pour des couleurs identiques ; le reste tiré de sa planche ; hexagones Désensibilisation, Corde, Troupeau : générés par Benjamin dans ChatGPT.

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
  rectangle en bas, le nom, la réplique, les réponses numérotées (clic seulement). Une réponse avec `suite`
  remplace la réplique par ce que rend la suite et disparaît ; sans suite, elle ferme. Utilisé par l'employé.
  Depuis le 2026-11-09 (PNJ) : `MenuDialogue.FermerDans(secondes)` (depuis une suite : les réponses restantes disparaissent, la
  conversation se ferme seule après ce délai, ex. « Au revoir ! » 2 s) et `MenuDialogue.FermerMaintenant()` (une réponse qui ouvre
  autre chose, ex. la cabine d'essayage).
  Style (2026-11-10, Benjamin : « plus de marron, une bordure blanche, sobre, bien arrondi ») : fond anthracite (`RayonCadre` 26),
  UNE bordure blanche en retrait de 6 px, nom en Merriweather souligné d'un trait blanc uni, réplique Source Sans 3 Medium ; réponses
  arrondies (`RayonReponse` 14) cerclées de blanc, numéro dans une pastille or clair (`Accent` = StyleRanch.OrClair), survol or clair,
  en fondu (`VitesseFondu`) ; le numéro n'est qu'un repère : les touches 1–9 ne choisissent PAS (Benjamin, 2026-11-10), on clique. Formes dessinées par code (`Forme(rayon, trait)`).
  Pendant la conversation, l'interface du joueur est cachée (`InterfaceJeu.Masquer`) : la conversation a son propre canvas
  (« Dialogue (canvas) », tri +10) pour rester visible.
- **Pancartes** : toute pancarte tenue en main se lit de la même façon (caméra en plongée, interface cachée par `InterfaceJeu.Masquer`, planche qui flotte) : voir `Pancartes.md`.
- **PlancheCheval** (sur la pancarte tenue en main, `FichePancarte` en mode « cheval » ; ouverte par `FicheCheval`, une `Pancarte`) : la fiche d'un cheval de box écrite sur la planche, avec des jauges et des lignes de compétences cliquables à la souris (lancer une séance d'éducation). Voir `Education.md`.
- **MenuStockage** + **CaseGlissable** : voir `Stockage.md`.
- Son de survol (`commun.survol`, « Very_soft_short_wind_#1 ») : trop faible (crête −28,6 dB contre −3,2 dB pour le clic, volume déjà
  à 1) → fichier remonté de +15 dB le 2026-11-11 (crête −13,6 dB) ; l'original dans `Sauvegardes/Sons-avant-gain/`. Plus fort ou plus
  doux : le volume du survol dans ReglagesRanch (il a maintenant de la marge).
- Sons d'interface : catégorie **Commerces** ajoutée le 2026-11-10 (`vente`, la transaction ; vide = son fabriqué par le menu du boucher).
- **MenuBoucher** (MenuFlottant, 2026-11-10) + `IconesBoucher` (icônes dessinées par code) + `PortraitBete` (photo d'une bête) : voir `Commerces.md`.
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
