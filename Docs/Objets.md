# Objets du joueur : types d'inventaire, objets tenus, pose, lasso, cigarette

Dossier : `Assets/Ranch/Scripts/Objets/` (`ObjetAPoser` (+ `TypeObjet`, `IObjetInventaire`), `ObjetTenu`, `Panier`,
`SacGraines`, `Cigarette`, `Lasso`, `CordeSimulee`, `ICibleLasso`, `PoseObjets`, `Fantome`).
Prefabs : `Prefabs/Objets/` (Seau, Bonbonne, Brouette, Panier, SacGraines5kg/10kg/20kg, Cigarette, Lasso).
Relu le 2026-10-16.

## Les types

- `TypeObjet` : Seau, Bonbonne, Brouette, BrouetteMoyenne, AbreuvoirDouble, AbreuvoirSource, GrandRatelier, Terrain,
  AbreuvoirSimple, Panier, SacGraines5, SacGraines10, SacGraines20, AbreuvoirPouleSimple/Moyen/Grand,
  MangeoireSimple/Moyenne/Grande, Cigarette, Lasso. **Toujours ajouter à la fin** (les scènes enregistrent le numéro ;
  la sauvegarde enregistre le nom).
- `IObjetInventaire` : `Type`, `Niveau` (d'un terrain ; 0 sinon), `Sortir(mains)`, `Ranger()`.
- Trois familles :
  1. objets physiques avec leur script : `Recipient` (seau, bonbonne — voir `Eau.md`), `Brouette` (voir `Foin.md`),
     `ObjetTenu` (panier, sac, cigarette, lasso) ;
  2. `ObjetAPoser` : une simple valeur (type + niveau) qui n'existe dans le monde qu'une fois posée : abreuvoirs de
     pâturage et de poulailler, mangeoires de poulailler, grand râtelier. Rien n'est tenu : c'est `PoseObjets` qui
     montre où il ira ;
  3. le terrain : jamais dans l'inventaire (il attend dans la propriété, `ZoneRanch`, et s'installe au PC).
- `ObjetAPoser.Nom(type, niveau)` : le nom affiché de n'importe quel type.

## ObjetTenu — base de Panier, SacGraines, Cigarette, Lasso

- En main : enfant de la caméra à `positionEnMain`, **réglée sur le script** (jamais déduite de la place dans un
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
- `Lasso.Retient(boeuf)` : vrai si un lasso tient cette bête (on peut alors monter à cheval avec elle au bout).
- Dessin : deux LineRenderer dans le monde (boucle 36 points, corde 64 points). En l'air, forme calculée (goutte
  pincée, irrégularités, ondulation). Au sol : `CordeSimulee` (Verlet : gravité, frottement, raideur de la boucle,
  la corde ne s'étire pas, dégagement des obstacles par `Physics.ComputePenetration` avec une sonde SphereCollider
  « SondeCorde » en trigger, couche Ignore Raycast).
- `ICibleLasso` : `Nom`, `transform`, `PeutEtreAttrapee`, `Attraper(mains, lasso)`, `TenueAuLasso(mains, lasso)`,
  `EnleverLeLasso(mains)`. Implémenté par `Boeuf` (libre, pas sauvage) et `BeteSauvage` (sauvage).
- Prix `prixLasso` ; vendu au magasin de matériel ; modèle des lassos achetés = `Lasso.Tous[0]`.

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
