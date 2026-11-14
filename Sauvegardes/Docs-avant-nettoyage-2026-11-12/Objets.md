# Objets du joueur : types d'inventaire, objets tenus, pose, lasso, cigarette

Dossier : `Assets/Ranch/Scripts/Objets/` (`ObjetAPoser` (+ `TypeObjet`, `IObjetInventaire`), `ObjetTenu`, `Panier`,
`SacGraines`, `Cigarette`, `Lasso`, `CordeSimulee`, `ICibleLasso`, `PoseObjets`, `Fantome`).
Prefabs : `Prefabs/Objets/` (Seau, Bonbonne, Brouette, Panier, SacGraines5kg/10kg/20kg, Cigarette, Lasso).
Relu le 2026-10-26 (ajout : prise en main).

## Les types

- `TypeObjet` : Seau, Bonbonne, Brouette, BrouetteMoyenne, AbreuvoirDouble, AbreuvoirSource, GrandRatelier, Terrain,
  AbreuvoirSimple, Panier, SacGraines5, SacGraines10, SacGraines20, AbreuvoirPouleSimple/Moyen/Grand,
  MangeoireSimple/Moyenne/Grande, Cigarette, Lasso, Coffre/CoffrePetit/CoffreGrand, Selle, TuyauArrosage, Brosse. **Toujours ajouter à la fin** (les scènes enregistrent le numéro ;
  la sauvegarde enregistre le nom).
