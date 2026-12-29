# Objets du joueur : types d'inventaire, objets tenus, pose, lasso, cigarette

Dossier : `Assets/Ranch/Scripts/Objets/` (`ObjetAPoser` (+ `TypeObjet`, `IObjetInventaire`), `ObjetTenu`, `PriseEnMain`, `Panier`,
`SacGraines`, `Cigarette`, `Lasso`, `CordeSimulee`, `ICibleLasso`, `Selle`, `Brosse`, `Licol`, `Longe`, `TuyauArrosage`, `PoseObjets`, `Fantome`).
Prefabs : `Prefabs/Objets/` (Seau, Bonbonne, Brouette, Panier, SacGraines5kg/10kg/20kg, Cigarette, Lasso, Brosse, Licol, Longe, TuyauArrosage).
Relu le 2026-12-29 (lasso sur un tronc, faux et marteau de l'essai) ; 2026-12-23 (la mauvaise bête : au lasso et dans l'enclos, plus dans la remorque ; le reste relu le 2026-11-12).

**Lasso (2026-12-29)** : il prend aussi un tronc (`TroncRanch`, essai du ranch dans la forêt). Une cible peut dire où la boucle se serre : `IAttacheLasso`.

**Faux et marteau (2026-12-29, `OutilDuJoueur`, essai « Le ranch qui grandit »)** : clic gauche tenu, John fauche le champ devant lui ou monte le chantier. Prefabs `FauxDeJohn`, `MarteauDeJohn` ; pas vus en jeu.

## Les types

- `TypeObjet` : Seau, Bonbonne, Brouette, BrouetteMoyenne, AbreuvoirDouble, AbreuvoirSource, GrandRatelier, Terrain,
  AbreuvoirSimple, Panier, SacGraines5, SacGraines10, SacGraines20, AbreuvoirPouleSimple/Moyen/Grand,
  MangeoireSimple/Moyenne/Grande, Cigarette, Lasso, Coffre/CoffrePetit/CoffreGrand, Selle, TuyauArrosage, Brosse, Licol, Longe, Affaire,
  Pistolet (2026-11-30 : l'arme de poing, `Armes.md`).
  **Toujours ajouter à la fin** (les scènes enregistrent le numéro ; la sauvegarde enregistre le nom).
- `IObjetInventaire` : `Type`, `Niveau` (d'un terrain ; 0 sinon), `Sortir(mains)`, `Ranger()`.
- Trois familles :
  1. objets physiques avec leur script : `Recipient` (seau, bonbonne : `Eau.md`), `Brouette` (`Foin.md`), `ObjetTenu` (panier, sac, cigarette, lasso, selle, brosse, licol, longe, pistolet du tuyau) ;
  2. `ObjetAPoser` : une simple valeur (type + niveau) qui n'existe dans le monde qu'une fois posée (abreuvoirs de pâturage et de poulailler, mangeoires, grand râtelier) ; `PoseObjets` montre où il ira ;
  3. le terrain : jamais dans l'inventaire (il attend dans la propriété, `ZoneRanch`, et s'installe au PC).
- `ObjetAPoser.Nom(type, niveau)` : le nom affiché de n'importe quel type.

## Prise en main : la main du corps sur l'objet tenu

Règle (CLAUDE.md) : un objet tenu est dans la main, il ne flotte pas devant la caméra. Méthode : l'objet garde sa place et ses gestes
(balancement, lasso qui tourne, lancer, versement), **la main vient sur lui** par cinématique inverse du bras.

- **`PriseEnMain`** (sur le prefab de l'objet) : `poignetDroit`, `orienterDoigts` + `doigtsDroits` (la main se referme sur l'objet), `deuxMains` + `poignetGauche`, dans le repère `repere` (vide : l'objet ; pas un sous-objet qui tourne). Sphères vertes / cyan dans la vue Scène. Réglage visuel : atelier de prise en main (`Editor/Outils/AtelierPriseEnMain.cs`, voir `Outils.md`).
- **`CorpsJoueur.MainsSurObjet`** (`DefaultExecutionOrder(200)`, après les objets) : prend la `PriseEnMain` active sous la caméra ; poids lissé (`lissageMains` 0,15 s) ; bras à deux segments (coude vers `directionCoude`), puis la main orientée : doigts vers l'objet ET pouce vers l'arrière du CORPS, à l'horizontale (`CorpsJoueur.OrienterMain`). Pouce vers la caméra = la main tournait avec l'inclinaison du regard : ne pas revenir à ça.
- **Point de tenue** (`Mains.PointDeTenue`, « Tenue des objets », enfant de la caméra) : objets tenus, seau, bonbonne (`Recipient.Sortir`) et poule (`Poule.Prendre`) s'y accrochent. À zéro en temps normal ; si le poignet voulu est hors de portée (> 90 % du bras depuis l'épaule), le point **recule** d'abord à même hauteur (remonter vers l'épaule collait l'objet à la caméra) ; calculé sans le décalage actuel (pas de dérive), lissage 0,05 s.
- **Prise automatique** : un objet tenu SANS `PriseEnMain` est pris par en dessous (poignet 4 cm sous sa boîte, doigts vers son centre), à deux mains s'il fait plus de 35 cm de large. La boîte se mesure aussi sur le maillage (la boîte d'un rendu animé peut être bien plus large, ex. la poule).
- **Réglages posés** :
  - Lasso : poignet 6 cm sous le bas du rouleau, doigts vers son centre (main verticale).
  - Seau et bonbonne : prise sur `AnseHaut` / `Poignee`, poignet 5 cm au-dessus ; `positionEnMain` seau (0,24 ; −1,10 ; 0,12), bonbonne (0,24 ; −1,07 ; 0,20) : pendus le long de la jambe. En main, `Recipient.LateUpdate` suit la direction du regard mais pas son inclinaison.
  - Poule : dans les bras (0 ; −0,6 ; 0,3), à deux mains sous le ventre.
  - Cigarette : au repos (0,16 ; −0,26 ; 0,38) ; `positionBouche` (0,01 ; −0,085 ; 0,16), un peu avancée devant les lèvres pour que la main reste devant le plan de coupe ; prise : les doigts passent SOUS elle (la main ne la cache pas). Braise : lumière 0,25 au plus, portée 0,3 m, `couleurBraise` 1,6 (plus fort colorait tout en rouge).
