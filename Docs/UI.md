# Interface : HUD, menus, fiches, boussole

Dossier : `Assets/Ranch/Scripts/UI/`. Textes en TextMeshPro, tous passés par `Langue.T` (voir `Langue.md`).
Relu le 2026-12-28 (base du nouveau style validée, rien de codé) ; 2026-12-22 (tâches par catégorie, trois au plus à l'écran) ; 2026-12-02 (audit : `FenetreModale`, `FabriqueUI.Ligne` et `TexteCentre`) ; 2026-11-30 (dialogue fermé par un combat ; sa taille à retravailler) ; 2026-11-29 (paroles en jeu essayées et retirées) ; avant : 2026-11-18 (tâches suivies : objectifs avec un lieu, boussole) ; avant : 2026-11-17 (audit : sons manquants, textes d'aide retirés, canvas des menus).

## Règles de Benjamin (toujours valables)

- **Rien d'affiché qui ne soit indispensable** ; **aucun texte d'aide à l'écran** (règle du 2026-10-28, CLAUDE.md) : pas d'invite, pas de ligne de commandes, pas de conseil. L'info passe par des images et le comportement du monde.
- **Exception : les objectifs** (voir « Objectifs » plus bas).
- **Polices** : Merriweather pour les titres, Source Sans 3 pour le reste (chargées par `StyleRanch`). Pas d'autre police sans lui demander.
- **Sons dans chaque interface** : survol, clic, refus, ouverture/fermeture dans tout commerce, menu, cabine, dialogue (`SonsInterface`).
- **DA des menus de commerce** : cadre simple, pro, pas cartoon (pas de planchette) ; référence : `MenuBoucher`. La planchette est réservée à la fiche du cheval.
- **Taille des images** : Unity réduit une image dont les côtés ne sont pas des puissances de 2 sans garder ses proportions (trophée écrasé). Une image affichée avec ses proportions (`Dessin` : `Icone_*`, `Hex_*`) est un carré de 2^n pixels, transparent autour du dessin.

## Le nouveau style des interfaces (2026-12-28, base validée, RIEN DE CODÉ)

