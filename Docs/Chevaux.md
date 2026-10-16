# Chevaux : monter, allures, sauts

Dossier : `Assets/Ranch/Scripts/Chevaux/` (`Cheval`, `AnimationCheval`, `ObstacleSaut`).
Prefabs : `Prefabs/Chevaux/Cheval` (Cheval + AnimationCheval + BeteSauvage), `Prefabs/Chevaux/Carriere` (sol de sable
avec `SolPoussiereux`, lisses de 1,4 m, un cavaletti de 45 cm et un vertical de 95 cm, chacun avec `ObstacleSaut`).
Générateur : `Editor/ConstructeurChevaux.cs` ; posés dans le bac à sable (migration `AjoutCarriereCheval`).
Relu le 2026-10-16.

## Cheval

- **Monter** : [E] « Monter sur… » (refusé avec la brouette, une poule, le tuyau, ou une bête au licol — sauf si elle
  est tenue au lasso : on l'emmène). Monter et descendre : un petit arc en `dureeMontee`. Le CharacterController du
  joueur est coupé et les colliders de ce qu'il porte sont ignorés par le corps du cheval.
- **Commandes** (lues dans `Cheval.Update`) :
  - [Z] le pas ; [Z] deux fois vite (`delaiDoubleAppui`) le trot, gardé tant que [Z] est tenu ;
  - [Maj] + [Z] le galop, après `delaiReaction` (0,5 s), avec un « élan » : accélération × (1 + `pousseeElan`), regard
    rejeté en arrière (`reculElan`), champ de vision qui s'ouvre (`champElan`) ; [Maj] lâché = retour à l'allure
    d'avant ;
  - lâcher [Z] : il ralentit sur son élan (`ralentissement`) ; [S] le freine (`freinage`) puis le fait reculer ;
  - [Q]/[D] tournent (degrés/s interpolés entre les allures, lissés par `douceurVirage`) ;
  - [Espace] saute, au sol et au-dessus de `vitesseMinSaut` (hauteur 1,3 m au galop, un quart de moins au trot : le
    vertical passe au galop, le cavaletti dès le trot, la lice jamais).
- **Allures** : tableau `allures` (Pas 1,8 m/s, Trot 4, Galop 9, avec leur virage).
- **Obstacles** : un BoxCast devant le poitrail (ou derrière la croupe en reculant) limite la vitesse pour s'arrêter
  à `margeObstacle` d'un mur ou d'une clôture, sauf la barre d'un `ObstacleSaut` (au cavalier de sauter). Bloqué de
  côté : il perd sa vitesse.
- **Descendre** : seulement au sol et sous `vitesseMaxDescente` ; à gauche, sinon à droite, sinon derrière (première
  place libre, CheckCapsule).
- **Le cavalier** (LateUpdate, après l'animation) : posé aux `yeuxCavalier` (enfant du modèle, ils suivent le dos)
  moins `Joueur.HauteurYeux` ; il tourne avec le cheval et regarde librement ; il reçoit une part du tangage et du
  roulis (`suiviTangage`, `suiviRoulis`) et du champ de vision au galop (`TangagePorte`, `RoulisPorte`, `ChampPorte`).
- `Consigne` : les commandes, affichées seulement à l'arrêt.
- **Sauvage** : `BeteSauvage` le mène ; `Vitesse`/`VitesseLacet` viennent alors d'elle (l'animation galope) ;
  maîtrisé → il se laisse monter, rien ne reste au bout de la corde. Devenu sauvage en Play : le cavalier est posé à
  terre.
- Détails : `corps.minMoveDistance = 0` (sinon, à haut FPS, il ne partirait jamais au pas) ; `PoserAuSol()` au
  lancement (le sable de la carrière dépasse de 5 cm).

## AnimationCheval — le mouvement, calculé

- Pas d'animation faite à la main. Une `Foulee` par allure (longueur, balancement des jambes, pli des genoux, rebond
  du dos, bascule, hochement de tête) ; les allures se mélangent selon la vitesse.
- Décalage des jambes : pas en 4 temps, trot en diagonales, galop en 3 temps.
- Penché dans les virages (inclinaison physique × `penchementVirage`, max `roulisMax`), suit la pente (raycasts
  avant/arrière), se cabre en montant et plonge en descendant pendant un saut, jambes repliées en l'air, tassement à
  l'atterrissage.
- Poussière des sabots si le sol touché a un `SolPoussiereux` (sa couleur et sa quantité), plus forte au galop et à
  l'atterrissage.
- Donne `Tangage` et `Roulis` au cavalier. Appelée par `Cheval.LateUpdate` (`Animer(dt)`), pas par elle-même.

## ObstacleSaut

Deux chandeliers et une barre (Rigidbody cinématique). Le cheval la touche (`OnControllerColliderHit`) → `Renverser` :
physique activée, poussée selon sa vitesse, collision avec le cheval ignorée ; remise en place après
`dureeAvantRemise` (4 s).

## Pas encore fait

Pas de sauvegarde ; pas de besoins du cheval (faim, soins, écurie) ; le cheval n'existe que dans le bac à sable.
Priorité du chantier : la physique et le ressenti (mémoire « Chevaux »).