- **Piège** : les maillages du corps ont `updateWhenOffscreen` (CorpsJoueur) ; sans ça, la main au visage faisait sortir la boîte du champ et le corps disparaissait par moments.
- **Buste** (`CorpsJoueur.TordreBuste`) : le buste prend l'écart entre la ligne des épaules et le regard (`torsionBuste` 1, `torsionMax` 90°) : à l'arrêt, les épaules suivent la souris, les jambes font leur pas de rotation.
- Vue vers le bas : `avanceRegardBas` 0,30 (on voit torse, pieds, objet, pas le col).
- **Pas encore fait / pas vérifié** : PriseEnMain réglée à la main pour sac, panier, selle, brosse, pistolet, pancarte, brouette (deux mains) ; le geste de ramasser (clips `Take_floor`, `Take_table_L/R`) ; la main pendant les gestes de puiser/verser et pendant le lasso qui tourne ou le lancer.

## ObjetTenu : base des objets tenus

- En main : enfant du point de tenue à `positionEnMain`, **réglée sur le script** (jamais déduite de la place dans un prefab : cause du bug « seau sur la tête »). `PlacerEnMain()` se surcharge (balancement, geste).
- Posé : `Poser(joueur)` (devant lui, au sol par raycast) ou `PoserA(position, rotY)` ; repris avec [E] (`Decrire` / `Interagir` → `Inventaire.Prendre`). `prise` : collider actif seulement posé.
- `Porter(main)` : tenu par un employé. `Ranger()` : caché, garde son contenu. `EnMain`, `EstPose`, `Image`, `Nom`.

