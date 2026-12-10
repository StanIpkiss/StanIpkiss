# Performances : ce qui fait baisser les FPS

Relu le 2026-12-09 (passe d'optimisation : points 1-10, 13, 14, 18 ; saccades de la carte de debug = la Hierarchy de l'éditeur) ; 2026-12-08 (audit complet : réglages de rendu + tout le code qui tourne à chaque image ; ombres raccourcies).
Source des chiffres : `Logs/Tests/performances.txt` du 2026-12-07 (outil « Mesurer les performances », carte principale, au ranch).

## À savoir sur la mesure du 2026-12-07

- Elle a été prise **avec la fenêtre [F8] ouverte** : à elle seule, la fenêtre coûtait 25 ms et 2,5 Mo alloués par image, et elle a
  causé les deux images à 2 s. La moyenne (46 ms, 22 i/s) est donc fausse ; la **médiane (18 ms, 55 i/s)** est plus proche du jeu.
  → **À refaire [F8] fermé**, puis une fois en ville (PNJ, voitures).
- « Objets qui projettent une ombre : 0 » est faux : ce compteur Unity ne marche pas en URP.
- `GetComponentNullErrorMessage` (un `GetComponent` qui ne trouve rien) n'alloue que dans l'éditeur ; le reste est valable en jeu.

## En cours (2026-12-08) : le rendu d'abord

- Étape 1 : mesurer chaque réglage au même endroit, outil « Comparer les réglages de rendu » (`Docs/Outils.md`) →
  `Logs/Tests/comparaison_rendu.txt`, au ranch puis en ville.