- `IObjetInventaire` : `Type`, `Niveau` (d'un terrain ; 0 sinon), `Sortir(mains)`, `Ranger()`.
- Trois familles :
  1. objets physiques avec leur script : `Recipient` (seau, bonbonne — voir `Eau.md`), `Brouette` (voir `Foin.md`),
     `ObjetTenu` (panier, sac, cigarette, lasso, selle, pistolet du tuyau d'arrosage) ;
  2. `ObjetAPoser` : une simple valeur (type + niveau) qui n'existe dans le monde qu'une fois posée : abreuvoirs de
     pâturage et de poulailler, mangeoires de poulailler, grand râtelier. Rien n'est tenu : c'est `PoseObjets` qui
     montre où il ira ;
  3. le terrain : jamais dans l'inventaire (il attend dans la propriété, `ZoneRanch`, et s'installe au PC).
- `ObjetAPoser.Nom(type, niveau)` : le nom affiché de n'importe quel type.

## Prise en main : la main du corps sur l'objet tenu (2026-10-26)

Règle (CLAUDE.md) : un objet tenu est dans la main du joueur, il ne flotte pas devant la caméra. Méthode : l'objet garde sa place et ses gestes
(balancement, lasso qui tourne, lancer, versement), **la main vient sur lui** par cinématique inverse du bras.

- **`PriseEnMain`** (`Scripts/Objets/PriseEnMain.cs`, sur le prefab de l'objet) : `poignetDroit` (où va le poignet), `orienterDoigts` +
  `doigtsDroits` (vers où pointent les doigts : la main se referme sur l'objet), `deuxMains` + `poignetGauche`, dans le repère `repere`
  (vide : l'objet ; pas un sous-objet qui tourne). Sphères vertes / cyan dans la vue Scène quand l'objet est sélectionné.
- **`CorpsJoueur.MainsSurObjet`** (après les objets : `DefaultExecutionOrder(200)`) : prend la `PriseEnMain` active sous la caméra ; poids qui
  monte / descend en `lissageMains` (0,15 s) ; bras à deux segments (épaule -> coude -> poignet, coude vers `directionCoude`), puis la main
  tournée vers les doigts.
- **Point de tenue** (`Mains.PointDeTenue`, « Tenue des objets », enfant de la caméra) : les objets tenus s'y accrochent (`ObjetTenu.Sortir`).
  À zéro en temps normal ; si le poignet voulu est hors de portée (plus de 90 % du bras depuis l'épaule : objet loin devant, accroupi), le
  corps le rapproche de l'épaule juste assez (calculé sans le décalage actuel : pas de dérive ; 0,05 s de lissage). Mesuré : le lasso, réglé
  à 0,6 m devant les yeux, était à 0,68 m de l'épaule debout et 0,84 m accroupi pour un bras de 0,54 m.
- **Prise automatique** (aucun objet tenu ne flotte) : un objet tenu sous le point de tenue SANS `PriseEnMain` est pris par en dessous
  (poignet 4 cm sous sa boîte, doigts vers son centre), à deux mains s'il fait plus de 35 cm de large (une poule dans les bras). Le seau, la
  bonbonne (`Recipient.Sortir`) et la poule (`Poule.Prendre`) s'accrochent désormais au point de tenue, comme les `ObjetTenu`. Banc : seau,
  bonbonne, panier, sac 5 kg, cigarette : poignet à 0,3 cm au pire. Images : correct pour bonbonne, panier, sac (tenus contre la poitrine) ;
  le seau serait mieux par l'anse ; la CIGARETTE (placée près de la bouche) fait monter la main devant les yeux : à régler avec sa PriseEnMain.
- **Retours de Benjamin (captures, 2026-10-26)** et corrections : (1) la poule remplissait l'écran -> place dans les bras (0 ; −0,35 ; 0,55)
  -> (0 ; −0,6 ; 0,3) et sa `PriseEnMain` à deux mains (sous le ventre, doigts vers le haut du corps, main gauche en miroir), mesurée sur son
  MAILLAGE : la boîte du rendu animé est élargie (1,1 m de large au lieu de 0,31), ce qui faussait la prise automatique (elle prend aussi la
  boîte du maillage désormais) ; en vue à la première personne, seule sa crête dépasse en bas. (2) Hors de portée, le point de tenue RECULE
  d'abord (même hauteur) au lieu de remonter vers l'épaule (presque à hauteur des yeux : l'objet se collait à la caméra). (3) La main
  entièrement orientée (doigts vers l'objet ET pouce vers le joueur) : avec les doigts seuls, elle tournait autour d'eux quand le bras bougeait.
  (4) Le col en regardant ses pieds : `avanceRegardBas` 0,20 -> 0,30 (à 78°, on voit son torse, ses pieds et le lasso, plus le col).
- **Cigarette (2026-10-26, « la main est énorme »)** : au repos elle était à 11 cm devant les yeux (faite pour flotter seule) : la main se
  collait à la caméra. Au repos -> (0,16 ; −0,26 ; 0,38) ; sa `PriseEnMain` : poignet à droite et un peu sous elle, doigts vers elle (une v1,
  poignet juste dessous, faisait monter les doigts devant les yeux en la portant à la bouche). Banc : point le plus haut de la main à 5 % de la
  hauteur de l'écran au repos, 12 % à la bouche (poignet contre la joue, presque dans le plan de la caméra).
  Puis (« la main traverse la caméra en fumant », « la chaleur est trop imposante ») : à la bouche, la cigarette est un peu AVANCÉE devant les
  lèvres, `positionBouche` (0,004 ; −0,05 ; 0,055) -> (0,01 ; −0,085 ; 0,16) : la main reste devant le plan de coupe (point le plus proche
  9,1 cm, plan à 5 cm) et se voit en bas de l'écran (compromis : vue de dehors, la cigarette est à quelques centimètres des lèvres) ; prise
  (0,07 ; −0,025 ; −0,03). Braise : lumière 0,8 -> 0,25 au plus, portée 0,6 -> 0,3 m (elle colorait en rouge tout ce qui est près), éclat
  (`couleurBraise`, HDR) 4 -> 1,6 (halo). Puis la main cachait la cigarette en fumant : prise v4, les doigts passent SOUS elle (poignet
  (0,11 ; −0,022 ; 0), doigts vers (−0,02 ; −0,015 ; 0,02)) : banc, cigarette visible au-dessus de la main (haut à 20 % de l'écran, main à
  8 %). Puis « la main et la cigarette disparaissent par moments » : la boîte englobante du corps sortait du champ pendant que la main était
  au visage (100 images sur 108) et Unity cessait de le dessiner -> `updateWhenOffscreen` sur les maillages du corps (CorpsJoueur) : 0/108.
- **Seau et bonbonne par l'anse (2026-10-26)** : `PriseEnMain` posée par la migration sur `AnseHaut` (seau) et `Poignee` (bonbonne) : poignet
  5 cm au-dessus du haut de la poignée, doigts refermés dessus ; `positionEnMain` déduite pour que la main soit à hauteur de hanche, à droite
  (0,24 ; −0,72 ; 0,12 dans le repère de la caméra) : seau (0,24 ; −1,10 ; 0,12), bonbonne (0,24 ; −1,07 ; 0,20) ; pendus le long de la jambe.
  `Recipient.LateUpdate` : en main, il suit la DIRECTION du regard mais plus son inclinaison (en baissant les yeux, il passait devant, bras
  tendu). Banc `JoueurSeau` : poignet à 0 / 0,2 cm. Puis « la main tourne, il faudrait qu'elle reste fixe » : le pouce était orienté vers
  la CAMÉRA, donc la main tournait avec l'inclinaison du regard -> pouce vers l'arrière du CORPS, à l'horizontale (`CorpsJoueur.OrienterMain`,
  vaut pour tous les objets) ; banc : la main tourne de 0° entre un regard à 10° et à 70° vers le bas (seau et bonbonne). Non testé : les gestes pour puiser et verser (le récipient va alors dans le monde : la
  main suit l'anse).
- **Scénarios** : `JoueurSeau`, `JoueurLasso`, `JoueurCigarette`, `JoueurPoule` (ciblés : un objet) ; `JoueurObjets` (tout) seulement quand on touche à la
  partie commune (CorpsJoueur, point de tenue).
- **Buste** (`CorpsJoueur.TordreBuste`) : le buste prend l'écart entre la ligne des épaules (pose réelle après l'animation) et le regard
  (`torsionBuste` 1, `torsionMax` 90°) : à l'arrêt, les épaules suivent la souris, les jambes restent puis font leur pas de rotation.
  Mesuré, lasso en main : regard tourné de 40° -> coude déplacé de 0,6 cm vu de la caméra (11 cm sans la torsion) ; quart de tour à 360°/s ->
  8 cm au pire pendant le mouvement, 0,2 cm à la fin (27 cm sans).
- **Branchés** : le lasso (migration « Ranch > Migrations > Objets : prises en main (lasso) », `Editor/Migrations/AjoutPrisesEnMain.cs`, lancée
  seule une fois ; poignet 6 cm sous le bas du rouleau, doigts vers son centre : la main, verticale, le tient par le bas). À faire, un par un :
  seau, bonbonne, sac, panier, cigarette, selle, brosse, pistolet du tuyau, pancarte, poule, brouette (deux mains) ; puis le geste de ramasser
  (clips `Take_floor`, `Take_table_L/R`).
- **Banc** (dans l'éditeur de Benjamin) : `JoueurObjets` : le lasso en main, distance poignet–prise à chaque image : 0 cm à l'arrêt, en marchant,
  accroupi, en regardant en bas, 0,1 cm en sprint. Non testé : le lasso qui tourne au-dessus de la tête et le lancer (la main suit l'objet ;
  le point de tenue gère la portée).

## ObjetTenu — base de Panier, SacGraines, Cigarette, Lasso

- En main : enfant du point de tenue de la caméra (`Mains.PointDeTenue`, voir « Prise en main ») à `positionEnMain`, **réglée sur le script** (jamais déduite de la place dans un
  prefab : c'était la cause du bug « seau sur la tête »). `PlacerEnMain()` se surcharge (balancement, geste).
- Posé : `Poser(joueur)` (devant lui, au sol par raycast) ou `PoserA(position, rotY)` ; repris avec [E] (`Decrire` /
  `Interagir` → `Inventaire.Prendre`). `prise` : collider actif seulement quand il est posé.
- `Porter(main)` : tenu par un employé. `Ranger()` : caché, garde son contenu. `EnMain`, `EstPose`, `Image`, `Nom`.

### Panier
- `contenance` 6 œufs ; `oeufsVisibles` affichés selon `Oeufs`. `Recevoir(oeuf)` : l'œuf vole en courbe puis se
  pose (coroutine) ; `Places` compte aussi ceux en route ; `Plein`. `RetirerOeuf()` (vente), `RestaurerOeufs(n)`,
  `Copier()` (vide, rangé), `Ouverture`, `Bornes` (sert à savoir si le curseur est sur le panier).
- En main : balancement de marche ; les œufs glissent sur un ressort amorti selon l'accélération du panier
  (adhérence, petits sauts, roulis). `AuRamassage` : pendant le ramassage, le panier vient plus près et se redresse.
- Test : `remplirPourTester` + `oeufsTest`. Liste statique `Tous` (le premier sert de modèle aux nouveaux paniers).

### SacGraines
- Un prefab par taille, même script : `type` (SacGraines5/10/20), `graines` (fiche Nourriture), `contenance` (kg).
  Prix dans `ReglagesRanch.prixSacsGraines` (même ordre que `sacsGraines`).
- `Quantite`, `Vide`, `Retirer(kg)`, `RestaurerQuantite`, `Nouveau()` (copie pleine et rangée).
- `Ouvert` / `Ouvrir()` : le haut du sac (enfant « Repli ») est détaché une fois coupé ; `Ouverture` = d'où coulent
  les graines ; `Taille` = son BoxCollider.
- Vide après un versement : détruit (par `RemplissageMangeoire` ou par l'employé).

### Cigarette
- Clic gauche maintenu : portée à la bouche, elle se consume (`dureeTotale` 15 s), la braise s'attise (émission,
  lumière, fumée du bout), les poumons se remplissent (`poumons` 2,5 s). Relâché : fumée recrachée selon la bouffée.
  Finie : quitte l'inventaire et disparaît après le dernier crachat.
- `Reste` (1 neuve → 0), `RestaurerReste`, `Copier`. Liste `Toutes`. Aucun effet de jeu (ambiance).
- Pas utilisable pendant un geste, un menu, au volant, ni curseur libre.

### Lasso (+ CordeSimulee, ICibleLasso)
Utilisable à pied et à cheval (`[DefaultExecutionOrder(100)]` : après Cheval). États :

| État | Ce qui se passe | Sortie |
|---|---|---|
| Roule | rouleau en main | clic gauche (pas de bête déjà menée) → Tourne |
| Tourne | la boucle tourne au-dessus de la tête, la charge monte (`dureeCharge`) | relâché → Vole |
| Vole | boucle lancée vers le centre de l'écran (`vitesseLancer` selon la charge + élan de la main), gravité, corde limitée à `longueurCorde` (16 m) | bête sous la boucle → Attache ; sol → AuSol |
| AuSol | corde simulée posée au sol | clic → Enroule |
| Enroule | la main tire par à-coups, la boucle glisse vers le joueur | proche → Revient |
| Revient | la corde rentre dans le rouleau | → Roule |
| Attache | la boucle serre le cou d'une `ICibleLasso` | cible plus tenue → Enroule |

- En vol : SphereCast ; un sol assez large (3 appuis sur 4) la pose ; le dessus d'une barre la fait glisser à côté ;
  de côté, elle rebondit. Prise si une cible libre est à moins de `rayonPrise` du centre.
- Attaché : clic droit = `EnleverLeLasso` ; une bête sauvage qui se débat : chaque clic gauche = `Tirer()` (jauge dans
  le texte `Aide`). `ChangerDeCible(nouvelle)` : la bête sauvage maîtrisée laisse sa place à son espèce.
- **Sur un cheval** (2026-10-29, Benjamin : « le lasso doit correctement s'attacher au cou du cheval ») : la boucle serre son VRAI cou, celui du modèle
  animé, entre les os `neck_1` et `neck_2` (`placeSurLeCou` 0,6 : le milieu de l'encolure), dans le plan en travers du cou, sur son **profil réel**
  (36 rayons venus de dehors sur les triangles de la peau calculée depuis les os, `PeauAnimee`, plus `margeCou` 2 cm), remesuré toutes les 4 images
  (le cou se déforme quand il baisse la tête) ; nœud en haut. Erreurs corrigées en chemin : un cercle (le cou est haut et étroit) flottait de 10 cm ;
  les sommets seuls (épars en low poly) sous-estimaient le cou et la moitié de la boucle y entrait ; entre `neck_2` et la tête, elle était derrière la
  mâchoire. Les autres bêtes : un point fixe de leur repère (`CouDe`). Banc `LassoCouCheval` : 6 s de débat, 0 point de la boucle dans le cou sur 2 160,
  centre à 1,1 cm de l'axe du cou au plus ; image : la boucle collée au milieu de l'encolure, sous la crinière.
- `Lasso.Retient(bovin)` : vrai si un lasso tient cette bête (on peut alors monter à cheval avec elle au bout).
- **Le cheval peut tenir la corde** (2026-11-05, `CordeDeSelle`, `Education.md`) : le joueur vise la selle et y pose la corde : le lasso quitte l'inventaire et la bête reste au cheval ; `Attachee`, `Rattacher`.
- Dessin : deux LineRenderer dans le monde (boucle 36 points, corde 64 points). En l'air, forme calculée (goutte
  pincée, irrégularités, ondulation). Au sol : `CordeSimulee` (Verlet : gravité, frottement, raideur de la boucle,
  la corde ne s'étire pas, dégagement des obstacles par `Physics.ComputePenetration` avec une sonde SphereCollider
  « SondeCorde » en trigger, couche Ignore Raycast). `CordeSimulee.FixerFin(position)` tient le dernier point (utilisé par le tuyau
  d'arrosage, voir `Chevaux.md`, avec une « boucle » d'un seul point).
- `ICibleLasso` : `Nom`, `transform`, `PeutEtreAttrapee`, `Attraper(mains, lasso)`, `TenueAuLasso(mains, lasso)`,
  `EnleverLeLasso(mains)`. Implémenté par `Bovin` (libre, pas sauvage) et `BeteSauvage` (sauvage).
- Prix `prixLasso` ; vendu au magasin de matériel ; modèle des lassos achetés = `Lasso.Tous[0]`.

### Selle
Dans chaque box de l'écurie (voir `Chevaux.md`, « Entretien ») : on la prend, on la tient, [E] sur un cheval la lui met (`Selle.MettreSur`),
la touche de dépose sur un cheval sellé, mains vides, la reprend (`QuitterLeCheval`) ; depuis le 2026-10-29, aussi « Reprendre la selle » dans la roue du
cheval sellé (grisée si l'inventaire est plein). `Porteur` = le cheval qui la porte ; `Toutes`.
Elle retient sa place de départ (`RemettreAuBox`, utilisé par le chargement d'une sauvegarde). Non sauvegardée.

### Brosse

`Brosse` (prefab `Objets/Brosse`, un `ObjetTenu`) : la brosse du cheval, tenue poils vers l'avant. « Brosser » dans la roue d'actions d'un cheval lance le mini-jeu de lavage avec la brosse (`LavageCheval`), voir `Elevage.md`.

### Licol, Longe

`Licol` et `Longe` (prefabs `Objets/Licol`, `Objets/Longe`, des `ObjetTenu`) : le licol se met au cheval par un mini-jeu de mousquetons ; la longe s'attache
à son anneau du bas (même geste) et le cheval suit le joueur, retenu par une corde simulée de 1,5 m (`CordeSimulee`), qui part de la main droite du joueur.
Voir `Elevage.md` « Mini-jeu du licol » et « La longe ».

### TuyauArrosage
Le pistolet du tuyau d'arrosage de l'écurie (voir `Chevaux.md`, « Tuyau d'arrosage ») : accroché au poste de lavage, on le prend, on le tient, [E] sur un
cheval dans son box le lave (`Laver` → `LavageCheval`). [G] le pose au sol comme un autre objet tenu (`PoserA`, un peu relevé) ; on le range en [E] sur l'enrouleur (`RangementTuyau` → `RemettreAuPoste`). `AuPoste`,
`Masquer` (caché pendant le mini-jeu), `Tous`. Son tuyau est une corde simulée comme celle du lasso (`PosteLavage`). Non sauvegardé : au chargement d'une sauvegarde, il retourne au poste.

## PoseObjets (sur le joueur) — poser un ObjetAPoser

Quand l'objet en main est un `ObjetAPoser`, `Interaction` lui laisse la main (sauf si on vise un rangement).

- **Abreuvoir simple / double / relié à la source** : l'emprise (boîte des meshes du prefab) suit le regard au sol
  (pas de 0,5 m), contour vert ou rouge (LineRenderer), aperçu (`Fantome`), [R] tourne de 90°, [E] pose. Valide si
  les 4 coins sont dans un pâturage et rien de solide dessous (OverlapBox ; bêtes et joueur ignorés). Posé = une
  instance du prefab (`modeleSimple/Double/Source`) enfant du pâturage, vide : `AjouterAbreuvoir(...)` (aussi utilisé
  par la sauvegarde).
- **Abreuvoir ou mangeoire de poulailler** : pareil dans l'enclos d'un poulailler (pas de 0,1 m), modèle pris dans
  les réglages, posé par `Poulailler.AjouterAbreuvoir` / `AjouterMangeoire`.
- **Grand râtelier** : viser le râtelier (ou l'abreuvoir) d'un pâturage à moins de 4 m, [E] → `Ratelier.Ameliorer()`.
- `Modele(genre)` : le prefab de chaque sorte d'abreuvoir (le magasin s'en sert pour afficher les contenances).
- Le contour est recréé au lancement si son lien est perdu.

## Fantome

Copie visuelle d'un objet (MeshRenderer seulement, couche Ignore Raycast, sans ombres, sans collider), reconstruite
si la source change. Sert à l'aperçu de pose (PoseObjets) et au PC.