- **Base validée** : le menu à la montagne (« ouais, c'est bien ce design »), `D:\HogarthDreams\beckwood\identite\trait-menu.png`.
- Une ligne blanche en forme de montagne, textes blancs posés sur le jeu, menu à gauche de haut en bas, noir et blanc, police Familjen Grotesk.
- **Dialogue toujours en bas, au centre.** Dans un coin : REFUSÉ.
- Il aime : « quelque chose de simple, mais avec une identité visuelle ». Menus aimés : Firewatch, Heat Guardian, Alba.
- **REFUSÉ** : trop cartoon, blocs de couleur (« très cubique »), pancartes, brun / orange / ocre, grands aplats bleus, tout ce qui fait « très IA ».
- **À décider** : les boutons, le contrat et le dialogue tirés de cette base (`trait-da.png`, `trait-dialogue.png`, `trait-en-jeu.png`). Il n'a pas encore répondu.
- **À décider** : la police remplace-t-elle Merriweather et Source Sans 3 ? En attendant, celles-ci restent.

## Le style commun : `StyleRanch`

- Couleurs (crème, brun, or, `OrClair`), polices (`Titre` : Merriweather ; `Courante`, `Moyenne`, `Grasse` : Source Sans 3 ; converties pour TextMesh Pro à la première demande, toutes langues), images (`Image(nom)`, `Dessin`), panneaux arrondis (`Arrondi`). Tout se charge depuis `Resources/Polices` et `Resources/Fiche` : rien à régler dans une scène.
- **Relief** dessiné par code à la taille de chaque élément : `Relief` (dégradé, bordure, reflet ; `densite` plus basse pour une grande surface), `Rainure`, `Remplissage`, `Surface`.
- **Survol** (`Survol`, `OrClair`, `Approcher`, `Grossir`) : un miel chaud au lieu du blanc, transition douce, léger grossissement autour du centre.
  Un bouton Unity : `GrossiAuSurvol.Poser(bouton)` (grossit sous la souris, pas grisé) ; le miel par son `ColorBlock` (`highlightedColor = Survol`).

## Sons de l'interface (`SonsInterface`, `SonsDeLInterface`)

- `ReglagesRanch` > section **Son** > **Sons Interface**, par catégories : `commun` (survol, clic, onglet, refus), `pancartes` (prise, raccrochage), **Commerces** (`vente` ; vide = son fabriqué par le menu du boucher). Chaque son : clip, volume, `variation` de hauteur ; sans clip, le silence. `onglet` vide : le son du clic.
- Un menu joue `SonsInterface.Sons.commun.clic.Jouer()`. Une catégorie de plus s'ajoute dans `SonsDeLInterface`.
- Ouverture / fermeture d'un menu : `SonsInterface.Ouverture()` / `Fermeture()` (sons de pancarte, comme les commerces) ; `MenuPnj` les joue seul quand son panneau s'affiche, `MenuStockage` et `MenuDialogue` aussi ; un bouton Unity : `SonsInterface.Brancher(bouton, clic)` (survol, clic, refus s'il est grisé ; composant `SonsBouton`, appelé avant ses autres `AddListener`). Vente ou achat : `MenuBoucher.JouerSonVente()` (aussi `MenuVente`, ancien panneau de `MenuMagasin`).
- Le début d'un clip est sauté jusqu'au vrai coup, à 10 % du pic (`SonInterface.Debut`, Load Type Decompress On Load ; la console dit où chacun démarre). Clips préchargés au chargement de la scène (`Precharger`).
- Fichiers : `Assets/Ranch/Sons/UI/` (`UIInterface`, `Essais`). Import : Decompress On Load, Vorbis, < 300 Ko (le mono changerait l'image stéréo : pas fait).
- Survol (`commun.survol`, « Very_soft_short_wind_#1 ») : fichier remonté de +15 dB (original dans `Sauvegardes/Sons-avant-gain/`) ; plus fort ou plus doux : son volume dans ReglagesRanch.

## Fiche du cheval (`PlancheCheval`, `PortraitCheval`)

- **Une feuille de papier sur une planchette** (Benjamin : horizontale, pas de plein écran, caméra plongée gardée, ni effet verre ni cadre en bois). Canvas `Fiche du cheval` dans le monde, enfant de la caméra (`PlancheCheval.PlacerFiche`, `DistanceFiche`, `InclinaisonFiche`, `PartEcran`). Images dans `Resources/Fiche` : `Planchette`, `Pince`. La planche 3D s'efface pendant la lecture ; elle vient du panneau accroché et y retourne (voir `Pancartes.md`). Se lit de plus près et plus droite que les autres pancartes (`FichePancarte.positionFicheCheval`, `inclinaisonFicheCheval`).
- Ouverte par `FicheCheval` (une `Pancarte`) via `FichePancarte` en mode « cheval ». Compétences cliquables à la souris : lancent une séance (voir `Education.md`).
- **À gauche, la carte du cheval** (`Panneau_Cheval` : paysage très flou, contour blanc fin `Contour_Lumineux`) : le cheval détouré en gros plan (fondu `Panneau_Cheval_Fondu`), le nom, l'identité (`Icone_Male` / `Icone_Femelle`, `Cheval.Age`), les 5 jauges crème (`Barre_Creme` sur un rail clair).
- **À droite** : titre et `Bandeau_Titre`, sa petite phrase, les 3 cartes de spécialisation (`Carte_*`, découpées dans un seul paysage pour des couleurs identiques ; l'ouverte : plus sombre, pastille cochée), les compétences en boutons à fin liseré (`Bouton_Creme`, hexagone, nom et phrase à gauche, pourcentage et barre courte à droite, sans ombre ; seule la confirmation en a une, `PoserOmbre`).
- **Refus de Benjamin** : plus de degré (« maladroit ») ni de flèche sur les compétences : le pourcentage, ou la coche. Compétence à 100 % : coche verte, carte teintée, plus cliquable ni survolée (`PlancheCheval.Cliquable`) ; les boutons du débogage la relancent quand même. L'étiquette miel ne sert qu'à une séance en cours ; pendant une séance, son texte remplace la description.
- Un refus s'écrit en bandeau (`Bouton_Brun`) par-dessus le bas. La confirmation de changement de spécialisation est une seconde feuille posée sur la première.
- Survol : `PlancheCheval.GrossiLigne`, `GrossiCarte`, `GrossiBouton`.
- **Barres** (`Resources/Fiche/Barre_*`, images de Benjamin) : rainure longue ou courte selon le format (les graduations ne s'étirent pas) ; remplissage vert ou orange (rouge au plus bas), étiré sans déformer ses bouts.
- Hexagones Désensibilisation, Corde, Troupeau : générés par Benjamin (ChatGPT).

### La photo du cheval (`PortraitCheval`)

Une **photo fixe** (Benjamin : pas une vidéo), tête et encolure de trois quarts, détourée. Ordre de priorité :
1. **Photo fixe** : `Resources/Fiche/Portrait_Cheval.png` s'il existe, à la place de tout.
2. **Photo par race** : `Resources/Fiche/Portraits/<Race>.png` (512 × 575, sans mise en puissance de 2, compression ni mipmaps), faite par **Ranch > Outils > Photographier les races de chevaux** (`Editor/Outils/PhotosRacesChevaux.cs`) : premier prefab de `Prefabs/` dont la racine porte un `Cheval` de cette race, posé dans une scène de prévisualisation (la scène ouverte n'est pas touchée), mêmes réglages que `PortraitCheval` (méthodes `static` partagées), lumière : soleil de la scène ouverte, direction fixe (`DirectionLumiere`). Race sans prefab : ignorée. Chargée une fois par race ; saleté et brossage ne s'y voient pas (accepté).
3. **Prise en jeu** : sur fond magenta, deux fois plus grande (`Largeur`, `Hauteur`) ; `Detourer` efface la couleur du coin et réduit de moitié. Pendant `ImagesDePrise` images, les rendus passent sur la couche 31, seule vue par sa caméra. Pose fixe : clip `idle_main` (`ClipDePose`) appliqué aux os par-dessus l'Animator. Cadrage : `PlaceCamera`, `ChampDeVision`.
   - Lecture par `AsyncGPUReadback` (le jeu n'attend pas le GPU). La première photo de la session est lue par `ReadPixels` et sert à mesurer l'ordre des lignes (`Comparer`, `SensLecture`) ; mesure incertaine, API incapable ou erreur : `ReadPixels`. Ouvrir une autre fiche avant l'arrivée ignore la lecture en route (`generation`).

## Deux sortes de menus

| | `MenuPnj` | `MenuFlottant` |
|---|---|---|
| Panneau | existe dans la scène (construit par le générateur, `ConstructeurMagasin`…) | créé par code à la 1re ouverture (`Obtenir(ref instance)`), dans « Menus (canvas) » : un canvas à eux, tri du HUD + 5, mise à l'échelle du HUD (2026-11-17 : `InterfaceJeu.Masquer` ne les rend plus invisibles) |
| Dérivés | MenuMagasin (MenuMateriel, MenuMarche, MenuTerrains, MarchandFoin), MenuVente, MenuBilanJournee | MenuStockage, MenuDialogue, MenuBoucher |
| Ouverture | `Ouvrir(mains, horaires)` | `OuvrirPour(mains)` (flou derrière sauf `Flouter` faux) |
| Fermeture | [E] ou Échap (sauf `FermeAuClavier` faux), commerce qui ferme, `Rafraichir()` faux ; curseur reverrouillé 3 images après | [E] ou Échap, `Rafraichir()` faux ; curseur reverrouillé 3 images après |

- Les deux : `[DefaultExecutionOrder(10)]` (après Interaction : la touche qui ouvre ne referme pas dans la même image), `mains.MiniJeuEnCours`, `mains.MenuOuvert`, `Joueur.RegardBloque`, curseur libre ; `Rafraichir()` chaque image.
- `FabriqueUI.AssurerClics(canvas)` ajoute un GraphicRaycaster et un EventSystem (nouvel Input System) s'ils manquent.
- **Panneau orphelin** : à chaque scène chargée (`SceneManager.sceneLoaded`, après les Awake), un panneau « Menu… » affiché à la racine d'un Canvas qu'aucun `MenuPnj` ne gère (PNJ supprimé avec son bâtiment) est caché, avec un message console (on peut le supprimer de la scène).
- **À faire** : la ligne d'aide en bas des menus de magasin (« Clic : voir un produit · Molette : défiler · [E] ou Échap : fermer », `ConstructeurMagasin`) est contraire à la règle « aucun texte d'aide ».

## InterfaceJeu : le HUD (aucune logique de jeu)

- `Viser(utilisable)` : sur ce qui est utilisable, le point du viseur (« Viseur ») est caché, seul un petit cercle reste (« CercleViseur »). `AfficherInvite(texte, peutAgir)` ne fait plus que ça (texte ignoré).
- `AfficherConsigne(texte)` (en bas) : seulement le texte d'une séance du cheval (`Interaction`). `AfficherMessage(texte)` (en haut, 2 s en temps réel) : messages courts (refus, « Inventaire plein »).
- **Retirés à la demande de Benjamin** : invite au centre, commandes en bas, ligne de l'objet tenu, fiche de la bête visée (l'état d'une bête se lisait dans la roue d'actions, supprimée le 2026-11-14). Les vieilles scènes gardent des objets « Invite », « EnMain », « Inspection » vides, inutilisés.
- Un geste à regarder pendant un dialogue : `MenuDialogue.Effacer()` à chaque image, le rectangle s'efface puis revient (2026-12-16, `RemiseArgent`).
- L'argent en continu ; un gain : « +3 150 $ » en vert dessous (3 s) et le solde qui monte (2026-12-16 ; en $, plus en €). Une partie chargée n'est pas un gain (`Argent.Remplacements`).
- `AfficherMonture(cheval)` : jauges rondes du cheval monté en bas à droite (`JaugesMonture`, créé par code ; voir `Chevaux.md`).
- Masquer toute l'interface : `ReglagesRanch.masquerInterface` (aussi en Play), inversé par [F1] (`toucheMasquerInterface`) ; `InterfaceJeu.Masquer(true/false)` (un compteur) quand le jeu la cache un moment (pancarte lue, dialogue).

## Objectifs (`Objectifs.cs`)

Règle de Benjamin (exception voulue à « aucun texte d'aide ») :
- **Phrase courte, en gras, à gauche, un peu au-dessus du milieu** (140 px de référence), avec une **case** ; fait : case **cochée** (deux traits verts), texte **vert**, puis fondu (1,4 s + 0,5 s).
- Un objectif dit **quoi faire, jamais quelle touche**, et c'est un **vrai but** à finir, pas chaque action pour y arriver (refusé : « Poser la couverture », une ligne par pièce ou par étape), jamais un constat ou une explication.
- API : `Objectifs.Ajouter(clé, texte)` ou `Ajouter(clé, texte, détail)` (2026-12-10, Benjamin : « trop d'informations » sur une ligne ; une **petite ligne grise** de 18 px sous la phrase, la ligne grandit de 22 px ; les missions de bêtes y mettent leurs exigences), `Cocher(clé)`, `Retirer(clé)` (effacé sans coche), `Echouer(clé, raison)` (croix rouge, raison en rouge, 2,5 s) ; `Affiche`, `Coche`, `Texte` pour les essais. Créé tout seul (un canvas par-dessus le jeu).
- **Tâches suivies** (2026-11-18, Benjamin : « que le joueur puisse gérer ses tâches comme bon lui semble ; chaque tâche doit désigner
  l'endroit dans la boussole avec l'objectif ») : `Placer(clé, point | Transform)` donne son lieu à une tâche (après `Ajouter`) ;
  `Suivre(clé, oui)` / `Suivie(clé)` : le joueur l'allume ou l'éteint dans le téléphone (Tâches). Éteinte : plus écrite à gauche (sans
  laisser de trou) ni marquée sur la boussole. Retenu par la clé, sauvé (`Cachees`, `RestaurerCachees`, `Partie.tachesCachees`).
  `Taches(liste)` : les tâches en cours (clé, texte traduit, suivie, lieu), lues par le téléphone et la boussole.
- **Catégories dans le téléphone** (2026-12-22, maquette « Téléphone 1 » choisie : « je suis plus fan du téléphone 1 » ; codé, à essayer) : Contrats et ventes, Commandes, Clans, Chevaux, Autres, d'après le début de la clé (`Objectifs.Debuts` : y ajouter toute nouvelle sorte). `EcranTelephoneTaches.cs` : une grosse icône par catégorie avec son nombre, un clic montre ses tâches (phrase, jour en doré, exigences). La **cloche**, dans le coin de chaque icône (« que le bouton des notifications soit accessible sur les icônes », 2026-12-22) et en haut de la catégorie, coupe toute la catégorie (« par catégorie désactiver toutes les tâches avec un bouton ») : rien à l'écran ni sur la boussole, les nouvelles comprises ; chaque tâche a aussi la sienne ; en rallumer une seule dans une catégorie coupée ne rallume qu'elle. Sauvé. Icônes : `Resources/Telephone/Icones`. Non retenus : la liste qui se déplie, les onglets, les interrupteurs.
- **À l'écran** (2026-12-22, maquette « Écran B » : « le deuxième, j'aime bien » ; « peut-être limiter le nombre de tâches à l'écran, sinon ça peut vite devenir le bordel » ; codé, à essayer) : **trois tâches au plus** (`Objectifs.AEcran`, **validé** le 2026-12-22 : « 3, c'est bien, il en faut pas plus »), une ligne chacune : l'icône de sa catégorie (à la place de la case ; la coche ou la croix la remplace), la phrase sans « Livrer », le jour en doré à droite. Ordre : ce qu'on est en train de faire (tutoriel, séance, rodéo), les plus pressées, les plus récentes. Les exigences (poids, prix) sont seulement dans le téléphone. REFUSÉ : un fond derrière les tâches (« je suis pas fan de ce carré »). `Ajouter(clé, texte, détail, échéance)` : l'échéance en heures du jeu, le jour s'écrit tout seul.
- Branché : séances de compétences (`EducationCheval` : lieu + « … • • • »), `SeanceCorde`, `SeanceDesensibilisation`, `SeanceTroupeau` (« Aller à la carrière », puis le but), rodéo (« Rester sur le cheval », `Cheval`, `ChevalCompetences`).

## La roue d'actions : SUPPRIMÉE (2026-11-14)

Benjamin : « ce game feel est beaucoup mieux comparé à la roue, on garde ce système, supprime l'ancien » → remplacée par le **choix des
actions en colonne** (`ChoixActions`, plus bas). `RoueActions.cs` et le scénario `RoueEtatCheval` sont retirés (copies dans
`Sauvegardes/Roue-retiree/`) ; `delaiRoue` (Interaction) et la case d'essai `choixActionsEnColonne` aussi. Tout est renommé pour la
colonne : `IActionsColonne` / `ActionsColonne()`, `ActionColonne`, `Jauge` (les jauges du cheval monté), `IconesDessinees` (les dessins,
dans leur fichier). L'« État » des bêtes est supprimé (Benjamin : « on peut le voir via la pancarte »).

## MenuDialogue (MenuFlottant)

- **(2026-11-30) Deux façons d'être à l'écran** : avec des CHOIX, il bloque (`OuvrirPour` : souris libre, regard arrêté, interface cachée,
  [E] / Échap ferment) ; une RÉPLIQUE SEULE, il est affiché SANS bloquer (`MenuFlottant.AfficherSansBloquer`, `Relacher` ; `ToucheFerme`
  faux : [E] sert au jeu), un peu plus haut (au-dessus de la barre d'inventaire) ; `Pause(loin)` le cache le temps que le joueur revienne
  (`Ouverte` reste vrai). `Bloque` : des choix à l'écran. Voir `Pnj.md` « Le jeu libre pendant un dialogue sans choix ».
  **2e version du même jour** : il ne bloque PLUS JAMAIS ; réponses aux touches [1]…[9] (`ChoixAuClavier`, l'inventaire ne lit pas les
  chiffres pendant ce temps) ; une réplique seule montre « [E] Suivant » en haut à droite (exception accordée par Benjamin, CLAUDE.md),
  [E] la fait passer. Un coup ou un tir près du joueur le ferme (`DialoguePnj.Combat`).
  **À RETRAVAILLER** (2026-11-30, Benjamin : « le dialogue prend beaucoup trop de place sur l'écran, ce n'est pas agréable ; c'est juste
  l'interface, pas important pour l'instant, mais il faut le noter ») : un rectangle plus petit, plus discret (maquette d'abord).

- **Refusé le 2026-11-29** : des « paroles en jeu » (sous-titre + choix aux touches [1] [2] [3], sans arrêter le jeu) pour le racket ;
  essayées puis retirées par Benjamin (« j'aime pas, remets comme avant »). Ne pas les refaire sans qu'il le demande.

- `MenuDialogue.Ouvrir(mains, qui, texte, (réponse, suite)…)` : rectangle en bas, nom, réplique, réponses numérotées. Une réponse avec `suite` remplace la réplique par ce que rend la suite et disparaît ; sans suite, elle ferme. Utilisé par l'employé et les PNJ.
- `FermerDans(secondes)` (depuis une suite : réponses retirées, fermeture après le délai, ex. « Au revoir ! » 2 s) ; `FermerMaintenant()` (une réponse qui ouvre autre chose, ex. la cabine d'essayage).
- **Clic seulement** : les touches 1–9 ne choisissent PAS (Benjamin) ; le numéro n'est qu'un repère.
- **Choix impossible = GRISÉ** (Benjamin, 2026-11-13 : « si le joueur ne peut pas faire l'action, rends le choix gris ») : texte, pastille
  et bord éteints, pas de survol ; un clic joue le son de refus. `Afficher(…, possibles)`.
  Dialogues dessinés : un choix relié directement à une carte Faire… reçoit `<<if …>>` à l'export (`ExportYarn.Possible`) avec la
  fonction `Possible` de chaque action (`ActionDialogue.Possible`, mêmes arguments) ; le présentateur montre alors les options
  indisponibles en gris au lieu de les cacher. Une action sans `Possible` est toujours possible.
- **Choix sans objet = CACHÉ** (Benjamin, 2026-11-13 : « au lieu qu'il soit gris, qu'il disparaisse ») : GRIS = possible plus tard (pas
  assez d'argent) ; CACHÉ = n'a plus de sens (dette payée, échéance déjà payée). `ActionDialogue.Visible` (fonction Yarn SANS paramètre) →
  l'export met `#visible:f,g` sur le choix → `PresentateurDialogueRanch` le retire si une est fausse (`PontYarn.Visible`, par réflexion
  sur les `[YarnFunction]` de PontYarn). Plus aucun choix montré : la conversation s'arrête. Rien à régler dans l'éditeur.
- Style (Benjamin : « plus de marron, une bordure blanche, sobre, bien arrondi ») : fond anthracite (`RayonCadre` 26), une bordure blanche en retrait de 6 px, nom en Merriweather souligné de blanc, réplique Source Sans 3 Medium ; réponses arrondies (`RayonReponse` 14) cerclées de blanc, numéro dans une pastille or clair (`Accent`), survol or clair en fondu (`VitesseFondu`). Formes par code (`Forme(rayon, trait)`).
- Pendant la conversation, l'interface du joueur est cachée (`InterfaceJeu.Masquer`) ; le dialogue a son propre canvas (« Dialogue (canvas) », tri +10).

## Le choix des actions (`ChoixActions`, 2026-11-14 ; VALIDÉ par Benjamin, remplace la roue)

- (2026-11-30) **Sous la menace** : en VISANT quelqu'un avec l'arme, la colonne s'ouvre TOUT DE SUITE (pas de [E] pour l'ouvrir) avec ses
  options ; molette, [E] fait l'option (`Menace`, `Pistolet.GererMenace`, voir `Armes.md`).

Benjamin : « quand le joueur veut interagir et qu'il a plusieurs choix : la touche E et, à côté, en colonne, chaque interaction avec son
nom ; il choisit avec la molette ». Ses choix : seulement à partir de 2 actions (une seule : le viseur, comme avant) ; d'abord une scène
d'essai pour voir le rendu, puis le cheval ; validé, elle a remplacé la roue partout.
- **En visant : seulement le viseur ; [E] OUVRE la colonne, la molette choisit, un 2e [E] fait l'action ; Échap ou regarder ailleurs la
  referme** (Benjamin : « E ouvre, molette, E valide » ; `Ouvrir()`, `Fermer()`, `Disponible`).
- **La règle pour tous les objets (Benjamin, 2026-12-16)** : **clic gauche = utiliser ce qu'on tient** (seau, graines, panier, selle, tuyaux,
  brouette pleine, fourche, objet à poser) ; **[E] = le monde**. Un objet à prendre (`IObjetInventaire`, tuyaux) ouvre la colonne même seul
  (« Prendre la brouette »), [E] encore le prend. `Interaction.SePrend`, `SUtiliseAvecLObjetTenu`, `ClicObjet`. Un nouvel objet suit la règle.
- À droite du viseur : la touche [E] (carré arrondi sombre, bord blanc) ; à sa droite la colonne des noms ; la ligne choisie reste en face de
  la touche (la colonne glisse), blanche et grasse sur une pastille sombre avec un trait or clair ; les autres s'effacent en s'éloignant ;
  grisée = impossible. Molette : suivante / précédente (son de survol) ; [E] : la touche s'enfonce, la pastille s'éclaire (clic ou refus).
- API : `ChoixActions.Montrer(noms, possibles)` chaque image, `Cacher()`, `Defiler(±1)`, `Valider()`, `Choisi`, `Visible`. Canvas à lui
  (tri 46). Réglages de rendu en constantes en tête du script.
- Une ligne **« Retour »** en bas, ajoutée d'office : elle referme la colonne sans rien faire (`SurRetour`).
- **Dans le jeu** (essayé sur le cheval ; « ce game feel est beaucoup mieux comparé à la roue ») : tout `IActionsColonne` visé (le cheval, les
  bêtes) : `Interaction.GererColonne`
  met dans la colonne son action habituelle (le texte de `Decrire`, `Interagir`) puis ses autres actions (`ActionsColonne()`) qui font quelque chose. **Pas
  son état** : une ligne « État » avec ses jauges a été essayée puis RETIRÉE (Benjamin : « le joueur voit les points du cheval quand il
  monte, ça suffit »). [E] ouvre, molette, [E] fait ; une seule action : [E] la fait tout de suite. Échap n'y est pas branché (il ouvre la pause) : « Retour » ou
  regarder ailleurs. Texte : une seule police pour toutes les lignes (la choisie en gras) — changer de police sous un contour mélangeait les
  lettres.
- Essai : « Ranch > Essais > Scène d'essai du choix des actions » (`Assets/Ranch/Scenes/Essais/ChoixActions.unity`, `EssaiChoixActions`) : la souris
  tourne la vue ; seul le CUBE en face a des actions (le regarder pour que [E] ouvre ; regarder ailleurs referme) ; molette, [E], Échap,
  [1] [2] [3] (3, 5 dont une grisée, 2 actions).

## Les autres écrans

- **FabriqueUI** (statique) : `Rect`, `Placer`, `Etirer`, `Texte`, `TexteCentre` (texte centré, police, place et taille), `Ligne` (la ligne de texte des menus de commerce : sans retour, titres en gras ; MenuBoucher, MenuCommerce, CarteAgenceFox, MenuRappelVehicule), `Contourer`, `Panneau`, `Bouton`, `Alignement`, `AssurerClics`.
- **FenetreModale** (base, audit 2026-12-02) : une fenêtre créée par code qui prend la main (`PrendreLaMain(mains)` : souris libre, regard arrêté, `MiniJeuEnCours`, `MenuOuvert`, HUD caché par `InterfaceJeu.Masquer`, son d'ouverture) et la rend une fois (`RendreLaMain(son)`), même détruite sans être fermée (`OnDestroy`, un changement de scène : le HUD restait caché). `ChoixAmenagement` et `SignatureContrat` en héritent ; une nouvelle fenêtre de ce genre aussi.
- **CouleursTexte** : couleurs des textes enrichis (Ok vert, Manque rouge clair, Danger, Attention orange, Libelle beige, Or).
- **Pancartes** : toute pancarte tenue se lit pareil (caméra en plongée, interface cachée, planche qui flotte) : voir `Pancartes.md`. **FichePancarte** : pâturage (nom, niveau, occupants/max, bêtes ; `betesVisibles` à la fois, la molette fait défiler : seuls « 1–4 sur 9 » et les flèches ▲ ▼ l'écrivent, plus « molette pour défiler ») ; poulailler (poules/max, œufs, niveau des mangeoires et abreuvoirs, poules).
- **MenuStockage** + **CaseGlissable** : voir `Stockage.md`.
- **MenuBoucher** (+ `IconesBoucher`, `PortraitBete`), **MenuVente**, **MenuMagasin** et dérivés : voir `Commerces.md`. Listes qui défilent (bêtes du boucher, produits de `MenuCommerce`) : une ligne n'est survolée ou cliquée que si la souris est aussi dans la fenêtre de la liste (`SurLigne`, `SurProduit`). `PortraitBete.Detruire()` rend sa texture et sa caméra quand le menu du boucher est détruit.
- **MenuBilanJournee** (MenuPnj, ouvert par le lit) : écran noir, « N jours au ranch », gain ou perte du jour ; jeu en pause (`Pause.Demander`) jusqu'à « Continuer » ; [E] et Échap ne ferment pas.
- **Boussole** (en haut) : points cardinaux qui défilent avec le cap (nord = +Z), icône orange de l'objectif (au bord si derrière), distance sous 50 m, ligne de mission dessous. `Boussole.Viser(point, mission)` / `Effacer()` (statiques, remis à zéro à chaque Play). Utilisée par le tutoriel de Stanley. **Tâches
  suivies** (2026-11-18) : une icône de plus par tâche suivie qui a un lieu (`Objectifs.Taches`), avec **toujours** sa distance dessous
  (Benjamin : « on doit voir à combien de mètres de l'objectif à chaque fois que l'objectif est visible » ; « 340 m », « 1.2 km ») ; celle
  qu'on regarde (à moins de `ecartTexteTache` 12° du milieu) a aussi son texte écrit sous la distance.
- **FlouDeFond** : Volume global de profondeur de champ créé à la demande, en fondu ; allume le post-traitement de la caméra le temps du flou.
- **AffichageHeure** : PROVISOIRE, l'heure en bas à gauche (objet « Heure » ; à supprimer avec le script).
- **InterfaceCinematique** (tutoriel de Stanley) : bandes noires, réplique lettre par lettre (`Dire(qui, texte, attendre)`, `ToutEcrit`, `EcrireTout`, `Taire`), écran noir (`Noir`, `Fondu`), titre (`Titre`).
- **InterfaceTutoriel** (ancien tutoriel de Walt) : objectif en haut à gauche, réplique en bas, écran de fin.

## Éditeur

- `Editor/InterfaceCacheeDansScene.cs` masque l'interface plein écran dans la vue Scene seulement (menu « Ranch > Interface dans la vue Scene » pour la remontrer).
- Les images des produits du magasin sont des photos des objets prises à la construction (`Genere/Icones`).
