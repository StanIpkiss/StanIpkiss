# Performances : ce qui fait baisser les FPS

Relu le 2026-12-08 (audit complet : réglages de rendu + tout le code qui tourne à chaque image ; ombres raccourcies, le reste pas encore corrigé).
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

- `CommandesOeufs.cs:184, 263, 298` : `FindObjectsByType<Transform>` (**tous** les objets de la carte) + `ToLowerInvariant` sur chaque nom,
  sans mémoire. Appelé à chaque offre, toutes les 2 s par `BureauDuComte.cs:155`, chaque seconde si un lieu est introuvable.
- `Employe.cs:575-584` (`Poste`) : `FindObjectsByType<PosteDeGestion>` 2 fois par seconde **par habitant** tant qu'il n'y a pas de PC
  (un `Employe` est posé sur chaque habitant sans métier). `PointAttente` calculé même pour ceux qui ne sont pas embauchés.
- `TerrainJeu.cs:43-46` : `FindObjectsByType<TerrainCollider>` toutes les 5 s.
- `QuadFoin.cs:40` (chaque image en chargement), `TuyauCiterne.cs:122` (chaque image, tuyau en main), `VolReed.cs:229-253` (2 par
  image tant que le chef est introuvable), `VueTachesPC.cs:860-907` (PC ouvert), `PatrouillesClans.cs:296` (4 toutes les 8 s).
- `Renommee.cs:83-91`, `StatutSocial.cs:85-93` : `De(null)` fait un `FindAnyObjectByType<Joueur>` à chaque appel.

## 5. Scripts qui travaillent pour rien à chaque image

- `TelephoneJoueur.cs:325` : chaque image, relit tous les messages de tous les contacts (copies de listes, `Split`) pour savoir s'il y a un non-lu.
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