### Panier
- `contenance` 6 œufs ; `oeufsVisibles` selon `Oeufs`. `Recevoir(oeuf)` : l'œuf vole en courbe puis se pose ; `Places` compte ceux en route ; `Plein`. `RetirerOeuf()` (vente), `RestaurerOeufs(n)`, `Copier()` (vide, rangé), `Ouverture`, `Bornes`.
- En main : balancement ; les œufs glissent sur un ressort amorti (adhérence, petits sauts, roulis). `AuRamassage` : le panier vient plus près et se redresse.
- Test : `remplirPourTester` + `oeufsTest`. Liste `Tous` (le premier sert de modèle aux nouveaux paniers).

### SacGraines
- Un prefab par taille, même script : `type` (SacGraines5/10/20), `graines` (fiche Nourriture), `contenance` (kg). Prix : `ReglagesRanch.prixSacsGraines` (même ordre que `sacsGraines`).
- `Quantite`, `Vide`, `Retirer(kg)`, `RestaurerQuantite`, `Nouveau()` (copie pleine et rangée).
- `Ouvert` / `Ouvrir()` : le haut (« Repli ») se détache une fois coupé ; `Ouverture` = d'où coulent les graines ; `Taille` = son BoxCollider.
- Vide après un versement : détruit (par `RemplissageMangeoire` ou l'employé).

### Cigarette
- Clic gauche maintenu : portée à la bouche, elle se consume (`dureeTotale` 15 s), la braise s'attise, les poumons se remplissent (`poumons` 2,5 s). Relâché : fumée recrachée selon la bouffée. Finie : quitte l'inventaire après le dernier crachat.
- `Reste` (1 → 0), `RestaurerReste`, `Copier`, liste `Toutes`. Aucun effet de jeu (ambiance).
- Pas utilisable pendant un geste, un menu, au volant, ni curseur libre.

### Lasso (+ CordeSimulee, ICibleLasso)
Utilisable à pied et à cheval (`[DefaultExecutionOrder(100)]` : après Cheval).

| État | Ce qui se passe | Sortie |
|---|---|---|
| Roule | rouleau en main | clic gauche (même si des bêtes suivent déjà) → Tourne |
| Tourne | la boucle tourne au-dessus de la tête, la charge monte (`dureeCharge`) | relâché → Vole |
| Vole | lancée vers le centre de l'écran (`vitesseLancer` selon la charge + élan), gravité, corde limitée à `longueurCorde` (16 m) | bête sous la boucle → Attache ; sol → AuSol |
| AuSol | corde simulée posée au sol | clic → Enroule |
| Enroule | la main tire par à-coups, la boucle glisse vers le joueur | proche → Revient |
| Revient | la corde rentre dans le rouleau | → Roule |
| Attache | la boucle serre le cou d'une `ICibleLasso` | cible plus tenue → Enroule |

- En vol : SphereCast ; un sol assez large (3 appuis sur 4) la pose ; le dessus d'une barre la fait glisser ; de côté, elle rebondit. Prise si une cible libre est à moins de `rayonPrise` du centre.
- Attaché : clic droit = `EnleverLeLasso` ; bête sauvage qui se débat : clic (ou appui si `TenuDoux`) = `Tirer()`. `ChangerDeCible(nouvelle)` : la bête sauvage maîtrisée laisse sa place à son espèce.
- **Sur un cheval** (Benjamin : « le lasso doit correctement s'attacher au cou ») : la boucle serre le vrai cou du modèle animé entre `neck_1` et `neck_2` (`placeSurLeCou` 0,6), dans le plan en travers du cou, sur son **profil réel** : 36 rayons sur les triangles de la peau (`PeauAnimee`) + `margeCou` 2 cm, remesuré toutes les 4 images ; nœud en haut. Pièges évités : un cercle flotte (cou haut et étroit) ; les sommets seuls (épars en low poly) sous-estiment le cou ; entre `neck_2` et la tête, la boucle passe derrière la mâchoire. Autres bêtes : un point fixe de leur repère (`CouDe`).
- **Mauvaise bête** (2026-12-21, « un feedback si on emmène une bête qui n'est pas demandée », codé, à essayer) : si un commerçant attend des bêtes,
  `FicheLasso` montre « 437 kg, min. 500 kg » en rouge avec une croix (« 512 kg » en vert avec une coche si elle convient). Emmenée, choisie ou dans
  l'enclos : `RepereMauvaiseBete` garde la croix et le poids au-dessus d'elle (30 m). **Au lasso : « c'était sympa ». Dans la remorque : retiré le 2026-12-23** (« pas intuitif de le mettre comme ça, là » ; à essayer, ce qui le remplace est ouvert). Règle : `NegociationCommercant.Convient` (adulte et assez lourde
  pour au moins un commerçant qui attend). Personne n'attend : rien. Pas encore branché sur les missions de vente du jeu principal.
- **Une bête du ranch prise** (2026-12-17) : `FicheLasso` montre son nom, son poids et sa qualité sous le viseur tant qu'elle est au bout ;
  la colonne du choix s'ouvre toute seule (`Interaction.ChoixDuLasso`), à pied comme à cheval : (2026-12-20 : « Choisir cette bête », « Reproduire avec X », « Lâcher le lasso » ; avant :) « Faire suivre X » (`Detacher` : la corde
  revient, elle suit), « Relâcher X » (= clic droit), « Retour » (elle reste au bout ; à pied [E] rouvre la colonne, sans la viser).
- `Lasso.Retient(bovin)` / `QuiTient` : le lasso qui tient cette bête. Les bêtes qui suivent n'empêchent plus de monter à cheval ni de
  sortir le lasso.
- **Le cheval peut tenir la corde** (`CordeDeSelle`, voir `Education.md`) : viser la selle et y poser la corde ; le lasso quitte l'inventaire, la bête reste au cheval ; `Attachee`, `Rattacher`.
- Dessin : deux LineRenderer (boucle 36 points, corde 64). En l'air, forme calculée (goutte pincée, irrégularités, ondulation). Au sol : `CordeSimulee` (Verlet : gravité, frottement, raideur de la boucle, pas d'étirement, dégagement par `Physics.ComputePenetration` avec une sonde « SondeCorde » en trigger, couche Ignore Raycast). `CordeSimulee.FixerFin(position)` tient le dernier point (tuyau d'arrosage, longe).
- **Le son de la corde** (`LassoSon`, 2026-12-20, VALIDÉ) : calé sur `LassoTraction`. Coup de la bête = `Bete_…` (tenu 0,5 s), clic de John = `John_…` (0,32 s), corde au
  bout = `Bete_…` tant qu'il force ; il s'éteint avec le geste, rien quand la corde pend. Entièrement en 3D : John tire = à sa main ; la bête tire = sur la corde, vers elle (2,5 m au plus). Réglage `volumeCorde` (prefab Lasso). Pas sur une bête sauvage ni un cheval.
  Morceaux dans `Resources/Sons/Lasso`, tous de « Rope Tightening » (EugeneEverett, CC0, https://freesound.org/people/EugeneEverett/sounds/596513/), coupés
  dans l'extrait MP3 ; à refaire depuis l'original : `python -I Tools/Son/decouper.py <original> Assets/Ranch/Resources/Sons/Lasso Bete_01:0.96:1.1
  Bete_02:5.86:1.15 Bete_03:10.66:1.2 Bete_04:11.92:1.2 Bete_05:17.34:1.2 John_01:8.80:0.75 John_02:12.46:0.75 John_03:14.48:0.75 John_04:19.68:0.75`.
- `ICibleLasso` : `Nom`, `transform`, `PeutEtreAttrapee`, `Attraper(mains, lasso)`, `TenueAuLasso(mains, lasso)`, `EnleverLeLasso(mains)`. Implémenté par `Bovin` (libre, pas sauvage) et `BeteSauvage`.
- Prix `prixLasso` ; magasin de matériel ; modèle des lassos achetés = `Lasso.Tous[0]`.

### Selle
Dans chaque box de l'écurie (voir `Chevaux.md`) : on la prend, [E] sur un cheval la lui met (`Selle.MettreSur`) ; la touche de dépose sur un cheval sellé, mains vides, la reprend (`QuitterLeCheval`), ou « Reprendre la selle » dans la colonne des actions (grisée si l'inventaire est plein). `Porteur`, `Toutes`. `RemettreAuBox` (chargement d'une sauvegarde). Non sauvegardée.

### Brosse
Prefab `Objets/Brosse` : tenue poils vers l'avant. « Brosser » dans la colonne des actions d'un cheval lance le mini-jeu de brossage (`LavageCheval.Brosser`, voir `Lavage.md`) ; les réglages du brossage sont sur le prefab de la brosse.

### Licol, Longe
Prefabs `Objets/Licol`, `Objets/Longe` : le licol se met par un mini-jeu de mousquetons (`MiniJeuMousqueton`) ; la longe s'attache à son anneau du bas (même geste) et le cheval suit, retenu par une `CordeSimulee` de 1,5 m partant de la main droite. Voir `Elevage.md`.

### TuyauArrosage
Le pistolet du poste de lavage de l'écurie (voir `Lavage.md`) : [E] sur un cheval dans son box le lave ; [G] le pose au sol (`PoserA`, un peu relevé) ; [E] sur l'enrouleur le range (`RangementTuyau` → `RemettreAuPoste`). `AuPoste`, `Masquer` (pendant le mini-jeu), `Tous`. Non sauvegardé : retourne au poste au chargement.

## PoseObjets (sur le joueur) : poser un ObjetAPoser

Quand l'objet en main est un `ObjetAPoser`, `Interaction` lui laisse la main (sauf si on vise un rangement).

- **Abreuvoir simple / double / relié à la source** : l'emprise (boîte des meshes) suit le regard au sol (pas de 0,5 m), contour vert ou rouge, aperçu (`Fantome`), [R] tourne de 90°, [E] pose. Valide si les 4 coins sont dans un pâturage et rien de solide dessous (OverlapBox ; bêtes et joueur ignorés). Posé : instance de `modeleSimple/Double/Source`, enfant du pâturage, vide : `AjouterAbreuvoir(...)` (aussi utilisé par la sauvegarde).
- **Abreuvoir ou mangeoire de poulailler** : pareil dans l'enclos (pas de 0,1 m), modèle pris dans les réglages, `Poulailler.AjouterAbreuvoir` / `AjouterMangeoire`.
- **Grand râtelier** : viser le râtelier (ou l'abreuvoir) d'un pâturage à moins de 4 m, [E] → `Ratelier.Ameliorer()`.
- `Modele(genre)` : le prefab de chaque sorte d'abreuvoir (le magasin s'en sert pour les contenances).
- Le contour est recréé au lancement si son lien est perdu.

## Fantome

Copie visuelle d'un objet (MeshRenderer seulement, couche Ignore Raycast, sans ombres ni collider), reconstruite si la source change. Aperçu de pose (PoseObjets) et PC.

## Porte (2026-11-13)

Une porte très simple (Benjamin : « un asset très basique ; quand le PNJ est face à une porte, qu'il l'ouvre ») : `Scripts/Objets/Porte.cs`,
prefab `Prefabs/Objets/Porte` (**Ranch > Construire la porte (prefab)**, `Editor/ConstructeurPorte.cs` ; une fois, jamais écrasée), pour
une ouverture de 1,20 × 2,50 m : origine au sol au milieu de l'ouverture, `Battant` (origine = axe des gonds, x −0,57 ; panneau 1,14 ×
2,45 × 0,05 m avec collider ; poignée des deux côtés). Le joueur : [E] l'ouvre (en s'écartant de lui) ou la ferme ; fermée, on ne passe
pas. Un PNJ (`IOuvrablePnj`, `Pnj.md`) l'ouvre en arrivant devant ; ouverte par un PNJ, elle se referme seule quand plus personne
(joueur, PNJ de `RegardConversation.Tous`) n'est à moins de `distanceLibre` (2,2 m) depuis `refermeApres` (1,5 s). Réglages :
`angleOuvert` 95°, `duree` 0,7 s. Première pose : **Ranch > Migrations > Agence des Fox : porte du bureau du patron** (dans
l'ouverture du bureau, prefab `InterieurAgenceFox` ; copie d'avant dans `Sauvegardes/`). Pas encore : un son, une serrure.