- **1re série (2026-12-08, carte principale)**, gain sur le temps d'image, ranch (23 ms, 43 i/s) / ville (17,6 ms, 57 i/s). Le jeu est
  limité par le **processeur** (CPU jeu 21 / 16 ms, carte graphique 11 / 13 ms) :
  - sans arbres du terrain : **+9,9 / +4,3 ms** (le CPU du jeu passe de 20,7 à 11,2 ms au ranch) ; arbres à 400 m : rien (à comprendre) ;
  - ombres à 150 m : **+4,6 / +2,0 ms** ; à 250 m : +2,2 / +0,6 ; sans ombres : +6,8 / +3,3 ;
  - sans herbe : +3,3 / +0,8 ms ;
  - **rien à gagner** : SSAO (demi-résolution ou coupé), lissage SMAA, ombres douces moyennes, vue à 1000 m → on les garde.
    (Au ranch, « sans SSAO » et « sans SMAA » ont donné 57 ms : à-coup de l'éditeur qui compile les variantes de shader, pas un vrai coût.)
- **2e série** (ranch 23,7 ms = 42 i/s / ville 18,3 ms = 55 i/s) :
  - sans les arbres des collines (3 072 hors zone) : +3,5 / +1,6 ms ; sans aucun arbre : +11,1 / +5,0 ms ;
  - ombres 150 m 4 tranches : +6,7 / +3,5 ; **150 m 2 tranches : +6,9 / +2,7** ; 200 m 3 tranches : +5,8 / +3,2 ; sans ombres : +8,0 / +4,1 ;
  - collines sans arbres + ombres 150 m 2 tranches : **+8,4 / +4,0 ms → 65 / 70 i/s** (mieux que « sans ombres »).
  - Arbres : 5 666 dans la zone jouable (ou à moins de 20 m du bord), 3 072 dans les collines (740 à 20-60 m du bord, 1 119 à 60-150 m,
    1 213 plus loin).
- **Étape 2 faite (2026-12-08)** : `PC_RPAsset` ombres **1 500 m / 4 tranches → 150 m / 2 tranches** (1re tranche 0,4 = 60 m, comme avant :
  même netteté près du joueur ; 2e tranche 60-150 m, un peu plus nette qu'avant), fondu de fin `m_CascadeBorder` 0,108 → 0,2 (30 m).
  Au-delà de 150 m, plus d'ombres portées. Ancien fichier : `Sauvegardes/Rendu-avant-ombres_<date>/PC_RPAsset.asset`.
  Si c'est trop court à l'œil : 200 m en 3 tranches (0,3 ; 0,6) coûte ~1 ms de plus.
- Étape 3 : faux arbres **seulement dans les collines hors de la zone de jeu** (Benjamin : « pas dans la map au centre »).
  Benjamin : « on enlève tous les arbres des collines » non jouables, et on essaie des effets de feuillage beaux et pas chers.
  En essai : « TOUT LANCER : la forêt des collines » (faux sapins fusionnés, canopée en relief ; `Docs/Exterieur.md` « Forêt des collines »).
  **Choisi** : faux sapins fusionnés au pied (20-150 m du bord), canopée au-delà ; canopée retouchée (couleurs, lisière), à revoir en essai.
  Mesure dans la scène d'essai (2026-12-08, vue « en l'air », 4 257 sapins dont 1 402 des collines) : vrais sapins 6,2 ms (7 796 batches) ;
  faux sapins partout 5,3 ms (5 756) ; faux sapins + canopée 5,3 ms (5 683) ; sans arbres 4,9 ms (5 406). Les faux sapins gardent ~70 % du
  gain d'une colline nue ; la canopée ne coûte ni plus ni moins que les faux sapins au loin : choix au visuel.
  **Fait (2026-12-08)** : « Forêt des collines : poser » (sapins des collines dessinés en série, canopée, beaucoup plus de sapins plantés ;
  `Docs/Exterieur.md`). **Validé par Benjamin.** 3 072 sapins retirés du terrain, 13 808 plantés : 5 770 au pied en série, 11 110 en canopée ;
  posée dans CartePrincipale, CarteDebug, CartePrincipaleBoucle, Tutoriel. Gain sur la carte pas encore mesuré.

- Étape 4 (2026-12-08, Benjamin : « tu peux optimiser ? » → « arbres de la zone ») : outil « Arbres de la zone : dessiner en série »
  (`Docs/Exterieur.md`). Attendu : ~6 ms au ranch (« sans arbres » +9,9 ms, dont collines +3,5). **À poser et mesurer** (« Comparer les
  réglages de rendu », 3e série, référence à comparer aux 23,7 ms / 18,3 ms de la 2e série).

## 1. Rendu (carte graphique) — le plus gros

| Quoi | Valeur actuelle | Où |
|---|---|---|
| Distance des ombres | ~~1 500 m, 4 cascades~~ → **150 m, 2 cascades** (2026-12-08), carte 4096, ombres douces | `Assets/Settings/PC_RPAsset.asset` |
| Ombres des lumières d'appoint | activées | idem |
| SSAO (ombrage d'ambiance) | actif, plein écran : **mesuré, ne coûte rien**, gardé | `Assets/Settings/PC_Renderer.asset` |
| Draw calls | **12 580 batches**, 334 SetPass, **5,2 M triangles** par image | mesure |
| Distance de vue | 2 200 m (`Ambiance.distanceVue`) | `Meteo/Ambiance.cs:35` |
| Arbres du terrain | distance 5 000 m, 5 269 arbres dont le vent est mis à jour chaque image | `QualitySettings` (terrainTreeDistance) |
| Occlusion culling | **pas calculé** (ce qui est caché derrière un bâtiment est quand même dessiné) | `CartePrincipale.unity` |
| GPU Resident Drawer (Unity 6) | coupé (il regroupe les objets identiques, utile avec 6 600 prefabs posés) | `PC_RPAsset.asset` |
| Canvas actifs | 99 | prefabs de scène (pancartes, menus PNJ) |

## 2. PNJ (27 dans la scène, 37 Animator, 268 maillages animés)

- **Tous animés même invisibles** : `ApparencePnj.cs:111` et `:152` forcent `AlwaysAnimate` (contournement du 2026-11-09 : les pièces arrivent
  après le démarrage). Un PNJ à 300 m fait tourner Animator, `CorpsPnj`, `RegardConversation`, `MorphologiePnj`. Aucun « LOD » de logique.
- **~10 maillages animés par PNJ** (tête, haut, pantalon, chaussures, chapeau, cheveux, barbe, lunettes) : 10 draw calls et 10 skinnings
  par PNJ. Les fusionner en 1 maillage (2 avec le chapeau métal) : 268 → ~40.
- `MorphologiePnj.LateUpdate` (`:110-135`) : chaque image, réécrit l'échelle du modèle et de la tête (tout le squelette notifié) et pose
  5 blendshapes par pièce en cherchant leur nom (~1 350 appels par image) ; si la forme manque, boucle sur les noms avec une chaîne
  allouée. Les valeurs ne changent jamais après le tirage → une seule fois suffit (et les blendshapes coûtent aussi en GPU).
- `OrientationPnj.cs:67` (`MarchePnj.Regler`, chaque image par PNJ qui bouge ou est assis) : `animator.parameters` copie tout le tableau
  des paramètres + lambda.
- `CorpsPnj.cs:511` → `GestePnj.Occupe` : `GetComponentInChildren<Animator>` + `GetComponent<GestePnj>` (null presque toujours), chaque image.
- `CorpsPnj.cs:346` : chaque PNJ qui marche parcourt toutes les portes chaque image ; raycast de sol chaque image (`:399`).
- `CerveauPnj.cs:394`, `FlanerPnj.cs:61` : 3 recherches de composants chaque image (avant même le test de la pause).
- `TemoinPnj.cs:161` : les 22 témoins font leur tick de 0,2 s **dans la même image** (pas de décalage) ; `foreach` qui alloue.
- `CerveauPnj.cs:73` : `journal = true` par défaut, construit des listes et des textes à chaque décision, même en jeu.
- `ConducteurPnj.cs:184,210`, `PiloteVehicule.cs:98,106` : textes et lambdas créés chaque image par voiture.
- `PiloteVehicule.cs:458-484` (`DevantLibre`) : 5 à 14 `OverlapBox` par voiture et par image + `GetComponent` sur chaque collider touché.

## 3. Recherche de chemin (`Employes/Chemin.cs`) — les saccades

- 2026-12-08 : attaque des saccades. D'abord la mesure en jeu (outil « Mesurer les saccades », `Logs/Tests/saccades.txt`) ;
  `Chemin.Trouver` a son marqueur du Profiler pour se voir avec son appelant.
- 1re mesure (carte principale, 60 s) : 48 images/s, 15 saccades. Les coupables et leur correction (à re-mesurer) :
  - **1re ouverture d'un commerce : 720 ms** (`MenuCommerce.Decouper`, le détourage des images des produits, ReadPixels pour chacune).
    → `MenuMagasin.Start` détoure les images en avance (une toutes les 0,1 s, 4 à 10 s après le chargement) ; seulement la zone
    de l'image est recopiée ; sprite en `FullRect` (plus de contour calculé).
  - **`CommandesBetes` : 55 ms toutes les ~19 s** : le lieu « Parc d'engraissement » (absent de la carte) recherché par son nom dans
    toute la scène toutes les 10 s. → un lieu introuvable n'est recherché qu'après le chargement d'une scène ; les repères
    « Livraison des bêtes » une fois par scène.
  - **`PatrouilleClan.MarcherVers` : jusqu'à 12 recherches de chemin dans une image (37 ms)** : les hommes de main se barraient la
    route entre eux. → `Chemin.Gene` : un homme de main est « ce qui bouge » (comme employés, bêtes, joueur) ; la nature de chaque
    collider est retenue le temps d'une image (`TryGetComponent`) ; les tableaux de la grille sont gardés d'une recherche à l'autre.
  - Pas touchés (une seule fois, ou éditeur seulement) : compilation à la volée de `Interaction` au 1er dialogue (62 ms, éditeur),
    police TMP qui ajoute des caractères (42 ms), arrivée d'une patrouille (`PatrouillesClans`, 12 ms).

- **2e mesure (2026-12-09, carte de debug, 43 s)** : 36 images/s (médiane 25,9 ms, contre 19,5 sur la carte principale), 107 saccades
  dont **94 de l'éditeur** (`EditorLoop` 65-100 ms : pas le jeu ; 10 seulement sur la carte principale). Le jeu :
  - `Salissure.Update` **4,8 ms à chaque image** (5 chevaux d'essai) → corrigé (`Docs/Lavage.md`), à re-mesurer ;
  - `EcranTelephone.Update` 123 ms à l'ouverture d'une page (contacts : taille de texte automatique retirée des noms) ;
  - `PatrouilleClan` : `Chemin.Trouver` (6 saccades, jusqu'à 29 ms ; connu, plus bas) ; `RessortsCrins` 64 ms deux fois (réveil
    des crinières d'un cheval proche) : pas touchés.
  - Les 94 saccades « éditeur » : piste (pas mesurée dans l'éditeur) : la fenêtre « Outils et debug » ouverte sur l'onglet **Tester**
    (d'où partent les « TOUT LANCER ») se redessinait en entier 10 fois par seconde pendant le Play. Corrigé : une fois par seconde, et
    seulement s'il y a un PNJ conducteur en route. À re-mesurer.
- **3e mesure (2026-12-09 14:22, carte de debug, 30 s)** : 32 images/s (médiane 28,3 ms), 86 saccades dont 61 « éditeur » (surtout
  les 3 premières secondes, et `Profiler.CollectUIStats` : la mesure elle-même qui compte l'interface). `Salissure` a disparu de la
  liste (corrigé). **Coupable du jeu : le téléphone**, `EcranTelephone.Update` 125 à 160 ms à l'ouverture d'une page, 4 fois en 30 s.
  Étiquettes du Profiler posées par page (`Telephone.Contacts`, `.Commandes`, `.Conversation`, `.Carte`, `.Taches`, `.Reputation`,
  `.Pastilles`, `.Construire`) : la prochaine mesure dit laquelle.
- **Cause trouvée dans le code (2026-12-09, Benjamin : « cherche ce qui va pas, je vais pas faire des tests à chaque fois »)** : le temps
  était « propre » à `EcranTelephone.Update` (du code C#, pas Unity) = la boucle de `StyleRanch.Forme`, qui **dessine pixel par pixel**
  une texture à 3 pixels par unité **pour chaque taille différente** d'élément arrondi. Chaque bulle de message a sa taille (~700 × 200
  pixels chacune, plusieurs par conversation), chaque étiquette de lieu de la carte sa largeur, la coque 1 000 × 1 700 pixels (et plus
  grande couchée pour la carte), refaites à chaque Play. → `StyleRanch.PoserRelief` : **une petite texture étirée en 9 tranches**
  (image identique : on n'étire que les colonnes loin du bord) ; branché sur les bulles, les cartes des commandes, la coque, la fiche
  et les étiquettes de la carte. Reste à faire si besoin : les autres interfaces appellent encore `Relief` à leur taille (une fois chacune).
- **Toujours lent après ça (2026-12-09, Benjamin : « 20-30 FPS », « ça va que dans la carte debug »)**. Ce que disent les mesures :
  les à-coups de la carte de debug sont surtout **l'éditeur de Unity** (`EditorLoop` 60-100 ms : 94 sur 107 puis 61 sur 86, contre 10
  sur la carte principale), pas le jeu ; et l'image ordinaire coûte 26-28 ms (19,5 sur la carte principale), sans qu'on sache encore
  quoi (la mesure ne détaillait que les à-coups, et pas l'éditeur). Trouvé dans le code : `InterfaceCacheeDansScene` (éditeur) parcourait
  toute la scène à **chaque** changement de la hiérarchie et recachait toutes les interfaces (avec leurs enfants) dès qu'il y en avait
  une de plus ; en Play, la hiérarchie change sans arrêt → corrigé : au plus une fois toutes les 2 s en Play. La mesure détaille
  maintenant l'éditeur et l'image ordinaire, et se lance seule au prochain Play (`Docs/Outils.md`) : une seule mesure pour tout voir.
- **[F6] (téléphone + missions coupés) : aucun changement** (Benjamin, 2026-12-09). **4e mesure (14:35, carte de debug, 12 s, éditeur
  détaillé)** : 31 images/s, médiane 29,5 ms. **Coupable des à-coups : la fenêtre Hierarchy de Unity**, `Search Engine Classic (Scene)
  ← SceneHierarchyWindow.FetchData` : **56 ms à chaque fois, toutes les ~1,2 s** (10 fois en 12 s) : la Hiérarchie refait sa recherche
  dans toute la scène à chaque changement (une recherche tapée dans son champ, ou la Hiérarchie dépliée sur une carte pleine d'objets).
  Pas le jeu : ça n'existe pas dans le jeu final. Aussi : la fenêtre [F8] ouverte (~3-5 ms par image, 26 ms au clic). Le jeu lui-même
  (scripts) est petit dans l'image ordinaire ; le reste est le rendu.
- **Passe d'optimisation (2026-12-09, Benjamin : « même dans la carte principale on descend à 35 fps » ; rapport de l'agent, points
  validés « 1-10, 13, 14, 18 »)**. Mesure de départ (`performances.txt` 14:43, carte principale, ranch) : 20 ms par image dans
  l'éditeur (rendu ~10 ms, 9 941 batches ; scripts 2,5-3 ms ; éditeur ~3 ms).
  - **14, sondes de lumière** : aucune scène n'a de sondes cuites (0 `LightProbeGroup`, système classique) → `SondesLumiere`
    (`Scripts/Systeme`) passe les objets en « Off » au chargement (et 5 s après), et les sapins en série (`ForetDesCollines`) aussi.
    Même lumière (avec « Off », Unity donne la sonde ambiante au shader, celle que « Blend Probes » prend sans sondes). Rien dans les
    scènes ni les prefabs ; si on cuit des sondes un jour, tout repasse en « Blend Probes » seul. Avant : 12 899 recherches par image.
  - **13, occlusion** : outil « Occlusion : marquer et calculer » (`Editor/Migrations/OcclusionCarte.cs`, à lancer sur la carte
    principale puis la carte de debug) : copie de la scène, objets fixes marqués (gros objets opaques = « cachent » ; jamais ce qui
    bouge, s'ouvre, se prend, vit, les interfaces, le verre), relief compris ; calcul en arrière-plan (plus petit objet qui cache 10 m,
    trou 0,5 m) ; bilan `Logs/Tests/occlusion.txt`. « Occlusion : retirer le calcul » l'efface.
    1er calcul (carte principale, 4,4 min) : 15 775 objets marqués dont 5 243 qui cachent, relief compris : **188 Mo de données** (trop
    gros pour GitHub, gardé hors du commit ; lu en jeu à chaque image), gain « correct mais sans plus ». **2e version** de l'outil : seuls
    les objets de 8 m et plus cachent, le relief ne cache plus, cellules de 25 m, trous de 1 m ; taille du fichier écrite dans le bilan. À relancer.
  - **1-10, code (même comportement, même image)** :
    1. `MorphologiePnj` : indices des formes mémorisés, poids poussés sur changement (et toutes les ~1 s, décalé par PNJ, au cas où
       un clip les remettrait à 0), échelles écrites seulement si elles diffèrent ;
    2. `MarchePnj.Regler` (`OrientationPnj`) : « a le paramètre Avant » mémorisé par contrôleur, plus de copie d'`animator.parameters` ;
    3. [F11] `Signalement` et [F8] `DebugJeu` : dessinés par `DessinIMGUI`, allumé seulement fenêtre ouverte (touches lues dans Update) ;
    4. `Boussole` (texte et activation de la mission) et l'heure du téléphone : écrits seulement s'ils changent ;
    5. patrouilles : hommes de main créés un par image (`PatrouilleClan.CreerHommesParImage`, la garde de livraison reste immédiate) ;
       liste des commerces gardée 30 s (`PatrouillesClans`) ;
    6. `HommeDeMain` : une recherche de chemin par image pour tous (sinon il part tout droit vers son but quelques images, le vrai chemin
       suit) ; `Chemin.SolideFixe` gardé 1,5 s au lieu d'une image ;
    7. `RessortsCrins` : préparation des crins faite en avance (un cheval par image), plus à la première approche ;
    8. `Nourriture.Lot.Teinter` : visuel et couleur mémorisés (`[NonSerialized]`, sauvegarde inchangée) ;
    9. `Source` / `PointEauMiniJeu` : tableaux réutilisés, filet pas redessiné invisible et sans seau ;
    10. `Paturage` (couleur du sol), `ConducteurPnj` (texte `Detail` fait à la lecture), `CorpsPnj` (`GestePnj` mémorisé), `TerrainJeu`
       (colliders gardés jusqu'au chargement suivant), `Employe` (« pas de PC » gardé 5 s), `Renommee`/`StatutSocial` (joueur mémorisé),
       `InventaireJoueur` (pastilles et compteurs mis en cache).
    Pas mesuré ni essayé en jeu.
  - **18, interfaces dans le monde** : vérifié, rien à faire : aucun des 34 prefabs à canvas monde n'a de `GraphicRaycaster` (un seul
    dans la carte) ; leurs textes ne coûtent donc rien aux clics. Les 0,13 ms d'`EventSystem` viennent des écrans cliquables.
- **Compteur FPS** (2026-12-09) : `CompteurFps` (`Scripts/Systeme`), en haut à gauche dans l'éditeur et les versions de développement :
  images par seconde, ms par image, pire image de la dernière seconde ; [F7] le cache ou le remontre.

- Une recherche alloue jusqu'à **3,5 Mo** (grille de 250 000 cases) et fait un `OverlapCapsule` par case explorée (jusqu'à 40 000) :
  449 par image en moyenne, **85 ms** dans une image. `Gene` (`:209`) fait un `GetComponent<SolMarchable>` qui échoue presque toujours.
- Appelée trop souvent :
  - `CerveauPnj.cs:755-757` : jusqu'à ~18 recherches dans la même image ; décisions toutes les 1,5 s sans décalage entre PNJ (`:48`).
  - `FlanerPnj.cs:101`, `CerveauPnj.cs:910` : jusqu'à 6 essais chacun.
  - `PatrouilleClan.cs:244, 319, 857, 1074` : les hommes de main sont ré-ordonnés toutes les 0,25 à 0,5 s pendant une poursuite.
  - `VolDeBetes.cs:475, 601` : chargeur et guetteur ré-ordonnés toutes les 0,25 s même déjà en route.
  - `CommandesOeufs.cs:304-321` (`EntreeArriere`) : jusqu'à 5 recherches dans la même image à l'acceptation d'une commande.
  - `Employe.cs:1763-1808` : jusqu'à 9 essais quand une bête barre la route ; `Ignores()` alloue un tableau à chaque appel.

## 4. Recherches dans toute la scène (pics de 30 à 40 ms)

- ~~`CommandesOeufs.cs:184, 263, 298` : `FindObjectsByType<Transform>` (**tous** les objets de la carte) + `ToLowerInvariant` sur chaque nom,
  sans mémoire. Appelé à chaque offre, toutes les 2 s par `BureauDuComte.cs:155`, chaque seconde si un lieu est introuvable.~~
  **Corrigé le 2026-12-09** (Benjamin : « ça bug encore trop à cause des messages ») : `CommandesOeufs.Lieu`, recherche commune qui retient
  le lieu trouvé (tant que l'objet existe) ; introuvable : recherché de nouveau à une nouvelle scène ou au bout de 60 s. Aussi pour le
  bâtiment du bureau du comté (cherché plusieurs fois par image dans [F8]). Il ne reste que le repère « Livraison arrière » (une fois par
  client, gardé). Pas mesuré.
- `Employe.cs:575-584` (`Poste`) : `FindObjectsByType<PosteDeGestion>` 2 fois par seconde **par habitant** tant qu'il n'y a pas de PC
  (un `Employe` est posé sur chaque habitant sans métier). `PointAttente` calculé même pour ceux qui ne sont pas embauchés.
- `TerrainJeu.cs:43-46` : `FindObjectsByType<TerrainCollider>` toutes les 5 s.
- `QuadFoin.cs:40` (chaque image en chargement), `TuyauCiterne.cs:122` (chaque image, tuyau en main), `VolReed.cs:229-253` (2 par
  image tant que le chef est introuvable), `VueTachesPC.cs:860-907` (PC ouvert), `PatrouillesClans.cs:296` (4 toutes les 8 s).
- `Renommee.cs:83-91`, `StatutSocial.cs:85-93` : `De(null)` fait un `FindAnyObjectByType<Joueur>` à chaque appel.

## 5. Scripts qui travaillent pour rien à chaque image

- ~~`TelephoneJoueur.cs:325` : chaque image, relit tous les messages de tous les contacts (copies de listes, `Split`) pour savoir s'il y a un non-lu.~~
  **Corrigé le 2026-12-09** (Benjamin : la carte de debug ramait, téléphone plein de contacts et de messages) : `Docs/Telephone.md`. Pas mesuré.
- `Nourriture.cs:95-99` (`Teinter`) : chaque image tant qu'il y a du foin (râtelier, grange, brouette, camionnette, quad, mangeoire,
  fourche) : `GetComponentsInChildren` + **`renderer.material`** (crée une copie du matériau à chaque rendu, jamais détruite, casse le regroupement).
- `Source.cs:69-193` (via `MiniJeu.cs:136`) : jet d'eau recalculé chaque image partout sur la carte, même loin ; tableaux neufs (`PointEauMiniJeu.cs:163`).
- `PiloteTrajet.cs:129-195`, `EvitementVehicule.cs:33-41`, `PilotePoursuite.cs:191-231` : comme `DevantLibre` (série d'`OverlapBox` + `GetComponent`).
- `CommerceAVendre.Personnel.cs:104-122`, `.Clients.cs:73-141` : chaque commerce acheté, chaque image : liste + tri (`RecetteParSemaine`), textes.
- `Boussole.cs:239-289` : textes traduits, `new Tache`, `SetActive`, couleurs réécrites chaque image (reconstruit le Canvas du HUD).
- `CycleJourNuit.cs:67-100`, `Ambiance.cs:44-56` : lumière ambiante et brouillard réécrits chaque image (recalcul de l'éclairage ambiant).
- `Bovin.cs:646-698` : 9 `SphereCast` par image et par vache rabattue + boucles sur toutes les vaches.
- `Cheval.cs:2041-2062` (BoxCast + `GetComponentInParent` par impact), `:1550-1563` (`GetComponentsInChildren` en mangeant).
- `MorphologieCheval.cs:49-55` : blendshapes réécrits chaque image, même à 0.
- `Recipient.cs:267-352` : surface d'eau de chaque seau/bonbonne posé recalculée chaque image, même immobile.
- `InventaireJoueur.cs:332-376` : 6 cases rafraîchies chaque image (`Transform.Find`, `GetComponentInChildren`, texte).
- `Poule.cs:799, 936, 986`, `PorteBox.cs:53-60`, `ZoneRanch.cs:23-63`, `Objectifs.cs:221-253`, `CarteTelephone.cs:694-762`,
  `EcranTelephone.cs:385-446`, `Paturage.cs:380` (`material.color` chaque image), `Barriere.cs:125`, `Abreuvoir.cs:260`,
  `PoussiereSable.cs:121`, `Signalement.cs:89` (`OnGUI` permanent), `Employe.cs:443-1768` (conditions recalculées chaque image) : petits coûts.
- `CarteDessinee.cs:78-284` : la **première ouverture** de la carte (téléphone, agence) alloue ~45 Mo et fait 30 720 raycasts par image pendant ~53 images.

## 6. Debug seulement (éditeur et builds de dev, pas le jeu final)

- Fenêtre [F8] : `EssaiAchatCommerce.cs:239-397`, `CommandesOeufs.cs:813-842`, `CommandesBetes.cs:857-891`, `BureauDuComte.cs:243-253`,
  `MarcheViande.cs:484`, `BoucleClans.cs:526` recalculent tout à chaque appel d'`OnGUI` (plusieurs fois par image). 25 ms et 2,5 Mo par image.
- `TerritoireClan.cs:122` : 11 instances lisent le clavier chaque image en build de dev.
